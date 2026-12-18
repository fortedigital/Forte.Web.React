using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Forte.Web.React.Configuration;
using Jering.Javascript.NodeJS;
using Microsoft.Extensions.DependencyInjection;

namespace Forte.Web.React.React;

public interface IReactService
{
    string GetInitJavascript();
    Task<IReadOnlyCollection<string>> GetAvailableComponentNames();

    Task RenderAsync(TextWriter writer, string componentName, object? props = null, RenderOptions? options = null);

    Task<string> RenderToStringAsync(string componentName, object? props = null, RenderToStringOptions? options = null);
}

public class ReactService : IReactService
{
    private List<Component> Components { get; } = new();

    private readonly INodeJSService _nodeJsService;
    private readonly ReactConfiguration _config;
    private readonly IJsonSerializationService _jsonService;
    
    private const string ContainerAttribute = "data-react-root";
    private const string CloseContainerTag = "</div>";
    
    private static readonly Dictionary<Type, string> MethodToNodeJsScriptName = new()
    {
        { typeof(HttpResponseMessage), "renderToPipeableStream.js" }, { typeof(string), "renderToString.js" }
    };

#if NET6_0_OR_GREATER
    public static IReactService Create(IServiceProvider serviceProvider)
    {
        return new ReactService(
            serviceProvider.GetRequiredService<INodeJSService>(),
            serviceProvider.GetRequiredService<ReactConfiguration>(),
            serviceProvider.GetRequiredService<IJsonSerializationService>());
    }

    private ReactService(INodeJSService nodeJsService, ReactConfiguration config, IJsonSerializationService jsonService)
    {
        _nodeJsService = nodeJsService;
        _config = config;
        _jsonService = jsonService;
    }
#endif

#if NET48
    public ReactService(INodeJSService nodeJsService, ReactConfiguration config)
    {
        _nodeJsService = nodeJsService;
        _config = config;
        _jsonService = new JsonSerializationService(new ReactJsonSerializerOptions().Options);
    }

    public ReactService(INodeJSService nodeJsService, IJsonSerializationService jsonService, ReactConfiguration config)
    {
        _nodeJsService = nodeJsService;
        _config = config;
        _jsonService = jsonService;
    }
#endif

    private async Task<T> InvokeRenderTo<T>(Component component, object? props = null, object? globalData = null, params object[] args)
    {
        var allArgs = new List<object>()
        {
            component.Path,
            component.JsonContainerId,
            props,
            _config.ScriptUrls,
            _config.NameOfObjectToSaveProps,
            _config.NameOfGlobalDataToSave,
            globalData
        };
        allArgs.AddRange(args);

        var type = typeof(T);
        var nodeJsScriptName = MethodToNodeJsScriptName[type];

        if (_config.UseCache)
        {
            var (success, cachedResult) = await _nodeJsService
                .TryInvokeFromCacheAsync<T>(nodeJsScriptName, args: allArgs.ToArray())
                .ConfigureAwait(false);

            if (success)
            {
                return cachedResult!;
            }
        }

        using var stream = GetStreamFromEmbeddedScript(nodeJsScriptName);

        var result = await _nodeJsService.InvokeFromStreamAsync<T>(stream,
                nodeJsScriptName,
                args: allArgs.ToArray())
            .ConfigureAwait(false);

        return result!;
    }

    public async Task<string> RenderToStringAsync(string componentName, object? props = null,
        RenderToStringOptions? options = null)
    {
        options ??= new RenderToStringOptions();
        var component = new Component(componentName, props, options.RenderingMode, options.ContainerOptions);
        Register(component);

        if (_config.IsServerSideDisabled || component.RenderingMode == RenderingMode.Client)
        {
            return WrapRenderedStringComponent(string.Empty, component);
        }

        var nodeOptions = new
        {
            IdentifierPrefix = IdentifierPrefixFor(component),
        };

        var result = await InvokeRenderTo<string>(component, props, options.GlobalData, nodeOptions)
            .ConfigureAwait(false);

        return WrapRenderedStringComponent(result, component);
    }

    public async Task RenderAsync(TextWriter writer, string componentName, object? props = null,
        RenderOptions? options = null)
    {
        options ??= new RenderOptions();
        var component = new Component(componentName, props, options.RenderingMode, options.ContainerOptions);
        Register(component);

        await writer.WriteAsync(OpenContainerTag(component)).ConfigureAwait(false);

        if (_config.IsServerSideDisabled || component.RenderingMode == RenderingMode.Client)
        {
            await writer.WriteAsync(CloseContainerTag).ConfigureAwait(false);
            return;
        }

        var streamingOptions = new
        {
            options.EnableStreaming,
            ServerOnly = component.RenderingMode == RenderingMode.Server,
            IdentifierPrefix = IdentifierPrefixFor(component),
        };

        var result = await InvokeRenderTo<HttpResponseMessage>(component, props, options.GlobalData, streamingOptions)
            .ConfigureAwait(false);

        using var reader = new StreamReader(await result.Content.ReadAsStreamAsync().ConfigureAwait(false));

        char[] buffer = new char[1024];
        int numChars;

        while ((numChars = await reader.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) != 0)
        {
            await writer.WriteAsync(buffer, 0, numChars).ConfigureAwait(false);
        }

        await writer.WriteAsync(CloseContainerTag).ConfigureAwait(false);
    }

    public async Task<IReadOnlyCollection<string>> GetAvailableComponentNames()
    {
        const string getAvailableComponentNames = "getAvailableComponentNames.js";

        if (_config.UseCache)
        {
            var (success, cachedResult) = await _nodeJsService
                .TryInvokeFromCacheAsync<string[]>(getAvailableComponentNames, args: new[] { _config.ScriptUrls })
                .ConfigureAwait(false);

            if (success)
            {
                return cachedResult!;
            }
        }

        using var stream = GetStreamFromEmbeddedScript(getAvailableComponentNames);

        var result = await _nodeJsService.InvokeFromStreamAsync<string[]>(stream,
                getAvailableComponentNames, args: new[] { _config.ScriptUrls })
            .ConfigureAwait(false);

        return result!;
    }

    private static Stream GetStreamFromEmbeddedScript(string scriptName)
    {
        var currentAssembly = typeof(ReactService).Assembly;

        var manifestResourceName = $"Forte.Web.React.Scripts.{scriptName}";
        var stream = currentAssembly.GetManifestResourceStream(manifestResourceName) ??
                     throw new InvalidOperationException(
                         $"Could not get manifest resource with name - {manifestResourceName}");

        return stream;
    }

    private static string WrapRenderedStringComponent(string? renderedStringComponent, Component component)
    {
        if (renderedStringComponent is null)
        {
            throw new ArgumentNullException(nameof(renderedStringComponent));
        }
        
        return $"{OpenContainerTag(component)}{renderedStringComponent}{CloseContainerTag}";
    }

    public string GetInitJavascript()
    {
        var componentInitiation = Components.Where(IsInitRequired).Select(GetInitJavascriptSource);

        return $"<script>{string.Join("", componentInitiation)}</script>";
    }

    private string GetInitJavascriptSource(Component c)
    {
        var shouldHydrate = !_config.IsServerSideDisabled && c.RenderingMode == RenderingMode.ClientAndServer;
        return shouldHydrate ? Hydrate(c) : Render(c);
    }

    private static bool IsInitRequired(Component c) => c.RenderingMode.HasFlag(RenderingMode.Client);

    private static string GetElementById(string containerId) => $"document.getElementById(\"{containerId}\")";

    private string CreateElement(Component component)
    {
        var element =
            $"React.createElement(window.__react.{component.Path}, window.{_config.NameOfObjectToSaveProps}[\"{component.JsonContainerId}\"])";

        return _config.StrictMode ? $"React.createElement(React.StrictMode, null, {element})" : element;
    }

    private string Render(Component component)
    {
        var bootstrapScript =
            $"(window.{_config.NameOfObjectToSaveProps} = window.{_config.NameOfObjectToSaveProps} || {{}})[\"{component.JsonContainerId}\"] = {_jsonService.Serialize(component.Props)};";

        var elementById = GetElementById(component.ContainerId);
        var element = CreateElement(component);
        var options = GetIdentifierPrefix(component);

        return bootstrapScript + (_config.ReactVersion.Major < 18
            ? $"ReactDOM.render({element}, {elementById});"
            : $"ReactDOMClient.createRoot({elementById}{options}).render({element});");
    }

    private string Hydrate(Component component)
    {
        var elementById = GetElementById(component.ContainerId);
        var element = CreateElement(component);
        var options = GetIdentifierPrefix(component);

        return _config.ReactVersion.Major < 18
            ? $"ReactDOM.hydrate({element}, {elementById});"
            : $"ReactDOMClient.hydrateRoot({elementById}, {element}{options});";
    }

    private string? IdentifierPrefixFor(Component component) =>
        _config.UseIdentifierPrefix ? component.ContainerId : null;

    private string GetIdentifierPrefix(Component component) => IdentifierPrefixFor(component) is { } prefix
        ? $", {{ identifierPrefix: '{prefix}' }}"
        : string.Empty;
    
    private void Register(Component component)
    {
        if (Components.Any(x => x.ContainerId == component.ContainerId))
        {
            throw new InvalidOperationException($"Duplicate container id '{component.ContainerId}'.");
        }

        Components.Add(component);
    }

    private static string OpenContainerTag(Component component)
    {
        var className = component.ContainerOptions?.ClassName != null 
            ? $" class=\"{WebUtility.HtmlEncode(component.ContainerOptions.ClassName)}\"" 
            : "";
        
        return $"<div id=\"{component.ContainerId}\"{className} {ContainerAttribute}=\"{WebUtility.HtmlEncode(component.Path)}\">";
    }
}

public class RenderOptions
{
    public RenderOptions() : this(RenderingMode.ClientAndServer, true)
    {
    }
    
    public RenderOptions(bool serverOnly, bool enableStreaming = true) : this(
        serverOnly ? RenderingMode.Server : RenderingMode.ClientAndServer, enableStreaming)
    {
    }

    public RenderOptions(RenderingMode renderingMode, bool enableStreaming = true)
    {
        RenderingMode = renderingMode;
        EnableStreaming = enableStreaming;
    }

    public RenderingMode RenderingMode { get; }
    public object? GlobalData { get; init; }
    public bool EnableStreaming { get; }
    public ContainerOptions? ContainerOptions { get; init; }
}
