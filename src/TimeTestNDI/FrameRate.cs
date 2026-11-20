namespace TimeTestNDI;

/// <summary>Freqüència de quadres racional (N/D), com la fa servir NDI.</summary>
public readonly record struct FrameRate(int N, int D, string Label)
{
    public double Fps => (double)N / D;

    /// <summary>Quadres "nominals" per segon (29.97 → 30, 59.94 → 60).</summary>
    public int Nominal => (int)Math.Round(Fps);

    public bool IsFractional => D != 1;

    /// <summary>El drop-frame només té sentit per a 29.97 i 59.94.</summary>
    public bool SupportsDropFrame => D == 1001 && (Nominal == 30 || Nominal == 60);

    public override string ToString() => Label;

    public static readonly FrameRate[] Presets =
    {
        new(24000, 1001, "23.976"),
        new(24, 1, "24"),
        new(25, 1, "25"),
        new(30000, 1001, "29.97"),
        new(30, 1, "30"),
        new(48, 1, "48"),
        new(50, 1, "50"),
        new(60000, 1001, "59.94"),
        new(60, 1, "60"),
        new(100, 1, "100"),
        new(120000, 1001, "119.88"),
        new(120, 1, "120"),
    };

    /// <summary>Durada del quadre n (inici) en unitats de 100 ns, exacte i sense deriva.</summary>
    public long FrameToTicks(long frame) => (long)((decimal)frame * 10_000_000m * D / N);

    /// <summary>Timecode SMPTE HH:MM:SS:FF (o HH:MM:SS;FF en drop-frame).</summary>
    public string Timecode(long frame, bool dropFrame)
    {
        int fps = Nominal;
        if (dropFrame && SupportsDropFrame)
        {
            int drop = fps == 60 ? 4 : 2;
            long framesPer10Min = fps * 600L - drop * 9L;
            long framesPerMin = fps * 60L - drop;
            long d = frame / framesPer10Min;
            long m = frame % framesPer10Min;
            if (m > drop)
                frame += drop * 9L * d + drop * ((m - drop) / framesPerMin);
            else
                frame += drop * 9L * d;
        }

        long ff = frame % fps;
        long totalSec = frame / fps;
        long ss = totalSec % 60;
        long mm = totalSec / 60 % 60;
        long hh = totalSec / 3600 % 24;
        char sep = dropFrame && SupportsDropFrame ? ';' : ':';
        return $"{hh:00}:{mm:00}:{ss:00}{sep}{ff.ToString(fps >= 100 ? "000" : "00")}";
    }
}
