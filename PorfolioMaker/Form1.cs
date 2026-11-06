using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Text;
using UglyToad.PdfPig;

namespace PorfolioMaker;

public partial class Form1 : Form
{
    class Particle
    {
        public float X, Y, Speed, Size;
        public int Alpha;
    }

    // Controls
    Button btnBrowse = new Button();
    Button btnAuto = new Button();
    Button btnRead = new Button();
    HoopGame hoop = new HoopGame();

    // Data
    string fullText = "Upload your resume in PDF format and let AI transform it into a polished, professional portfolio website. Preview the result instantly and download it with a single click.";
    string selectedPdfPath = "";
    string fileName = "";
    bool uploaded = false;

    // Animation state
    System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    List<Particle> particles = new List<Particle>();
    Random rnd = new Random();
    int tick = 0;
    int typedCount = 0;
    bool typingDone = false;
    float hoopT = 0f;
    float readT = 0f;
    float angleY = 0f;
    float tiltX = 0.45f;
    float parX, parY, targetX, targetY;

    // Layout
    int logoY, taglineY, descY, hoopY, smallY, fileY, readY;
    float hoopScale = 1f;
    StringFormat fileFormat = new StringFormat
    {
        Alignment = StringAlignment.Center,
        Trimming = StringTrimming.EllipsisCharacter,
        FormatFlags = StringFormatFlags.NoWrap
    };
    Bitmap? bgCache;
    List<string>? wrapped;
    int wrappedWidth;

    // Fonts and formats
    Font logoFont = new Font("Segoe UI", 64, FontStyle.Bold);
    Font taglineFont = new Font("Segoe UI", 16, FontStyle.Italic);
    Font descFont = new Font("Segoe UI", 14);
    Font fileFont = new Font("Segoe UI", 11);
    StringFormat tight = StringFormat.GenericTypographic;
    StringFormat center = new StringFormat { Alignment = StringAlignment.Center };


    Font footerFont = new Font("Segoe UI", 13, FontStyle.Regular, GraphicsUnit.Pixel);
    Font footerBold = new Font("Segoe UI", 13, FontStyle.Bold, GraphicsUnit.Pixel);
    Font footerSmall = new Font("Segoe UI", 12, FontStyle.Regular, GraphicsUnit.Pixel);
    StringFormat footerFmt = new StringFormat(StringFormat.GenericTypographic)
    {
        FormatFlags = StringFormatFlags.MeasureTrailingSpaces
    };

    public Form1() : this(null)
    {
    }

    public Form1(string? restorePdf)
    {
            InitializeComponent();
            BuildUI();
        if (restorePdf != null) RestoreState(restorePdf);
    }
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x02000000; // WS_EX_COMPOSITED
            return cp;
        }
    }

    void BuildUI()
    {
        this.Text = "FolioAI";
        this.WindowState = FormWindowState.Maximized;
        this.MinimumSize = new Size(900, 600);
        this.BackColor = ColorTranslator.FromHtml("#0F172A");
        this.DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer, true);

        for (int i = 0; i < 70; i++)
        {
            particles.Add(new Particle
            {
                X = (float)rnd.NextDouble(),
                Y = (float)rnd.NextDouble(),
                Speed = 0.0005f + (float)rnd.NextDouble() * 0.0015f,
                Size = 2 + (float)rnd.NextDouble() * 3,
                Alpha = rnd.Next(80, 200)
            });
        }

        StyleButton(btnBrowse, "Browse files", "#334155", 42, 11, 170);
        StyleButton(btnAuto, "Take the shot for me", "#334155", 42, 11, 170);
        StyleButton(btnRead, "Read Resume", "#22C55E", 54, 12, 200);

        btnBrowse.Click += BtnBrowse_Click;
        btnAuto.Click += (s, e) => hoop.AutoShoot();
        btnRead.Click += BtnRead_Click;

        // Jab file hoop mein chali jaye: Read Resume dikhao
        hoop.Scored += () =>
        {
            uploaded = true;
            readT = 0f;
            btnRead.Visible = true;
            PositionButtons();
        };

        // Explorer se PDF drag-drop
        this.AllowDrop = true;
        this.DragEnter += Form_DragEnter;
        this.DragDrop += Form_DragDrop;

        this.Resize += (s, e) =>
        {
            wrapped = null;
            ComputeLayout();

            PositionButtons();
            Invalidate();
        };

        this.VisibleChanged += (s, e) => timer.Enabled = this.Visible;

        ComputeLayout();
        PositionButtons();

        timer.Interval = 20;
        timer.Tick += Timer_Tick;
        this.FormClosed += (s, e) =>
        {
            timer.Stop();
            timer.Dispose();
        };
        timer.Start();

    }

    void StyleButton(Button btn, string text, string colorHex, int height, float fontSize, int minWidth)
    {
        Color baseColor = ColorTranslator.FromHtml(colorHex);
        btn.Text = text;
        btn.Font = new Font("Segoe UI", fontSize, FontStyle.Bold);

        // Text ki asli chaurai naapo, taake kisi bhi screen scaling par na kate
        int textW = TextRenderer.MeasureText(text, btn.Font).Width;
        btn.Size = new Size(Math.Max(minWidth, textW + 56), height);

        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = ControlPaint.Light(baseColor, 0.25f);
        btn.BackColor = baseColor;
        btn.ForeColor = Color.White;
        btn.Cursor = Cursors.Hand;
        btn.Visible = false;

        using (GraphicsPath path = RoundedRect(new Rectangle(0, 0, btn.Width, btn.Height), 12))
        {
            btn.Region = new Region(path);
        }

        this.Controls.Add(btn);
    }

    void ComputeLayout()
    {
        int fixedAbove = 250;                 // logo se description tak
        int fixedBelow = 6 + 42 + 14 + 30 + 8 + 54;   // buttons, file label, Read Resume

        // Screen ki height ke hisaab se hoop ka size (chhoti screen par chhota, bari par bara)
        int avail = ClientSize.Height - 100 - fixedAbove - fixedBelow;  
        hoopScale = Math.Clamp(avail / (float)HoopGame.H, 0.8f, 1.35f);
        hoop.Scale = hoopScale;

        int hoopH = (int)(HoopGame.H * hoopScale);
        int block = fixedAbove + hoopH + fixedBelow;
        int top = Math.Max(20, (ClientSize.Height - block - 60) / 2);

        logoY = top;
        taglineY = top + 130;
        descY = top + 175;
        hoopY = descY + 75;
        smallY = hoopY + hoopH + 6;
        fileY = smallY + 42 + 14;
        readY = fileY + 30 + 8;
    }

    void PositionButtons()
    {
        int cx = ClientSize.Width / 2;
        int slide = (int)((1 - Ease(hoopT)) * 40);

        int hoopW = (int)(HoopGame.W * hoopScale);
        hoop.Origin = new Point(cx - hoopW / 2, hoopY + slide);

        // Dono chhote buttons beech mein, apni asli chaurai ke saath
        int sy = smallY + slide;
        int gap = 20;
        int total = btnBrowse.Width + gap + btnAuto.Width;
        int x0 = cx - total / 2;
        btnBrowse.Location = new Point(x0, sy);
        btnAuto.Location = new Point(x0 + btnBrowse.Width + gap, sy);

        int ry = readY + (int)((1 - Ease(readT)) * 30);
        btnRead.Location = new Point(cx - btnRead.Width / 2, ry);
    }
    void Timer_Tick(object? sender, EventArgs e)
    {
        tick++;

        foreach (var p in particles)
        {
            p.Y -= p.Speed;
            if (p.Y < -0.02f)
            {
                p.Y = 1.02f;
                p.X = (float)rnd.NextDouble();
            }
        }

        parX += (targetX - parX) * 0.08f;
        parY += (targetY - parY) * 0.08f;

        angleY += 0.006f + parX * 0.004f;
        tiltX = 0.45f + parY * 0.15f;

        // Logo aur tagline ke baad typing
        if (tick > 70 && !typingDone)
        {
            typedCount++;
            if (typedCount >= fullText.Length)
            {
                typedCount = fullText.Length;
                typingDone = true;
                btnBrowse.Visible = true;
                btnAuto.Visible = true;
            }
        }

        // Typing ke baad hoop aur buttons slide karke aate hain
        if (typingDone && hoopT < 1f)
        {
            hoopT = Math.Min(1f, hoopT + 0.04f);
            PositionButtons();
        }

        // Upload hone ke baad Read Resume slide karke aata hai
        if (uploaded && readT < 1f)
        {
            readT = Math.Min(1f, readT + 0.05f);
            PositionButtons();
        }

        hoop.Step();
        Invalidate();
    }

    // ---------- Mouse ----------

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (ClientSize.Width > 0 && ClientSize.Height > 0)
        {
            targetX = (e.X / (float)ClientSize.Width - 0.5f) * 2f;
            targetY = (e.Y / (float)ClientSize.Height - 0.5f) * 2f;
        }

        if (typingDone && hoopT >= 1f)
        {
            hoop.MouseMove(e.Location);
            Cursor = hoop.IsOverSprite(e.Location) ? Cursors.Hand : Cursors.Default;
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && typingDone && hoopT >= 1f)
        {
            hoop.MouseDown(e.Location);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        hoop.MouseUp();
    }

    // ---------- Drag and drop ----------

    void Form_DragEnter(object? sender, DragEventArgs e)
    {
        e.Effect = (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            ? DragDropEffects.Copy
            : DragDropEffects.None;
    }

    void Form_DragDrop(object? sender, DragEventArgs e)
    {
        if (!typingDone) return;

        if (e.Data?.GetData(DataFormats.FileDrop) is string[] paths && paths.Length > 0)
        {
            string p = paths[0];
            if (p.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                OnFileChosen(p);
            }
            else
            {
                hoop.ShowHint("Only PDF files are supported.");
            }
        }
    }

    // ---------- File selection ----------

    void BtnBrowse_Click(object? sender, EventArgs e)
    {
        using (OpenFileDialog dialog = new OpenFileDialog())
        {
            dialog.Title = "Select your resume";
            dialog.Filter = "PDF files (*.pdf)|*.pdf";

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                OnFileChosen(dialog.FileName);
            }
        }
    }

    void OnFileChosen(string path)
    {
        selectedPdfPath = path;
        fileName = Path.GetFileName(path);

        // Nayi file: pehle wala upload reset
        uploaded = false;
        readT = 0f;
        btnRead.Visible = false;

        hoop.LoadFile(fileName);
    }

    // ---------- Drawing ----------

    void EnsureBackground()
    {
        int w = ClientSize.Width, h = ClientSize.Height;
        if (w <= 0 || h <= 0) return;
        if (bgCache != null && bgCache.Width == w && bgCache.Height == h) return;

        bgCache?.Dispose();
        bgCache = new Bitmap(w, h);

        using (Graphics gg = Graphics.FromImage(bgCache))
        using (var br = new LinearGradientBrush(new Rectangle(0, 0, w, h),
            ColorTranslator.FromHtml("#0F172A"),
            ColorTranslator.FromHtml("#2E1065"), 45f))
        {
            gg.FillRectangle(br, 0, 0, w, h);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        EnsureBackground();
        if (bgCache == null) return;

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        int W = ClientSize.Width, H = ClientSize.Height;

        g.DrawImageUnscaled(bgCache, 0, 0);
        DrawGlobe(g, W, H);
        DrawParticles(g, W, H);
        DrawLogo(g, W);
        DrawTexts(g, W);

        if (typingDone) hoop.Draw(g);

        DrawFooter(g, W, H);
    }

    void DrawGlobe(Graphics g, int W, int H)
    {
        float R = Math.Min(W, H) * 0.34f;
        float cx = W / 2f + parX * 25f;
        float cy = H / 2f + parY * 15f;
        const int segs = 40;

        float cosY = MathF.Cos(angleY), sinY = MathF.Sin(angleY);
        float cosX = MathF.Cos(tiltX), sinX = MathF.Sin(tiltX);

        PointF Project(float x, float y, float z, out float depth)
        {
            float x1 = x * cosY + z * sinY;
            float z1 = -x * sinY + z * cosY;
            float y1 = y * cosX - z1 * sinX;
            float z2 = y * sinX + z1 * cosX;
            float scale = 700f / (700f + z2);
            depth = z2;
            return new PointF(cx + x1 * scale, cy + y1 * scale);
        }

        int AlphaFor(float depth, int min, int max)
        {
            float closeness = 1f - (depth + R) / (2f * R);
            closeness = Math.Clamp(closeness, 0f, 1f);
            return (int)(min + (max - min) * closeness);
        }

        using (var pen = new Pen(Color.White, 1.2f))
        {
            for (int i = 1; i < 7; i++)
            {
                double phi = -Math.PI / 2 + Math.PI * i / 7;
                float r = R * (float)Math.Cos(phi);
                float y = R * (float)Math.Sin(phi);
                PointF prev = default;
                float prevD = 0;

                for (int s = 0; s <= segs; s++)
                {
                    double th = 2 * Math.PI * s / segs;
                    PointF pt = Project(r * (float)Math.Cos(th), y, r * (float)Math.Sin(th), out float d);
                    if (s > 0)
                    {
                        pen.Color = Color.FromArgb(AlphaFor((prevD + d) / 2f, 12, 90), 129, 140, 248);
                        g.DrawLine(pen, prev, pt);
                    }
                    prev = pt;
                    prevD = d;
                }
            }

            for (int j = 0; j < 12; j++)
            {
                double th = 2 * Math.PI * j / 12;
                PointF prev = default;
                float prevD = 0;

                for (int s = 0; s <= segs; s++)
                {
                    double phi = -Math.PI / 2 + Math.PI * s / segs;
                    float x = R * (float)(Math.Cos(phi) * Math.Cos(th));
                    float y = R * (float)Math.Sin(phi);
                    float z = R * (float)(Math.Cos(phi) * Math.Sin(th));
                    PointF pt = Project(x, y, z, out float d);
                    if (s > 0)
                    {
                        pen.Color = Color.FromArgb(AlphaFor((prevD + d) / 2f, 12, 90), 129, 140, 248);
                        g.DrawLine(pen, prev, pt);
                    }
                    prev = pt;
                    prevD = d;
                }
            }
        }

        using (var br = new SolidBrush(Color.White))
        {
            for (int i = 1; i < 7; i++)
            {
                double phi = -Math.PI / 2 + Math.PI * i / 7;
                for (int j = 0; j < 12; j++)
                {
                    double th = 2 * Math.PI * j / 12;
                    float x = R * (float)(Math.Cos(phi) * Math.Cos(th));
                    float y = R * (float)Math.Sin(phi);
                    float z = R * (float)(Math.Cos(phi) * Math.Sin(th));
                    PointF pt = Project(x, y, z, out float d);
                    br.Color = Color.FromArgb(AlphaFor(d, 20, 200), 56, 189, 248);
                    g.FillEllipse(br, pt.X - 2.5f, pt.Y - 2.5f, 5, 5);
                }
            }
        }
    }

    void DrawParticles(Graphics g, int W, int H)
    {
        using (var pen = new Pen(Color.White, 1f))
        {
            for (int i = 0; i < particles.Count; i++)
            {
                for (int j = i + 1; j < particles.Count; j++)
                {
                    float dx = (particles[i].X - particles[j].X) * W;
                    float dy = (particles[i].Y - particles[j].Y) * H;
                    float dist = MathF.Sqrt(dx * dx + dy * dy);
                    if (dist < 110)
                    {
                        int a = (int)(55 * (1 - dist / 110));
                        pen.Color = Color.FromArgb(a, 129, 140, 248);
                        g.DrawLine(pen,
                            particles[i].X * W, particles[i].Y * H,
                            particles[j].X * W, particles[j].Y * H);
                    }
                }
            }
        }

        using (var br = new SolidBrush(Color.White))
        {
            foreach (var p in particles)
            {
                br.Color = Color.FromArgb(p.Alpha, 165, 180, 252);
                g.FillEllipse(br, p.X * W, p.Y * H, p.Size, p.Size);
            }
        }
    }

    void DrawLogo(Graphics g, int W)
    {
        float t = Ease(Math.Min(1f, tick / 50f));
        int alpha = (int)(255 * t);

        SizeF folioSize = g.MeasureString("Folio", logoFont, PointF.Empty, tight);
        SizeF aiSize = g.MeasureString("AI", logoFont, PointF.Empty, tight);
        const float gap = 8f;

        float totalW = folioSize.Width + aiSize.Width + gap;
        float x = (W - totalW) / 2f + parX * 10f;
        float y = logoY + (1 - t) * 30f + parY * 6f;

        using (GraphicsPath glowPath = new GraphicsPath())
        {
            glowPath.AddEllipse(W / 2f - 380, logoY - 40, 760, 230);
            using (var glow = new PathGradientBrush(glowPath))
            {
                glow.CenterColor = Color.FromArgb((int)(65 * t), 99, 102, 241);
                glow.SurroundColors = new[] { Color.FromArgb(0, 99, 102, 241) };
                g.FillPath(glow, glowPath);
            }
        }

        float ox = -parX * 1.3f;
        float oy = 1.0f - parY * 0.9f;
        const int layers = 14;

        for (int d = layers; d >= 1; d--)
        {
            int k = layers - d;
            Color c = Color.FromArgb(alpha, 30 + k * 3, 27 + k * 2, 100 + k * 5);
            using (var br = new SolidBrush(c))
            {
                g.DrawString("Folio", logoFont, br, x + ox * d, y + oy * d, tight);
                g.DrawString("AI", logoFont, br, x + folioSize.Width + gap + ox * d, y + oy * d, tight);
            }
        }

        using (var white = new SolidBrush(Color.FromArgb(alpha, Color.White)))
        {
            g.DrawString("Folio", logoFont, white, x, y, tight);
        }

        RectangleF aiRect = new RectangleF(x + folioSize.Width + gap, y, aiSize.Width, aiSize.Height);
        using (var grad = new LinearGradientBrush(aiRect,
            Color.FromArgb(alpha, 56, 189, 248),
            Color.FromArgb(alpha, 168, 85, 247), 45f))
        {
            g.DrawString("AI", logoFont, grad, aiRect.X, aiRect.Y, tight);
        }
    }

    void DrawTexts(Graphics g, int W)
    {
        float t2 = Ease(Math.Clamp((tick - 40) / 40f, 0f, 1f));
        using (var br = new SolidBrush(Color.FromArgb((int)(255 * t2), 56, 189, 248)))
        {
            g.DrawString("From PDF to portfolio in seconds.", taglineFont, br,
                new RectangleF(0, taglineY + (1 - t2) * 12f, W, 40), center);
        }

        float maxW = Math.Min(900, W - 160);
        if (wrapped == null || wrappedWidth != (int)maxW)
        {
            wrapped = WrapText(g, fullText, descFont, maxW);
            wrappedWidth = (int)maxW;
        }

        int remaining = typedCount;
        bool blink = (tick / 12) % 2 == 0;

        using (var br = new SolidBrush(ColorTranslator.FromHtml("#CBD5E1")))
        {
            for (int i = 0; i < wrapped.Count && remaining > 0; i++)
            {
                string line = wrapped[i];
                int take = Math.Min(remaining, line.Length);
                float lineW = g.MeasureString(line, descFont, PointF.Empty, tight).Width;
                float x = (W - lineW) / 2f;

                string shown = line.Substring(0, take);
                bool isCurrent = remaining <= line.Length;
                if (!typingDone && isCurrent && blink) shown += "|";

                g.DrawString(shown, descFont, br, x, descY + i * 32, tight);
                remaining -= line.Length + 1;
            }
        }

        // File ka status
        if (typingDone)
        {
            float bt = Ease(hoopT);
            string text;
            Color c;

            if (uploaded)
            {
                text = "Uploaded: " + fileName;
                c = ColorTranslator.FromHtml("#4ADE80");
            }
            else if (fileName != "")
            {
                text = fileName + "  -  now shoot it into the hoop!";
                c = Color.White;
            }
            else
            {
                text = "No file selected";
                c = ColorTranslator.FromHtml("#94A3B8");
            }

            using (var br = new SolidBrush(Color.FromArgb((int)(255 * bt), c)))
            {
                g.DrawString(text, fileFont, br,
                                    new RectangleF(W / 2f - 450, fileY + (1 - bt) * 40f, 900, 30), fileFormat);
            }
        }
    }

    List<string> WrapText(Graphics g, string text, Font font, float maxWidth)
    {
        var lines = new List<string>();
        string current = "";

        foreach (string word in text.Split(' '))
        {
            string test = current.Length == 0 ? word : current + " " + word;
            float w = g.MeasureString(test, font, PointF.Empty, tight).Width;

            if (w > maxWidth && current.Length > 0)
            {
                lines.Add(current);
                current = word;
            }
            else
            {
                current = test;
            }
        }
        if (current.Length > 0) lines.Add(current);
        return lines;
    }

    static float Ease(float t)
    {
        return 1 - (float)Math.Pow(1 - t, 3);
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

    // ---------- Read Resume ----------

    void BtnRead_Click(object? sender, EventArgs e)
    {
        try
        {
            StringBuilder sb = new StringBuilder();

            using (PdfDocument pdf = PdfDocument.Open(selectedPdfPath))
            {
                foreach (var page in pdf.GetPages())
                {
                    sb.AppendLine(page.Text);
                    sb.AppendLine();
                }
            }

            string resumeText = sb.ToString();

            if (string.IsNullOrWhiteSpace(resumeText))
            {
                MessageBox.Show("No text found. This PDF may be a scanned image.");
                return;
            }

            AppNavigator.GoTo(new ResumeForm(resumeText, selectedPdfPath), this);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not read the PDF: " + ex.Message);
        }
    }

    // Back dabane par: intro chhod ke seedha "uploaded" halat mein aao
    void RestoreState(string path)
    {
        selectedPdfPath = path;
        fileName = Path.GetFileName(path);

        tick = 200;
        typedCount = fullText.Length;
        typingDone = true;
        hoopT = 1f;
        uploaded = true;
        readT = 1f;

        btnBrowse.Visible = true;
        btnAuto.Visible = true;
        btnRead.Visible = true;

        hoop.MarkUploaded(fileName);
        PositionButtons();
    }
    void DrawFooter(Graphics g, int W, int H)
    {
        float t = Ease(Math.Clamp((tick - 90) / 40f, 0f, 1f));
        if (t <= 0f) return;

        using (var line = new Pen(Color.FromArgb((int)(45 * t), 255, 255, 255), 1f))
        {
            g.DrawLine(line, W / 2f - 170, H - 62, W / 2f + 170, H - 62);
        }

        string p1 = "Designed & developed by ";
        string p2 = AppInfo.Author;
        float w1 = g.MeasureString(p1, footerFont, PointF.Empty, footerFmt).Width;
        float w2 = g.MeasureString(p2, footerBold, PointF.Empty, footerFmt).Width;
        float x = (W - (w1 + w2)) / 2f;

        using (var dim = new SolidBrush(Color.FromArgb((int)(175 * t), 148, 163, 184)))
        using (var accent = new SolidBrush(Color.FromArgb((int)(255 * t), 56, 189, 248)))
        {
            g.DrawString(p1, footerFont, dim, x, H - 52, footerFmt);
            g.DrawString(p2, footerBold, accent, x + w1, H - 52, footerFmt);
            g.DrawString(AppInfo.Copyright, footerSmall, dim,
                new RectangleF(0, H - 31, W, 18), center);
        }
    }
}