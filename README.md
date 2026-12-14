![ForteDigital](https://avatars.githubusercontent.com/u/31007705?s=200&v=4)

# Forte.Web.React

[![Nuget](https://img.shields.io/nuget/vpre/Forte.Web.React?label=nuget)](https://www.nuget.org/packages/Forte.Web.React)
[![Downloads](https://img.shields.io/nuget/dt/Forte.Web.React?label=downloads)](https://www.nuget.org/packages/Forte.Web.React)
![target core](https://img.shields.io/badge/target-.Net%20Core%206.0-%23512bd4)
![target framework](https://img.shields.io/badge/target-.Net%204.8-%23512bd4)
[![License](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/fortedigital/Forte.Web.React/blob/master/LICENSE)
![GitHub Workflow Status (with event)](https://img.shields.io/github/actions/workflow/status/fortedigital/Forte.Web.React/build.yml)

Unlock the power of Server Side rendered React components within your ASP.NET Core MVC or ASP.NET MVC applicaiton.
**Forte.Web.React** can render components on server only, client only, on both - using hydration.
This library uses an out-of-process Node Service using [Javascript.NodeJS](https://github.com/JeringTech/Javascript.NodeJS) as a C# proxy.

## Examples

- [ASP.NET Core Example](examples/Forte.Web.React.Examples.Core)
- [ASP.NET (Framework) Example](examples/Forte.Web.React.Examples.Framework)

## Usage (.Net Core)

For .Net Framework usage, check the example mentioned above.

```
  services.AddReact(nodeJsProcessOptions => {...}, configureOutOfProcessNodeJS => {...})
```

```
  app.UseReact(filesToInclude, new Version("x.x.x"));
```

#### Optional `ReactService` decoration

To give client code possibility to decorate with custom behavior rendering to string done by `React` to log or send some metrics optional parameter `reactServiceFactory` is exposed in `AddReact` method. Sample usage can look as follow:

```
  var customReactServiceFactory = new CustomReactServiceFactory();
  services.AddReact(
                nodeJsProcessOptions => { },
                configureOutOfProcessNodeJS => { },
                customReactServiceFactory);
```

```
  internal class CustomReactServiceFactory : IReactServiceFactory
  {
      public IReactService Create(IServiceProvider serviceProvider)
      {
          return new CustomReactServiceDecorator(ReactService.Create(serviceProvider));
      }
  }

  internal class CustomReactServiceDecorator : IReactService
  {
    private readonly IReactService _reactService;

    public CustomReactServiceDecorator(IReactService reactService)
    {
      _reactService = reactService;
    }

    public Task<string> RenderToStringAsync(string componentName, object? props = null,
        RenderToStringOptions? options = null)
    {
      // decorator logic
      return _reactService.RenderToStringAsync(componentName, props, options);
    }

    public string GetInitJavascript()
    {
      // decorator logic
      return _reactService.GetInitJavascript();
    }
  }
```

#### Container element

Every rendered component is wrapped in a container element with a `data-react-root` attribute holding the component name:

```
<div id="1a2b3c4d" data-react-root="MyComponent">...</div>
```

A custom container `id` and `class` can be set with `ContainerOptions`.

When rendering an `IReactComponent`, the component carries its own `RenderingMode` and `ContainerOptions`. Set them where the component is created, so that each render gets its own id:

```
@await Html.ReactAsync(new ExampleComponent
{
    Props = Model.Props,
    RenderingMode = RenderingMode.ClientAndServer,
    ContainerOptions = new ContainerOptions { Id = "my-component", ClassName = "my-component-root" },
}, globalData)
```

When rendering by component name, pass `RenderToStringOptions`:

```
@await Html.ReactAsync("MyComponent", props, new RenderToStringOptions
{
    GlobalData = globalData,
    ContainerOptions = new ContainerOptions { Id = "my-component", ClassName = "my-component-root" },
})
```

When streaming, set it on `RenderOptions`:

```
await reactService.RenderAsync(writer, "MyComponent", props, new RenderOptions(RenderingMode.ClientAndServer)
{
    ContainerOptions = new ContainerOptions { Id = "my-component", ClassName = "my-component-root" },
});
```

The id may contain only `A-Z`, `a-z`, `0-9`, `_` and `-`. Rendering two components with the same container id in one request throws an `InvalidOperationException`.

## Migrating from 1.x to 2.0

See [CHANGELOG.md](CHANGELOG.md#200).
