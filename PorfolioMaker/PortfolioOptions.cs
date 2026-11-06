namespace PorfolioMaker;

public enum TechStack
{
    HtmlCssJs,
    Tailwind,
    React
}

public enum VisualStyle
{
    Normal,
    ThreeD
}

public class PortfolioOptions
{
    public TechStack Stack = TechStack.HtmlCssJs;
    public VisualStyle Style = VisualStyle.Normal;

    public string Describe()
    {
        string stack = Stack switch
        {
            TechStack.HtmlCssJs => "HTML, CSS & JS",
            TechStack.Tailwind => "HTML + Tailwind",
            TechStack.React => "React",
            _ => ""
        };
        string style = Style == VisualStyle.ThreeD ? "3D Animated" : "Normal";
        return stack + "  |  " + style;
    }
}