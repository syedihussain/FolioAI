namespace PorfolioMaker;

public static class AppInfo
{
    public const string AppName = "FolioAI";
    public const string Author = "Syed Usman Hussain";
    public const int Year = 2026;
    public const string Version = "1.0.0";

    public static string Copyright => "© " + Year + " " + Author + ". All rights reserved.";

    // Har generated portfolio ke aakhir mein chhota badge + hidden comment lagata hai
    public static void AddFooterBadge(Dictionary<string, string> files)
    {
        if (!files.TryGetValue("index.html", out string? html)) return;

        string badge =
            "\n<!-- Generated with " + AppName + " by " + Author + " -->\n" +
            "<div style=\"text-align:center;padding:16px;font:12px sans-serif;opacity:.55;\">" +
            "Built with " + AppName + "</div>\n";

        int i = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
        html = i >= 0 ? html.Insert(i, badge) : html + badge;

        files["index.html"] = html;
    }
}