namespace Forte.Web.React.React;

public class RenderToStringOptions
{
    public RenderToStringOptions()
    {
    }

    internal RenderToStringOptions(IReactComponent component, object? globalData = null)
    {
        RenderingMode = component.RenderingMode;
        ContainerOptions = component.ContainerOptions;
        GlobalData = globalData;
    }

    public RenderingMode RenderingMode { get; init; } = RenderingMode.ClientAndServer;
    public object? GlobalData { get; init; }
    public ContainerOptions? ContainerOptions { get; init; }
}
