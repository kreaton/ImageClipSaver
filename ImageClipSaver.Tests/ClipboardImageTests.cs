using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ImageClipSaver.Tests;

public class ClipboardImageTests
{
    private const int Rgb = 0, Bitfields = 3;

    /// <summary>A bitmap as Windows puts it on the clipboard: a header, then the pixels from the bottom row up.</summary>
    private static byte[] Dib(int headerSize, int width, int height, short bits, int compression, byte[] afterHeader, byte[] pixels,
        uint alphaMask = 0, int colorsUsed = 0)
    {
        using var stream = new MemoryStream();
        using var w = new BinaryWriter(stream);
        w.Write(headerSize); w.Write(width); w.Write(height);
        w.Write((short)1); w.Write(bits); w.Write(compression);
        w.Write(pixels.Length); w.Write(0); w.Write(0); w.Write(colorsUsed); w.Write(0);
        if (headerSize > 40)
        {
            w.Write(0x00FF0000u); w.Write(0x0000FF00u); w.Write(0x000000FFu); w.Write(alphaMask);
            w.Write(0x73524742);      // sRGB
            w.Write(new byte[headerSize - 60]);
        }
        w.Write(afterHeader);
        w.Write(pixels);
        return stream.ToArray();
    }

    private static byte[] Bgra(BitmapSource image)
    {
        var converted = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        var pixels = new byte[image.PixelWidth * image.PixelHeight * 4];
        converted.CopyPixels(pixels, image.PixelWidth * 4, 0);
        return pixels;
    }

    [Fact]
    public void A_24_bit_bitmap_keeps_its_colours()
    {
        // One blue and one red pixel, padded to four bytes
        var image = ClipboardImage.FromDib(Dib(40, 2, 1, 24, Rgb, [], [255, 0, 0, 0, 0, 255, 0, 0]));
        Assert.NotNull(image);
        Assert.Equal([255, 0, 0, 255, 0, 0, 255, 255], Bgra(image));
    }

    [Fact]
    public void Colour_masks_after_the_header_are_not_read_as_pixels()
    {
        byte[] masks = [0, 0, 255, 0, 0, 255, 0, 0, 255, 0, 0, 0];
        var image = ClipboardImage.FromDib(Dib(40, 1, 1, 32, Bitfields, masks, [10, 20, 30, 0]));
        Assert.NotNull(image);
        Assert.Equal([10, 20, 30, 255], Bgra(image));
    }

    [Fact]
    public void A_palette_is_not_read_as_pixels()
    {
        // Two colours: index 0 is black, 1 is green; one row of one byte, padded
        var image = ClipboardImage.FromDib(Dib(40, 1, 1, 8, Rgb, [0, 0, 0, 0, 0, 255, 0, 0], [1, 0, 0, 0], colorsUsed: 2));
        Assert.NotNull(image);
        Assert.Equal([0, 255, 0, 255], Bgra(image));
    }

    [Fact]
    public void A_screenshot_with_an_empty_alpha_channel_is_not_saved_as_transparent()
    {
        var image = ClipboardImage.FromDib(Dib(124, 2, 1, 32, Bitfields, [], [1, 2, 3, 0, 4, 5, 6, 0], alphaMask: 0xFF000000));
        Assert.NotNull(image);
        Assert.Equal([1, 2, 3, 255, 4, 5, 6, 255], Bgra(image));
    }

    [Fact]
    public void Real_transparency_is_kept()
    {
        var image = ClipboardImage.FromDib(Dib(124, 2, 1, 32, Bitfields, [], [1, 2, 3, 0, 4, 5, 6, 255], alphaMask: 0xFF000000));
        Assert.NotNull(image);
        var pixels = Bgra(image);
        Assert.Equal(0, pixels[3]);
        Assert.Equal(255, pixels[7]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(39)]
    [InlineData(60)]
    public void Data_that_is_not_a_bitmap_gives_nothing(int length) =>
        Assert.Null(ClipboardImage.FromDib(new byte[length]));

    [Fact]
    public void A_saved_png_has_the_same_pixels()
    {
        byte[] pixels = [1, 2, 3, 255, 40, 50, 60, 255];
        var png = ClipboardImage.EncodePng(BitmapSource.Create(2, 1, 96, 96, PixelFormats.Bgra32, null, pixels, 8));

        Assert.Equal([0x89, (byte)'P', (byte)'N', (byte)'G'], png[..4]);
        var decoded = BitmapDecoder.Create(new MemoryStream(png), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        Assert.Equal(pixels, Bgra(decoded));
    }
}
