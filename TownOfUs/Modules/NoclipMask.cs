using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace TownOfUs.Modules;

/// <summary>
/// A painted map of the places where players can stand, used to get the Noclip out of walls.
/// Kept free of Unity so it can be tested on its own.
/// File format (little-endian): "NCM1", float originX, float originY (world position of the image's bottom-left
/// corner), float pixelsPerUnit, int width, int height, then one bit per pixel: bit i = row * width + col is bit
/// i % 8 of byte i / 8, row 0 is the bottom row, 1 means a player can stand there.
/// </summary>
public sealed class NoclipMask
{
    private const string Magic = "NCM1";

    private readonly bool[] _walkable;

    public NoclipMask(float originX, float originY, float pixelsPerUnit, int width, int height, bool[] walkable)
    {
        if (width <= 0 || height <= 0 || pixelsPerUnit <= 0f || !float.IsFinite(pixelsPerUnit) ||
            !float.IsFinite(originX) || !float.IsFinite(originY))
        {
            throw new ArgumentException("The mask needs a positive size and finite coordinates.");
        }

        if (walkable.Length != (long)width * height)
        {
            throw new ArgumentException("The mask needs one value per pixel.", nameof(walkable));
        }

        OriginX = originX;
        OriginY = originY;
        PixelsPerUnit = pixelsPerUnit;
        Width = width;
        Height = height;
        _walkable = walkable;
    }

    public float OriginX { get; }

    public float OriginY { get; }

    public float PixelsPerUnit { get; }

    public int Width { get; }

    public int Height { get; }

    public static NoclipMask Read(Stream stream)
    {
        using var reader = new BinaryReader(stream, Encoding.ASCII, leaveOpen: true);
        try
        {
            var magic = reader.ReadBytes(Magic.Length);
            if (magic.Length != Magic.Length || Encoding.ASCII.GetString(magic) != Magic)
            {
                throw new InvalidDataException("Not a Noclip mask.");
            }

            var originX = reader.ReadSingle();
            var originY = reader.ReadSingle();
            var pixelsPerUnit = reader.ReadSingle();
            var width = reader.ReadInt32();
            var height = reader.ReadInt32();
            if (width <= 0 || height <= 0 || (long)width * height > int.MaxValue)
            {
                throw new InvalidDataException("The Noclip mask has a wrong size.");
            }

            var count = width * height;
            var bits = reader.ReadBytes((count + 7) / 8);
            if (bits.Length != (count + 7) / 8)
            {
                throw new InvalidDataException("The Noclip mask is cut short.");
            }

            var walkable = new bool[count];
            for (var i = 0; i < count; i++)
            {
                walkable[i] = (bits[i / 8] & (1 << (i % 8))) != 0;
            }

            return new NoclipMask(originX, originY, pixelsPerUnit, width, height, walkable);
        }
        catch (EndOfStreamException e)
        {
            throw new InvalidDataException("The Noclip mask is cut short.", e);
        }
        catch (ArgumentException e)
        {
            throw new InvalidDataException(e.Message, e);
        }
    }

    /// <summary>Whether the point is painted as a place to stand; everything outside the image is not.</summary>
    public bool IsWalkable(float x, float y)
    {
        return IsWalkablePixel(ColumnOf(x), RowOf(y));
    }

    /// <summary>
    /// The point itself when it is painted and <paramref name="fits"/> accepts it; otherwise the centre of the
    /// nearest painted pixel within <paramref name="maxDistance"/> that <paramref name="fits"/> accepts (ties go to
    /// the lower row, then the lower column); null when there is none.
    /// </summary>
    public (float X, float Y)? FindNearest(float x, float y, float maxDistance, Func<float, float, bool> fits)
    {
        if (IsWalkable(x, y) && fits(x, y))
        {
            return (x, y);
        }

        var pixel = 1f / PixelsPerUnit;
        var startCol = ColumnOf(x);
        var startRow = RowOf(y);

        // Past this ring there are no pixels of the image left.
        var lastRing = Math.Max(Math.Max(startCol, Width - 1 - startCol), Math.Max(startRow, Height - 1 - startRow));
        lastRing = (int)Math.Min(lastRing, Math.Ceiling(maxDistance * PixelsPerUnit) + 1);

        (float Distance, int Row, int Col)? best = null;
        var candidates = new List<(float Distance, int Row, int Col)>();

        for (var ring = 0; ring <= lastRing; ring++)
        {
            // The point lies inside its own pixel, so every centre in this ring is at least this far away.
            var nearestPossible = Math.Max(0f, (ring - 0.5f) * pixel);
            if (nearestPossible > maxDistance || (best.HasValue && nearestPossible > best.Value.Distance))
            {
                break;
            }

            candidates.Clear();
            foreach (var (col, row) in Ring(startCol, startRow, ring))
            {
                if (!IsWalkablePixel(col, row))
                {
                    continue;
                }

                var distance = Distance(x, y, CentreX(col), CentreY(row));
                if (distance <= maxDistance)
                {
                    candidates.Add((distance, row, col));
                }
            }

            candidates.Sort();
            foreach (var candidate in candidates)
            {
                if (best.HasValue && candidate.CompareTo(best.Value) >= 0)
                {
                    break;
                }

                if (fits(CentreX(candidate.Col), CentreY(candidate.Row)))
                {
                    best = candidate;
                    break;
                }
            }
        }

        return best.HasValue ? (CentreX(best.Value.Col), CentreY(best.Value.Row)) : null;
    }

    /// <summary>
    /// <see cref="FindNearest"/> for a player whose feet are at (<paramref name="feetX"/>, <paramref name="feetY"/>)
    /// and whose collider is centred (<paramref name="toCentreX"/>, <paramref name="toCentreY"/>) away from them: the
    /// mask and <paramref name="fits"/> are checked at the collider's centre, and the answer is where the feet go.
    /// </summary>
    public (float X, float Y)? FindNearestFeet(float feetX, float feetY, float toCentreX, float toCentreY,
        float maxDistance, Func<float, float, bool> fits)
    {
        var centre = FindNearest(feetX + toCentreX, feetY + toCentreY, maxDistance, fits);
        return centre.HasValue ? (centre.Value.X - toCentreX, centre.Value.Y - toCentreY) : null;
    }

    private static IEnumerable<(int Col, int Row)> Ring(int col, int row, int ring)
    {
        if (ring == 0)
        {
            yield return (col, row);
            yield break;
        }

        for (var dc = -ring; dc <= ring; dc++)
        {
            yield return (col + dc, row - ring);
            yield return (col + dc, row + ring);
        }

        for (var dr = -ring + 1; dr <= ring - 1; dr++)
        {
            yield return (col - ring, row + dr);
            yield return (col + ring, row + dr);
        }
    }

    private static float Distance(float x1, float y1, float x2, float y2)
    {
        var dx = x2 - x1;
        var dy = y2 - y1;
        return MathF.Sqrt((dx * dx) + (dy * dy));
    }

    private bool IsWalkablePixel(int col, int row)
    {
        return col >= 0 && col < Width && row >= 0 && row < Height && _walkable[(row * Width) + col];
    }

    private int ColumnOf(float x) => (int)MathF.Floor((x - OriginX) * PixelsPerUnit);

    private int RowOf(float y) => (int)MathF.Floor((y - OriginY) * PixelsPerUnit);

    private float CentreX(int col) => OriginX + ((col + 0.5f) / PixelsPerUnit);

    private float CentreY(int row) => OriginY + ((row + 0.5f) / PixelsPerUnit);
}
