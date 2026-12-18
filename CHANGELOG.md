# Changelog

## 2.1.0

### Behavior changes

Versions 1.0.3 to 2.0.0 ignored several options in `RenderAsync`. This release makes them work as intended, so the output changes when you upgrade:

- `RenderAsync` streams by default again (`EnableStreaming` is `true`). Content inside `<Suspense>` that is still loading is written first as its fallback, then streamed in with inline scripts that swap it in on the client. Pass `enableStreaming: false` to keep getting fully resolved HTML.
- With `UseIdentifierPrefix` enabled, `useId` values now include the prefix in `RenderAsync` and in server-rendered `RenderToStringAsync` output.
- `RenderToStringAsync` sets the global data to an empty object instead of `null` when `GlobalData` isn't set.
- `EnableStreaming` is ignored for server-only rendering in `RenderAsync`.
- With React 18 and later, server-only rendering in `RenderAsync` uses `renderToPipeableStream` instead of `renderToStaticNodeStream`, which React 19 removed:
  - It always waits for all content, including `<Suspense>` boundaries, before writing the response.
  - The HTML now contains React's comment markers, such as `<!-- -->` between adjacent text nodes and `<!--$-->` / `<!--/$-->` around `<Suspense>` boundaries. Update any code or snapshot tests that compare server-only HTML.
  - If a component inside a `<Suspense>` boundary throws, the output keeps the boundary's fallback, because nothing hydrates on the client. The error is logged to the Node console.
- With React 16 and 17, server-only rendering in `RenderAsync` still uses `renderToStaticNodeStream`, and its output doesn't change.

### Changes

- Added `useIdentifierPrefix` parameter on `UseReact`.
- Server-only rendering in `RenderAsync` works with React 19.

### Fixes

- `RenderAsync` no longer fails when a component inside a `<Suspense>` boundary throws. React renders the boundary's fallback instead, and the error is logged to the Node console. Errors outside any boundary still fail the call.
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
