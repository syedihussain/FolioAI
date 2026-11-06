using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace PorfolioMaker;

public class HoopGame
{
    public const int W = 640;
    public const int H = 300;

    public event Action? Scored;
    public Point Origin;            // is area ka top-left (form ke coordinates mein)
    public float Scale = 1f;        // screen ke hisaab se bara/chhota
    public bool HasFile;
    public string FileName = "";

    enum State { Idle, Aiming, Flying, Scoring, Done }
    State state = State.Idle;

    // Tuning
    const float Gravity = 0.32f;
    const float PullPower = 0.17f;
    const float MaxPull = 70f;
    const int RimY = 118;
    const int RimHalf = 54;
    const float CX = W / 2f;
    static readonly PointF Rest = new PointF(CX, 225f);

    PointF pos = Rest;
    PointF vel;
    PointF drag = Rest;
    float rot, spin, spawn = 1f, boardGlow, netSway;
    int tick, scoringTick, hintTick;
    string hint = "";
    Random rnd = new Random();

    // Fonts pixel units mein: Windows DPI scaling se text bara nahi hoga
    static readonly Font TitleFont = new Font("Segoe UI", 16, FontStyle.Bold, GraphicsUnit.Pixel);
    static readonly Font SmallFont = new Font("Segoe UI", 12.5f, FontStyle.Regular, GraphicsUnit.Pixel);
    static readonly Font CaptionFont = new Font("Segoe UI", 13, FontStyle.Regular, GraphicsUnit.Pixel);
    static readonly Font TagFont = new Font("Segoe UI", 9, FontStyle.Bold, GraphicsUnit.Pixel);

    // ---------- Public API ----------

    public void LoadFile(string name)
    {
        FileName = name;
        HasFile = true;
        boardGlow = 0f;
        netSway = 0f;
        ResetSprite();
    }

    public void ShowHint(string text)
    {
        hint = text;
        hintTick = 150;
    }

    public bool IsOverSprite(Point p)
    {
        if (state != State.Idle && state != State.Aiming) return false;
        return Dist(ToLocal(p), Rest) < 36;
    }

    public void MouseDown(Point p)
    {
        if (state != State.Idle) return;
        if (Dist(ToLocal(p), Rest) > 36) return;

        if (!HasFile)
        {
            ShowHint("Choose a PDF first using Browse files");
            return;
        }

        state = State.Aiming;
        drag = Rest;
    }

    public void MouseMove(Point p)
    {
        if (state != State.Aiming) return;

        PointF l = ToLocal(p);
        float dx = l.X - Rest.X;
        float dy = l.Y - Rest.Y;
        float len = MathF.Sqrt(dx * dx + dy * dy);
        if (len > MaxPull)
        {
            dx *= MaxPull / len;
            dy *= MaxPull / len;
        }
        drag = new PointF(Rest.X + dx, Rest.Y + dy);
    }

    public void MouseUp()
    {
        if (state != State.Aiming) return;

        float px = Rest.X - drag.X;
        float py = Rest.Y - drag.Y;
        float len = MathF.Sqrt(px * px + py * py);

        if (len < 14f)
        {
            state = State.Idle;
            drag = Rest;
            return;
        }

        Launch(drag, new PointF(px * PullPower, py * PullPower));
    }

    public void AutoShoot()
    {
        if (!HasFile)
        {
            ShowHint("Choose a PDF first using Browse files");
            return;
        }
        if (state != State.Idle) return;

        float vy = -10.8f;
        float disc = vy * vy - 2f * Gravity * (Rest.Y - RimY);
        float t = (-vy + MathF.Sqrt(disc)) / Gravity;
        float targetX = CX + (float)(rnd.NextDouble() * 20 - 10);
        float vx = (targetX - Rest.X) / t;

        Launch(Rest, new PointF(vx, vy));
    }

    public void Step()
    {
        tick++;
        if (spawn < 1f) spawn = MathF.Min(1f, spawn + 0.07f);
        if (hintTick > 0) hintTick--;
        netSway *= 0.95f;

        if (state == State.Flying)
        {
            PointF prev = pos;
            vel = new PointF(vel.X, vel.Y + Gravity);
            pos = new PointF(pos.X + vel.X, pos.Y + vel.Y);
            rot += spin;

            if (vel.Y > 0 && prev.Y < RimY && pos.Y >= RimY)
            {
                float frac = (RimY - prev.Y) / (pos.Y - prev.Y);
                float xAt = prev.X + (pos.X - prev.X) * frac;
                float off = MathF.Abs(xAt - CX);

                if (off <= RimHalf - 10)
                {
                    state = State.Scoring;
                    scoringTick = 0;
                    netSway = 1f;
                    pos = new PointF(xAt, RimY);
                    vel = new PointF(vel.X * 0.25f, 3f);
                }
                else if (off <= RimHalf + 12)
                {
                    vel = new PointF(vel.X + (xAt < CX ? -1.6f : 1.6f), -vel.Y * 0.45f);
                    pos = new PointF(pos.X, RimY - 2);
                    spin = -spin;
                    netSway = 0.4f;
                }
            }

            if (pos.Y > H + 60 || pos.X < -70 || pos.X > W + 70)
            {
                ResetSprite();
                ShowHint("Off the rim. Pull back and shoot again.");
            }
        }
        else if (state == State.Scoring)
        {
            scoringTick++;
            vel = new PointF(vel.X * 0.92f, MathF.Min(vel.Y + 0.1f, 4f));
            pos = new PointF(pos.X + vel.X, pos.Y + vel.Y);
            rot *= 0.95f;
            boardGlow = MathF.Min(1f, boardGlow + 0.06f);

            if (scoringTick >= 45)
            {
                state = State.Done;
                boardGlow = 1f;
                Scored?.Invoke();
            }
        }
    }

    // ---------- Internals ----------

    // Screen ke point ko hoop ke andar ke (scale se pehle wale) point mein badalta hai
    PointF ToLocal(Point p) => new PointF((p.X - Origin.X) / Scale, (p.Y - Origin.Y) / Scale);

    static float Dist(PointF a, PointF b)
    {
        float dx = a.X - b.X, dy = a.Y - b.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    void ResetSprite()
    {
        pos = Rest;
        vel = default;
        drag = Rest;
        rot = 0f;
        spin = 0f;
        spawn = 0f;
        state = State.Idle;
    }

    void Launch(PointF start, PointF v)
    {
        pos = start;
        vel = v;
        spin = v.X * 0.04f + 0.05f;
        state = State.Flying;
    }

    // ---------- Drawing ----------

    public void Draw(Graphics g)
    {
        GraphicsState saved = g.Save();
        g.TranslateTransform(Origin.X, Origin.Y);
        g.ScaleTransform(Scale, Scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        DrawBoard(g);
        DrawRim(g, true);
        if (state == State.Aiming) DrawAim(g);
        DrawSprite(g);
        DrawNet(g);
        DrawRim(g, false);
        DrawCaption(g);

        g.Restore(saved);
    }

    // Back se wapas aane par: file pehle se uploaded dikhao
    public void MarkUploaded(string name)
    {
        FileName = name;
        HasFile = true;
        state = State.Done;
        boardGlow = 1f;
    }

    void DrawBoard(Graphics g)
    {
        Rectangle rect = new Rectangle((int)CX - 135, 4, 270, RimY - 8);
        Color fill = Lerp(Color.FromArgb(205, 30, 41, 59), Color.FromArgb(225, 20, 83, 45), boardGlow);
        Color border = Lerp(Color.FromArgb(255, 71, 85, 105), Color.FromArgb(255, 34, 197, 94), boardGlow);

        using (GraphicsPath path = RoundedRect(rect, 14))
        using (var br = new SolidBrush(fill))
        using (var pen = new Pen(border, 2f))
        {
            g.FillPath(br, path);
            g.DrawPath(pen, path);
        }

        using (var center = new StringFormat
        {
            Alignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        })
        {
            if (state == State.Done)
            {
                using (var br = new SolidBrush(Color.FromArgb(255, 34, 197, 94)))
                {
                    g.FillEllipse(br, CX - 15, 12, 30, 30);
                }
                using (var pen = new Pen(Color.White, 3f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    g.DrawLines(pen, new[]
                    {
                        new PointF(CX - 7, 28), new PointF(CX - 2, 33), new PointF(CX + 8, 21)
                    });
                }
                g.DrawString("Resume uploaded", TitleFont, Brushes.White, new RectangleF(10, 47, W - 20, 22), center);
                using (var br = new SolidBrush(Color.FromArgb(255, 187, 247, 208)))
                {
                    g.DrawString(FileName, SmallFont, br, new RectangleF(CX - 120, 71, 240, 18), center);
                }
            }
            else
            {
                using (var pen = new Pen(Color.FromArgb(210, 226, 232, 240), 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    g.DrawLine(pen, CX, 36, CX, 14);
                    g.DrawLines(pen, new[] { new PointF(CX - 7, 21), new PointF(CX, 14), new PointF(CX + 7, 21) });
                    g.DrawLines(pen, new[] { new PointF(CX - 13, 30), new PointF(CX - 13, 40), new PointF(CX + 13, 40), new PointF(CX + 13, 30) });
                }
                g.DrawString("Drop your resume here", TitleFont, Brushes.White, new RectangleF(10, 50, W - 20, 22), center);
                using (var br = new SolidBrush(Color.FromArgb(255, 148, 163, 184)))
                {
                    g.DrawString("or take the shot", SmallFont, br, new RectangleF(10, 74, W - 20, 18), center);
                }
            }
        }
    }

    void DrawRim(Graphics g, bool back)
    {
        RectangleF r = new RectangleF(CX - RimHalf, RimY - 8, RimHalf * 2, 16);
        using (var pen = new Pen(Color.FromArgb(255, 249, 115, 22), 4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            if (back) g.DrawArc(pen, r, 180, 180);
            else g.DrawArc(pen, r, 0, 180);
        }
    }

    void DrawNet(Graphics g)
    {
        const int n = 7;
        float topY = RimY + 1;
        float botY = RimY + 56;
        float sway = MathF.Sin(tick * 0.45f) * netSway * 7f;

        PointF[] top = new PointF[n + 1];
        PointF[] bot = new PointF[n + 1];
        for (int i = 0; i <= n; i++)
        {
            top[i] = new PointF(CX - RimHalf + 2f * RimHalf * i / n, topY);
            bot[i] = new PointF(CX - 22 + 44f * i / n + sway, botY);
        }

        using (var pen = new Pen(Color.FromArgb(170, 255, 255, 255), 1.2f))
        {
            for (int i = 0; i < n; i++)
            {
                g.DrawLine(pen, top[i], bot[i + 1]);
                g.DrawLine(pen, top[i + 1], bot[i]);
            }

            foreach (float f in new[] { 0.35f, 0.7f })
            {
                PointF[] ring = new PointF[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    ring[i] = new PointF(
                        top[i].X + (bot[i].X - top[i].X) * f,
                        top[i].Y + (bot[i].Y - top[i].Y) * f);
                }
                g.DrawLines(pen, ring);
            }
            g.DrawLines(pen, bot);
        }
    }

    void DrawAim(Graphics g)
    {
        float px = Rest.X - drag.X;
        float py = Rest.Y - drag.Y;
        if (MathF.Sqrt(px * px + py * py) < 14f) return;

        using (var pen = new Pen(Color.FromArgb(90, 255, 255, 255), 1.5f))
        {
            g.DrawLine(pen, Rest, drag);
        }

        float x = drag.X, y = drag.Y;
        float vx = px * PullPower, vy = py * PullPower;

        for (int i = 0; i < 80; i++)
        {
            vy += Gravity;
            x += vx;
            y += vy;

            if (i % 3 == 0)
            {
                int a = Math.Clamp(235 - i * 3, 40, 235);
                using (var br = new SolidBrush(Color.FromArgb(a, 239, 68, 68)))
                {
                    g.FillEllipse(br, x - 2.5f, y - 2.5f, 5f, 5f);
                }
            }
            if (y > H + 20) break;
        }
    }

    void DrawSprite(Graphics g)
    {
        if (state == State.Done) return;

        PointF c;
        float scale = 1f;
        int alpha;

        if (state == State.Aiming)
        {
            c = drag;
            alpha = 255;
        }
        else if (state == State.Idle)
        {
            float bob = HasFile ? MathF.Sin(tick * 0.08f) * 3f : 0f;
            c = new PointF(Rest.X, Rest.Y + bob);
            alpha = HasFile ? (int)(255 * spawn) : 110;

            using (var br = new SolidBrush(Color.FromArgb((int)(55 * spawn), 0, 0, 0)))
            {
                g.FillEllipse(br, Rest.X - 20, Rest.Y + 27, 40, 7);
            }
        }
        else if (state == State.Flying)
        {
            c = pos;
            alpha = 255;
        }
        else
        {
            c = pos;
            scale = 1f - 0.4f * MathF.Min(1f, scoringTick / 45f);
            alpha = (int)(255 * (1f - Math.Clamp((scoringTick - 18) / 27f, 0f, 1f)));
        }

        DrawFile(g, c, rot, scale, Math.Clamp(alpha, 0, 255));
    }

    void DrawFile(Graphics g, PointF c, float rotRad, float scale, int alpha)
    {
        GraphicsState st = g.Save();
        g.TranslateTransform(c.X, c.Y);
        g.RotateTransform(rotRad * 180f / MathF.PI);
        g.ScaleTransform(scale, scale);

        PointF[] body =
        {
            new PointF(-18, -23), new PointF(6, -23), new PointF(18, -11),
            new PointF(18, 23), new PointF(-18, 23)
        };

        using (var fill = new SolidBrush(Color.FromArgb(alpha, 248, 250, 252)))
        using (var border = new Pen(Color.FromArgb(alpha, 148, 163, 184), 1.5f) { LineJoin = LineJoin.Round })
        {
            g.FillPolygon(fill, body);
            g.DrawPolygon(border, body);
        }

        using (var fold = new SolidBrush(Color.FromArgb(alpha, 203, 213, 225)))
        {
            g.FillPolygon(fold, new[] { new PointF(6, -23), new PointF(6, -11), new PointF(18, -11) });
        }

        using (var line = new Pen(Color.FromArgb(alpha, 203, 213, 225), 2f))
        {
            g.DrawLine(line, -11, -10, 0, -10);
            g.DrawLine(line, -11, -4, 11, -4);
        }

        RectangleF tag = new RectangleF(-13, 5, 26, 13);
        using (var red = new SolidBrush(Color.FromArgb(alpha, 239, 68, 68)))
        using (var white = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255)))
        using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            g.FillRectangle(red, tag);
            g.DrawString("PDF", TagFont, white, tag, center);
        }

        g.Restore(st);
    }

    void DrawCaption(Graphics g)
    {
        using (var center = new StringFormat
        {
            Alignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        })
        {
            if (HasFile && state == State.Idle)
            {
                using (var br = new SolidBrush(Color.FromArgb((int)(255 * spawn), 226, 232, 240)))
                {
                    g.DrawString(FileName, SmallFont, br, new RectangleF(CX - 140, 256, 280, 18), center);
                }
            }

            string text = "";
            Color color = Color.FromArgb(255, 148, 163, 184);

            if (hintTick > 0)
            {
                text = hint;
                color = Color.FromArgb(255, 251, 191, 36);
            }
            else if (state == State.Idle)
            {
                text = HasFile ? "Pull the file back and release to shoot" : "Choose a PDF to start";
            }

            if (text.Length > 0 && state != State.Aiming)
            {
                using (var br = new SolidBrush(color))
                {
                    g.DrawString(text, CaptionFont, br, new RectangleF(0, 278, W, 20), center);
                }
            }
        }
    }

    static Color Lerp(Color a, Color b, float t)
    {
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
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