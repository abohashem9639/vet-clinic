using Microsoft.AspNetCore.Html;

namespace VetClinic.Helpers;

/// <summary>
/// Projeye özel, tek çizgi kalınlığında (1.6px) çizilmiş SVG ikonları.
/// Harici ikon kütüphanesi ya da emoji kullanılmaz; renk her zaman metnin rengidir (currentColor).
/// Kullanım: @Icons.Get("calendar")
/// </summary>
public static class Icons
{
    private static readonly Dictionary<string, string> Paths = new()
    {
        ["overview"] = "<path d=\"M4 4.5h6.5v7H4zM13.5 4.5H20v4h-6.5zM13.5 11.5H20v8h-6.5zM4 14.5h6.5v5H4z\"/>",
        ["calendar"] = "<rect x=\"3.5\" y=\"5\" width=\"17\" height=\"15\" rx=\"2\"/><path d=\"M3.5 10h17M8 3v4M16 3v4\"/>",
        ["stethoscope"] = "<path d=\"M6 3.5H5v5a4.5 4.5 0 0 0 9 0v-5h-1\"/><path d=\"M9.5 13v1.5a5 5 0 0 0 10 0V13\"/><circle cx=\"19.5\" cy=\"11\" r=\"2\"/>",
        ["vet"] = "<circle cx=\"10\" cy=\"8\" r=\"3.5\"/><path d=\"M3.5 20c.8-3.5 3.3-5.5 6.5-5.5 1.2 0 2.3.3 3.3.8\"/><path d=\"M18 14v6M15 17h6\"/>",
        ["users"] = "<circle cx=\"9\" cy=\"8\" r=\"3.5\"/><path d=\"M2.5 20c.8-3.5 3.4-5.5 6.5-5.5s5.7 2 6.5 5.5\"/><path d=\"M16 4.8a3.5 3.5 0 0 1 0 6.4M18.5 14.8c1.6.9 2.6 2.6 3 5.2\"/>",
        ["paw"] = "<ellipse cx=\"12\" cy=\"16\" rx=\"4.2\" ry=\"3.6\"/><circle cx=\"5.8\" cy=\"10.6\" r=\"1.8\"/><circle cx=\"9.4\" cy=\"6.4\" r=\"1.8\"/><circle cx=\"14.6\" cy=\"6.4\" r=\"1.8\"/><circle cx=\"18.2\" cy=\"10.6\" r=\"1.8\"/>",
        ["syringe"] = "<path d=\"M17.5 3.5l3 3M19 5l-3.5 3.5M14 6l4 4M15 7l-8.5 8.5-.5 3 3-.5L17.5 9.5M3.5 20.5L6 18\"/>",
        ["clock"] = "<circle cx=\"12\" cy=\"12\" r=\"8.5\"/><path d=\"M12 7.5V12l3 2\"/>",
        ["chevron-right"] = "<path d=\"M9.5 6l6 6-6 6\"/>",
        ["chevron-left"] = "<path d=\"M14.5 6l-6 6 6 6\"/>",
        ["menu"] = "<path d=\"M4 7h16M4 12h16M4 17h16\"/>",
        ["close"] = "<path d=\"M6 6l12 12M18 6L6 18\"/>",
        ["logout"] = "<path d=\"M14 4h4a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2h-4M10 16l-4-4 4-4M6 12h10\"/>",
        ["check"] = "<path d=\"M5 12.5l4.5 4.5L19 7.5\"/>",
        ["alert"] = "<circle cx=\"12\" cy=\"12\" r=\"8.5\"/><path d=\"M12 7.5v5.5M12 16.2v.3\"/>",
        ["plus"] = "<path d=\"M12 5v14M5 12h14\"/>",
        ["site"] = "<path d=\"M4 11l8-6.5 8 6.5M6 9.5V20h12V9.5M10 20v-5h4v5\"/>",
        ["phone"] = "<path d=\"M6.5 3.5h3l1.5 4-2 1.5a10 10 0 0 0 6 6l1.5-2 4 1.5v3a2 2 0 0 1-2 2A16 16 0 0 1 4.5 5.5a2 2 0 0 1 2-2z\"/>",
        ["pin"] = "<path d=\"M12 21s-6.5-6-6.5-11a6.5 6.5 0 0 1 13 0c0 5-6.5 11-6.5 11z\"/><circle cx=\"12\" cy=\"10\" r=\"2.3\"/>",
        ["arrow-right"] = "<path d=\"M5 12h14M13 6l6 6-6 6\"/>",
        ["tag"] = "<path d=\"M3.5 12.2V4.5a1 1 0 0 1 1-1h7.7l8.3 8.3a1.4 1.4 0 0 1 0 2l-6.7 6.7a1.4 1.4 0 0 1-2 0z\"/><circle cx=\"8\" cy=\"8\" r=\"1.5\"/>",
    };

    public static IHtmlContent Get(string name, string? cssClass = null)
    {
        var body = Paths.TryGetValue(name, out var p) ? p : Paths["alert"];
        var cls = cssClass is null ? "" : $" class=\"{cssClass}\"";
        return new HtmlString(
            $"<svg{cls} viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.6\" " +
            $"stroke-linecap=\"round\" stroke-linejoin=\"round\" aria-hidden=\"true\" focusable=\"false\">{body}</svg>");
    }

    /// <summary>Kliniğin işareti: dolu pati izi, yalnızca logo yerinde kullanılır.</summary>
    public static IHtmlContent Mark(string cssClass = "brand-mark") => new HtmlString(
        $"<svg class=\"{cssClass}\" viewBox=\"0 0 24 24\" fill=\"currentColor\" aria-hidden=\"true\" focusable=\"false\">" +
        "<path d=\"M12 11.2c-3 0-5.6 2.7-5.6 5.6 0 2 1.6 3.2 3.4 3.2 1 0 1.5-.5 2.2-.5s1.2.5 2.2.5c1.8 0 3.4-1.2 3.4-3.2 0-2.9-2.6-5.6-5.6-5.6z\"/>" +
        "<ellipse cx=\"5\" cy=\"10\" rx=\"2\" ry=\"2.5\" transform=\"rotate(-20 5 10)\"/>" +
        "<ellipse cx=\"9\" cy=\"5.2\" rx=\"2\" ry=\"2.6\" transform=\"rotate(-8 9 5.2)\"/>" +
        "<ellipse cx=\"15\" cy=\"5.2\" rx=\"2\" ry=\"2.6\" transform=\"rotate(8 15 5.2)\"/>" +
        "<ellipse cx=\"19\" cy=\"10\" rx=\"2\" ry=\"2.5\" transform=\"rotate(20 19 10)\"/></svg>");
}
