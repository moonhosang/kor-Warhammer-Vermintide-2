// 윈도우의 공식 창 캡처(Windows.Graphics.Capture, OBS의 창 캡처와 같은 기능)로 게임 창의 그림만 받는다.
// 덧자막은 별도의 창이라 여기에 찍히지 않으므로, 영어 자막 위를 덮어도 계속 읽을 수 있다.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading;
using Windows.Foundation;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;

class Capture : IDisposable
{
    [ComImport, Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IItemInterop { IntPtr CreateForWindow(IntPtr window, ref Guid iid); IntPtr CreateForMonitor(IntPtr monitor, ref Guid iid); }
    [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(IntPtr adapter, int type, IntPtr sw, int flags, IntPtr levels, int n, int sdk, out IntPtr dev, out int level, out IntPtr ctx);
    [DllImport("d3d11.dll")] static extern int CreateDirect3D11DeviceFromDXGIDevice(IntPtr dxgi, out IntPtr inspectable);

    public readonly IntPtr Window; readonly IDirect3DDevice device; readonly GraphicsCaptureItem item; readonly Direct3D11CaptureFramePool pool; readonly GraphicsCaptureSession session;
    Windows.Graphics.SizeInt32 size; Bitmap last;

    public Capture(IntPtr window)
    {
        Window = window; IntPtr dev, ctx, dxgi, insp; int lv; var gd = new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c"); var gi = new Guid("79C3F95B-31F7-4EC2-A464-632EF5D30760");
        Marshal.ThrowExceptionForHR(D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out dev, out lv, out ctx)); Marshal.Release(ctx);
        int hr = Marshal.QueryInterface(dev, ref gd, out dxgi); Marshal.Release(dev); Marshal.ThrowExceptionForHR(hr);
        hr = CreateDirect3D11DeviceFromDXGIDevice(dxgi, out insp); Marshal.Release(dxgi); Marshal.ThrowExceptionForHR(hr);
        device = (IDirect3DDevice)Marshal.GetObjectForIUnknown(insp); Marshal.Release(insp);
        IntPtr p = ((IItemInterop)WindowsRuntimeMarshal.GetActivationFactory(typeof(GraphicsCaptureItem))).CreateForWindow(window, ref gi);
        item = (GraphicsCaptureItem)Marshal.GetObjectForIUnknown(p); Marshal.Release(p); size = item.Size;
        pool = Direct3D11CaptureFramePool.CreateFreeThreaded(device, DirectXPixelFormat.B8G8R8A8UIntNormalized, 2, size);
        session = pool.CreateCaptureSession(item);
        // 윈도우 10에는 아래 기능이 없다. 없는 이름이 든 메서드는 실행되기도 전에 통째로 실패하므로, 따로 떼어 부르는 쪽에서 잡는다
        try { HideCursor(session); } catch { }
        try { HideBorder(session); } catch { } // 윈도우 10에서는 노란 테두리가 남는다
        session.StartCapture();
    }

#if NOCURSOR
    static void HideCursor(GraphicsCaptureSession s) { }
#else
    [MethodImpl(MethodImplOptions.NoInlining)] static void HideCursor(GraphicsCaptureSession s) { s.IsCursorCaptureEnabled = false; }
#endif
#if NOBORDER // 윈도우 10에는 이 기능의 이름조차 없어, 설치기가 이 부분을 빼고 만든다
    static void HideBorder(GraphicsCaptureSession s) { }
#else
    [MethodImpl(MethodImplOptions.NoInlining)] static void HideBorder(GraphicsCaptureSession s) { Wait(GraphicsCaptureAccess.RequestAccessAsync(GraphicsCaptureAccessKind.Borderless)); s.IsBorderRequired = false; }
#endif

    static T Wait<T>(IAsyncOperation<T> o) { var w = System.Diagnostics.Stopwatch.StartNew(); while (o.Status == AsyncStatus.Started) { if (w.ElapsedMilliseconds > 3000) { o.Cancel(); throw new TimeoutException("창 캡처가 대답하지 않습니다."); } Thread.Sleep(1); } return o.GetResults(); }

    // 가장 새 그림. 화면이 바뀌지 않았으면 앞서 받은 그림을 그대로 준다. 돌려준 그림은 이 클래스가 관리한다.
    public Bitmap Latest()
    {
        Direct3D11CaptureFrame f = null, g;
        for (int t = 0; t < (last == null ? 100 : 3); t++) { while ((g = pool.TryGetNextFrame()) != null) { if (f != null) f.Dispose(); f = g; } if (f != null && t > 0) break; Thread.Sleep(10); }
        if (f == null) return last;
        using (f)
        {
            var now = f.ContentSize;
            using (var s = Wait(SoftwareBitmap.CreateCopyFromSurfaceAsync(f.Surface, BitmapAlphaMode.Ignore)))
            {
                int w = s.PixelWidth, h = s.PixelHeight; var buf = new Windows.Storage.Streams.Buffer((uint)(w * h * 4)); s.CopyToBuffer(buf); byte[] px; Windows.Security.Cryptography.CryptographicBuffer.CopyToByteArray(buf, out px);
                if (last == null || last.Width != w || last.Height != h) { if (last != null) last.Dispose(); last = new Bitmap(w, h, PixelFormat.Format32bppRgb); }
                var d = last.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb); Marshal.Copy(px, 0, d.Scan0, px.Length); last.UnlockBits(d);
            }
            if (now.Width != size.Width || now.Height != size.Height) { size = now; pool.Recreate(device, DirectXPixelFormat.B8G8R8A8UIntNormalized, 2, size); }
        }
        return last;
    }
    public void Dispose() { try { session.Dispose(); pool.Dispose(); } catch { } if (last != null) last.Dispose(); }
}
