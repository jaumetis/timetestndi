using System.Reflection;
using System.Runtime.InteropServices;

namespace TimeTestNDI.Ndi;

/// <summary>
/// P/Invoke mínim de l'NDI SDK (Processing.NDI.Lib.x64.dll).
/// La DLL ve amb l'NDI Runtime / NDI Tools. Es busca a les variables
/// d'entorn NDI_RUNTIME_DIR_V6/V5/V4 o a la carpeta de l'aplicació.
/// </summary>
internal static class NdiInterop
{
    public const string LibName = "Processing.NDI.Lib.x64.dll";

    private static int _resolverSet;

    public static void EnsureResolver()
    {
        if (Interlocked.Exchange(ref _resolverSet, 1) == 1) return;
        NativeLibrary.SetDllImportResolver(typeof(NdiInterop).Assembly, Resolve);
    }

    private static IntPtr Resolve(string name, Assembly asm, DllImportSearchPath? path)
    {
        if (!name.Equals(LibName, StringComparison.OrdinalIgnoreCase)) return IntPtr.Zero;

        var candidates = new List<string> { Path.Combine(AppContext.BaseDirectory, LibName) };
        foreach (var env in new[] { "NDI_RUNTIME_DIR_V6", "NDI_RUNTIME_DIR_V5", "NDI_RUNTIME_DIR_V4" })
        {
            var dir = Environment.GetEnvironmentVariable(env);
            if (!string.IsNullOrWhiteSpace(dir)) candidates.Add(Path.Combine(dir, LibName));
        }

        foreach (var c in candidates)
            if (File.Exists(c) && NativeLibrary.TryLoad(c, out var h)) return h;

        return NativeLibrary.TryLoad(LibName, asm, path, out var h2) ? h2 : IntPtr.Zero;
    }

    public static int FourCC(char a, char b, char c, char d) =>
        (byte)a | ((byte)b << 8) | ((byte)c << 16) | ((byte)d << 24);

    public static readonly int FourCC_BGRX = FourCC('B', 'G', 'R', 'X');
    public const int FrameFormatProgressive = 1;

    [StructLayout(LayoutKind.Sequential)]
    public struct SendCreate
    {
        public IntPtr p_ndi_name;     // const char* (UTF-8)
        public IntPtr p_groups;       // const char*
        [MarshalAs(UnmanagedType.U1)] public bool clock_video;
        [MarshalAs(UnmanagedType.U1)] public bool clock_audio;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct VideoFrameV2
    {
        public int xres;
        public int yres;
        public int FourCC;
        public int frame_rate_N;
        public int frame_rate_D;
        public float picture_aspect_ratio;
        public int frame_format_type;
        public long timecode;
        public IntPtr p_data;
        public int line_stride_in_bytes;
        public IntPtr p_metadata;
        public long timestamp;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct AudioFrameV2
    {
        public int sample_rate;
        public int no_channels;
        public int no_samples;
        public long timecode;
        public IntPtr p_data;          // float planar
        public int channel_stride_in_bytes;
        public IntPtr p_metadata;
        public long timestamp;
    }

    [DllImport(LibName, EntryPoint = "NDIlib_initialize", CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.U1)]
    public static extern bool Initialize();

    [DllImport(LibName, EntryPoint = "NDIlib_destroy", CallingConvention = CallingConvention.Cdecl)]
    public static extern void Destroy();

    [DllImport(LibName, EntryPoint = "NDIlib_version", CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr Version();

    [DllImport(LibName, EntryPoint = "NDIlib_send_create", CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr SendCreateInstance(ref SendCreate settings);

    [DllImport(LibName, EntryPoint = "NDIlib_send_destroy", CallingConvention = CallingConvention.Cdecl)]
    public static extern void SendDestroy(IntPtr instance);

    [DllImport(LibName, EntryPoint = "NDIlib_send_send_video_async_v2", CallingConvention = CallingConvention.Cdecl)]
    public static extern void SendVideoAsync(IntPtr instance, ref VideoFrameV2 frame);

    /// <summary>Passar IntPtr.Zero com a frame buida la cua asíncrona.</summary>
    [DllImport(LibName, EntryPoint = "NDIlib_send_send_video_async_v2", CallingConvention = CallingConvention.Cdecl)]
    public static extern void SendVideoAsyncFlush(IntPtr instance, IntPtr nullFrame);

    [DllImport(LibName, EntryPoint = "NDIlib_send_send_audio_v2", CallingConvention = CallingConvention.Cdecl)]
    public static extern void SendAudio(IntPtr instance, ref AudioFrameV2 frame);

    [DllImport(LibName, EntryPoint = "NDIlib_send_get_no_connections", CallingConvention = CallingConvention.Cdecl)]
    public static extern int GetNoConnections(IntPtr instance, uint timeoutMs);
}
