// Dibuja los empapelados, alfombras, posters y papeles de la casa. Se corre con Herramientas/dibujos.ps1
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

public static class Dibujos
{
    static string dir;
    static Color C(int r, int g, int b, int a = 255) { return Color.FromArgb(a, r, g, b); }
    static Brush B(Color c) { return new SolidBrush(c); }

    static Bitmap New(int w, int h, Color bg, Action<Graphics> draw)
    {
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(bg); draw(g);
        }
        return bmp;
    }

    static void Save(Bitmap b, string name) { b.Save(System.IO.Path.Combine(dir, name + ".png"), ImageFormat.Png); b.Dispose(); Console.WriteLine(name); }

    // ---------- ruido que se repite sin costura ----------
    static float Hash(int x, int y, int seed) { unchecked { int n = x * 374761393 + y * 668265263 + seed * 144665; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xffff) / 65535f; } }
    static float Noise(float x, float y, int per, int seed)
    {
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y); float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        Func<int, int, float> H = (a, b) => Hash(((a % per) + per) % per, ((b % per) + per) % per, seed);
        float p = H(xi, yi) * (1 - fx) + H(xi + 1, yi) * fx, q = H(xi, yi + 1) * (1 - fx) + H(xi + 1, yi + 1) * fx;
        return p * (1 - fy) + q * fy;
    }
    static float Fbm(float u, float v, int per, int seed) { float s = 0, a = 0.5f; for (int i = 0; i < 5; i++) { s += a * Noise(u * per, v * per, per, seed + i); per *= 2; a *= 0.5f; } return s; }

    /// Envejece: manchas suaves, grano del papel y juntas entre paños
    static void Age(Bitmap b, float amount, int seams, int seed)
    {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        var px = new byte[d.Stride * b.Height]; Marshal.Copy(d.Scan0, px, 0, px.Length);
        var rnd = new Random(seed);
        for (int y = 0; y < b.Height; y++)
            for (int x = 0; x < b.Width; x++)
            {
                float u = (float)x / b.Width, v = (float)y / b.Height;
                float n = Fbm(u, v, 3, seed) - 0.5f, st = Math.Max(0, Fbm(u, v, 5, seed + 40) - 0.56f) * 3.2f;
                float k = 1f + amount * (n * 0.45f) - amount * st * 0.22f + ((float)rnd.NextDouble() - 0.5f) * 0.045f;
                float sr = 1f, sb = 1f - amount * st * 0.3f;
                if (seams > 0) { float f = u * seams - (float)Math.Round(u * seams); float dist = Math.Abs(f) * b.Width / seams; if (dist < 2.2f) k *= 0.86f; else if (dist < 5) k *= 1.04f; }
                int i = y * d.Stride + x * 4;
                px[i] = Clamp(px[i] * k * sb); px[i + 1] = Clamp(px[i + 1] * k * (0.5f + sb * 0.5f)); px[i + 2] = Clamp(px[i + 2] * k * sr);
            }
        Marshal.Copy(px, 0, d.Scan0, px.Length); b.UnlockBits(d);
    }
    static byte Clamp(float f) { return (byte)Math.Max(0, Math.Min(255, f)); }

    // ---------- hojas y flores ----------
    static void Leaf(Graphics g, Brush b, float x, float y, float deg, float len, float wid, float curl = 0)
    {
        var st = g.Save(); g.TranslateTransform(x, y); g.RotateTransform(deg);
        using (var p = new GraphicsPath())
        {
            p.AddBezier(0, 0, wid * 0.9f, -len * 0.2f, wid * 0.75f + curl, -len * 0.7f, curl * 1.5f, -len);
            p.AddBezier(curl * 1.5f, -len, -wid * 0.55f + curl, -len * 0.7f, -wid * 0.9f, -len * 0.2f, 0, 0);
            g.FillPath(b, p);
        }
        g.Restore(st);
    }

    static void Damask(Graphics g, float s, Brush fg, Brush bg, Brush mid)
    {
        foreach (int m in new[] { -1, 1 })
        {
            using (var pen = new Pen(((SolidBrush)fg).Color, s * 0.034f)) { pen.StartCap = pen.EndCap = LineCap.Round; g.DrawBezier(pen, 0, s * 1.0f, m * s * 0.2f, s * 0.75f, m * s * 0.75f, s * 0.45f, m * s * 0.56f, 0); g.DrawBezier(pen, m * s * 0.56f, 0, m * s * 0.45f, -s * 0.4f, m * s * 0.12f, -s * 0.55f, m * s * 0.1f, -s * 0.8f); }
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f, yy = s * (0.78f - t * 1.05f), xx = m * s * (0.2f + 0.36f * (float)Math.Sin(t * 2.3f + 0.25f));
                Leaf(g, fg, xx, yy, m * (62 - t * 70), s * 0.25f, s * 0.085f, m * s * 0.03f);
                Leaf(g, mid, xx, yy, m * (-38 - t * 60), s * 0.2f, s * 0.07f, -m * s * 0.03f);
            }
            foreach (var a in new[] { 34f, 64f, 96f }) Leaf(g, fg, 0, s * 0.3f, m * a, s * (0.56f - a * 0.0018f), s * 0.11f, m * s * 0.05f);
            foreach (var a in new[] { 18f, 44f }) Leaf(g, fg, 0, -s * 0.42f, m * a, s * 0.36f, s * 0.075f, m * s * 0.04f);
            foreach (var a in new[] { 128f, 156f }) Leaf(g, fg, 0, s * 0.42f, m * a, s * 0.4f, s * 0.09f, -m * s * 0.04f);
        }
        Leaf(g, fg, 0, s * 0.38f, 0, s * 0.82f, s * 0.36f); Leaf(g, bg, 0, s * 0.3f, 0, s * 0.64f, s * 0.26f); Leaf(g, mid, 0, s * 0.25f, 0, s * 0.52f, s * 0.19f); Leaf(g, bg, 0, s * 0.18f, 0, s * 0.34f, s * 0.09f);
        Leaf(g, fg, 0, -s * 0.42f, 0, s * 0.46f, s * 0.1f); Leaf(g, fg, 0, s * 0.4f, 180, s * 0.5f, s * 0.11f);
        g.FillEllipse(fg, -s * 0.04f, -s * 0.5f, s * 0.08f, s * 0.08f);
    }

    static void Rose(Graphics g, float r, Color a, Color dark, Color light)
    {
        for (int i = 0; i < 6; i++) { double t = i * Math.PI / 3 + 0.3; g.FillEllipse(B(i % 2 == 0 ? a : dark), (float)Math.Cos(t) * r * 0.55f - r * 0.55f, (float)Math.Sin(t) * r * 0.5f - r * 0.5f, r * 1.1f, r); }
        g.FillEllipse(B(a), -r * 0.62f, -r * 0.6f, r * 1.24f, r * 1.2f);
        for (int i = 0; i < 4; i++) using (var p = new Pen(i % 2 == 0 ? light : dark, r * 0.09f)) { float q = r * (0.56f - i * 0.13f); g.DrawArc(p, -q, -q, q * 2, q * 1.9f, 20 + i * 100, 230); }
    }

    static void Tile(Graphics g, int W, int H, int nx, int ny, bool drop, Action<float> draw)
    {
        float cw = (float)W / nx, ch = (float)H / ny;
        for (int i = -1; i <= nx; i++) for (int j = -1; j <= ny; j++)
                for (int k = 0; k < (drop ? 2 : 1); k++)
                { var st = g.Save(); g.TranslateTransform((i + 0.5f + k * 0.5f) * cw, (j + 0.5f + k * 0.5f) * ch); draw(k); g.Restore(st); }
    }

    static void Wallpapers()
    {
        const int N = 2048;
        var b = New(N, N, C(62, 84, 74), g => Tile(g, N, N, 6, 4, true, k => Damask(g, 236, B(C(92, 112, 92)), B(C(62, 84, 74)), B(C(122, 124, 88)))));
        Age(b, 0.5f, 4, 11); Save(b, "Empapelado_Comedor");

        b = New(N, N, C(186, 160, 118), g =>
        {
            float w = N / 12f;
            for (int i = 0; i < 12; i++) { if (i % 2 == 0) g.FillRectangle(B(C(166, 132, 84)), i * w, 0, w, N); g.FillRectangle(B(C(120, 86, 50)), i * w - 2.5f, 0, 5, N); g.FillRectangle(B(C(205, 184, 146)), i * w + 12, 0, 3, N); g.FillRectangle(B(C(205, 184, 146)), (i + 1) * w - 15, 0, 3, N); }
            Tile(g, N, N, 6, 10, true, k => { var f = B(k == 0 ? C(128, 92, 54) : C(142, 98, 58)); foreach (var a in new[] { 0, 42, -42, 180, 138, -138 }) Leaf(g, f, 0, 0, a, Math.Abs(a) % 180 == 0 ? 52 : 36, 13); g.FillEllipse(B(C(196, 168, 118)), -7, -7, 14, 14); });
        });
        Age(b, 0.5f, 4, 23); Save(b, "Empapelado_Living");

        b = New(N, N, C(214, 196, 182), g =>
        {
            for (int i = 0; i < 32; i++) g.FillRectangle(B(C(204, 183, 170)), i * 64, 0, 22, N);
            Tile(g, N, N, 8, 8, true, k =>
            {
                var gr = B(C(122, 130, 98)); var gr2 = B(C(146, 150, 116)); float f = k == 0 ? 1f : -1f;
                using (var p = new Pen(C(128, 128, 96), 4)) { g.DrawBezier(p, 0, 4, f * 14, 40, -f * 18, 62, f * 10, 98); g.DrawBezier(p, 0, 8, -f * 30, 24, -f * 46, 30, -f * 58, 58); }
                Leaf(g, gr, f * 4, 36, f * 70, 46, 15); Leaf(g, gr2, -f * 2, 60, -f * 64, 42, 14); Leaf(g, gr, f * 2, 80, f * 110, 34, 11); Leaf(g, gr2, -f * 28, 24, f * 150, 34, 11);
                Rose(g, 34, C(184, 112, 108), C(156, 84, 84), C(214, 154, 146));
                var st = g.Save(); g.TranslateTransform(-f * 60, 66); Rose(g, 16, C(192, 126, 120), C(160, 90, 90), C(220, 168, 158)); g.Restore(st);
            });
        });
        Age(b, 0.45f, 4, 37); Save(b, "Empapelado_Mama");

        b = New(1024, 1024, C(226, 220, 206), g => { for (int i = 0; i < 16; i++) { if (i % 2 == 0) { g.FillRectangle(B(C(150, 40, 38, 130)), i * 64, 0, 64, 1024); g.FillRectangle(B(C(150, 40, 38, 130)), 0, i * 64, 1024, 64); } } });
        Age(b, 0.25f, 0, 5); Save(b, "Mantel_Cuadros");
    }

    // ---------- alfombras ----------
    static void Border(Graphics g, float x, float y, float w, float h, Color band, Color motif, float size)
    {
        g.FillRectangle(B(band), x, y, w, h);
        Action<float, float> M = (cx, cy) => { foreach (var a in new[] { 0, 90, 180, 270 }) Leaf(g, B(motif), cx, cy, a, size * 0.46f, size * 0.14f); g.FillEllipse(B(band), cx - size * 0.07f, cy - size * 0.07f, size * 0.14f, size * 0.14f); };
        int nx = (int)Math.Round((w - size) / size), ny = (int)Math.Round((h - size) / size);
        for (int i = 0; i <= nx; i++) { float cx = x + size / 2 + (w - size) * i / nx; M(cx, y + size / 2); M(cx, y + h - size / 2); }
        for (int i = 1; i < ny; i++) { float cy = y + size / 2 + (h - size) * i / ny; M(x + size / 2, cy); M(x + w - size / 2, cy); }
    }

    static void Rug(string name, int W, int H, Color outer, Color mid, Color field, Color gold, Color ink, int seed, bool medallion)
    {
        var b = New(W, H, outer, g =>
        {
            float u = Math.Min(W, H) / 20f;
            Border(g, u * 0.6f, u * 0.6f, W - u * 1.2f, H - u * 1.2f, outer, gold, u * 1.1f);
            g.FillRectangle(B(gold), u * 1.8f, u * 1.8f, W - u * 3.6f, H - u * 3.6f);
            Border(g, u * 1.95f, u * 1.95f, W - u * 3.9f, H - u * 3.9f, mid, gold, u * 1.9f);
            g.FillRectangle(B(ink), u * 4.0f, u * 4.0f, W - u * 8f, H - u * 8f);
            g.FillRectangle(B(field), u * 4.15f, u * 4.15f, W - u * 8.3f, H - u * 8.3f);
            g.SetClip(new RectangleF(u * 4.15f, u * 4.15f, W - u * 8.3f, H - u * 8.3f));
            float s = u * 2.1f; int nx = (int)(W / s) + 2, ny = (int)(H / s) + 2;
            for (int i = -nx; i <= nx; i++) for (int j = -ny; j <= ny; j++)
                { var st = g.Save(); g.TranslateTransform(W / 2f + (i + (Math.Abs(j) % 2) * 0.5f) * s, H / 2f + j * s * 0.6f); foreach (var a in new[] { 45, 135, 225, 315 }) Leaf(g, B((i + j) % 2 == 0 ? mid : gold), 0, 0, a, s * 0.28f, s * 0.09f); g.FillEllipse(B(ink), -s * 0.05f, -s * 0.05f, s * 0.1f, s * 0.1f); g.Restore(st); }
            if (medallion)
            {
                float mw = (W - u * 8.3f) * 0.42f, mh = (H - u * 8.3f) * 0.36f;
                foreach (var q in new[] { 1f, 0.9f, 0.62f, 0.5f })
                {
                    var pts = new PointF[33];
                    for (int i = 0; i <= 32; i++) { double t = i * Math.PI / 16; float lobe = 1f - 0.12f * (float)Math.Abs(Math.Sin(t * 4)); pts[i] = new PointF(W / 2f + (float)Math.Cos(t) * mw * q * lobe, H / 2f + (float)Math.Sin(t) * mh * q * lobe); }
                    g.FillPolygon(B(q == 1f ? gold : q == 0.9f ? mid : q == 0.62f ? gold : outer), pts);
                }
                for (int i = 0; i < 16; i++) Leaf(g, B(gold), W / 2f, H / 2f, i * 22.5f, mh * 0.42f, mh * 0.05f);
                for (int i = 0; i < 12; i++) { var st = g.Save(); g.TranslateTransform(W / 2f, H / 2f); g.RotateTransform(i * 30); g.TranslateTransform(0, -mh * 0.73f); foreach (var a in new[] { 0, 60, 120, 180, 240, 300 }) Leaf(g, B(gold), 0, 0, a, u * 0.5f, u * 0.17f); g.Restore(st); }
            }
            g.ResetClip();
        });
        Age(b, 0.55f, 0, seed); Save(b, name);
    }

    // ---------- papeles ----------
    static void Text(Graphics g, string s, string font, FontStyle st, float size, Color c, float x, float y, float w, StringAlignment al = StringAlignment.Center)
    { using (var f = new Font(font, size, st, GraphicsUnit.Pixel)) using (var sf = new StringFormat { Alignment = al }) g.DrawString(s, f, B(c), new RectangleF(x, y, w, 4000), sf); }

    static void Papers()
    {
        // Poster de la banda
        var b = New(900, 1280, C(24, 22, 24), g =>
        {
            for (int i = 0; i < 36; i++) { var st = g.Save(); g.TranslateTransform(450, 560); g.RotateTransform(i * 10); g.FillPolygon(B(i % 2 == 0 ? C(176, 42, 34) : C(140, 30, 26)), new[] { new PointF(0, 0), new PointF(-90, -1100), new PointF(90, -1100) }); g.Restore(st); }
            g.FillEllipse(B(C(232, 214, 170)), 200, 310, 500, 500);
            // guitarra en silueta
            var s2 = g.Save(); g.TranslateTransform(450, 580); g.RotateTransform(32); var k = B(C(20, 18, 20));
            g.FillEllipse(k, -105, 60, 210, 200); g.FillEllipse(k, -84, -50, 168, 180); g.FillRectangle(k, -18, -360, 36, 360); g.FillPolygon(k, new[] { new PointF(-22, -350), new PointF(30, -350), new PointF(44, -450), new PointF(-14, -460) }); using (var pk = new Pen(C(20, 18, 20), 44) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { g.DrawBezier(pk, 48, 30, 66, 0, 74, -30, 62, -66); g.DrawBezier(pk, -44, 30, -66, 10, -72, -8, -64, -30); }
            g.FillRectangle(B(C(232, 214, 170)), -36, 60, 72, 14); g.FillRectangle(B(C(232, 214, 170)), -36, 100, 72, 14); g.FillRectangle(B(C(232, 214, 170)), -40, 160, 80, 18); g.Restore(s2);
            Text(g, "APAGÓN", "Impact", FontStyle.Regular, 236, C(238, 226, 192), -50, 18, 1000);
            g.FillRectangle(B(C(24, 22, 24)), 0, 905, 900, 375);
            Text(g, "EN VIVO", "Impact", FontStyle.Regular, 120, C(214, 62, 44), 0, 915, 900);
            Text(g, "VIERNES 22 HS · CLUB SOCIAL DEL BARRIO", "Arial", FontStyle.Bold, 34, C(238, 226, 192), 0, 1070, 900);
            Text(g, "junto a PERRO MUDO y LOS DEL FONDO", "Arial", FontStyle.Regular, 30, C(200, 188, 160), 0, 1124, 900);
            Text(g, "entrada a la gorra · traé abrigo que no anda la estufa", "Arial", FontStyle.Italic, 24, C(150, 140, 120), 0, 1186, 900);
        });
        Age(b, 0.35f, 0, 71); Save(b, "Poster_Banda");

        // Poster de videojuego, en pixeles
        b = New(900, 1200, C(14, 16, 42), g =>
        {
            g.SmoothingMode = SmoothingMode.None; var r = new Random(3);
            for (int i = 0; i < 160; i++) { int s = r.Next(1, 3) * 5; g.FillRectangle(B(C(200, 210, 255, r.Next(60, 220))), r.Next(90) * 10, r.Next(120) * 10, s, s); }
            string[] inv = { "00100000100", "00010001000", "00111111100", "01101110110", "11111111111", "10111111101", "10100000101", "00011011000" };
            Color[] cs = { C(230, 70, 90), C(250, 170, 60), C(90, 210, 140), C(90, 170, 240) };
            for (int row = 0; row < 4; row++) for (int col = 0; col < 5; col++) for (int y = 0; y < 8; y++) for (int x = 0; x < 11; x++) if (inv[y][x] == '1') g.FillRectangle(B(cs[row]), 75 + col * 155 + x * 10, 330 + row * 115 + y * 10, 10, 10);
            string[] ship = { "0000001000000", "0000011100000", "0000011100000", "0111111111110", "1111111111111", "1111111111111" };
            for (int y = 0; y < 6; y++) for (int x = 0; x < 13; x++) if (ship[y][x] == '1') g.FillRectangle(B(C(220, 226, 240)), 372 + x * 12, 960 + y * 12, 12, 12);
            g.FillRectangle(B(C(250, 240, 120)), 444, 850, 12, 70);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Text(g, "INVASIÓN", "Consolas", FontStyle.Bold, 158, C(250, 210, 70), -60, 40, 1020); Text(g, "2090", "Consolas", FontStyle.Bold, 110, C(230, 70, 90), 0, 190, 900);
            Text(g, "INSERTE FICHA", "Consolas", FontStyle.Bold, 52, C(220, 226, 240), 0, 1085, 900);
        });
        Age(b, 0.25f, 0, 72); Save(b, "Poster_Juego");

        // Poster de película de terror
        b = New(900, 1280, C(16, 26, 34), g =>
        {
            using (var lg = new LinearGradientBrush(new Rectangle(0, 0, 900, 1280), C(22, 44, 56), C(8, 12, 16), 90f)) g.FillRectangle(lg, 0, 0, 900, 1280);
            g.FillEllipse(B(C(214, 208, 178)), 520, 150, 240, 240); g.FillEllipse(B(C(190, 184, 154)), 580, 200, 50, 40); g.FillEllipse(B(C(190, 184, 154)), 660, 280, 34, 30);
            var k = B(C(6, 8, 10)); g.FillPolygon(k, new[] { new PointF(170, 640), new PointF(420, 430), new PointF(670, 640) }); g.FillRectangle(k, 210, 630, 420, 330); g.FillRectangle(k, 560, 440, 50, 120);
            g.FillEllipse(k, -300, 880, 1500, 700);
            g.FillRectangle(B(C(236, 176, 72)), 300, 700, 70, 90); g.FillRectangle(k, 332, 700, 6, 90); g.FillRectangle(k, 300, 742, 70, 6); g.FillEllipse(k, 338, 722, 34, 40); g.FillRectangle(k, 336, 756, 40, 34);
            using (var p = new Pen(C(6, 8, 10), 16)) { g.DrawBezier(p, 800, 1000, 780, 800, 840, 700, 760, 520); g.DrawBezier(p, 790, 760, 700, 700, 720, 620, 650, 580); g.DrawBezier(p, 812, 690, 860, 620, 850, 560, 890, 500); }
            Text(g, "LA PIEZA DEL FONDO", "Georgia", FontStyle.Bold, 60, C(206, 196, 168), 0, 1010, 900); Text(g, "no toques la puerta", "Georgia", FontStyle.Italic, 38, C(160, 50, 40), 0, 1112, 900); Text(g, "SÓLO EN CINES", "Arial", FontStyle.Regular, 22, C(120, 120, 110), 0, 1210, 900);
        });
        Age(b, 0.3f, 0, 73); Save(b, "Poster_Pelicula");

        // Almanaque de la carnicería
        b = New(700, 1000, C(234, 228, 212), g =>
        {
            g.FillRectangle(B(C(150, 36, 32)), 0, 0, 700, 400);
            Text(g, "CARNICERÍA", "Georgia", FontStyle.Bold, 62, C(244, 234, 208), 0, 40, 700); Text(g, "Don Tito", "Segoe Script", FontStyle.Bold, 104, C(250, 214, 110), 0, 115, 700);
            Text(g, "Cortes de primera · Achuras · Chorizo casero", "Arial", FontStyle.Regular, 25, C(244, 234, 208), 0, 290, 700); Text(g, "les desea muy felices fiestas", "Georgia", FontStyle.Italic, 28, C(244, 234, 208), 0, 335, 700);
            Text(g, "DICIEMBRE", "Arial", FontStyle.Bold, 58, C(40, 36, 34), 0, 420, 700);
            string[] d = { "L", "M", "M", "J", "V", "S", "D" };
            for (int i = 0; i < 7; i++) Text(g, d[i], "Arial", FontStyle.Bold, 34, i == 6 ? C(170, 40, 34) : C(90, 84, 78), 30 + i * 92, 505, 90);
            for (int n = 1; n <= 31; n++) { int c = (n - 1) % 7, r = (n - 1) / 7; Text(g, n.ToString(), "Arial", FontStyle.Regular, 42, c == 6 || n == 25 ? C(170, 40, 34) : C(40, 36, 34), 30 + c * 92, 562 + r * 80, 90); }
            using (var p = new Pen(C(30, 50, 130), 5)) { for (int n = 1; n <= 13; n++) { float x = 30 + ((n - 1) % 7) * 92 + 18, y = 560 + ((n - 1) / 7) * 80; g.DrawLine(p, x, y + 4, x + 54, y + 46); } g.DrawEllipse(p, 30 + 2 * 92 + 6, 552 + 3 * 80, 78, 62); }
        });
        Age(b, 0.3f, 0, 74); Save(b, "Almanaque");

        // Dibujo de Luis de chico con el abuelo
        b = New(900, 640, C(236, 232, 220), g =>
        {
            var r = new Random(8); Func<float> j = () => (float)r.NextDouble() * 8 - 4;
            Action<Color, float, PointF[]> cr = (c, w, ps) => { for (int k = 0; k < 2; k++) { var q = (PointF[])ps.Clone(); for (int i = 0; i < q.Length; i++) { q[i].X += j(); q[i].Y += j(); } using (var p = new Pen(Color.FromArgb(200, c), w) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawCurve(p, q); } };
            Func<float, float, float, float, PointF[]> circ = (x, y, rx, ry) => { var q = new PointF[14]; for (int i = 0; i < 14; i++) { double t = i * Math.PI * 2 / 13; q[i] = new PointF(x + (float)Math.Cos(t) * rx, y + (float)Math.Sin(t) * ry); } return q; };
            Func<float[], PointF[]> P = a => { var q = new PointF[a.Length / 2]; for (int i = 0; i < q.Length; i++) q[i] = new PointF(a[i * 2], a[i * 2 + 1]); return q; };
            for (int i = 0; i < 60; i++) { float x = i * 15; cr(C(80, 150, 60), 6, P(new float[] { x, 600, x + 6, 560 + j() * 3 })); }
            cr(C(240, 190, 40), 9, circ(790, 100, 46, 46)); for (int i = 0; i < 8; i++) { double t = i * Math.PI / 4; cr(C(240, 190, 40), 7, P(new float[] { 790 + (float)Math.Cos(t) * 62, 100 + (float)Math.Sin(t) * 62, 790 + (float)Math.Cos(t) * 96, 100 + (float)Math.Sin(t) * 96 })); }
            // abuelo, con campera
            cr(C(60, 40, 30), 7, circ(330, 200, 52, 58)); cr(C(90, 60, 40), 22, P(new float[] { 330, 275, 330, 340, 330, 420 })); cr(C(90, 60, 40), 22, P(new float[] { 300, 280, 300, 420 })); cr(C(90, 60, 40), 22, P(new float[] { 360, 280, 360, 420 }));
            cr(C(60, 40, 30), 8, P(new float[] { 300, 430, 296, 560 })); cr(C(60, 40, 30), 8, P(new float[] { 360, 430, 366, 560 })); cr(C(90, 60, 40), 12, P(new float[] { 370, 290, 420, 350, 470, 400 })); cr(C(90, 60, 40), 12, P(new float[] { 290, 290, 240, 350, 230, 410 }));
            cr(C(120, 120, 120), 8, P(new float[] { 300, 218, 330, 206, 360, 218 })); cr(C(60, 40, 30), 5, P(new float[] { 306, 236, 330, 250, 354, 236 })); g.FillEllipse(B(C(40, 30, 30)), 308, 186, 10, 12); g.FillEllipse(B(C(40, 30, 30)), 342, 186, 10, 12);
            // Luis
            cr(C(60, 40, 30), 7, circ(540, 330, 42, 44)); cr(C(50, 90, 190), 24, P(new float[] { 540, 392, 540, 480 })); cr(C(60, 40, 30), 8, P(new float[] { 526, 490, 522, 562 })); cr(C(60, 40, 30), 8, P(new float[] { 556, 490, 562, 562 })); cr(C(60, 40, 30), 7, P(new float[] { 526, 404, 490, 404, 472, 400 })); cr(C(60, 40, 30), 7, P(new float[] { 556, 404, 600, 440, 612, 470 }));
            g.FillEllipse(B(C(40, 30, 30)), 522, 318, 9, 11); g.FillEllipse(B(C(40, 30, 30)), 550, 318, 9, 11); cr(C(180, 50, 50), 5, P(new float[] { 520, 346, 540, 360, 560, 346 }));
            Text(g, "EL AVUELO Y YO", "Comic Sans MS", FontStyle.Bold, 54, C(170, 50, 60), 20, 20, 640); Text(g, "Luis 6 años", "Comic Sans MS", FontStyle.Regular, 30, C(50, 90, 190), 620, 590, 270);
        });
        Age(b, 0.25f, 0, 75); Save(b, "Dibujo_Abuelo");

        // Lista del súper
        b = New(400, 560, C(240, 226, 150), g =>
        {
            for (int i = 0; i < 11; i++) using (var p = new Pen(C(150, 170, 200, 120), 2)) g.DrawLine(p, 0, 70 + i * 44, 400, 70 + i * 44);
            string[] l = { "Súper:", "- yerba", "- pan", "- leche", "- pilas p/ linterna", "- comida Gordito", "- remedio mamá", "  ¡¡NO OLVIDAR!!" };
            for (int i = 0; i < l.Length; i++) Text(g, l[i], "Segoe Print", i == 0 ? FontStyle.Bold : FontStyle.Regular, 34, C(30, 40, 110), 24, 18 + i * 60, 380, StringAlignment.Near);
        });
        Age(b, 0.2f, 0, 76); Save(b, "Lista_Super");

        // Acordes
        b = New(1000, 700, C(238, 234, 222), g =>
        {
            Text(g, "ACORDES", "Arial Black", FontStyle.Regular, 60, C(30, 30, 36), 0, 14, 1000); string[] n = { "DO", "RE", "MI", "FA", "SOL", "LA", "SI", "Lam", "Mim", "Rem" }; var r = new Random(4);
            for (int i = 0; i < 10; i++)
            {
                float x = 50 + (i % 5) * 190, y = 130 + (i / 5) * 285; Text(g, n[i], "Arial", FontStyle.Bold, 36, C(150, 40, 36), x, y, 130);
                using (var p = new Pen(C(50, 50, 56), 3)) { for (int s = 0; s < 6; s++) g.DrawLine(p, x + s * 26, y + 54, x + s * 26, y + 224); for (int f = 0; f < 5; f++) g.DrawLine(p, x, y + 54 + f * 42.5f, x + 130, y + 54 + f * 42.5f); }
                g.FillRectangle(B(C(30, 30, 36)), x - 2, y + 48, 134, 9); for (int k = 0; k < 3; k++) g.FillEllipse(B(C(30, 30, 36)), x + r.Next(6) * 26 - 10, y + 65 + k * 42.5f, 20, 20);
            }
        });
        Age(b, 0.2f, 0, 77); Save(b, "Acordes");

        // Estampita / cuadro de flores para mamá
        b = New(600, 800, C(206, 196, 170), g =>
        {
            using (var lg = new LinearGradientBrush(new Rectangle(0, 0, 600, 800), C(120, 116, 92), C(70, 62, 50), 90f)) g.FillRectangle(lg, 0, 0, 600, 800);
            g.FillEllipse(B(C(60, 48, 38)), 60, 610, 480, 130); Leaf(g, B(C(196, 188, 168)), 300, 700, 0, 260, 210); g.FillRectangle(B(C(176, 168, 148)), 262, 440, 76, 40);
            var r = new Random(5);
            for (int i = 0; i < 26; i++) Leaf(g, B(C(62 + r.Next(40), 84 + r.Next(40), 56)), 300, 450, r.Next(-100, 100), 170 + r.Next(130), 24);
            for (int i = 0; i < 15; i++) { var st = g.Save(); double a = r.NextDouble() * Math.PI; float d = 60 + r.Next(170); g.TranslateTransform(300 + (float)Math.Cos(a) * d, 400 - (float)Math.Sin(a) * d); bool red = i % 3 != 0; Rose(g, 34 + r.Next(22), red ? C(176, 84, 78) : C(220, 200, 170), red ? C(128, 50, 50) : C(186, 160, 126), red ? C(212, 134, 122) : C(242, 230, 206)); g.Restore(st); }
        });
        Age(b, 0.4f, 0, 78); Save(b, "Cuadro_Flores");
    }

    // ---------- La tele: cuatro cuadros de una película vieja de tango ----------
    static void Film()
    {
        for (int f = 0; f < 4; f++)
        {
            int W = 960, H = 514; var rnd = new Random(60 + f); int ff = f;
            var b = New(W, H, C(16, 16, 16), g =>
            {
                // Fondo: telón y foco de luz
                for (int i = 0; i < 24; i++) { int v = 46 + (i % 2) * 22; using (var br = new LinearGradientBrush(new RectangleF(i * 40, 0, 41, H), C(v, v, v), C(v / 2, v / 2, v / 2), 0f)) g.FillRectangle(br, i * 40, 0, 41, 400); }
                using (var path = new GraphicsPath()) { path.AddEllipse(120, -60, 720, 620); using (var br = new PathGradientBrush(path)) { br.CenterColor = C(255, 255, 255, 150); br.SurroundColors = new Color[] { C(255, 255, 255, 0) }; g.FillPath(br, path); } }
                g.FillRectangle(B(C(58, 58, 58)), 0, 400, W, 120); g.FillEllipse(B(C(205, 205, 205, 200)), 190, 396, 590, 92);
                // Músicos en sombra
                foreach (float mx in new float[] { 90, 190, 770, 880 }) { g.FillEllipse(B(C(22, 22, 22)), mx - 20, 250, 40, 48); g.FillEllipse(B(C(22, 22, 22)), mx - 44, 296, 88, 150); }
                g.FillRectangle(B(C(90, 90, 90)), 60, 336 + (ff % 2) * 4, 66, 34);
                // La pareja
                float sway = new float[] { -30, 6, 34, 2 }[ff], lean = new float[] { -7, 3, 10, -2 }[ff], step = new float[] { 46, 10, 54, 22 }[ff];
                var st = g.Save(); g.TranslateTransform(480 + sway, 440); g.RotateTransform(lean);
                var ink = C(12, 12, 12); var dress = C(112, 112, 112);
                Action<Color, float, float, float, float, float> limb = (c, w, x0, y0, x1, y1) => { using (var pen = new Pen(c, w)) { pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; g.DrawLine(pen, x0, y0, x1, y1); } };
                limb(ink, 22, -26, -160, -36 - step * 0.5f, -80); limb(ink, 18, -36 - step * 0.5f, -80, -30 - step, 0); limb(ink, 22, -20, -160, 0, -78); limb(ink, 18, 0, -78, 6 - step * 0.2f, 0);
                g.FillEllipse(B(ink), -62, -290, 66, 150); g.FillEllipse(B(ink), -44, -340, 42, 52); g.FillRectangle(B(ink), -52, -342, 58, 9); g.FillRectangle(B(ink), -42, -362, 38, 26); g.FillEllipse(B(C(190, 190, 190)), -22, -326, 20, 30);
                g.FillEllipse(B(dress), 8, -276, 46, 110); g.FillPolygon(B(dress), new PointF[] { new PointF(12, -190), new PointF(52, -190), new PointF(86 + step * 0.7f, -50), new PointF(40, -34), new PointF(4, -56) });
                limb(C(200, 200, 200), 11, 44, -60, 60 + step * 0.8f, 0); limb(C(200, 200, 200), 11, 24, -60, 22, 0);
                g.FillEllipse(B(C(205, 205, 205)), 8, -318, 34, 44); g.FillEllipse(B(ink), 16, -326, 38, 40); g.FillEllipse(B(ink), 40, -312, 22, 22);
                limb(ink, 15, -30, -262, 30, -214); limb(ink, 14, -30, -262, -96, -282 - ff * 6); limb(C(205, 205, 205), 10, 26, -256, -92, -284 - ff * 6); limb(C(205, 205, 205), 10, 34, -258, -34, -262);
                g.Restore(st);
                // Rayas, motas y viñeta
                for (int i = 0; i < 5; i++) { float x = rnd.Next(W); using (var pen = new Pen(C(255, 255, 255, 60), 1.4f)) g.DrawLine(pen, x, 0, x + rnd.Next(-6, 6), H); }
                for (int i = 0; i < 26; i++) g.FillEllipse(B(rnd.Next(2) == 0 ? C(0, 0, 0, 150) : C(255, 255, 255, 140)), rnd.Next(W), rnd.Next(H), rnd.Next(2, 8), rnd.Next(2, 6));
                using (var path = new GraphicsPath()) { path.AddEllipse(-230, -190, W + 460, H + 380); using (var br = new PathGradientBrush(path)) { br.CenterColor = C(0, 0, 0, 0); br.SurroundColors = new Color[] { C(0, 0, 0, 255) }; br.FocusScales = new PointF(0.45f, 0.4f); g.FillPath(br, path); } }
                for (int y = 0; y < H; y += 4) g.FillRectangle(B(C(0, 0, 0, 34)), 0, y, W, 2);
            });
            Save(b, "Tele_" + (f + 1));
        }
    }

    public static void Run(string outDir)
    {
        dir = outDir; Film(); System.IO.Directory.CreateDirectory(dir);
        Wallpapers();
        Rug("Alfombra_Living", 1024, 1536, C(92, 30, 28), C(34, 42, 58), C(116, 42, 34), C(184, 148, 94), C(30, 22, 22), 51, true);
        Rug("Alfombra_Comedor", 1024, 1536, C(44, 54, 48), C(96, 44, 36), C(62, 74, 62), C(180, 150, 100), C(26, 24, 22), 52, true);
        Rug("Alfombra_Mama", 900, 1536, C(120, 72, 70), C(170, 140, 118), C(140, 92, 86), C(206, 184, 150), C(70, 44, 42), 53, false);
        // Camino: se repite a lo largo
        var b = New(640, 1024, C(96, 28, 28), g =>
        {
            foreach (var x in new[] { 26f, 92f, 534f, 600f }) g.FillRectangle(B(C(184, 148, 94)), x, 0, 10, 1024);
            for (int i = 0; i < 16; i++) foreach (var x in new[] { 64f, 572f }) foreach (var a in new[] { 0, 90, 180, 270 }) Leaf(g, B(C(184, 148, 94)), x, 32 + i * 64, a, 24, 8);
            Tile(g, 640, 1024, 1, 2, false, k => { Damask(g, 235, B(C(150, 92, 60)), B(C(96, 28, 28)), B(C(184, 148, 94))); });
        });
        Age(b, 0.5f, 0, 54); Save(b, "Camino_Persa");
        Papers();
    }
}
