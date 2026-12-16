using System.Diagnostics;
using System.Runtime.InteropServices;
using TowersOfBabble.Core;

namespace TowersOfBabble.Desktop;

// One Windows Graphics Capture session for each requested frame. Keep the native
// interop isolated from the UI and transfer only the lower part of the game window.
internal static unsafe class GameWindowCapture
{
    private const int Bgra8 = 87;
    private static readonly Guid CaptureItemInterop = new("3628e81b-3cac-4c60-b7f4-23ce0e0c3356");
    private static readonly Guid CaptureItem = new("79c3f95b-31f7-4ec2-a464-632ef5d30760");
    private static readonly Guid FramePoolStatics = new("589b103f-6bbc-5df5-a991-02e28b3b66d5");
    private static readonly Guid CaptureSession2 = new("2c39ae40-7d2e-5044-804e-8b6799d4cf9e");
    private static readonly Guid DxgiDevice = new("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
    private static readonly Guid Direct3DDevice = new("a37624ab-8d5f-4650-9d3e-9eae3d9bc670");
    private static readonly Guid DxgiInterfaceAccess = new("a9b3d012-3df2-4ee3-b8d1-8695f457d3c1");
    private static readonly Guid Texture2D = new("6f15aaf2-d208-4e89-9ab4-489535d34f9c");
    private static readonly Guid Closable = new("30d5a829-7fa4-4026-83bb-d75bae4ea99e");

    public static RackFrame Read()
    {
        nint window = FindWindow("UnityWndClass", "TowersOfBabble");
        if (window == 0 || IsIconic(window))
            throw new InvalidOperationException("Open Towers of Babble and make its rack visible.");

        Check(RoInitialize(1));
        try
        {
            using var itemFactory = GetFactory("Windows.Graphics.Capture.GraphicsCaptureItem", CaptureItemInterop);
            Guid id = CaptureItem;
            nint itemPointer;
            // IGraphicsCaptureItemInterop::CreateForWindow
            Check(((delegate* unmanaged[Stdcall]<nint, nint, Guid*, nint*, int>)Slot(itemFactory, 3))(
                itemFactory, window, &id, &itemPointer));
            using var item = new ComPointer(itemPointer);
            Size size;
            // IGraphicsCaptureItem::get_Size
            Check(((delegate* unmanaged[Stdcall]<nint, Size*, int>)Slot(item, 7))(item, &size));
            if (size.Width < 320 || size.Height < 240)
                throw new InvalidOperationException("The game window is too small to read. Try making it larger.");

            // A hardware device with BGRA support shares the capture surface with WinRT.
            Check(D3D11CreateDevice(0, 1, 0, 0x20, 0, 0, 7, out nint devicePointer, out _, out nint contextPointer));
            using var device = new ComPointer(devicePointer);
            using var context = new ComPointer(contextPointer);
            using var dxgiDevice = Query(device, DxgiDevice);
            Check(CreateDirect3D11DeviceFromDXGIDevice(dxgiDevice, out nint inspectablePointer));
            using var inspectable = new ComPointer(inspectablePointer);
            using var winrtDevice = Query(inspectable, Direct3DDevice);

            using var poolFactory = GetFactory("Windows.Graphics.Capture.Direct3D11CaptureFramePool", FramePoolStatics);
            nint poolPointer;
            // IDirect3D11CaptureFramePoolStatics2::CreateFreeThreaded
            Check(((delegate* unmanaged[Stdcall]<nint, nint, int, int, Size, nint*, int>)Slot(poolFactory, 6))(
                poolFactory, winrtDevice, Bgra8, 1, size, &poolPointer));
            using var pool = new ComPointer(poolPointer, close: true);
            nint sessionPointer;
            // IDirect3D11CaptureFramePool::CreateCaptureSession
            Check(((delegate* unmanaged[Stdcall]<nint, nint, nint*, int>)Slot(pool, 10))(pool, item, &sessionPointer));
            using var session = new ComPointer(sessionPointer, close: true);
            using var cursorControl = TryQuery(session, CaptureSession2);
            if (cursorControl is not null)
            {
                // IGraphicsCaptureSession2::put_IsCursorCaptureEnabled
                _ = ((delegate* unmanaged[Stdcall]<nint, byte, int>)Slot(cursorControl, 7))(cursorControl, 0);
            }
            // IGraphicsCaptureSession::StartCapture
            Check(((delegate* unmanaged[Stdcall]<nint, int>)Slot(session, 6))(session));

            var timeout = Stopwatch.StartNew();
            while (timeout.ElapsedMilliseconds < 1800)
            {
                nint framePointer = 0;
                // IDirect3D11CaptureFramePool::TryGetNextFrame
                Check(((delegate* unmanaged[Stdcall]<nint, nint*, int>)Slot(pool, 7))(pool, &framePointer));
                if (framePointer != 0)
                {
                    using var frame = new ComPointer(framePointer, close: true);
                    return CopyRackRegion(frame, device, context, size);
                }
                Thread.Sleep(16);
            }
            throw new InvalidOperationException("Windows returned no game frame. Restore the game window and try again.");
        }
        finally
        {
            RoUninitialize();
        }
    }

    private static RackFrame CopyRackRegion(nint frame, nint device, nint context, Size poolSize)
    {
        Size size;
        // IDirect3D11CaptureFrame::get_ContentSize and get_Surface
        Check(((delegate* unmanaged[Stdcall]<nint, Size*, int>)Slot(frame, 8))(frame, &size));
        if (size.Width < 320 || size.Height < 240 || size.Width > poolSize.Width || size.Height > poolSize.Height)
            throw new InvalidOperationException("The game window changed size. Try reading the rack again.");
        nint surfacePointer;
        Check(((delegate* unmanaged[Stdcall]<nint, nint*, int>)Slot(frame, 6))(frame, &surfacePointer));
        using var surface = new ComPointer(surfacePointer);
        using var access = Query(surface, DxgiInterfaceAccess);
        Guid id = Texture2D;
        nint sourcePointer;
        // IDirect3DDxgiInterfaceAccess::GetInterface
        Check(((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)Slot(access, 3))(access, &id, &sourcePointer));
        using var source = new ComPointer(sourcePointer);

        int top = (int)(size.Height * 0.72);
        int height = size.Height - top;
        var desc = new TextureDescription
        {
            Width = (uint)size.Width,
            Height = (uint)height,
            MipLevels = 1,
            ArraySize = 1,
            Format = Bgra8,
            SampleCount = 1,
            Usage = 3, // D3D11_USAGE_STAGING
            CpuAccess = 0x20000 // D3D11_CPU_ACCESS_READ
        };
        nint stagingPointer;
        // ID3D11Device::CreateTexture2D
        Check(((delegate* unmanaged[Stdcall]<nint, TextureDescription*, nint, nint*, int>)Slot(device, 5))(
            device, &desc, 0, &stagingPointer));
        using var staging = new ComPointer(stagingPointer);
        var region = new TextureBox { Top = (uint)top, Right = (uint)size.Width, Bottom = (uint)size.Height, Back = 1 };
        // ID3D11DeviceContext::CopySubresourceRegion
        ((delegate* unmanaged[Stdcall]<nint, nint, uint, uint, uint, uint, nint, uint, TextureBox*, void>)Slot(context, 46))(
            context, staging, 0, 0, 0, 0, source, 0, &region);
        MappedTexture mapped;
        // ID3D11DeviceContext::Map / Unmap
        Check(((delegate* unmanaged[Stdcall]<nint, nint, uint, uint, uint, MappedTexture*, int>)Slot(context, 14))(
            context, staging, 0, 1, 0, &mapped));
        try
        {
            int rowBytes = checked(size.Width * 4);
            byte[] pixels = new byte[checked(rowBytes * height)];
            for (int row = 0; row < height; row++)
                Marshal.Copy(mapped.Data + checked(row * (int)mapped.RowPitch), pixels, row * rowBytes, rowBytes);
            return new RackFrame(size.Width, size.Height, top, pixels);
        }
        finally
        {
            ((delegate* unmanaged[Stdcall]<nint, nint, uint, void>)Slot(context, 15))(context, staging, 0);
        }
    }

    private static nint Slot(nint instance, int index) => (*(nint**)instance)[index];

    private static ComPointer GetFactory(string type, Guid id)
    {
        Check(WindowsCreateString(type, (uint)type.Length, out nint name));
        try
        {
            Check(RoGetActivationFactory(name, in id, out nint result));
            return new ComPointer(result);
        }
        finally { WindowsDeleteString(name); }
    }

    private static ComPointer Query(nint instance, Guid id)
    {
        Check(Marshal.QueryInterface(instance, in id, out nint result));
        return new ComPointer(result);
    }

    private static ComPointer? TryQuery(nint instance, Guid id) =>
        Marshal.QueryInterface(instance, in id, out nint result) >= 0 ? new ComPointer(result) : null;

    private static void Check(int result) => Marshal.ThrowExceptionForHR(result);

    private sealed class ComPointer(nint pointer, bool close = false) : IDisposable
    {
        private nint value = pointer;
        public static implicit operator nint(ComPointer instance) => instance.value;

        public void Dispose()
        {
            nint current = value;
            value = 0;
            if (current == 0) return;
            if (close)
            {
                using var closer = TryQuery(current, Closable);
                if (closer is not null)
                    _ = ((delegate* unmanaged[Stdcall]<nint, int>)Slot(closer, 6))(closer);
            }
            Marshal.Release(current);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Size { public int Width, Height; }

    [StructLayout(LayoutKind.Sequential)]
    private struct TextureDescription
    {
        public uint Width, Height, MipLevels, ArraySize, Format, SampleCount, SampleQuality, Usage, BindFlags, CpuAccess, MiscFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TextureBox { public uint Left, Top, Front, Right, Bottom, Back; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MappedTexture { public nint Data; public uint RowPitch, DepthPitch; }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint FindWindow(string className, string windowName);
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(nint window);
    [DllImport("combase.dll")]
    private static extern int RoInitialize(uint type);
    [DllImport("combase.dll")]
    private static extern void RoUninitialize();
    [DllImport("combase.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int WindowsCreateString(string source, uint length, out nint result);
    [DllImport("combase.dll")]
    private static extern int WindowsDeleteString(nint value);
    [DllImport("combase.dll")]
    private static extern int RoGetActivationFactory(nint displayName, in Guid id, out nint result);
    [DllImport("d3d11.dll")]
    private static extern int D3D11CreateDevice(nint adapter, uint driverType, nint software, uint flags,
        nint featureLevels, uint featureLevelCount, uint sdkVersion, out nint device, out uint featureLevel, out nint context);
    [DllImport("d3d11.dll")]
    private static extern int CreateDirect3D11DeviceFromDXGIDevice(nint dxgiDevice, out nint graphicsDevice);
}
