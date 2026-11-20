using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using TimeTestNDI.Rendering;

namespace TimeTestNDI.Ndi;

public sealed record SenderSettings(
    string Name,
    string? Groups,
    int Width,
    int Height,
    FrameRate Rate,
    bool DropFrame,
    bool Audio,
    int BeepHz,
    int FlashFrames,
    int PreviewWidth);

public sealed record SenderStats(long FramesSent, double MeasuredFps, double RenderMs, int Connections, long LateFrames);

/// <summary>
/// Fil que genera el patró i l'envia per NDI. El vídeo va rellotjat per NDI
/// (clock_video) i a més hi ha un control propi perquè mai s'avanci.
/// L'àudio es genera quadre a quadre amb el mateix timecode que el vídeo.
/// </summary>
public sealed class PatternSender : IDisposable
{
    private const int SampleRate = 48000;
    private const int Channels = 2;

    private readonly SenderSettings _s;
    private Thread? _thread;
    private volatile bool _stop;

    public event Action<Bitmap>? PreviewReady;
    public event Action<SenderStats>? StatsUpdated;
    public event Action<string>? Failed;

    private static bool _ndiInitialized;
    private static readonly object InitLock = new();

    public PatternSender(SenderSettings settings) => _s = settings;

    public static string? NdiVersion()
    {
        try
        {
            EnsureNdi();
            return Marshal.PtrToStringUTF8(NdiInterop.Version());
        }
        catch
        {
            return null;
        }
    }

    private static void EnsureNdi()
    {
        lock (InitLock)
        {
            if (_ndiInitialized) return;
            NdiInterop.EnsureResolver();
            if (!NdiInterop.Initialize())
                throw new InvalidOperationException("NDI no s'ha pogut inicialitzar (CPU no compatible?).");
            _ndiInitialized = true;
        }
    }

    public static void ShutdownNdi()
    {
        lock (InitLock)
        {
            if (!_ndiInitialized) return;
            try { NdiInterop.Destroy(); } catch { /* ignorar */ }
            _ndiInitialized = false;
        }
    }

    public void Start()
    {
        _stop = false;
        _thread = new Thread(Run) { IsBackground = true, Name = "NDI pattern sender", Priority = ThreadPriority.AboveNormal };
        _thread.Start();
    }

    public void Stop()
    {
        _stop = true;
        _thread?.Join(3000);
        _thread = null;
    }

    private void Run()
    {
        IntPtr sender = IntPtr.Zero, namePtr = IntPtr.Zero, groupsPtr = IntPtr.Zero;
        FrameBuffer[] buffers = Array.Empty<FrameBuffer>();
        PatternRenderer? renderer = null;
        try
        {
            EnsureNdi();

            namePtr = Marshal.StringToCoTaskMemUTF8(_s.Name);
            groupsPtr = string.IsNullOrWhiteSpace(_s.Groups) ? IntPtr.Zero : Marshal.StringToCoTaskMemUTF8(_s.Groups);
            var create = new NdiInterop.SendCreate
            {
                p_ndi_name = namePtr,
                p_groups = groupsPtr,
                clock_video = true,
                clock_audio = false,
            };
            sender = NdiInterop.SendCreateInstance(ref create);
            if (sender == IntPtr.Zero) throw new InvalidOperationException("No s'ha pogut crear l'emissor NDI.");

            renderer = new PatternRenderer(_s.Width, _s.Height, _s.Rate, _s.DropFrame, _s.Name);
            // Doble buffer: NDI fa servir el buffer enviat en asíncron fins a la crida següent.
            buffers = new[] { new FrameBuffer(_s.Width, _s.Height), new FrameBuffer(_s.Width, _s.Height) };

            Loop(sender, renderer, buffers);
        }
        catch (DllNotFoundException)
        {
            Failed?.Invoke("No s'ha trobat Processing.NDI.Lib.x64.dll. Instal·la l'NDI Runtime o NDI Tools (ndi.video).");
        }
        catch (Exception ex)
        {
            Failed?.Invoke(ex.Message);
        }
        finally
        {
            if (sender != IntPtr.Zero)
            {
                try { NdiInterop.SendVideoAsyncFlush(sender, IntPtr.Zero); } catch { /* ignorar */ }
                NdiInterop.SendDestroy(sender);
            }
            foreach (var b in buffers) b.Dispose();
            renderer?.Dispose();
            if (namePtr != IntPtr.Zero) Marshal.FreeCoTaskMem(namePtr);
            if (groupsPtr != IntPtr.Zero) Marshal.FreeCoTaskMem(groupsPtr);
        }
    }

    private unsafe void Loop(IntPtr sender, PatternRenderer renderer, FrameBuffer[] buffers)
    {
        var rate = _s.Rate;
        int nominal = rate.Nominal;
        int flashFrames = Math.Clamp(_s.FlashFrames, 1, nominal);

        // Àudio: buffer per al quadre més llarg possible
        int maxSamples = (int)Math.Ceiling((double)SampleRate * rate.D / rate.N) + 2;
        var audio = new float[maxSamples * Channels];
        double phase = 0, phaseInc = 2 * Math.PI * _s.BeepHz / SampleRate;
        const float amp = 0.5f;                     // -6 dBFS
        int ramp = SampleRate / 2000;               // rampa de 0,5 ms per evitar clics

        int previewEvery = Math.Max(1, nominal / 10);
        int previewH = Math.Max(1, (int)((long)_s.PreviewWidth * _s.Height / _s.Width));

        var sw = Stopwatch.StartNew();
        long ticksPerFrame = rate.FrameToTicks(1);
        long statsFrames = 0, late = 0, lastIter = 0;
        double renderAcc = 0;
        var statsSw = Stopwatch.StartNew();
        int connections = 0;

        for (long frame = 0; !_stop; frame++)
        {
            // Control propi del ritme: mai més d'un quadre per davant.
            long target = rate.FrameToTicks(frame);
            long elapsed = sw.Elapsed.Ticks;
            if (target - elapsed > ticksPerFrame)
                Thread.Sleep(TimeSpan.FromTicks(target - elapsed - ticksPerFrame / 2));

            // Iteracions que han trigat més de 2,5 quadres (possible salt al receptor).
            long nowTicks = sw.Elapsed.Ticks;
            if (frame > 0 && nowTicks - lastIter > ticksPerFrame * 5 / 2) late++;
            lastIter = nowTicks;

            int f = (int)(frame % nominal);
            bool flash = f < flashFrames;

            var buf = buffers[frame & 1];
            long t0 = Stopwatch.GetTimestamp();
            renderer.Render(buf, frame, DateTime.Now, flash);
            renderAcc += Stopwatch.GetElapsedTime(t0).TotalMilliseconds;

            if (frame % previewEvery == 0 && PreviewReady != null)
                PreviewReady.Invoke(MakePreview(buf, _s.PreviewWidth, previewH));

            long tc = rate.FrameToTicks(frame);
            var vf = new NdiInterop.VideoFrameV2
            {
                xres = _s.Width,
                yres = _s.Height,
                FourCC = NdiInterop.FourCC_BGRX,
                frame_rate_N = rate.N,
                frame_rate_D = rate.D,
                picture_aspect_ratio = (float)_s.Width / _s.Height,
                frame_format_type = NdiInterop.FrameFormatProgressive,
                timecode = tc,
                p_data = buf.Data,
                line_stride_in_bytes = buf.Stride,
                p_metadata = IntPtr.Zero,
                timestamp = 0,
            };
            NdiInterop.SendVideoAsync(sender, ref vf);

            if (_s.Audio)
            {
                // Mostres exactes per quadre (p. ex. 1601/1602 a 29.97) sense deriva.
                long s0 = frame * SampleRate * rate.D / rate.N;
                long s1 = (frame + 1) * SampleRate * rate.D / rate.N;
                int ns = (int)(s1 - s0);

                if (flash)
                {
                    long beepStart = (frame - f) * SampleRate * rate.D / rate.N;          // inici del segon
                    long beepEnd = (frame - f + flashFrames) * SampleRate * rate.D / rate.N;
                    for (int i = 0; i < ns; i++)
                    {
                        long abs = s0 + i;
                        float env = 1f;
                        long fromStart = abs - beepStart, toEnd = beepEnd - abs;
                        if (fromStart < ramp) env = fromStart / (float)ramp;
                        if (toEnd < ramp) env = Math.Min(env, toEnd / (float)ramp);
                        float v = amp * env * (float)Math.Sin(phase);
                        phase += phaseInc;
                        audio[i] = v;
                        audio[maxSamples + i] = v;
                    }
                }
                else
                {
                    phase = 0;
                    Array.Clear(audio);
                }

                fixed (float* p = audio)
                {
                    var af = new NdiInterop.AudioFrameV2
                    {
                        sample_rate = SampleRate,
                        no_channels = Channels,
                        no_samples = ns,
                        timecode = tc,
                        p_data = (IntPtr)p,
                        channel_stride_in_bytes = maxSamples * sizeof(float),
                        p_metadata = IntPtr.Zero,
                        timestamp = 0,
                    };
                    NdiInterop.SendAudio(sender, ref af);
                }
            }

            statsFrames++;
            if (statsSw.ElapsedMilliseconds >= 500)
            {
                connections = NdiInterop.GetNoConnections(sender, 0);
                double secs = statsSw.Elapsed.TotalSeconds;
                StatsUpdated?.Invoke(new SenderStats(frame + 1, statsFrames / secs, renderAcc / statsFrames, connections, late));
                statsFrames = 0;
                renderAcc = 0;
                statsSw.Restart();
            }
        }
    }

    private static Bitmap MakePreview(FrameBuffer src, int w, int h)
    {
        var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(bmp);
        g.InterpolationMode = InterpolationMode.Bilinear;
        g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImage(src.Bitmap, 0, 0, w, h);
        return bmp;
    }

    public void Dispose() => Stop();
}
