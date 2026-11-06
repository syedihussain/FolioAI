using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace PorfolioMaker;

// Ek selectable card (tech ya style chunne ke liye)
public class OptionCard : Control
{
    public string Title = "";
    public string Desc = "";
    public string Badge = "";
    public Color BadgeColor = Color.SteelBlue;
    public bool Selected;

    bool hover;
    Font titleFont = new Font("Segoe UI", 14, FontStyle.Bold);
    Font descFont = new Font("Segoe UI", 11);
    Font badgeFont = new Font("Segoe UI", 12, FontStyle.Bold);

    public OptionCard()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        BackColor = ColorTranslator.FromHtml("#0F172A");
    }

    public void SetSelected(bool value)
    {
        Selected = value;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.Clear(BackColor);

        Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);

        // Card ka background aur border
        Color fill = Selected ? ColorTranslator.FromHtml("#1E2D5C")
                   : hover ? ColorTranslator.FromHtml("#27364D")
                   : ColorTranslator.FromHtml("#1E293B");
        Color border = Selected ? ColorTranslator.FromHtml("#3B82F6")
                     : ColorTranslator.FromHtml("#334155");

        using (GraphicsPath path = RoundedRect(rect, 14))
        {
            using (var br = new SolidBrush(fill)) g.FillPath(br, path);
            using (var pen = new Pen(border, Selected ? 2.5f : 1.2f)) g.DrawPath(pen, path);
        }

        // Badge (chhota rangeen box)
        Rectangle badgeRect = new Rectangle(18, 18, 44, 44);
        using (GraphicsPath bp = RoundedRect(badgeRect, 10))
        using (var br = new SolidBrush(BadgeColor))
        {
            g.FillPath(br, bp);
        }
        using (var center = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        })
        {
            g.DrawString(Badge, badgeFont, Brushes.White, badgeRect, center);
        }

        // Title aur description
        g.DrawString(Title, titleFont, Brushes.White, 74, 28);
        using (var br = new SolidBrush(ColorTranslator.FromHtml("#94A3B8")))
        {
            g.DrawString(Desc, descFont, br, new RectangleF(20, 84, Width - 40, Height - 92));
        }

        // Selected hone par tick
        if (Selected)
        {
            using (var br = new SolidBrush(ColorTranslator.FromHtml("#3B82F6")))
            {
                g.FillEllipse(br, Width - 38, 14, 22, 22);
            }
            using (var pen = new Pen(Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLines(pen, new[]
                {
                    new PointF(Width - 33, 25),
                    new PointF(Width - 29, 29),
                    new PointF(Width - 22, 20)
                });
            }
        }
    }

    static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        int d = radius * 2;
        GraphicsPath path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

// Options chunne ka dialog
public class OptionsForm : Form
{
    public PortfolioOptions Options = new PortfolioOptions();

    List<OptionCard> stackCards = new List<OptionCard>();
    List<OptionCard> styleCards = new List<OptionCard>();

    public OptionsForm()
    {
        BuildUI();
    }

    void BuildUI()
    {
        this.Text = "FolioAI - Customize";
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.ShowInTaskbar = false;
        this.StartPosition = FormStartPosition.CenterParent;
        this.ClientSize = new Size(1100, 760);
        this.BackColor = ColorTranslator.FromHtml("#0F172A");

        int margin = 40;
        int contentW = ClientSize.Width - margin * 2; // 1020

        AddLabel("Customize your portfolio", margin, 28, 28, FontStyle.Bold, "#FFFFFF");
        AddLabel("Choose how your website should be built. The AI will use your resume content.",
            margin + 2, 85, 12, FontStyle.Regular, "#94A3B8");

        // 1. Technology (3 cards barabar chaurai ke)
        AddLabel("1.  Technology", margin, 135, 16, FontStyle.Bold, "#38BDF8");

        int gap = 20;
        int cardW3 = (contentW - gap * 2) / 3;
        int cardH3 = 190;
        int y1 = 180;

        AddCard(stackCards, "</>", "#E44D26", "HTML, CSS & JS",
            "Classic and lightweight. Separate index.html, style.css and script.js files. Easy to edit and host anywhere.",
            TechStack.HtmlCssJs, new Rectangle(margin, y1, cardW3, cardH3));

        AddCard(stackCards, "TW", "#0EA5E9", "HTML + Tailwind CSS",
            "Modern utility-first styling in a single HTML file. Fast to build and easy to customize.",
            TechStack.Tailwind, new Rectangle(margin + cardW3 + gap, y1, cardW3, cardH3));

        AddCard(stackCards, "Re", "#2563EB", "React",
            "Component-based single page site that runs without any build step. Best if you plan to extend it later.",
            TechStack.React, new Rectangle(margin + (cardW3 + gap) * 2, y1, cardW3, cardH3));

        // 2. Style (2 cards)
        AddLabel("2.  Visual style", margin, 400, 16, FontStyle.Bold, "#38BDF8");

        int cardW2 = (contentW - gap) / 2;
        int cardH2 = 150;
        int y2 = 445;

        AddCard(styleCards, "2D", "#475569", "Normal",
            "Clean, elegant and fast. Smooth scroll animations and hover effects.",
            VisualStyle.Normal, new Rectangle(margin, y2, cardW2, cardH2));

        AddCard(styleCards, "3D", "#7C3AED", "3D Animated",
            "Interactive 3D background built with Three.js (floating shapes and particles). More eye-catching.",
            VisualStyle.ThreeD, new Rectangle(margin + cardW2 + gap, y2, cardW2, cardH2));

        // Note (lamba text ab wrap hoga)
        AddLabel("Note: React, Tailwind and 3D load their libraries from the internet, so an internet connection is required to view the result.",
            margin + 2, 620, 10.5f, FontStyle.Italic, "#64748B", contentW);

        // Buttons
        Button btnCancel = MakeButton("Cancel", "#475569", new Rectangle(ClientSize.Width - margin - 200 - 20 - 160, 680, 160, 56));
        btnCancel.DialogResult = DialogResult.Cancel;

        Button btnGo = MakeButton("Generate", "#22C55E", new Rectangle(ClientSize.Width - margin - 200, 680, 200, 56));
        btnGo.Click += (s, e) =>
        {
            Options.Stack = (TechStack)stackCards.First(c => c.Selected).Tag!;
            Options.Style = (VisualStyle)styleCards.First(c => c.Selected).Tag!;
            this.DialogResult = DialogResult.OK;
            this.Close();
        };

        stackCards[0].SetSelected(true);
        styleCards[0].SetSelected(true);

        this.CancelButton = btnCancel;
    }

    void AddLabel(string text, int x, int y, float size, FontStyle style, string colorHex, int maxWidth = 0)
    {
        Label l = new Label();
        l.Text = text;
        l.AutoSize = true;
        if (maxWidth > 0) l.MaximumSize = new Size(maxWidth, 0);
        l.Location = new Point(x, y);
        l.ForeColor = ColorTranslator.FromHtml(colorHex);
        l.BackColor = Color.Transparent;
        l.Font = new Font("Segoe UI", size, style);
        this.Controls.Add(l);
    }

    void AddCard(List<OptionCard> group, string badge, string badgeColor, string title, string desc, object value, Rectangle bounds)
    {
        OptionCard card = new OptionCard();
        card.Badge = badge;
        card.BadgeColor = ColorTranslator.FromHtml(badgeColor);
        card.Title = title;
        card.Desc = desc;
        card.Tag = value;
        card.Bounds = bounds;

        card.Click += (s, e) =>
        {
            foreach (var c in group) c.SetSelected(c == card);
        };

        group.Add(card);
        this.Controls.Add(card);
    }

    Button MakeButton(string text, string colorHex, Rectangle bounds)
    {
        Button b = new Button();
        b.Text = text;
        b.Font = new Font("Segoe UI", 13, FontStyle.Bold);
        b.Bounds = bounds;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.BackColor = ColorTranslator.FromHtml(colorHex);
        b.ForeColor = Color.White;
        b.Cursor = Cursors.Hand;
        this.Controls.Add(b);
        return b;
    }
}