using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace TimeTestNDI.Rendering;

/// <summary>
/// Dibuixa el patró de proves de timing. La part estàtica es pinta una sola
/// vegada en un buffer de fons i, a cada quadre, es copia i s'hi afegeixen
/// els elements que es mouen. La geometria és a <see cref="PatternLayout"/>
/// i cada lletra s'escala perquè el seu text càpiga al seu rectangle.
/// </summary>
internal sealed class PatternRenderer : IDisposable
{
    private const int CodeBits = 24;
    private const string Mono = "Consolas";

    private readonly int _w, _h;
    private readonly FrameRate _rate;
    private readonly bool _dropFrame;
    private readonly FrameBuffer _background;
    private readonly PatternLayout _l;
    private readonly float _u;
    private readonly string _digits;

    // Lletres (cadascuna ajustada al seu espai)
    private readonly Font _fTitle, _fHeaderInfo, _fBig, _fTc, _fInfoRow, _fLabel, _fBeep, _fLadder;

    private readonly SolidBrush _bText = new(Color.White);
    private readonly SolidBrush _bDim = new(Color.FromArgb(150, 150, 160));
    private readonly SolidBrush _bAccent = new(Color.FromArgb(0, 200, 255));
    private readonly SolidBrush _bAccentDim = new(Color.FromArgb(0, 70, 95));
    private readonly SolidBrush _bHighlight = new(Color.FromArgb(255, 190, 0));
    private readonly SolidBrush _bBlack = new(Color.Black);
    private readonly SolidBrush _bCodeOff = new(Color.FromArgb(34, 34, 38));
    private readonly SolidBrush _bPanel = new(Color.FromArgb(26, 26, 32));
    private readonly StringFormat _center = new(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
    private readonly StringFormat _left = new(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
    private readonly StringFormat _right = new(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };

    private static readonly Color Bg = Color.FromArgb(16, 16, 20);

    private readonly string _headerInfo, _ladderText, _scanText, _codeText;
    private const string CircleText = "1 volta = 1 segon";
    private const string FlashText = "FLAIX + BEEP";

    public PatternRenderer(int width, int height, FrameRate rate, bool dropFrame, string sourceName)
    {
        _w = width;
        _h = height;
        _rate = rate;
        _dropFrame = dropFrame && rate.SupportsDropFrame;
        _l = new PatternLayout(width, height);
        _u = Math.Min(height / 1080f, width / 1920f);
        int n = rate.Nominal;
        _digits = n >= 100 ? "000" : "00";

        _headerInfo = $"{sourceName}  ·  {_w}x{_h}  ·  {_rate.Label} fps{(_dropFrame ? " DF" : "")}";
        _ladderText = $"ESCALA DE QUADRES  0–{n - 1}";
        _scanText = "BARRA D'ESCOMBRAT  ·  un pas per quadre";
        _codeText = $"CODI BINARI DEL QUADRE  ·  {CodeBits} bits, MSB a l'esquerra";

        _background = new FrameBuffer(width, height);
        var g = _background.Graphics;

        _fTitle = Fit(g, FontStyle.Bold, "TIMETEST NDI", _l.HeaderTitle.Size, _l.HeaderTitle.Height * 0.8f);
        _fHeaderInfo = Fit(g, FontStyle.Regular, _headerInfo, _l.HeaderInfo.Size, _l.HeaderTitle.Height * 0.5f);
        _fBig = Fit(g, FontStyle.Bold, _digits, _l.BigNumber.Size, float.MaxValue);
        _fTc = Fit(g, FontStyle.Bold, n >= 100 ? "00:00:00:000" : "00:00:00:00", _l.Timecode.Size, float.MaxValue);

        // Rellotge i comptador amb la mateixa mida
        var a = Fit(g, FontStyle.Bold, "PC 00:00:00.000", _l.InfoLeft.Size, _l.InfoLeft.Height * 0.75f);
        var b = Fit(g, FontStyle.Bold, "#0000000   00000.000 s", _l.InfoRight.Size, _l.InfoRight.Height * 0.75f);
        _fInfoRow = a.Size <= b.Size ? a : b;
        (a.Size <= b.Size ? b : a).Dispose();

        // Totes les etiquetes amb la mateixa mida (la de la que menys hi cap)
        float labelMax = _l.LadderLabel.Height * 0.8f;
        (string t, SizeF s)[] labels =
        {
            (CircleText, _l.CircleLabel.Size), (FlashText, _l.FlashLabel.Size),
            (_ladderText, _l.LadderLabel.Size), (_scanText, _l.ScanLabel.Size), (_codeText, _l.CodeLabel.Size),
        };
        float labelSize = labelMax;
        foreach (var (t, s) in labels)
        {
            using var f = Fit(g, FontStyle.Regular, t, s, labelMax);
            labelSize = Math.Min(labelSize, f.Size);
        }
        _fLabel = new Font(Mono, labelSize, FontStyle.Regular, GraphicsUnit.Pixel);

        _fBeep = Fit(g, FontStyle.Bold, "BEEP", new SizeF(_l.FlashBox.Width * 0.8f, _l.FlashBox.Height * 0.5f), float.MaxValue);
        var box = LadderBox(0);
        _fLadder = Fit(g, FontStyle.Bold, (n - 1).ToString(), new SizeF(box.Width * 0.9f, box.Height * 0.8f), 28 * _u);

        DrawStatic(g);
    }

    /// <summary>La mida de lletra més gran (≤ maxPx) amb què <paramref name="text"/> cap a <paramref name="box"/>.</summary>
    private static Font Fit(Graphics g, FontStyle style, string text, SizeF box, float maxPx)
    {
        float size = Math.Max(5f, Math.Min(maxPx, box.Height));
        while (true)
        {
            var f = new Font(Mono, size, style, GraphicsUnit.Pixel);
            var m = g.MeasureString(text, f);
            if ((m.Width <= box.Width && m.Height <= box.Height * 1.05f) || size <= 5f) return f;
            f.Dispose();
            size = Math.Max(5f, size * 0.94f);
        }
    }

    private RectangleF LadderBox(int i)
    {
        int n = _rate.Nominal;
        float boxW = _l.Ladder.Width / n, gap = Math.Max(1, boxW * 0.12f);
        return new RectangleF(_l.Ladder.X + i * boxW + gap / 2, _l.Ladder.Y, boxW - gap, _l.Ladder.Height);
    }

    private bool LadderNumbers => LadderBox(0).Width >= 12 * _u && _fLadder.Size >= 7;

    // ------------------------------------------------------------------ estàtic

    private void DrawStatic(Graphics g)
    {
        g.Clear(Bg);
        float W = _w, H = _h;
        int n = _rate.Nominal;
        var l = _l;

        // Vora i marques de centre
        using (var pen = new Pen(Color.FromArgb(70, 70, 80), Math.Max(1, 2 * _u)))
        {
            g.DrawRectangle(pen, 1, 1, W - 3, H - 3);
            g.DrawLine(pen, W / 2, 0, W / 2, 0.012f * H);
            g.DrawLine(pen, W / 2, H - 0.012f * H, W / 2, H);
            g.DrawLine(pen, 0, H / 2, 0.012f * H, H / 2);
            g.DrawLine(pen, W - 0.012f * H, H / 2, W, H / 2);
        }

        // Capçalera
        g.DrawString("TIMETEST NDI", _fTitle, _bAccent, l.HeaderTitle, _left);
        g.DrawString(_headerInfo, _fHeaderInfo, _bDim, l.HeaderInfo, _right);

        // Panells de fons
        g.FillRectangle(_bPanel, l.MainPanel);
        g.FillRectangle(_bPanel, l.InfoPanel);

        // Cercle d'escombrat: una volta per segon, una marca per quadre
        var c = l.CircleCenter;
        float r = l.CircleR;
        using (var penRing = new Pen(Color.FromArgb(90, 90, 100), Math.Max(1, 3 * _u)))
            g.DrawEllipse(penRing, c.X - r, c.Y - r, 2 * r, 2 * r);
        using (var penTick = new Pen(Color.FromArgb(140, 140, 150), Math.Max(1, 2 * _u)))
        {
            for (int i = 0; i < n; i++)
            {
                double ang = -Math.PI / 2 + 2 * Math.PI * i / n;
                float r1 = r * (i % 5 == 0 ? 1.04f : 1.07f), r2 = l.CircleTickR;
                g.DrawLine(penTick,
                    c.X + (float)Math.Cos(ang) * r1, c.Y + (float)Math.Sin(ang) * r1,
                    c.X + (float)Math.Cos(ang) * r2, c.Y + (float)Math.Sin(ang) * r2);
            }
        }
        g.DrawString(CircleText, _fLabel, _bDim, l.CircleLabel, _center);

        // Caixa de flaix
        using (var pen = new Pen(Color.FromArgb(120, 120, 130), Math.Max(1, 3 * _u)))
            g.DrawRectangle(pen, l.FlashBox.X, l.FlashBox.Y, l.FlashBox.Width, l.FlashBox.Height);
        g.DrawString(FlashText, _fLabel, _bDim, l.FlashLabel, _center);

        // Escala de quadres
        g.DrawString(_ladderText, _fLabel, _bDim, l.LadderLabel, _left);
        using (var pen = new Pen(Color.FromArgb(80, 80, 90), Math.Max(1, _u)))
        {
            for (int i = 0; i < n; i++)
            {
                var rc = LadderBox(i);
                g.DrawRectangle(pen, rc.X, rc.Y, rc.Width, rc.Height);
                if (LadderNumbers) g.DrawString(i.ToString(), _fLadder, _bDim, rc, _center);
            }
        }

        // Banda d'escombrat
        g.DrawString(_scanText, _fLabel, _bDim, l.ScanLabel, _left);
        g.FillRectangle(_bPanel, l.ScanBand);
        using (var pen = new Pen(Color.FromArgb(110, 110, 120), Math.Max(1, _u)))
        {
            float step = l.ScanBand.Width / n;
            for (int i = 0; i <= n; i++)
            {
                float x = l.ScanBand.X + i * step;
                float len = l.ScanBand.Height * (i % 5 == 0 ? 0.22f : 0.11f);
                g.DrawLine(pen, x, l.ScanBand.Bottom - len, x, l.ScanBand.Bottom);
            }
        }

        // Barres de color (75 %)
        Color[] bars =
        {
            Color.FromArgb(191, 191, 191), Color.FromArgb(191, 191, 0), Color.FromArgb(0, 191, 191),
            Color.FromArgb(0, 191, 0), Color.FromArgb(191, 0, 191), Color.FromArgb(191, 0, 0),
            Color.FromArgb(0, 0, 191), Color.FromArgb(0, 0, 0),
        };
        float bw = l.Bars.Width / bars.Length;
        for (int i = 0; i < bars.Length; i++)
            using (var br = new SolidBrush(bars[i]))
                g.FillRectangle(br, l.Bars.X + i * bw, l.Bars.Y, bw + 1, l.Bars.Height);

        // Codi binari
        g.DrawString(_codeText, _fLabel, _bDim, l.CodeLabel, _left);
    }

    // ------------------------------------------------------------------ dinàmic

    /// <param name="frame">Número absolut de quadre des de l'inici.</param>
    /// <param name="flash">Si aquest quadre és de flaix (inici de segon).</param>
    public void Render(FrameBuffer target, long frame, DateTime now, bool flash)
    {
        target.CopyFrom(_background);
        var g = target.Graphics;
        var l = _l;
        int n = _rate.Nominal;
        int f = (int)(frame % n);

        // Flaix: caixa blanca i vora de tota la imatge
        if (flash)
        {
            float pw = Math.Max(2, 8 * _u);
            using var pen = new Pen(Color.White, pw);
            g.DrawRectangle(pen, pw / 2, pw / 2, _w - pw, _h - pw);
            g.FillRectangle(_bText, l.FlashBox);
            g.DrawString("BEEP", _fBeep, _bBlack, l.FlashBox, _center);
        }

        // Cercle: recorregut acumulat + segment del quadre actual
        var c = l.CircleCenter;
        float r = l.CircleR * 0.97f;
        float seg = 360f / n;
        if (f > 0) g.FillPie(_bAccentDim, c.X - r, c.Y - r, 2 * r, 2 * r, -90f, f * seg);
        g.FillPie(_bHighlight, c.X - r, c.Y - r, 2 * r, 2 * r, -90f + f * seg, seg);
        using (var penHand = new Pen(Color.White, Math.Max(1, 3 * _u)))
        {
            double ang = (-90.0 + (f + 0.5) * seg) * Math.PI / 180.0;
            g.DrawLine(penHand, c.X, c.Y, c.X + (float)Math.Cos(ang) * r, c.Y + (float)Math.Sin(ang) * r);
        }

        // Número de quadre dins el segon i timecode
        g.DrawString(f.ToString(_digits), _fBig, flash ? _bHighlight : _bText, l.BigNumber, _center);
        g.DrawString(_rate.Timecode(frame, _dropFrame), _fTc, _bAccent, l.Timecode, _center);

        // Escala de quadres
        var box = LadderBox(f);
        g.FillRectangle(_bHighlight, box);
        if (LadderNumbers) g.DrawString(f.ToString(), _fLadder, _bBlack, box, _center);

        // Barra d'escombrat
        float step = l.ScanBand.Width / n;
        g.FillRectangle(_bText, l.ScanBand.X + f * step, l.ScanBand.Y, Math.Max(2, step), l.ScanBand.Height * 0.74f);

        // Rellotge del PC i comptador absolut
        double secs = (double)frame * _rate.D / _rate.N;
        g.DrawString($"PC {now:HH:mm:ss.fff}", _fInfoRow, _bText, l.InfoLeft, _left);
        g.DrawString($"#{frame:0000000}   {secs,9:0.000} s", _fInfoRow, _bText, l.InfoRight, _right);

        // Codi binari
        float cw = l.Code.Width / CodeBits;
        long code = frame & ((1L << CodeBits) - 1);
        for (int i = 0; i < CodeBits; i++)
        {
            bool bit = ((code >> (CodeBits - 1 - i)) & 1) != 0;
            g.FillRectangle(bit ? _bText : _bCodeOff, l.Code.X + i * cw + 1, l.Code.Y, cw - 2, l.Code.Height);
        }

        g.Flush(FlushIntention.Sync);
    }

    public void Dispose()
    {
        _background.Dispose();
        foreach (var d in new IDisposable[]
                 {
                     _fTitle, _fHeaderInfo, _fBig, _fTc, _fInfoRow, _fLabel, _fBeep, _fLadder,
                     _bText, _bDim, _bAccent, _bAccentDim, _bHighlight, _bBlack, _bCodeOff, _bPanel,
                     _center, _left, _right,
                 })
            d.Dispose();
    }
}
