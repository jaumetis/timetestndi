using System.Drawing;
using System.Drawing.Drawing2D;

namespace TimeTestNDI.Rendering;

/// <summary>
/// Dibuixa el patró de proves de timing. La part estàtica es pinta una sola
/// vegada en un buffer de fons i, a cada quadre, es copia i s'hi afegeixen
/// els elements que es mouen.
/// </summary>
internal sealed class PatternRenderer : IDisposable
{
    private const int CodeBits = 24;

    private readonly int _w, _h;
    private readonly FrameRate _rate;
    private readonly bool _dropFrame;
    private readonly FrameBuffer _background;

    // Disseny
    private readonly float _u, _m;
    private readonly RectangleF _header, _bigNumber, _timecode, _flashBox, _ladder, _scanBand,
        _infoRow, _bars, _code;
    private readonly PointF _circleCenter;
    private readonly float _circleR;

    // Recursos
    private readonly Font _fTitle, _fInfo, _fBig, _fTc, _fMid, _fSmall, _fLadder;
    private readonly SolidBrush _bText = new(Color.White);
    private readonly SolidBrush _bDim = new(Color.FromArgb(150, 150, 160));
    private readonly SolidBrush _bAccent = new(Color.FromArgb(0, 200, 255));
    private readonly SolidBrush _bAccentDim = new(Color.FromArgb(0, 70, 95));
    private readonly SolidBrush _bHighlight = new(Color.FromArgb(255, 190, 0));
    private readonly SolidBrush _bFlash = new(Color.White);
    private readonly SolidBrush _bBlack = new(Color.Black);
    private readonly SolidBrush _bCodeOff = new(Color.FromArgb(30, 30, 30));
    private readonly StringFormat _center = new() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
    private readonly StringFormat _left = new() { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
    private readonly StringFormat _right = new() { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };

    private static readonly Color Bg = Color.FromArgb(18, 18, 22);
    private static readonly Color Grid = Color.FromArgb(36, 36, 44);

    public PatternRenderer(int width, int height, FrameRate rate, bool dropFrame, string sourceName)
    {
        _w = width;
        _h = height;
        _rate = rate;
        _dropFrame = dropFrame && rate.SupportsDropFrame;

        float W = width, H = height;
        _u = Math.Min(H / 1080f, W / 1920f);
        _m = 0.02f * W;

        _header = new RectangleF(_m, 0.015f * H, W - 2 * _m, 0.075f * H);

        _circleR = Math.Min(0.14f * H, 0.13f * W);
        _circleCenter = new PointF(Math.Max(0.15f * W, _m + _circleR), 0.265f * H);

        float flashS = Math.Min(0.26f * H, 0.2f * W);
        float flashCx = Math.Min(0.85f * W, W - _m - flashS / 2);
        _flashBox = new RectangleF(flashCx - flashS / 2, _circleCenter.Y - flashS / 2, flashS, flashS);

        float midL = _circleCenter.X + _circleR + _m, midR = _flashBox.Left - _m;
        _bigNumber = new RectangleF(midL, 0.10f * H, midR - midL, 0.24f * H);
        _timecode = new RectangleF(midL, 0.335f * H, midR - midL, 0.085f * H);

        _ladder = new RectangleF(_m, 0.465f * H, W - 2 * _m, 0.07f * H);
        _scanBand = new RectangleF(_m, 0.585f * H, W - 2 * _m, 0.11f * H);
        _infoRow = new RectangleF(_m, 0.725f * H, W - 2 * _m, 0.07f * H);
        _bars = new RectangleF(_m, 0.82f * H, W - 2 * _m, 0.07f * H);
        _code = new RectangleF(_m, 0.91f * H, W - 2 * _m, 0.065f * H);

        const string mono = "Consolas";
        _fTitle = new Font(mono, Math.Max(8, 46 * _u), FontStyle.Bold, GraphicsUnit.Pixel);
        _fInfo = new Font(mono, Math.Max(7, 26 * _u), FontStyle.Regular, GraphicsUnit.Pixel);
        _fBig = new Font(mono, Math.Max(20, Math.Min(_bigNumber.Height * 0.95f, _bigNumber.Width * 0.5f)), FontStyle.Bold, GraphicsUnit.Pixel);
        _fTc = new Font(mono, Math.Max(10, Math.Min(_timecode.Height * 0.85f, _timecode.Width / 7.5f)), FontStyle.Bold, GraphicsUnit.Pixel);
        _fMid = new Font(mono, Math.Max(8, 40 * _u), FontStyle.Bold, GraphicsUnit.Pixel);
        _fSmall = new Font(mono, Math.Max(6, 19 * _u), FontStyle.Regular, GraphicsUnit.Pixel);
        float boxW = _ladder.Width / rate.Nominal;
        _fLadder = new Font(mono, Math.Max(5, Math.Min(boxW * 0.42f, 24 * _u)), FontStyle.Bold, GraphicsUnit.Pixel);

        _background = new FrameBuffer(width, height);
        DrawStatic(_background.Graphics, sourceName);
    }

    // ------------------------------------------------------------------ estàtic

    private void DrawStatic(Graphics g, string sourceName)
    {
        g.Clear(Bg);
        float W = _w, H = _h;
        int n = _rate.Nominal;

        // Quadrícula de fons i creu central
        using (var pen = new Pen(Grid, Math.Max(1, _u)))
        {
            for (int i = 1; i < 16; i++) g.DrawLine(pen, W * i / 16f, 0, W * i / 16f, H);
            for (int i = 1; i < 9; i++) g.DrawLine(pen, 0, H * i / 9f, W, H * i / 9f);
        }
        using (var pen = new Pen(Color.FromArgb(70, 70, 80), Math.Max(1, 2 * _u)))
        {
            g.DrawLine(pen, W / 2, 0, W / 2, 0.08f * H);
            g.DrawLine(pen, W / 2, H - 0.02f * H, W / 2, H);
            g.DrawRectangle(pen, 1, 1, W - 3, H - 3);
        }

        // Capçalera
        g.DrawString("TIMETEST NDI", _fTitle, _bAccent, _header, _left);
        string info = $"{sourceName}  ·  {_w}x{_h}  ·  {_rate.Label} fps{(_dropFrame ? " DF" : "")}";
        g.DrawString(info, _fInfo, _bDim, _header, _right);

        // Cercle d'escombrat: una volta per segon, una marca per quadre
        var c = _circleCenter;
        float r = _circleR;
        using (var penRing = new Pen(Color.FromArgb(90, 90, 100), Math.Max(1, 3 * _u)))
            g.DrawEllipse(penRing, c.X - r, c.Y - r, 2 * r, 2 * r);
        using (var penTick = new Pen(Color.FromArgb(140, 140, 150), Math.Max(1, 2 * _u)))
        {
            for (int i = 0; i < n; i++)
            {
                double a = -Math.PI / 2 + 2 * Math.PI * i / n;
                bool major = i % 5 == 0;
                float r1 = r * (major ? 1.06f : 1.02f), r2 = r * 1.12f;
                g.DrawLine(penTick,
                    c.X + (float)Math.Cos(a) * r1, c.Y + (float)Math.Sin(a) * r1,
                    c.X + (float)Math.Cos(a) * r2, c.Y + (float)Math.Sin(a) * r2);
            }
        }
        g.DrawString("1 volta = 1 s", _fSmall, _bDim,
            new RectangleF(c.X - r, c.Y + r * 1.13f, 2 * r, 24 * _u + 4), _center);

        // Caixa de flaix
        using (var pen = new Pen(Color.FromArgb(120, 120, 130), Math.Max(1, 3 * _u)))
            g.DrawRectangle(pen, _flashBox.X, _flashBox.Y, _flashBox.Width, _flashBox.Height);
        g.DrawString("FLAIX + BEEP", _fSmall, _bDim,
            new RectangleF(_flashBox.X, _flashBox.Bottom + 2, _flashBox.Width, 24 * _u + 4), _center);

        // Escala de quadres
        DrawBandLabel(g, _ladder, $"ESCALA DE QUADRES (0..{n - 1})");
        float boxW = _ladder.Width / n, gap = Math.Max(1, boxW * 0.12f);
        using (var pen = new Pen(Color.FromArgb(80, 80, 90), Math.Max(1, _u)))
        {
            for (int i = 0; i < n; i++)
            {
                var rc = new RectangleF(_ladder.X + i * boxW + gap / 2, _ladder.Y, boxW - gap, _ladder.Height);
                g.DrawRectangle(pen, rc.X, rc.Y, rc.Width, rc.Height);
                if (boxW >= 14 * _u)
                    g.DrawString(i.ToString(), _fLadder, _bDim, rc, _center);
            }
        }

        // Banda d'escombrat
        DrawBandLabel(g, _scanBand, "BARRA D'ESCOMBRAT (un pas per quadre)");
        using (var b = new SolidBrush(Color.FromArgb(28, 28, 34)))
            g.FillRectangle(b, _scanBand);
        using (var pen = new Pen(Color.FromArgb(110, 110, 120), Math.Max(1, _u)))
        {
            float step = _scanBand.Width / n;
            for (int i = 0; i <= n; i++)
            {
                float x = _scanBand.X + i * step;
                float len = i % 5 == 0 ? _scanBand.Height * 0.25f : _scanBand.Height * 0.12f;
                g.DrawLine(pen, x, _scanBand.Bottom - len, x, _scanBand.Bottom);
            }
        }

        // Barres de color (75 %)
        Color[] bars =
        {
            Color.FromArgb(191, 191, 191), Color.FromArgb(191, 191, 0), Color.FromArgb(0, 191, 191),
            Color.FromArgb(0, 191, 0), Color.FromArgb(191, 0, 191), Color.FromArgb(191, 0, 0),
            Color.FromArgb(0, 0, 191), Color.FromArgb(0, 0, 0),
        };
        float bw = _bars.Width / bars.Length;
        for (int i = 0; i < bars.Length; i++)
            using (var b = new SolidBrush(bars[i]))
                g.FillRectangle(b, _bars.X + i * bw, _bars.Y, bw + 1, _bars.Height);

        // Codi binari
        DrawBandLabel(g, _code, $"CODI BINARI DEL QUADRE ({CodeBits} bits, MSB a l'esquerra)");
    }

    private void DrawBandLabel(Graphics g, RectangleF band, string text)
    {
        var rc = new RectangleF(band.X, band.Y - 26 * _u - 4, band.Width, 26 * _u);
        g.DrawString(text, _fSmall, _bDim, rc, _left);
    }

    // ------------------------------------------------------------------ dinàmic

    /// <param name="frame">Número absolut de quadre des de l'inici.</param>
    /// <param name="flash">Si aquest quadre és de flaix (inici de segon).</param>
    public void Render(FrameBuffer target, long frame, DateTime now, bool flash)
    {
        target.CopyFrom(_background);
        var g = target.Graphics;
        int n = _rate.Nominal;
        int f = (int)(frame % n);

        // Vora que parpelleja amb el flaix
        if (flash)
        {
            using var pen = new Pen(Color.White, Math.Max(2, 10 * _u));
            g.DrawRectangle(pen, pen.Width / 2, pen.Width / 2, _w - pen.Width, _h - pen.Width);
            g.FillRectangle(_bFlash, _flashBox);
            g.DrawString("BEEP", _fMid, _bBlack, _flashBox, _center);
        }

        // Cercle: recorregut acumulat + segment del quadre actual
        var c = _circleCenter;
        float r = _circleR * 0.97f;
        var circleRect = new RectangleF(c.X - r, c.Y - r, 2 * r, 2 * r);
        float seg = 360f / n;
        if (f > 0) g.FillPie(_bAccentDim, circleRect.X, circleRect.Y, circleRect.Width, circleRect.Height, -90f, f * seg);
        g.FillPie(_bHighlight, circleRect.X, circleRect.Y, circleRect.Width, circleRect.Height, -90f + f * seg, seg);
        using (var penHand = new Pen(Color.White, Math.Max(1, 3 * _u)))
        {
            double a = (-90.0 + (f + 0.5) * seg) * Math.PI / 180.0;
            g.DrawLine(penHand, c.X, c.Y, c.X + (float)Math.Cos(a) * r, c.Y + (float)Math.Sin(a) * r);
        }

        // Número de quadre dins el segon i timecode
        string fmt = n >= 100 ? "000" : "00";
        g.DrawString(f.ToString(fmt), _fBig, flash ? _bHighlight : _bText, _bigNumber, _center);
        g.DrawString(_rate.Timecode(frame, _dropFrame), _fTc, _bAccent, _timecode, _center);

        // Escala de quadres
        float boxW = _ladder.Width / n, gap = Math.Max(1, boxW * 0.12f);
        var box = new RectangleF(_ladder.X + f * boxW + gap / 2, _ladder.Y, boxW - gap, _ladder.Height);
        g.FillRectangle(_bHighlight, box);
        if (boxW >= 14 * _u) g.DrawString(f.ToString(), _fLadder, _bBlack, box, _center);

        // Barra d'escombrat
        float step = _scanBand.Width / n;
        g.FillRectangle(_bText, _scanBand.X + f * step, _scanBand.Y, Math.Max(2, step), _scanBand.Height * 0.72f);

        // Rellotge del PC i comptador absolut
        double secs = (double)frame * _rate.D / _rate.N;
        g.DrawString($"PC {now:HH:mm:ss.fff}", _fMid, _bText, _infoRow, _left);
        g.DrawString($"#{frame:0000000}  {secs,9:0.000} s", _fMid, _bText, _infoRow, _right);

        // Codi binari
        float cw = _code.Width / CodeBits;
        long code = frame & ((1L << CodeBits) - 1);
        for (int i = 0; i < CodeBits; i++)
        {
            bool bit = ((code >> (CodeBits - 1 - i)) & 1) != 0;
            g.FillRectangle(bit ? _bText : _bCodeOff, _code.X + i * cw + 1, _code.Y, cw - 2, _code.Height);
        }

        g.Flush(FlushIntention.Sync);
    }

    public void Dispose()
    {
        _background.Dispose();
        foreach (var d in new IDisposable[]
                 {
                     _fTitle, _fInfo, _fBig, _fTc, _fMid, _fSmall, _fLadder, _bText, _bDim, _bAccent,
                     _bAccentDim, _bHighlight, _bFlash, _bBlack, _bCodeOff, _center, _left, _right,
                 })
            d.Dispose();
    }
}
