using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace Catalyst.Helpers;

/// <summary>
/// Extracts high-resolution icons from executable files and saves them as PNG cover images.
/// Uses Windows Shell API for the best available icon quality (up to 256x256).
/// </summary>
public static class CoverImageHelper
{
    private static readonly string CoversFolder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Catalyst", "covers");

    #region Native Interop

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(
        string pszPath,
        IntPtr pbc,
        ref Guid riid,
        out IntPtr ppv);

    // IShellItemImageFactory GUID
    private static Guid IID_IShellItemImageFactory = new("bcc18b79-ba16-442f-80c4-8a59c30c463b");

    // IShellItemImageFactory::GetImage flags
    private const int SIIGBF_RESIZETOFIT = 0x00000000;

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
    private interface IShellItemImageFactory
    {
        [PreserveSig]
        int GetImage(SIZE size, int flags, out IntPtr phbm);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE
    {
        public int cx;
        public int cy;

        public SIZE(int cx, int cy)
        {
            this.cx = cx;
            this.cy = cy;
        }
    }

    #endregion

    /// <summary>
    /// Extracts the icon from an executable and saves it as a PNG file.
    /// Tries to get the highest quality image available (256x256 via Shell API).
    /// Returns the path to the saved cover image, or empty string on failure.
    /// </summary>
    public static string ExtractAndSaveCover(string exePath, string gameId)
    {
        if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
            return string.Empty;

        try
        {
            Directory.CreateDirectory(CoversFolder);
            string outputPath = Path.Combine(CoversFolder, $"{gameId}.png");

            // If cover already exists, return it
            if (File.Exists(outputPath))
                return outputPath;

            // Try high-res extraction via Shell API first
            if (TryExtractShellImage(exePath, outputPath))
                return outputPath;

            // Fallback: use System.Drawing.Icon
            if (TryExtractFallbackIcon(exePath, outputPath))
                return outputPath;

            return string.Empty;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to extract icon from {exePath}: {ex.Message}");
            return string.Empty;
        }
    }

    /// <summary>
    /// Extracts a high-resolution image (up to 256x256) using IShellItemImageFactory.
    /// </summary>
    private static bool TryExtractShellImage(string exePath, string outputPath)
    {
        try
        {
            int hr = SHCreateItemFromParsingName(exePath, IntPtr.Zero, ref IID_IShellItemImageFactory, out IntPtr ppv);
            if (hr != 0 || ppv == IntPtr.Zero)
                return false;

            var factory = (IShellItemImageFactory)Marshal.GetObjectForIUnknown(ppv);
            Marshal.Release(ppv);

            // Request 256x256 image
            hr = factory.GetImage(new SIZE(256, 256), SIIGBF_RESIZETOFIT, out IntPtr hBitmap);
            if (hr != 0 || hBitmap == IntPtr.Zero)
                return false;

            try
            {
                using var bmp = Image.FromHbitmap(hBitmap);
                bmp.Save(outputPath, ImageFormat.Png);
                return true;
            }
            finally
            {
                DeleteObject(hBitmap);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Shell image extraction failed for {exePath}: {ex.Message}");
            return false;
        }
    }

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr hObject);

    /// <summary>
    /// Fallback: extract icon using System.Drawing.Icon.ExtractAssociatedIcon.
    /// </summary>
    private static bool TryExtractFallbackIcon(string exePath, string outputPath)
    {
        try
        {
            using var icon = Icon.ExtractAssociatedIcon(exePath);
            if (icon is null) return false;

            using var bitmap = icon.ToBitmap();
            bitmap.Save(outputPath, ImageFormat.Png);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Deletes the cached cover for a game (e.g. for re-extraction).
    /// </summary>
    public static void DeleteCover(string gameId)
    {
        string path = Path.Combine(CoversFolder, $"{gameId}.png");
        if (File.Exists(path))
        {
            try { File.Delete(path); }
            catch { /* ignore */ }
        }
    }

    /// <summary>
    /// Checks if a cover image exists for the given game ID.
    /// </summary>
    public static bool CoverExists(string gameId)
    {
        string path = Path.Combine(CoversFolder, $"{gameId}.png");
        return File.Exists(path);
    }

    /// <summary>
    /// Gets the cover image path for a game ID (may not exist).
    /// </summary>
    public static string GetCoverPath(string gameId)
    {
        return Path.Combine(CoversFolder, $"{gameId}.png");
    }
}
