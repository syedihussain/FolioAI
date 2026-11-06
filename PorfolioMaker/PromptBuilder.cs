using System.Text;

namespace PorfolioMaker;

public static class PromptBuilder
{
    public static string Build(string resumeText, PortfolioOptions o)
    {
        var sb = new StringBuilder();

        sb.AppendLine("You are an expert front-end developer and web designer. Using ONLY the resume below, build a complete, professional, responsive personal portfolio website.");
        sb.AppendLine();

        sb.AppendLine("CONTENT RULES:");
        sb.AppendLine("- Use only facts from the resume. Never invent skills, projects, links, numbers or companies.");
        sb.AppendLine("- Include these sections when the resume has data for them: Hero (name, title, short tagline), About/Summary, Skills, Experience, Education, Projects, Certifications, Contact.");
        sb.AppendLine("- Omit any section that has no data in the resume.");
        sb.AppendLine("- Mobile friendly, semantic HTML, good contrast, smooth-scroll navigation bar, elegant typography.");
        sb.AppendLine("- Pick a cohesive, modern color palette that suits the person's profession.");
        sb.AppendLine();

        sb.AppendLine("TECHNOLOGY:");
        switch (o.Stack)
        {
            case TechStack.HtmlCssJs:
                sb.AppendLine("- Create exactly 3 files: index.html, style.css, script.js.");
                sb.AppendLine("- index.html must reference the others with relative paths: <link rel=\"stylesheet\" href=\"style.css\"> and <script src=\"script.js\" defer></script>.");
                sb.AppendLine("- Plain HTML, CSS and vanilla JavaScript only. No frameworks.");
                break;

            case TechStack.Tailwind:
                sb.AppendLine("- Create exactly 1 file: index.html.");
                sb.AppendLine("- Style with Tailwind CSS loaded via <script src=\"https://cdn.tailwindcss.com\"></script>.");
                sb.AppendLine("- Put any custom CSS in a <style> tag and any JavaScript in a <script> tag inside the same file.");
                break;

            case TechStack.React:
                sb.AppendLine("- Create exactly 1 file: index.html. React must work with NO build step.");
                sb.AppendLine("- Load these scripts: https://unpkg.com/react@18/umd/react.production.min.js , https://unpkg.com/react-dom@18/umd/react-dom.production.min.js , https://unpkg.com/@babel/standalone/babel.min.js");
                sb.AppendLine("- Write the app inside <script type=\"text/babel\">, split into components (Navbar, Hero, About, Skills, Experience, Education, Contact...), and render with ReactDOM.createRoot.");
                sb.AppendLine("- Do NOT use import or export statements. Use hooks via React.useState / React.useEffect.");
                sb.AppendLine("- Put all CSS in a <style> tag.");
                break;
        }
        sb.AppendLine();

        sb.AppendLine("VISUAL STYLE:");
        if (o.Style == VisualStyle.ThreeD)
        {
            sb.AppendLine("- Add an interactive 3D animated experience using Three.js loaded from https://cdnjs.cloudflare.com/ajax/libs/three.js/r128/three.min.js . No other 3D libraries and no ES module imports.");
            sb.AppendLine("- Render it on a full-screen fixed canvas behind the content (z-index -1, pointer-events none): for example floating geometric shapes plus a particle field that reacts subtly to mouse movement and scroll.");
            sb.AppendLine("- Keep it light: cap pixel ratio at 2, fewer than 2000 particles, handle window resize, wrap setup in try/catch in case WebGL is unavailable, and respect prefers-reduced-motion.");
            sb.AppendLine("- Text must stay perfectly readable on top of the 3D background.");
            sb.AppendLine("- Also add smooth CSS fade-in animations on scroll.");
        }
        else
        {
            sb.AppendLine("- Do NOT use WebGL or Three.js.");
            sb.AppendLine("- Use tasteful CSS animations only: fade-in on scroll (IntersectionObserver), hover effects, smooth scrolling and subtle gradient accents.");
        }
        sb.AppendLine();

        sb.AppendLine("OUTPUT FORMAT (follow EXACTLY, output nothing else, no explanations, no markdown fences):");
        sb.AppendLine("=====FILE: index.html=====");
        sb.AppendLine("(full file content here)");
        if (o.Stack == TechStack.HtmlCssJs)
        {
            sb.AppendLine("=====FILE: style.css=====");
            sb.AppendLine("(full file content here)");
            sb.AppendLine("=====FILE: script.js=====");
            sb.AppendLine("(full file content here)");
        }
        sb.AppendLine("=====END=====");
        sb.AppendLine();

        sb.AppendLine("RESUME:");
        sb.AppendLine(resumeText);

        return sb.ToString();
    }
}