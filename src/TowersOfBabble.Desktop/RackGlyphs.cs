using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TowersOfBabble.Core;

namespace TowersOfBabble.Desktop;

internal static class RackGlyphs
{
    // Use installed Windows fonts for the letter templates.
    public static IReadOnlyList<RackGlyphTemplate> Create()
    {
        const int size = 76;
        const double fontSize = 48;
        var result = new List<RackGlyphTemplate>();
        foreach (string family in new[] { "Arial", "Segoe UI", "Tahoma", "Verdana", "Bahnschrift" })
        {
            var face = new Typeface(new FontFamily(family), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            for (char letter = 'A'; letter <= 'Z'; letter++)
            {
                var canvas = new DrawingVisual();
                using (DrawingContext drawing = canvas.RenderOpen())
                {
                    drawing.DrawRectangle(Brushes.White, null, new Rect(0, 0, size, size));
                    var text = new FormattedText(letter.ToString(), CultureInfo.InvariantCulture,
                        FlowDirection.LeftToRight, face, fontSize, Brushes.Black, 1);
                    drawing.DrawText(text, new Point((size - text.Width) / 2, (size - text.Height) / 2 - 3));
                }

                var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(canvas);
                byte[] pixels = new byte[size * size * 4];
                bitmap.CopyPixels(pixels, size * 4, 0);
                RackGlyph? glyph = RackRecognition.ReadGlyph(new RackFrame(size, size, 0, pixels),
                    new TileBox(0, 0, size, size));
                if (glyph is not null) result.Add(new RackGlyphTemplate(letter, glyph));
            }
        }
        return result;
    }
}
