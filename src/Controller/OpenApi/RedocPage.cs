namespace Idtp.Controller.OpenApi;

internal static class RedocPage
{
    public const string Html = """
        <!doctype html>
        <html lang="en">
          <head>
            <meta charset="utf-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1" />
            <title>MIDTP Platform API — Reference</title>
            <link rel="preconnect" href="https://fonts.googleapis.com" />
            <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin />
            <link
              href="https://fonts.googleapis.com/css2?family=JetBrains+Mono:wght@400;500&family=Plus+Jakarta+Sans:wght@400;500;600;700&display=swap"
              rel="stylesheet"
            />
            <style>
              body { margin: 0; padding: 0; background: #ffffff; }
            </style>
          </head>
          <body>
            <div id="redoc-container"></div>
            <script type="module">
              import { init } from "https://cdn.redoc.ly/redoc/v3.4.2/bundles/redoc.standalone.js";
              init(
                "/openapi/v1.json",
                {
                  requiredPropsFirst: true,
                  pathInMiddlePanel: true,
                  nativeScrollbars: true,
                  hideDownloadButton: false,
                  theme: {
                    typography: {
                      fontSize: "14px",
                      fontFamily: "'Plus Jakarta Sans', system-ui, -apple-system, sans-serif",
                      headings: { fontFamily: "'Plus Jakarta Sans', system-ui, sans-serif", fontWeight: "700" },
                      code: { fontSize: "13px", fontFamily: "'JetBrains Mono', monospace" }
                    },
                    colors: { primary: { main: "#0f766e" } },
                    sidebar: { width: "280px", backgroundColor: "#f8fafc" }
                  }
                },
                document.getElementById("redoc-container")
              );
            </script>
          </body>
        </html>
        """;
}
