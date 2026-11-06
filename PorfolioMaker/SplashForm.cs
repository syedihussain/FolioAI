    using System.Drawing.Drawing2D;
    using System.Drawing.Text;

    namespace PorfolioMaker;

    public partial class SplashForm : Form
    {
        class Particle
        {
            public float X, Y, Speed, Size;
            public int Alpha;
        }

        List<Particle> particles = new List<Particle>();
        Random rnd = new Random();
        System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();

        int tick = 0;
        const int TotalTicks = 200; // 200 x 16ms = lagbhag 3 second

        string[] statuses =
        {
            "Starting up...",
            "Loading AI engine...",
            "Preparing workspace...",
            "Almost ready..."
        };

        Font logoFont = new Font("Segoe UI", 54, FontStyle.Bold);
        Font taglineFont = new Font("Segoe UI", 13);
        Font statusFont = new Font("Segoe UI", 10);
        public SplashForm()
        {
            InitializeComponent();


            this.FormBorderStyle = FormBorderStyle.None;
            this.WindowState = FormWindowState.Normal;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(760, 440);
            this.DoubleBuffered = true;
            this.ShowInTaskbar = false;

            // Gol kone (rounded corners)
            using (GraphicsPath path = RoundedRect(new Rectangle(0, 0, Width, Height), 24))
            {
                this.Region = new Region(path);
            }

            // Floating particles
            for (int i = 0; i < 45; i++)
            {
                particles.Add(new Particle
                {
                    X = rnd.Next(Width),
                    Y = rnd.Next(Height),
                    Speed = 0.3f + (float)rnd.NextDouble() * 0.9f,
                    Size = 2 + (float)rnd.NextDouble() * 3,
                    Alpha = rnd.Next(80, 200)
                });
            }

            timer.Interval = 16;
            timer.Tick += (s, e) =>
            {
                tick++;

                foreach (var p in particles)
                {
                    p.Y -= p.Speed;
                    if (p.Y < -10)
                    {
                        p.Y = Height + 10;
                        p.X = rnd.Next(Width);
                    }
                }

                // Loading khatam hone ke baad halka sa fade-out
                if (tick > TotalTicks + 10)
                {
                    this.Opacity -= 0.08;
                    if (this.Opacity <= 0.05)
                    {
                        timer.Stop();
                        this.Close();
                    }
                }

                this.Invalidate();
            };
            timer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            Rectangle rect = this.ClientRectangle;

            // 1. Gradient background
            using (var bg = new LinearGradientBrush(rect,
                ColorTranslator.FromHtml("#0F172A"),
                ColorTranslator.FromHtml("#2E1065"), 45f))
            {
                g.FillRectangle(bg, rect);
            }

            // 2. Particles ke beech lines (network effect)
            for (int i = 0; i < particles.Count; i++)
            {
                for (int j = i + 1; j < particles.Count; j++)
                {
                    float dx = particles[i].X - particles[j].X;
                    float dy = particles[i].Y - particles[j].Y;
                    float dist = MathF.Sqrt(dx * dx + dy * dy);
                    if (dist < 90)
                    {
                        int a = (int)(60 * (1 - dist / 90));
                        using (var pen = new Pen(Color.FromArgb(a, 129, 140, 248), 1))
                        {
                            g.DrawLine(pen, particles[i].X, particles[i].Y, particles[j].X, particles[j].Y);
                        }
                    }
                }
            }

            // 3. Particles (chhote dots)
            foreach (var p in particles)
            {
                using (var br = new SolidBrush(Color.FromArgb(p.Alpha, 165, 180, 252)))
                {
                    g.FillEllipse(br, p.X, p.Y, p.Size, p.Size);
                }
            }

            // 4. Logo: fade-in + upar slide
            float t = Ease(Math.Min(1f, tick / 50f));
            int alpha = (int)(255 * t);

            // Logo ke peeche glow
            using (GraphicsPath glowPath = new GraphicsPath())
            {
                glowPath.AddEllipse(Width / 2f - 220, Height / 2f - 150, 440, 240);
                using (var glow = new PathGradientBrush(glowPath))
                {
                    glow.CenterColor = Color.FromArgb((int)(70 * t), 99, 102, 241);
                    glow.SurroundColors = new[] { Color.FromArgb(0, 99, 102, 241) };
                    g.FillPath(glow, glowPath);
                }
            }

            StringFormat tight = StringFormat.GenericTypographic;
            SizeF folioSize = g.MeasureString("Folio", logoFont, PointF.Empty, tight);
            SizeF aiSize = g.MeasureString("AI", logoFont, PointF.Empty, tight);

            float totalW = folioSize.Width + aiSize.Width + 6;
            float x = (Width - totalW) / 2f;
            float baseY = Height / 2f - 125;
            float y = baseY + (1 - t) * 25;

            using (var white = new SolidBrush(Color.FromArgb(alpha, Color.White)))
            {
                g.DrawString("Folio", logoFont, white, x, y, tight);
            }

            RectangleF aiRect = new RectangleF(x + folioSize.Width + 6, y, aiSize.Width, aiSize.Height);
            using (var grad = new LinearGradientBrush(aiRect,
                Color.FromArgb(alpha, 56, 189, 248),
                Color.FromArgb(alpha, 168, 85, 247), 45f))
            {
                g.DrawString("AI", logoFont, grad, aiRect.X, aiRect.Y, tight);
            }

            // 5. Tagline (logo ke baad aata hai)
            float t2 = Ease(Math.Clamp((tick - 40) / 40f, 0f, 1f));
            using (var br = new SolidBrush(Color.FromArgb((int)(255 * t2), 148, 163, 184)))
            using (var center = new StringFormat { Alignment = StringAlignment.Center })
            {
                g.DrawString("From PDF to portfolio in seconds.", taglineFont, br,
                    new RectangleF(0, baseY + aiSize.Height + 6 + (1 - t2) * 10, Width, 40), center);
            }

            // 6. Progress bar
            float progress = Math.Min(1f, tick / (float)TotalTicks);
            int barW = 360, barH = 6;
            Rectangle barRect = new Rectangle((Width - barW) / 2, Height - 90, barW, barH);

            using (GraphicsPath track = RoundedRect(barRect, 3))
            using (var trackBrush = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
            {
                g.FillPath(trackBrush, track);
            }

            int fillW = (int)(barW * progress);
            if (fillW > 6)
            {
                Rectangle fillRect = new Rectangle(barRect.X, barRect.Y, fillW, barH);
                using (GraphicsPath fillPath = RoundedRect(fillRect, 3))
                using (var fillBrush = new LinearGradientBrush(fillRect,
                    ColorTranslator.FromHtml("#38BDF8"),
                    ColorTranslator.FromHtml("#A855F7"), 0f))
                {
                    g.FillPath(fillBrush, fillPath);
                }
            }

            // 7. Status text
            int idx = Math.Min(statuses.Length - 1, (int)(progress * statuses.Length));
            using (var br = new SolidBrush(ColorTranslator.FromHtml("#64748B")))
            using (var center = new StringFormat { Alignment = StringAlignment.Center })
            {
                g.DrawString(statuses[idx], statusFont, br,
                    new RectangleF(0, Height - 72, Width, 24), center);
            }
            // 8. Developer credit
            using (var br = new SolidBrush(Color.FromArgb(150, 148, 163, 184)))
            using (var center = new StringFormat { Alignment = StringAlignment.Center })
            {
                g.DrawString("Developed by " + AppInfo.Author, statusFont, br,
                    new RectangleF(0, Height - 34, Width, 22), center);
            }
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
    }