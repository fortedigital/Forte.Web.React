# Changelog

## 2.0.0

### Breaking changes

- Add custom `id` and `class` attributes on React `<div>` mounting wrapper through `ContainerOptions`: on `IReactComponent.ContainerOptions`, `RenderToStringOptions.ContainerOptions` and `RenderOptions.ContainerOptions`.
- Every container element has a `data-react-root` attribute holding the component name.
- Add `RenderToStringOptions`, which groups the options for `RenderToStringAsync`.

#### `IReactService.RenderToStringAsync` takes an options object

```diff
- Task<string> RenderToStringAsync(string componentName, object? props = null,
-     RenderingMode renderingMode = RenderingMode.ClientAndServer, object? globalData = null);
+ Task<string> RenderToStringAsync(string componentName, object? props = null,
+     RenderToStringOptions? options = null);
```

Callers:

```diff
- await reactService.RenderToStringAsync("MyComponent", props, RenderingMode.Server, globalData);
+ await reactService.RenderToStringAsync("MyComponent", props, new RenderToStringOptions
+ {
+     RenderingMode = RenderingMode.Server,
+     GlobalData = globalData,
+ });
```

Custom `IReactService` implementations and decorators must update their `RenderToStringAsync` signature and pass `options` through.

#### `IReactComponent` has a `ContainerOptions` property

Every `IReactComponent` implementation must add it:

```diff
  public class ExampleComponent : IReactComponent<ExampleComponentProps>
  {
      public string Path => "Example";
      public RenderingMode RenderingMode { get; set; }
      public ExampleComponentProps Props { get; set; }
+     public ContainerOptions? ContainerOptions { get; set; }
  }
```

#### `React` / `ReactAsync` HtmlHelpers for component names take `RenderToStringOptions` instead of `globalData`

```diff
- @await Html.ReactAsync("MyComponent", props, globalData)
+ @await Html.ReactAsync("MyComponent", props, new RenderToStringOptions { GlobalData = globalData })
```

The same change applies to the `React` helpers for .NET Framework. Calls that didn't pass `globalData` don't need changes.
