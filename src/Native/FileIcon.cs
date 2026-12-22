using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading.Tasks;

using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace SourceGit.Native
{
    /// <summary>
    ///     Loads the icons that the system file manager shows for files. Only Windows is supported for now.
    ///     All public methods must be called from the UI thread.
    /// </summary>
    public static class FileIcon
    {
        public static bool IsSupported => OperatingSystem.IsWindows();

        /// <summary>
        ///     Gets the icon associated with the type of the file. The file does not have to exist.
        /// </summary>
        public static Bitmap GetByType(string path, bool isFolder)
        {
            if (!OperatingSystem.IsWindows())
                return null;

            var key = isFolder ? "/" : Path.GetExtension(path).ToLowerInvariant();
            if (!_byType.TryGetValue(key, out var icon))
            {
                icon = LoadByType(key, isFolder);
                _byType.Add(key, icon);
            }

            return icon;
        }

        /// <summary>
        ///     Whether files of this type carry their own icons.
        /// </summary>
        public static bool HasOwnIcon(string path)
        {
            var ext = Path.GetExtension(path);
            return ext.Equals(".exe", StringComparison.OrdinalIgnoreCase) ||
                ext.Equals(".ico", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     Gets the icon stored in the file itself. Returns null if there is none.
        /// </summary>
        public static async Task<Bitmap> GetOwnAsync(string fullpath)
        {
            if (!OperatingSystem.IsWindows())
                return null;

            // The file is read in background since it may be large or be blocked by an antivirus.
            _own.TryGetValue(fullpath, out var cached);
            var loaded = await Task.Run(() =>
            {
                try
                {
                    var time = File.GetLastWriteTimeUtc(fullpath);
                    if (cached != null && cached.Time == time)
                        return cached;

                    return new OwnIcon(time, OperatingSystem.IsWindows() ? LoadOwn(fullpath, GetSystemMetrics(SM_CXSMICON)) : null);
                }
                catch
                {
                    return new OwnIcon(DateTime.MinValue, null);
                }
            });

            _own[fullpath] = loaded;
            return loaded.Icon;
        }

        /// <summary>
        ///     Reads the first icon of an `.exe` or `.ico` file in the given size. Can be called from any thread.
        /// </summary>
        public static Bitmap Extract(string fullpath, int size)
        {
            return OperatingSystem.IsWindows() ? LoadOwn(fullpath, size) : null;
        }

        [SupportedOSPlatform("windows")]
        private static Bitmap LoadByType(string ext, bool isFolder)
        {
            var info = new SHFILEINFO();
            var attr = isFolder ? FILE_ATTRIBUTE_DIRECTORY : FILE_ATTRIBUTE_NORMAL;
            var name = isFolder ? "folder" : $"file{ext}";
            var flags = SHGFI_ICON | SHGFI_SMALLICON | SHGFI_USEFILEATTRIBUTES;
            if (SHGetFileInfoW(name, attr, ref info, (uint)Marshal.SizeOf<SHFILEINFO>(), flags) == IntPtr.Zero)
                return null;

            return ToBitmap(info.hIcon);
        }

        [SupportedOSPlatform("windows")]
        private static Bitmap LoadOwn(string fullpath, int size)
        {
            var icons = new IntPtr[1];
            var ids = new uint[1];
            var count = PrivateExtractIconsW(fullpath, 0, size, size, icons, ids, 1, 0);
            return count == 1 ? ToBitmap(icons[0]) : null;
        }

        [SupportedOSPlatform("windows")]
        private static Bitmap ToBitmap(IntPtr icon)
        {
            if (icon == IntPtr.Zero)
                return null;

            var info = new ICONINFO();
            var dc = IntPtr.Zero;

            try
            {
                if (!GetIconInfo(icon, ref info) || info.hbmColor == IntPtr.Zero)
                    return null;

                var bm = new BITMAP();
                if (GetObjectW(info.hbmColor, Marshal.SizeOf<BITMAP>(), ref bm) == 0)
                    return null;

                var width = bm.bmWidth;
                var height = bm.bmHeight;
                dc = CreateCompatibleDC(IntPtr.Zero);

                var pixels = ReadPixels(dc, info.hbmColor, width, height);
                if (pixels == null)
                    return null;

                // Old icons have no alpha channel and use a separate mask.
                var hasAlpha = false;
                for (var i = 3; i < pixels.Length && !hasAlpha; i += 4)
                    hasAlpha = pixels[i] != 0;

                if (!hasAlpha)
                {
                    var mask = ReadPixels(dc, info.hbmMask, width, height);
                    for (var i = 0; i < pixels.Length; i += 4)
                        pixels[i + 3] = mask == null || mask[i] == 0 ? (byte)255 : (byte)0;
                }

                var handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
                try
                {
                    return new Bitmap(
                        PixelFormat.Bgra8888,
                        AlphaFormat.Unpremul,
                        handle.AddrOfPinnedObject(),
                        new PixelSize(width, height),
                        new Vector(96, 96),
                        width * 4);
                }
                finally
                {
                    handle.Free();
                }
            }
            finally
            {
                if (dc != IntPtr.Zero)
                    DeleteDC(dc);
                if (info.hbmColor != IntPtr.Zero)
                    DeleteObject(info.hbmColor);
                if (info.hbmMask != IntPtr.Zero)
                    DeleteObject(info.hbmMask);
                DestroyIcon(icon);
            }
        }

        [SupportedOSPlatform("windows")]
        private static byte[] ReadPixels(IntPtr dc, IntPtr bitmap, int width, int height)
        {
            var header = new BITMAPINFO
            {
                biSize = 40,
                biWidth = width,
                biHeight = -height, // top-down
                biPlanes = 1,
                biBitCount = 32,
            };

            var pixels = new byte[width * height * 4];
            return GetDIBits(dc, bitmap, 0, (uint)height, pixels, ref header, 0) == 0 ? null : pixels;
        }

        private record OwnIcon(DateTime Time, Bitmap Icon);

        private const uint FILE_ATTRIBUTE_DIRECTORY = 0x10;
        private const uint FILE_ATTRIBUTE_NORMAL = 0x80;
        private const uint SHGFI_ICON = 0x100;
        private const uint SHGFI_SMALLICON = 0x1;
        private const uint SHGFI_USEFILEATTRIBUTES = 0x10;
        private const int SM_CXSMICON = 49;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ICONINFO
        {
            public int fIcon;
            public int xHotspot;
            public int yHotspot;
            public IntPtr hbmMask;
            public IntPtr hbmColor;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAP
        {
            public int bmType;
            public int bmWidth;
            public int bmHeight;
            public int bmWidthBytes;
            public ushort bmPlanes;
            public ushort bmBitsPixel;
            public IntPtr bmBits;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFO
        {
            public uint biSize;
            public int biWidth;
            public int biHeight;
            public ushort biPlanes;
            public ushort biBitCount;
            public uint biCompression;
            public uint biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public uint biClrUsed;
            public uint biClrImportant;

            // Reserved for the color table.
            public uint color0;
            public uint color1;
            public uint color2;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHGetFileInfoW(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint PrivateExtractIconsW(string szFileName, int nIconIndex, int cxIcon, int cyIcon, [Out] IntPtr[] phicon, [Out] uint[] piconid, uint nIcons, uint flags);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll")]
        private static extern bool GetIconInfo(IntPtr hIcon, ref ICONINFO piconinfo);

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("gdi32.dll")]
        private static extern int GetObjectW(IntPtr h, int c, ref BITMAP pv);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr ho);

        [DllImport("gdi32.dll")]
        private static extern int GetDIBits(IntPtr hdc, IntPtr hbm, uint start, uint cLines, [Out] byte[] lpvBits, ref BITMAPINFO lpbmi, uint usage);

        private static readonly Dictionary<string, Bitmap> _byType = [];
        private static readonly Dictionary<string, OwnIcon> _own = [];
    }
}
