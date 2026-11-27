namespace CatholicConnect.Report.API.Common
{
    /// <summary>
    /// One choice card on a start page, for example the Swagger UI or Scalar link.
    /// </summary>
    /// <param name="Name">Card title.</param>
    /// <param name="Description">One short sentence under the title.</param>
    /// <param name="Href">Address the card opens.</param>
    public sealed record ApiStartPageLink(string Name, string Description, string Href);

    /// <summary>
    /// One row of the list below the cards, for example a service and its path template.
    /// </summary>
    /// <param name="Name">Row label.</param>
    /// <param name="Detail">Row detail, shown as code.</param>
    public sealed record ApiStartPageItem(string Name, string Detail);

    /// <summary>
    /// Everything a start page shows. A blank <paramref name="ListHeading"/> leaves the list out.
    /// </summary>
    /// <param name="Title">Page heading and browser title.</param>
    /// <param name="Subtitle">One sentence under the heading.</param>
    /// <param name="Links">The choice cards.</param>
    /// <param name="ListHeading">Heading of the list below the cards.</param>
    /// <param name="ListHint">Sentence under the list heading.</param>
    /// <param name="Items">The list rows.</param>
    /// <param name="Footer">Small text at the bottom, for example the environment name.</param>
    public sealed record ApiStartPageModel(string Title, string Subtitle, IReadOnlyList<ApiStartPageLink> Links, string ListHeading, string ListHint, IReadOnlyList<ApiStartPageItem> Items, string Footer);

    /// <summary>
    /// Builds the HTML start page that the gateway and every service show at "/": the choice between the Swagger UI and Scalar,
    /// and optionally a list. One page for all hosts keeps their design the same; it needs no script and loads nothing from outside.
    /// </summary>
    public static class ApiStartPage
    {
        /// <summary>Card title of the Swagger UI link.</summary>
        public const string SwaggerName = "Swagger UI";

        /// <summary>Card text of the Swagger UI link.</summary>
        public const string SwaggerDescription = "Try the endpoints in an interactive explorer.";

        /// <summary>Card title of the Scalar link.</summary>
        public const string ScalarName = "Scalar";

        /// <summary>Card text of the Scalar link.</summary>
        public const string ScalarDescription = "Read the API reference in a modern, searchable layout.";

        /// <summary>
        /// Builds the start page. Every text of the model is HTML-encoded.
        /// </summary>
        /// <param name="model">What the page shows.</param>
        /// <returns>The HTML document.</returns>
        public static string Html(ApiStartPageModel model)
        {
            ArgumentNullException.ThrowIfNull(model);

            var cards = new StringBuilder();
            foreach (var link in model.Links)
            {
                cards.Append("<a class=\"card\" href=\"").Append(WebUtility.HtmlEncode(link.Href)).Append("\"><h2>")
                    .Append(WebUtility.HtmlEncode(link.Name)).Append("</h2><p>")
                    .Append(WebUtility.HtmlEncode(link.Description)).Append("</p><span>Open &rarr;</span></a>");
            }

            var list = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(model.ListHeading))
            {
                list.Append("<section><h3>").Append(WebUtility.HtmlEncode(model.ListHeading)).Append("</h3><p class=\"hint\">")
                    .Append(WebUtility.HtmlEncode(model.ListHint)).Append("</p><ul class=\"list\">");
                foreach (var item in model.Items)
                {
                    list.Append("<li><strong>").Append(WebUtility.HtmlEncode(item.Name)).Append("</strong><code>")
                        .Append(WebUtility.HtmlEncode(item.Detail)).Append("</code></li>");
                }

                list.Append("</ul></section>");
            }

            string title = WebUtility.HtmlEncode(model.Title);

            return $$"""
                <!DOCTYPE html>
                <html lang="en">
                <head>
                    <meta charset="utf-8">
                    <meta name="viewport" content="width=device-width, initial-scale=1">
                    <title>{{title}}</title>
                    <style>
                        :root { --bg: #f4f5f7; --card: #ffffff; --text: #1b1f24; --muted: #5b6672; --border: #e3e6ea; --accent: #a61e3a; --code: #f1f3f5; }
                        @media (prefers-color-scheme: dark) {
                            :root { --bg: #14171a; --card: #1d2125; --text: #e8eaed; --muted: #9aa4af; --border: #2c3238; --accent: #e0566f; --code: #262b31; }
                        }
                        * { box-sizing: border-box; }
                        body { margin: 0; font-family: system-ui, -apple-system, "Segoe UI", Roboto, Arial, sans-serif; background: var(--bg); color: var(--text); line-height: 1.5; }
                        main { max-width: 880px; margin: 0 auto; padding: 56px 20px; }
                        .brand { display: inline-flex; align-items: center; gap: 8px; font-size: 13px; font-weight: 600; letter-spacing: 0.06em; text-transform: uppercase; color: var(--accent); }
                        .brand::before { content: ""; width: 10px; height: 10px; border-radius: 50%; background: var(--accent); }
                        h1 { font-size: 32px; line-height: 1.2; margin: 12px 0 8px; }
                        .lead { color: var(--muted); margin: 0 0 32px; max-width: 60ch; }
                        .cards { display: grid; gap: 16px; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); }
                        .card { display: block; padding: 24px; background: var(--card); border: 1px solid var(--border); border-radius: 14px; color: inherit; text-decoration: none; transition: border-color 0.15s, box-shadow 0.15s, transform 0.15s; }
                        .card:hover, .card:focus-visible { border-color: var(--accent); box-shadow: 0 6px 20px rgba(0, 0, 0, 0.1); transform: translateY(-2px); outline: none; }
                        .card h2 { font-size: 18px; margin: 0 0 6px; }
                        .card p { margin: 0 0 16px; color: var(--muted); font-size: 14px; }
                        .card span { color: var(--accent); font-weight: 600; font-size: 14px; }
                        section { margin-top: 40px; }
                        h3 { font-size: 16px; margin: 0 0 4px; }
                        .hint { color: var(--muted); font-size: 14px; margin: 0 0 16px; }
                        .list { list-style: none; margin: 0; padding: 0; background: var(--card); border: 1px solid var(--border); border-radius: 14px; overflow: hidden; }
                        .list li { display: flex; flex-wrap: wrap; justify-content: space-between; align-items: center; gap: 6px 16px; padding: 12px 20px; border-top: 1px solid var(--border); font-size: 14px; }
                        .list li:first-child { border-top: 0; }
                        code { background: var(--code); padding: 2px 8px; border-radius: 6px; font-size: 13px; font-family: ui-monospace, SFMono-Regular, Consolas, monospace; overflow-wrap: anywhere; }
                        footer { margin-top: 40px; color: var(--muted); font-size: 13px; }
                        footer:empty { display: none; }
                        @media (prefers-reduced-motion: reduce) { .card { transition: none; } .card:hover, .card:focus-visible { transform: none; } }
                    </style>
                </head>
                <body>
                    <main>
                        <div class="brand">Catholic Connect</div>
                        <h1>{{title}}</h1>
                        <p class="lead">{{WebUtility.HtmlEncode(model.Subtitle)}}</p>
                        <div class="cards">{{cards}}</div>
                        {{list}}
                        <footer>{{WebUtility.HtmlEncode(model.Footer)}}</footer>
                    </main>
                </body>
                </html>
                """;
        }
    }
}
