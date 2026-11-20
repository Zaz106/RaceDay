using Microsoft.AspNetCore.Html;

namespace RaceDay.Web.Infrastructure;

/// <summary>Small inline SVG icon set (stroke icons, 24x24). Inline so there is no icon font or CDN to load.</summary>
public static class Icons
{
    private static readonly Dictionary<string, string> Paths = new()
    {
        ["home"] = "<path d=\"M3 11.5 12 4l9 7.5\"/><path d=\"M5.5 10v9.5h13V10\"/><path d=\"M10 19.5v-5h4v5\"/>",
        ["calendar"] = "<rect x=\"3.5\" y=\"5\" width=\"17\" height=\"15.5\" rx=\"3\"/><path d=\"M3.5 10h17M8 3v4M16 3v4\"/>",
        ["tag"] = "<path d=\"M3.5 12.2V4.5a1 1 0 0 1 1-1h7.7a1 1 0 0 1 .7.3l7.8 7.8a1 1 0 0 1 0 1.4l-7.4 7.4a1 1 0 0 1-1.4 0l-7.8-7.8a1 1 0 0 1-.3-.7Z\"/><circle cx=\"8\" cy=\"8\" r=\"1.3\"/>",
        ["users"] = "<circle cx=\"9\" cy=\"8.5\" r=\"3.5\"/><path d=\"M2.5 20c.6-3.4 3.2-5.5 6.5-5.5s5.9 2.1 6.5 5.5\"/><path d=\"M16 5.2a3.5 3.5 0 0 1 0 6.6M18 14.8c2 .7 3.2 2.5 3.5 5.2\"/>",
        ["trophy"] = "<path d=\"M7.5 4h9v5a4.5 4.5 0 0 1-9 0V4Z\"/><path d=\"M7.5 6H4.5v1.5A3 3 0 0 0 7.8 10.5M16.5 6h3v1.5a3 3 0 0 1-3.3 3\"/><path d=\"M12 13.5V17M8.5 20h7M10 17h4\"/>",
        ["ticket"] = "<path d=\"M4 7.5A1.5 1.5 0 0 1 5.5 6h13A1.5 1.5 0 0 1 20 7.5V10a2 2 0 0 0 0 4v2.5a1.5 1.5 0 0 1-1.5 1.5h-13A1.5 1.5 0 0 1 4 16.5V14a2 2 0 0 0 0-4V7.5Z\"/><path d=\"M14.5 6v12\" stroke-dasharray=\"1.5 2\"/>",
        ["login"] = "<path d=\"M14 4h4a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2h-4\"/><path d=\"M10 8l4 4-4 4M14 12H4\"/>",
        ["user-plus"] = "<circle cx=\"10\" cy=\"8\" r=\"3.5\"/><path d=\"M3.5 20c.6-3.6 3.2-5.5 6.5-5.5s5.9 1.9 6.5 5.5M19 8v6M16 11h6\"/>",
        ["logout"] = "<path d=\"M10 4H6a2 2 0 0 0-2 2v12a2 2 0 0 0 2 2h4\"/><path d=\"M16 8l4 4-4 4M20 12H9\"/>",
        ["flag"] = "<path d=\"M5.5 21V4M5.5 5h12l-2.2 4 2.2 4h-12\"/>",
        ["arrow-up-right"] = "<path d=\"M7 17 17 7M9 7h8v8\"/>",
    };

    public static IHtmlContent Svg(string name) =>
        new HtmlString(
            "<svg class=\"icon\" viewBox=\"0 0 24 24\" width=\"20\" height=\"20\" fill=\"none\" stroke=\"currentColor\" " +
            "stroke-width=\"1.7\" stroke-linecap=\"round\" stroke-linejoin=\"round\" aria-hidden=\"true\" focusable=\"false\">" +
            (Paths.TryGetValue(name, out var p) ? p : "") + "</svg>");
}
