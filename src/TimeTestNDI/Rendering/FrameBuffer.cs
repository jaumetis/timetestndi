using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace TimeTestNDI.Rendering;

/// <summary>
/// Bitmap BGRA (32bpp, alfa = 255) amb la memòria en un buffer natiu,
/// de manera que es pot passar el punter directament a NDI.
/// </summary>
internal sealed class FrameBuffer : IDisposable
{
    public int Width { get; }
    public int Height { get; }
    public int Stride { get; }
    public IntPtr Data { get; private set; }
    public Bitmap Bitmap { get; }
    public Graphics Graphics { get; }

    public long SizeInBytes => (long)Stride * Height;

    public FrameBuffer(int width, int height)
    {
        Width = width;
        Height = height;
        Stride = width * 4;
        Data = Marshal.AllocHGlobal((IntPtr)SizeInBytes);
        Bitmap = new Bitmap(width, height, Stride, PixelFormat.Format32bppPArgb, Data);
        Graphics = Graphics.FromImage(Bitmap);
        Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        Graphics.PixelOffsetMode = PixelOffsetMode.Half;
        Graphics.CompositingQuality = CompositingQuality.HighSpeed;
        Graphics.InterpolationMode = InterpolationMode.Low;
    }

    public unsafe void CopyFrom(FrameBuffer src)
    {
        if (src.SizeInBytes != SizeInBytes) throw new ArgumentException("Mides diferents");
        Buffer.MemoryCopy((void*)src.Data, (void*)Data, SizeInBytes, SizeInBytes);
    }

    public void Dispose()
    {
        Graphics.Dispose();
        Bitmap.Dispose();
        if (Data != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(Data);
            Data = IntPtr.Zero;
        }
    }
}
