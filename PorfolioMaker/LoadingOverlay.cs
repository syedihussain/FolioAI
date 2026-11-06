using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace PorfolioMaker;

public class LoadingOverlay : Control
{
    Bitmap? background;
    System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    int tick = 0;
    public string Status = "Designing your portfolio with AI...";

    Font titleFont = new Font("Segoe UI", 44, FontStyle.Bold);
    Font statusFont = new Font("Segoe UI", 14);
    StringFormat tight = StringFormat.GenericTypographic;
    StringFormat center = new StringFormat { Alignment = StringAlignment.Center };

    public LoadingOverlay()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);

        Visible = false;
        Cursor = Cursors.WaitCursor;

        timer.Interval = 20;
        timer.Tick += (s, e) =>
        {
            tick++;
            Invalidate();
        };
    }

    // snapshot = PDF ki tasveer. Usay blur karke peeche dikhate hain
    public void Start(Bitmap? snapshot)
    {
        background?.Dispose();
        background = snapshot == null ? null : Blur(snapshot);
        tick = 0;
        Visible = true;
        BringToFront();
        timer.Start();
    }

    public void Stop()
    {
        timer.Stop();
        Visible = false;
        background?.Dispose();
        background = null;
    }

    // Blur ki trick: tasveer ko bohat chhota karo, phir wapas bara karo
    static Bitmap Blur(Bitmap src)
    {
        int w = Math.Max(1, src.Width / 18);
        int h = Math.Max(1, src.Height / 18);

        using (var small = new Bitmap(w, h))
        {
            using (Graphics g = Graphics.FromImage(small))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(src, 0, 0, w, h);
            }

            var result = new Bitmap(src.Width, src.Height);
            using (Graphics g = Graphics.FromImage(result))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(small, 0, 0, src.Width, src.Height);
            }
            return result;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        int W = Width, H = Height;
        float cx = W / 2f;
        float cy = H / 2f;

        // 1. Blur wali PDF, upar gehra parda
        if (background != null) g.DrawImage(background, 0, 0, W, H);
        else g.Clear(ColorTranslator.FromHtml("#0F172A"));

        using (var tint = new SolidBrush(Color.FromArgb(190, 15, 23, 42)))
        {
            g.FillRectangle(tint, 0, 0, W, H);
        }

        // 2. Beech mein glow
        using (GraphicsPath path = new GraphicsPath())
        {
            path.AddEllipse(cx - 360, cy - 210, 720, 420);
            using (var glow = new PathGradientBrush(path))
            {
                glow.CenterColor = Color.FromArgb(75, 99, 102, 241);
                glow.SurroundColors = new[] { Color.FromArgb(0, 99, 102, 241) };
                g.FillPath(glow, path);
            }
        }

        // 3. 3D orbit: dots ek jhuke hue ring par ghoomte hain
        float ringY = cy - 125;
        const float rx = 95f, ry = 28f;
        const int dots = 10;
        Color cyan = Color.FromArgb(56, 189, 248);
        Color purple = Color.FromArgb(168, 85, 247);

        for (int i = 0; i < dots; i++)
        {
            float a = tick * 0.06f + i * MathF.PI * 2 / dots;
            float depth = (MathF.Sin(a) + 1f) / 2f; // 0 = peeche, 1 = aage
            float x = cx + MathF.Cos(a) * rx;
            float y = ringY + MathF.Sin(a) * ry;
            float size = 4f + depth * 8f;
            int alpha = (int)(70 + depth * 185);

            using (var br = new SolidBrush(Blend(cyan, purple, i / (float)dots, alpha)))
            {
                g.FillEllipse(br, x - size / 2, y - size / 2, size, size);
            }
        }

        // 4. 3D title: "Generating Portfolio"
        string title = "Generating Portfolio";
        SizeF sz = g.MeasureString(title, titleFont, PointF.Empty, tight);
        float bob = MathF.Sin(tick * 0.05f) * 4f;
        float tx = cx - sz.Width / 2f;
        float ty = cy - sz.Height / 2f - 10 + bob;

        // Depth ki direction halki halki badalti rehti hai
        float ox = MathF.Cos(tick * 0.03f) * 1.3f;
        float oy = 1.0f + MathF.Sin(tick * 0.03f) * 0.35f;
        const int layers = 12;

        for (int d = layers; d >= 1; d--)
        {
            int k = layers - d;
            using (var br = new SolidBrush(Color.FromArgb(30 + k * 3, 27 + k * 2, 100 + k * 6)))
            {
                g.DrawString(title, titleFont, br, tx + ox * d, ty + oy * d, tight);
            }
        }

        RectangleF faceRect = new RectangleF(tx, ty, sz.Width, sz.Height);
        using (var face = new LinearGradientBrush(faceRect,
            Color.White, Color.FromArgb(199, 210, 254), 90f))
        {
            g.DrawString(title, titleFont, face, tx, ty, tight);
        }

        // 5. Status text
        float statusY = ty + sz.Height + 38;
        using (var br = new SolidBrush(ColorTranslator.FromHtml("#94A3B8")))
        {
            g.DrawString(Status, statusFont, br, new RectangleF(0, statusY, W, 30), center);
        }

        // 6. Teen uchalte dots
        for (int i = 0; i < 3; i++)
        {
            float bounce = MathF.Abs(MathF.Sin(tick * 0.10f - i * 0.6f)) * 12f;
            using (var br = new SolidBrush(Blend(cyan, purple, i / 2f, 255)))
            {
                g.FillEllipse(br, cx - 24 + i * 24, statusY + 52 - bounce, 10, 10);
            }
        }
    }

    static Color Blend(Color a, Color b, float t, int alpha)
    {
        return Color.FromArgb(alpha,
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Stop();
            timer.Dispose();
            background?.Dispose();
        }
        base.Dispose(disposing);
    }
}