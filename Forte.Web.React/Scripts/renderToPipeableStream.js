const callbackPipe = (callback, pipe, error) => {
  callback(error, null, (res) => {
    pipe(res);
    return true;
  });
};

module.exports = (
  callback,
  componentName,
  jsonContainerId,
  props = {},
  scriptFiles,
  nameOfObjectToSaveProps,
  nameOfGlobalDataToSave,
  globalData,
  options = {},
) => {
  try {
    scriptFiles.forEach((scriptFile) => {
      require(scriptFile);
    });

    const ReactDOMServer = global["ReactDOMServer"];
    const React = global["React"];
    const componentRepository = global["__react"] || {};

    const path = componentName.split(".");
    let component = componentRepository[path[0]];

    for (let segment = 1; segment < path.length; segment++) {
      component = component[path[segment]];
    }

    if (options.serverOnly) {
      // React < 18 has no renderToPipeableStream
      if (typeof ReactDOMServer.renderToPipeableStream !== "function") {
        const res = ReactDOMServer.renderToStaticNodeStream(
          React.createElement(component, props),
        );

        callback(null, res);
        return;
      }

      let shellFailed = false;

      const { pipe } = ReactDOMServer.renderToPipeableStream(
        React.createElement(component, props),
        {
          onAllReady() {
            if (shellFailed) return;
            // Errors inside <Suspense> are recoverable: React rendered the fallback.
            callbackPipe(callback, pipe, null);
          },
          onShellError(err) {
            shellFailed = true;
            callback(err, null);
          },
          onError(err) {
            console.error(err);
          },
          identifierPrefix: options.identifierPrefix ?? undefined,
        },
      );
      return;
    }

    let shellFailed = false;
    const bootstrapScriptContent = `(window.${nameOfObjectToSaveProps} = window.${nameOfObjectToSaveProps} || {})['${jsonContainerId}'] = ${JSON.stringify(
      props,
    )};`;

    const { pipe } = ReactDOMServer.renderToPipeableStream(
      React.createElement(component, props),
      {
        bootstrapScriptContent: bootstrapScriptContent,
        onShellReady() {
          if (options.enableStreaming) {
            callbackPipe(callback, pipe, null);
          }
        },
        onShellError(err) {
          shellFailed = true;
          callback(err, null);
        },
        onAllReady() {
          if (shellFailed || options.enableStreaming) return;
          // Errors inside <Suspense> are recoverable: React rendered the fallback.
          callbackPipe(callback, pipe, null);
        },
        onError(err) {
          console.error(err);
        },
        identifierPrefix: options.identifierPrefix ?? undefined,
      },
    );
  } catch (err) {
    callback(err, null);
  }
};
