#region License
// Wee Hardware Stat Monitor
// Copyright (C) 2021 Vinod Mishra and contributors
// 
// This program is free software; you can redistribute it and/or
// modify it under the terms of the GNU General Public License
// as published by the Free Software Foundation; either version 2
// of the License, or (at your option) any later version.
// 
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
// 
// You should have received a copy of the GNU General Public License
// along with this program; If not, see <http://www.gnu.org/licenses/>.
#endregion

using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WeeHardwareStatMonitor.Services;

/// <summary>A picture of one colour, as the firmware draws it.</summary>
public sealed class MonoPicture
{
    private readonly bool[] _pixels;

    private MonoPicture(int width, int height, bool[] pixels)
    {
        Width = width;
        Height = height;
        _pixels = pixels;
    }

    public int Width { get; }
    public int Height { get; }

    /// <summary>Makes a file fit into this size. What is transparent, or as light or dark as the corners, isn't drawn.</summary>
    /// <exception cref="FirmwareException">The file isn't a picture.</exception>
    public static MonoPicture Load(string file, int maxWidth, int maxHeight)
    {
        try
        {
            using var stream = File.OpenRead(file);
            var source = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
            var scale = Math.Min(1, Math.Min((double)maxWidth / source.PixelWidth, (double)maxHeight / source.PixelHeight));
            return Convert(source, Math.Max(1, (int)Math.Round(source.PixelWidth * scale)), Math.Max(1, (int)Math.Round(source.PixelHeight * scale)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException or ArgumentException)
        {
            throw new FirmwareException($"{Path.GetFileName(file)} can't be used as a picture. {ex.Message}");
        }
    }

    /// <summary>The bitmap for Bitmaps.h.</summary>
    public string ToCode(string name)
    {
        var rowBytes = (Width + 7) / 8;
        var code = new StringBuilder($"const unsigned char {name} [] PROGMEM = {{\r\n");
        for (var y = 0; y < Height; y++)
        {
            code.Append("  ");
            for (var i = 0; i < rowBytes; i++)
            {
                var value = 0;
                for (var x = 8 * i; x < 8 * i + 8; x++)
                    value = value << 1 | (x < Width && _pixels[y * Width + x] ? 1 : 0);
                code.Append($"0x{value:x2}, ");
            }

            code.Append("\r\n");
        }

        return code.Append("};\r\n").ToString();
    }

    /// <summary>Shows what the display will draw.</summary>
    public BitmapSource ToBitmap(Color color)
    {
        var pixels = new byte[4 * _pixels.Length];
        for (var i = 0; i < _pixels.Length; i++)
        {
            if (_pixels[i])
                (pixels[4 * i], pixels[4 * i + 1], pixels[4 * i + 2]) = (color.B, color.G, color.R);
            pixels[4 * i + 3] = 255;
        }

        var bitmap = BitmapSource.Create(Width, Height, 96, 96, PixelFormats.Bgra32, null, pixels, 4 * Width);
        bitmap.Freeze();
        return bitmap;
    }

    private static MonoPicture Convert(BitmapSource source, int width, int height)
    {
        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var context = visual.RenderOpen())
            context.DrawImage(source, new Rect(0, 0, width, height));
        var scaled = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        scaled.Render(visual);
        var bytes = new byte[4 * width * height];
        scaled.CopyPixels(bytes, 4 * width, 0);

        // From 0 to 1, and the colours are already multiplied by how opaque they are
        double Opacity(int i) => bytes[4 * i + 3] / 255.0;
        double Light(int i) => (0.114 * bytes[4 * i] + 0.587 * bytes[4 * i + 1] + 0.299 * bytes[4 * i + 2]) / 255;

        int[] corners = [0, width - 1, (height - 1) * width, height * width - 1];
        var pixels = Enumerable.Range(0, width * height);
        if (corners.Average(Opacity) < 0.5)
            return new MonoPicture(width, height, [.. pixels.Select(i => Opacity(i) >= 0.5)]);

        var isBackgroundLight = corners.Average(Light) >= 0.5;
        return new MonoPicture(width, height, [.. pixels.Select(i => Light(i) >= 0.5 != isBackgroundLight)]);
    }
}
