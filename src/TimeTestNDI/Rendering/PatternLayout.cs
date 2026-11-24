using System.Drawing;

namespace TimeTestNDI.Rendering;

/// <summary>
/// Geometria de la carta d'ajust. Tot es reparteix en files que no se
/// solapen; cada bloc té la seva franja d'etiqueta reservada a sobre.
/// Les mides de lletra es calculen després perquè hi càpiguen (vegeu PatternRenderer).
/// </summary>
internal sealed class PatternLayout
{
    public float W { get; }
    public float H { get; }
    public float Mx { get; }           // marge horitzontal
    public float Gap { get; }          // separació petita entre etiqueta i bloc

    public RectangleF Header { get; }
    public RectangleF HeaderTitle { get; }
    public RectangleF HeaderInfo { get; }

    public RectangleF MainPanel { get; }
    public PointF CircleCenter { get; }
    public float CircleR { get; }
    public float CircleTickR => CircleR * 1.12f;
    public RectangleF CircleLabel { get; }
    public RectangleF FlashBox { get; }
    public RectangleF FlashLabel { get; }
    public RectangleF BigNumber { get; }
    public RectangleF Timecode { get; }

    public RectangleF LadderLabel { get; }
    public RectangleF Ladder { get; }
    public RectangleF ScanLabel { get; }
    public RectangleF ScanBand { get; }
    public RectangleF InfoLeft { get; }
    public RectangleF InfoRight { get; }
    public RectangleF InfoPanel { get; }
    public RectangleF Bars { get; }
    public RectangleF CodeLabel { get; }
    public RectangleF Code { get; }

    public PatternLayout(int width, int height)
    {
        W = width;
        H = height;
        Mx = 0.025f * Math.Min(W, H * 16f / 9f);
        Gap = 0.006f * H;
        float cw = W - 2 * Mx;           // amplada útil
        float lh = 0.032f * H;           // alçada de les etiquetes

        RectangleF Row(float y0, float y1) => new(Mx, y0 * H, cw, (y1 - y0) * H);

        // Capçalera: títol a l'esquerra (35 %), info a la dreta (la resta)
        Header = Row(0.02f, 0.085f);
        HeaderTitle = new RectangleF(Header.X, Header.Y, cw * 0.35f, Header.Height);
        HeaderInfo = new RectangleF(Header.X + cw * 0.37f, Header.Y, cw * 0.63f, Header.Height);

        // Fila principal: cercle | número + timecode | flaix
        MainPanel = Row(0.105f, 0.475f);
        float pad = 0.02f * H;
        float rowTop = MainPanel.Y + pad, rowH = MainPanel.Height - 2 * pad;

        CircleR = Math.Min((rowH - lh - Gap) / 2.24f, 0.115f * W);
        float tickR = CircleTickR;
        float groupTop = rowTop + (rowH - (2 * tickR + Gap + lh)) / 2;
        CircleCenter = new PointF(MainPanel.X + pad + tickR, groupTop + tickR);
        CircleLabel = new RectangleF(CircleCenter.X - tickR, groupTop + 2 * tickR + Gap, 2 * tickR, lh);

        float flashS = Math.Min(rowH - lh - Gap, 0.2f * W);
        float flashTop = rowTop + (rowH - (flashS + Gap + lh)) / 2;
        FlashBox = new RectangleF(MainPanel.Right - pad - flashS, flashTop, flashS, flashS);
        FlashLabel = new RectangleF(FlashBox.X - flashS * 0.25f, FlashBox.Bottom + Gap, flashS * 1.5f, lh);

        float midL = CircleCenter.X + tickR + pad, midR = FlashBox.Left - pad;
        float midW = Math.Max(10, midR - midL);
        BigNumber = new RectangleF(midL, rowTop, midW, rowH * 0.70f);
        Timecode = new RectangleF(midL, rowTop + rowH * 0.72f, midW, rowH * 0.28f);

        // Escala de quadres
        LadderLabel = Row(0.49f, 0.49f + 0.032f);
        Ladder = Row(0.522f + 0.006f, 0.595f);

        // Barra d'escombrat
        ScanLabel = Row(0.61f, 0.61f + 0.032f);
        ScanBand = Row(0.642f + 0.006f, 0.74f);

        // Rellotge i comptador: dues meitats separades
        InfoPanel = Row(0.755f, 0.82f);
        float ip = 0.015f * cw;
        InfoLeft = new RectangleF(InfoPanel.X + ip, InfoPanel.Y, cw / 2 - 2 * ip, InfoPanel.Height);
        InfoRight = new RectangleF(InfoPanel.X + cw / 2 + ip, InfoPanel.Y, cw / 2 - 2 * ip, InfoPanel.Height);

        // Barres de color i codi binari
        Bars = Row(0.835f, 0.88f);
        CodeLabel = Row(0.892f, 0.892f + 0.032f);
        Code = Row(0.924f + 0.006f, 0.975f);
    }
}
