namespace TowersOfBabble.Core;

public sealed record RackFrame(int Width, int Height, int Top, byte[] Bgra);
public readonly record struct TileBox(int X, int Y, int Width, int Height);
public sealed record RackGlyph(byte[] Pixels, double AspectRatio, int EnclosedRegions);
public sealed record RackGlyphTemplate(char Letter, RackGlyph Glyph);
public sealed record RackReading(string Letters, bool NeedsReview);

public static class RackRecognition
{
    private const int GlyphWidth = 20;
    private const int GlyphHeight = 24;
    private const int RackRows = 3;
    public const char UnreadableLetter = '·';

    public static RackReading Read(RackFrame frame, IReadOnlyList<RackGlyphTemplate> templates)
    {
        List<TileBox> candidates = FindCandidates(frame);
        List<TileBox> row = FindRackRow(candidates);
        if (row.Count == 0) return new("", false);

        var letters = new List<char>();
        foreach ((TileBox box, bool hasTileFace) in FindRackSlots(frame, row, candidates))
        {
            RackGlyph? glyph = ReadGlyph(frame, box);
            if (glyph is null && !hasTileFace && !HasBeveledFace(frame, box)) continue;
            letters.Add(glyph is null ? UnreadableLetter : BestLetter(glyph, templates));
        }
        return new(new string(letters.ToArray()), letters.Contains(UnreadableLetter));
    }

    public static RackGlyph? ReadGlyph(RackFrame frame, TileBox box)
    {
        var ink = new byte[checked(box.Width * box.Height)];
        int background = (Brightness(frame, box.X + box.Width / 5, box.Y + box.Height / 5) +
                          Brightness(frame, box.X + box.Width * 4 / 5, box.Y + box.Height / 5)) / 2;
        int threshold = Math.Clamp(background * 2 / 3, 72, 142);
        for (int y = (int)(box.Height * 0.12); y < Math.Ceiling(box.Height * 0.87); y++)
        {
            for (int x = (int)(box.Width * 0.10); x < Math.Ceiling(box.Width * 0.90); x++)
            {
                // Ignore the corner point label, whose strokes are much smaller.
                if (x >= box.Width * 0.76 && y >= box.Height * 0.76) continue;
                if (Brightness(frame, box.X + x, box.Y + y) < threshold)
                    ink[y * box.Width + x] = 1;
            }
        }
        var components = new List<(TileBox Bounds, int[] Pixels)>();
        ScanComponents(ink, box.Width, box.Height,
            (component, points) => components.Add((component, points.ToArray())));
        if (components.Count == 0) return null;
        (TileBox bounds, int[] body) = components.MaxBy(part => part.Pixels.Length);
        if (body.Length < 8 || bounds.Height - 1 < box.Height * 0.22 || bounds.Height - 1 > box.Height * 0.7)
            return null;

        foreach (int point in body) ink[point] = 1;
        foreach ((TileBox part, int[] pixels) in components)
        {
            if (pixels == body || pixels.Length < Math.Max(3, body.Length * 0.04)) continue;
            int gap = Math.Max(1, box.Width / 12);
            if (part.X > bounds.X + bounds.Width + gap || part.X + part.Width < bounds.X - gap ||
                part.Y > bounds.Y + bounds.Height + gap || part.Y + part.Height < bounds.Y - gap) continue;
            foreach (int point in pixels) ink[point] = 1;
            int left = Math.Min(bounds.X, part.X), top = Math.Min(bounds.Y, part.Y);
            bounds = new TileBox(left, top, Math.Max(bounds.X + bounds.Width, part.X + part.Width) - left,
                Math.Max(bounds.Y + bounds.Height, part.Y + part.Height) - top);
        }

        var shape = new byte[GlyphWidth * GlyphHeight];
        for (int y = 0; y < GlyphHeight; y++)
        {
            for (int x = 0; x < GlyphWidth; x++)
            {
                int atX = (int)Math.Floor(bounds.X + (bounds.Width - 1) * (x + 0.5) / GlyphWidth + 0.5);
                int atY = (int)Math.Floor(bounds.Y + (bounds.Height - 1) * (y + 0.5) / GlyphHeight + 0.5);
                shape[y * GlyphWidth + x] = ink[atY * box.Width + atX];
            }
        }
        return new(shape, (double)bounds.Width / bounds.Height, CountEnclosedRegions(shape));
    }

    private static int CountEnclosedRegions(byte[] shape)
    {
        byte[] background = Array.ConvertAll(shape, pixel => (byte)(1 - pixel));
        int regions = 0;
        ScanComponents(background, GlyphWidth, GlyphHeight, (box, points) =>
        {
            if (points.Length >= 12 && box.X > 0 && box.Y > 0 &&
                box.X + box.Width < GlyphWidth && box.Y + box.Height < GlyphHeight)
                regions++;
        });
        return regions;
    }

    private static List<TileBox> FindCandidates(RackFrame frame)
    {
        int left = (int)(frame.Width * 0.18);
        int top = Math.Max(frame.Top, (int)(frame.Height * 0.79));
        int width = (int)Math.Ceiling(frame.Width * 0.89) - left;
        int height = frame.Height - top;
        var mask = new byte[checked(width * height)];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int pixel = (((y + top - frame.Top) * frame.Width) + left + x) * 4;
                int blue = frame.Bgra[pixel], green = frame.Bgra[pixel + 1], red = frame.Bgra[pixel + 2];
                bool warm = red > 142 && red - blue > 17 && green - blue > 13 && Math.Abs(red - green) < 62;
                bool cool = red > 95 && blue - red >= 5 && blue > green && green > red;
                // Upgraded gray-green faces keep a slight yellow tint. The flat
                // gray empty slots and panel have no corresponding color bias.
                bool muted = red > 142 && red - blue >= 6 && green - blue >= 8 && Math.Abs(red - green) <= 12;
                if (warm || cool || muted) mask[y * width + x] = 1;
            }
        }

        var boxes = new List<TileBox>();
        ScanComponents(mask, width, height, (box, points) =>
        {
            double aspect = (double)box.Width / box.Height;
            if (box.Width >= 12 && box.Height >= 12 && box.Width < frame.Height * 0.11 &&
                box.Height < frame.Height * 0.11 && aspect is > 0.72 and < 1.38 &&
                points.Length > box.Width * box.Height * 0.58)
            {
                boxes.Add(box with { X = box.X + left, Y = box.Y + top });
            }
        });
        return boxes;
    }

    private static List<TileBox> FindRackRow(List<TileBox> candidates)
    {
        var row = new List<TileBox>();
        foreach (TileBox anchor in candidates)
        {
            List<TileBox> group = candidates.Where(box =>
                Math.Abs(anchor.Y - box.Y) < anchor.Height * 0.25 &&
                Math.Abs(anchor.Height - box.Height) < anchor.Height * 0.27 &&
                Math.Abs(anchor.Width - box.Width) < anchor.Width * 0.27).ToList();
            if (group.Count > row.Count) row = group;
        }
        row.Sort((a, b) => a.X.CompareTo(b.X));
        return row.Count >= 2 ? row : [];
    }

    private static IEnumerable<(TileBox Box, bool HasTileFace)> FindRackSlots(
        RackFrame frame, List<TileBox> row, List<TileBox> candidates)
    {
        int tileWidth = Median(row.Select(box => box.Width));
        int tileHeight = Median(row.Select(box => box.Height));
        int[] adjacent = row.Zip(row.Skip(1), (before, after) => after.X - before.X)
            .Where(gap => gap >= tileWidth * 0.95 && gap <= tileWidth * 1.45).ToArray();
        int pitch = adjacent.Length > 0 ? Median(adjacent) : (int)Math.Round(tileWidth * 1.11);
        int rowPitch = pitch;
        int left = row[0].X;
        int top = Median(row.Select(box => box.Y));
        // The tile rail starts just inside the left edge of the game rack panel.
        // Infer hidden edge slots from the live pitch rather than the color mask.
        int railStart = (int)(frame.Width * 0.28);
        while (left - pitch >= railStart - pitch / 3) left -= pitch;

        var aligned = candidates.Where(box =>
            Math.Abs(tileWidth - box.Width) <= tileWidth * 0.27 &&
            Math.Abs(tileHeight - box.Height) <= tileHeight * 0.27 &&
            Math.Abs(box.X - left - Math.Round((double)(box.X - left) / pitch) * pitch) <= pitch * 0.22)
            .ToArray();
        TileBox[] otherRow = aligned.Where(box =>
            Math.Abs(box.Y - top) >= tileHeight * 0.9 && Math.Abs(box.Y - top) <= tileHeight * 1.45).ToArray();
        if (otherRow.Length > 0)
        {
            rowPitch = Median(otherRow.Select(box => Math.Abs(box.Y - top)));
            if (otherRow.Count(box => box.Y < top) >= 2) top -= rowPitch;
        }
        // The rack can grow past 15 columns. Stop at the panel edge before
        // the damage readout, using the measured tile width and spacing.
        int rowLimit = (int)(frame.Width * 0.86);
        for (int rowIndex = 0; rowIndex < RackRows; rowIndex++)
        {
            int y = top + rowIndex * rowPitch;
            if (y + tileHeight > frame.Height) break;
            TileBox[] positioned = aligned.Where(box => Math.Abs(box.Y - y) <= tileHeight * 0.28).ToArray();
            for (int x = left; x + tileWidth <= rowLimit; x += pitch)
            {
                TileBox match = positioned.FirstOrDefault(box => Math.Abs(box.X - x) <= pitch * 0.27);
                if (match.Width != 0) yield return (match, true);
                else yield return (new TileBox(x, y, tileWidth, tileHeight), false);
            }
        }
    }

    private static bool HasBeveledFace(RackFrame frame, TileBox box)
    {
        // Empty rack cells have a flat fill. A tile has a light top and a dark
        // bottom edge even when its face is too neutral for the color mask.
        int light = 0, middle = 0, shadow = 0;
        for (int sample = 1; sample <= 5; sample++)
        {
            int x = box.X + box.Width * sample / 6;
            light += Brightness(frame, x, box.Y + box.Height / 16);
            middle += Brightness(frame, x, box.Y + box.Height / 5);
            shadow += Brightness(frame, x, box.Y + box.Height * 15 / 16);
        }
        return light - middle >= 45 && middle - shadow >= 70;
    }

    private static int Brightness(RackFrame frame, int x, int y)
    {
        int offset = ((y - frame.Top) * frame.Width + x) * 4;
        return (frame.Bgra[offset] + frame.Bgra[offset + 1] + frame.Bgra[offset + 2]) / 3;
    }

    private static int Median(IEnumerable<int> values)
    {
        int[] sorted = values.Order().ToArray();
        return sorted[sorted.Length / 2];
    }

    private static char BestLetter(RackGlyph glyph, IReadOnlyList<RackGlyphTemplate> templates)
    {
        var distanceByLetter = new double[26];
        Array.Fill(distanceByLetter, double.PositiveInfinity);
        foreach (RackGlyphTemplate template in templates)
        {
            int i = template.Letter - 'A';
            double distance = Distance(glyph, template.Glyph);
            distanceByLetter[i] = Math.Min(distanceByLetter[i], distance);
        }

        int bestLetter = Array.IndexOf(distanceByLetter, distanceByLetter.Min());
        double best = distanceByLetter[bestLetter];
        distanceByLetter[bestLetter] = double.PositiveInfinity;
        return best <= 0.26 && distanceByLetter.Min() - best >= 0.025
            ? (char)('A' + bestLetter) : UnreadableLetter;
    }

    private static double Distance(RackGlyph a, RackGlyph b)
    {
        int best = int.MaxValue;
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                int mismatch = 0;
                for (int y = 0; y < GlyphHeight; y++)
                {
                    for (int x = 0; x < GlyphWidth; x++)
                    {
                        int xx = x + dx, yy = y + dy;
                        byte pixel = xx is >= 0 and < GlyphWidth && yy is >= 0 and < GlyphHeight
                            ? b.Pixels[yy * GlyphWidth + xx] : (byte)0;
                        if (a.Pixels[y * GlyphWidth + x] != pixel)
                        {
                            // Boundary pixels vary with font weight and raster size.
                            // Disagreeing interiors are better evidence of a different letter.
                            mismatch += IsBoundary(a.Pixels, x, y) || IsBoundary(b.Pixels, xx, yy) ? 1 : 2;
                        }
                    }
                }
                best = Math.Min(best, mismatch);
            }
        }
        // A short stroke can change the letter without moving much of its outline.
        // The lower corners help distinguish Q's tail from the balanced shape of O.
        double cornerDifference = Math.Abs(LowerCornerBalance(a.Pixels) - LowerCornerBalance(b.Pixels));
        return (double)best / (a.Pixels.Length * 1.5) + 0.2 * Math.Abs(a.AspectRatio - b.AspectRatio) +
            0.24 * cornerDifference + 0.14 * Math.Abs(a.EnclosedRegions - b.EnclosedRegions);
    }

    private static double LowerCornerBalance(byte[] pixels)
    {
        int balance = 0;
        const int cornerWidth = 6;
        const int cornerHeight = 6;
        for (int y = GlyphHeight - cornerHeight; y < GlyphHeight; y++)
        {
            for (int x = 0; x < cornerWidth; x++)
                balance += pixels[y * GlyphWidth + GlyphWidth - 1 - x] - pixels[y * GlyphWidth + x];
        }
        return (double)balance / (cornerWidth * cornerHeight);
    }

    private static bool IsBoundary(byte[] pixels, int x, int y)
    {
        if (x <= 0 || y <= 0 || x >= GlyphWidth - 1 || y >= GlyphHeight - 1) return true;
        int index = y * GlyphWidth + x;
        byte value = pixels[index];
        return pixels[index - 1] != value || pixels[index + 1] != value ||
            pixels[index - GlyphWidth] != value || pixels[index + GlyphWidth] != value;
    }

    private delegate void VisitComponent(TileBox bounds, ReadOnlySpan<int> positions);

    private static void ScanComponents(byte[] mask, int width, int height, VisitComponent visit)
    {
        var points = new int[mask.Length];
        for (int start = 0; start < mask.Length; start++)
        {
            if (mask[start] == 0) continue;
            mask[start] = 0;
            points[0] = start;
            int count = 1, left = width, top = height, right = 0, bottom = 0;
            for (int i = 0; i < count; i++)
            {
                int at = points[i];
                int x = at % width, y = at / width;
                left = Math.Min(left, x);
                top = Math.Min(top, y);
                right = Math.Max(right, x);
                bottom = Math.Max(bottom, y);
                if (x > 0) Queue(at - 1, mask, points, ref count);
                if (x + 1 < width) Queue(at + 1, mask, points, ref count);
                if (y > 0) Queue(at - width, mask, points, ref count);
                if (y + 1 < height) Queue(at + width, mask, points, ref count);
            }
            visit(new TileBox(left, top, right - left + 1, bottom - top + 1), points.AsSpan(0, count));
        }
    }

    private static void Queue(int pixel, byte[] mask, int[] points, ref int count)
    {
        if (mask[pixel] == 0) return;
        mask[pixel] = 0;
        points[count++] = pixel;
    }
}
