# Changelog

## 2.1.0

### Changes

- `RenderAsync` streams by default again (`EnableStreaming` is `true`). Content inside `<Suspense>` that is still loading is written first as its fallback, then streamed in with inline scripts that swap it in on the client. Pass `enableStreaming: false` to get fully resolved HTML.
- `RenderAsync` sets the global data on every call, to an empty object when `GlobalData` isn't set.
- Added `useIdentifierPrefix` parameter on `UseReact`.
- Added `RenderOptions.GlobalData` for `RenderAsync`.
- Server-only rendering in `RenderAsync` works with React 19.

### Fixes

- `RenderAsync` ignored `UseIdentifierPrefix`, `EnableStreaming` and server-only rendering since 1.0.3.
- `RenderToStringAsync` didn't apply `UseIdentifierPrefix` on the server, which could cause hydration mismatches when using React's `useId` hook.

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
