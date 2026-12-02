using ChihiroImage.ChihiroImage.Encoding.Compression.CompressionHelpers;
using System.Buffers.Binary;

namespace ChihiroImage.Encoding.Compression.CompressionHelpers
{
    internal static class DxtColorHelper
    {
        internal static byte ClampByte(double value) => (byte)Math.Clamp((int)Math.Round(value), 0, 255);
        internal static int ColorDistance(ColorRgba32 a, ColorRgba32 b)
        {
            int dr = a.r - b.r;
            int dg = a.g - b.g;
            int db = a.b - b.b;
            return dr * dr + dg * dg + db * db;
        }
        internal static uint RGB(uint r, uint g, uint b) => r | g << 8 | b << 16 | 0xFF000000;
        internal static uint Scale031(uint i) => (i * 527 + 23) >> 6;
        internal static uint Scale063(uint i) => (i * 259 + 33) >> 6;
        internal static uint Scale093(uint i) => (i * 351 + 61) >> 7;
        internal static uint Scale189(uint i) => (i * 2763 + 1039) >> 11;
        internal static uint Scale062(uint i) => (i * 1053 + 125) >> 8;
        internal static uint Scale126(uint i) => (i * 4145 + 1019) >> 11;
        internal static ushort RGB565(byte r, byte g, byte b)
        {
            uint r5 = ((uint)r * 31 + 127) / 255;
            uint g6 = ((uint)g * 63 + 127) / 255;
            uint b5 = ((uint)b * 31 + 127) / 255;

            return (ushort)((r5 << 11) | (g6 << 5) | b5);
        }

        internal static ColorRgba32 From565(ushort c)
        {
            uint r5 = (uint)((c >> 11) & 0x1F);
            uint g6 = (uint)((c >> 5) & 0x3F);
            uint b5 = (uint)(c & 0x1F);

            byte r8 = (byte)Scale031(r5);
            byte g8 = (byte)Scale063(g6);
            byte b8 = (byte)Scale031(b5);

            return new ColorRgba32(r8, g8, b8, 255);
        }
        internal static ColorRgba32 Interpolate(ColorRgba32 c1, ColorRgba32 c2, float t)
        {
            return new ColorRgba32((byte)(c1.r * (1 - t) + c2.r * t), (byte)(c1.g * (1 - t) + c2.g * t), (byte)(c1.b * (1 - t) + c2.b * t), 255);
        }

        internal static (ColorRgba32, ColorRgba32) SelectEndpoints(ColorRgba32[,] block)
        {
            ColorRgba32 colorA = block[0, 0];
            ColorRgba32 colorB = block[0, 0];

            int maxDistance = -1;

            for (int i = 0; i < 16; i++)
            {
                ColorRgba32 a = block[i % 4, i / 4];
                for (int j = i + 1; j < 16; j++)
                {
                    ColorRgba32 b = block[j % 4, j / 4];
                    int distance = ColorDistance(a, b);

                    if (distance > maxDistance)
                    {
                        maxDistance = distance;
                        colorA = a;
                        colorB = b;
                    }
                }
            }
            return (colorA, colorB);
        }
        private static bool RefineColors(ColorRgba32[,] block, uint indices, out ushort c0, out ushort c1)
        {
            double aa = 0, ab = 0, bb = 0;
            double r0 = 0, r1 = 0;
            double g0 = 0, g1 = 0;
            double b0 = 0, b1 = 0;

            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    ColorRgba32 px = block[x, y];
                    double weight = px.a / 255.0;

                    if (weight <= 0) continue;

                    int index = (int)((indices >> (2 * (y * 4 + x))) & 3);
                    var (a, b) = GetColorWeights(index);

                    aa += weight * a * a;
                    ab += weight * a * b;
                    bb += weight * b * b;

                    r0 += weight * a * px.r;
                    r1 += weight * b * px.r;
                    g0 += weight * a * px.g;
                    g1 += weight * b * px.g;
                    b0 += weight * a * px.b;
                    b1 += weight * b * px.b;
                }
            }

            double det = aa * bb - ab * ab;

            if (det < 1e-8)
            {
                c0 = c1 = 0;
                return false;
            }

            var (red0, red1) = SolveColorChannel(r0, r1, aa, ab, bb, det);
            var (green0, green1) = SolveColorChannel(g0, g1, aa, ab, bb, det);
            var (blue0, blue1) = SolveColorChannel(b0, b1, aa, ab, bb, det);

            c0 = RGB565(red0, green0, blue0);
            c1 = RGB565(red1, green1, blue1);

            return true;
        }
        private static ColorSolution OptimizeColors(ColorRgba32[,] block, ushort c0, ushort c1, int passes)
        {
            ColorSolution best = AssignColors(block, c0, c1);

            for (int pass = 0; pass < passes; pass++)
            {
                if (!RefineColors(block, best.Indices, out ushort next0, out ushort next1))
                    break;

                ColorSolution candidate = AssignColors(block, next0, next1);
                if (candidate.Error >= best.Error)
                    break;

                best = candidate;
            }
            return best;
        }
        internal static void EncodeFourColors(ColorRgba32 colorA, ColorRgba32 colorB, ColorRgba32[,] block, byte[] output, int offset = 0)
        {
            ushort c0 = RGB565(colorA.r, colorA.g, colorA.b);
            ushort c1 = RGB565(colorB.r, colorB.g, colorB.b);

            if (c0 < c1)
                (c0, c1) = (c1, c0);

            ColorRgba32 p0 = From565(c0);
            ColorRgba32 p1 = From565(c1);

            ColorRgba32[] palette = new ColorRgba32[4];

            palette[0] = p0;
            palette[1] = p1;
            palette[2] = Interpolate(p0, p1, 1f / 3f);
            palette[3] = Interpolate(p0, p1, 2f / 3f);

            uint indices = 0;
            int bitPos = 0;

            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    ColorRgba32 px = block[x, y];
                    int best = 0;
                    double bestDist = double.MaxValue;

                    for (int i = 0; i < 4; i++)
                    {
                        double dist = ColorDistance(px, palette[i]);

                        if (dist < bestDist)
                        {
                            bestDist = dist;
                            best = i;
                        }
                    }

                    indices |= (uint)best << bitPos;
                    bitPos += 2;
                }
            }
            BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(offset, 2), c0);
            BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(offset + 2, 2), c1);
            BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(offset + 4, 4), indices);
        }
        private static ColorSolution AssignColors(ColorRgba32[,] block, ushort c0, ushort c1)
        {
            if (c0 < c1)
                (c0, c1) = (c1, c0);

            ColorRgba32[] palette = BuildFourColorPalette(c0, c1);

            uint indices = 0;
            long error = 0;

            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    int pixelIndex = y * 4 + x;
                    ColorRgba32 px = block[x, y];

                    if (px.a == 0) continue;

                    int bestIndex = 0;
                    int minError = int.MaxValue;

                    for (int i = 0; i < 4; i++)
                    {
                        int dist = (int)ColorDistance(px, palette[i]);

                        if (dist < minError)
                        {
                            minError = dist;
                            bestIndex = i;
                        }
                    }

                    indices |= (uint)bestIndex << (pixelIndex * 2);
                    error += (long)minError * px.a;
                }
            }
            return new ColorSolution(c0, c1, indices, error);
        }

        private static long CalculateColorError(ColorRgba32[,] block, ushort c0, ushort c1, uint indices)
        {
            ColorRgba32[] palette = BuildFourColorPalette(c0, c1);
            long error = 0;

            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    ColorRgba32 px = block[x, y];
                    int index = (y * 4 + x) * 2;
                    int selected = (int)((indices >> index) & 3);

                    error += (long)ColorDistance(px, palette[selected]) * px.a;
                }
            }
            return error;
        }
        internal static void EncodeExplicitAlpha(ColorRgba32[,] block, byte[] output, int offset = 0)
        {
            ulong alphaBits = 0;

            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    int a = block[x, y].a;
                    ulong a4 = (ulong)((a * 15 + 127) / 255);

                    int shift = 4 * (y * 4 + x);
                    alphaBits |= a4 << shift;
                }
            }
            BinaryPrimitives.WriteUInt64LittleEndian(output.AsSpan(offset, 8), alphaBits);
        }
        internal static void EncodeInterpolatedAlpha(ColorRgba32[,] block, byte[] output, int offset = 0)
        {
            byte[] alphas = new byte[16];

            int min = 255, max = 0;
            int minInterior = 255, maxInterior = 0;
            bool hasInterior = false;

            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    byte alpha = block[x, y].a;
                    alphas[y * 4 + x] = alpha;

                    min = Math.Min(min, alpha);
                    max = Math.Max(max, alpha);

                    if (alpha > 0 && alpha < 255)
                    {
                        hasInterior = true;
                        minInterior = Math.Min(minInterior, alpha);
                        maxInterior = Math.Max(maxInterior, alpha);
                    }
                }
            }

            long bestError = long.MaxValue;
            byte best0 = 0, best1 = 0;
            ulong bestBits = 0;

            TryAlphaEndpoints(alphas, (byte)max, (byte)min, ref bestError, ref best0, ref best1, ref bestBits);

            byte low = hasInterior ? (byte)minInterior : (byte)0;
            byte high = hasInterior ? (byte)maxInterior : (byte)255;

            TryAlphaEndpoints(alphas, low, high, ref bestError, ref best0, ref best1, ref bestBits);

            output[offset] = best0;
            output[offset + 1] = best1;

            for (int i = 0; i < 6; i++)
                output[offset + 2 + i] = (byte)(bestBits >> (8 * i));
        }
        internal static byte[] DecodeInterpolatedAlpha(byte[] data, int offset = 0)
        {
            byte[] palette = BuildAlphaPalette(data[offset], data[offset + 1]);
            ulong bits = 0;

            for (int i = 0; i < 6; i++)
                bits |= (ulong)data[offset + 2 + i] << (8 * i);

            byte[] result = new byte[16];

            for (int i = 0; i < 16; i++)
                result[i] = palette[(int)((bits >> (3 * i)) & 7)];

            return result;
        }
        private static byte[] BuildAlphaPalette(byte a0, byte a1)
        {
            byte[] palette = new byte[8];
            palette[0] = a0;
            palette[1] = a1;

            if (a0 > a1)
            {
                for (int i = 2; i < 8; i++)
                    palette[i] = (byte)(((8 - i) * a0 + (i - 1) * a1) / 7);
            }
            else
            {
                for (int i = 2; i < 6; i++)
                    palette[i] = (byte)(((6 - i) * a0 + (i - 1) * a1) / 5);

                palette[6] = 0;
                palette[7] = 255;
            }
            return palette;
        }

        internal static ColorRgba32[,] DecodeFourColors(BinaryReader reader)
        {
            ushort c0 = reader.ReadUInt16();
            ushort c1 = reader.ReadUInt16();
            uint indices = reader.ReadUInt32();

            ColorRgba32[] palette = BuildFourColorPalette(c0, c1);
            ColorRgba32[,] block = new ColorRgba32[4, 4];

            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    int shift = 2 * (y * 4 + x);
                    int index = (int)((indices >> shift) & 3);
                    block[x, y] = palette[index];
                }
            }
            return block;
        }

        internal static byte[] DecodeExplicitAlpha(ulong bits)
        {
            byte[] alpha = new byte[16];

            for (int i = 0; i < 16; i++)
            {
                alpha[i] = (byte)(((bits >> (i * 4)) & 15) * 17);
            }

            return alpha;
        }

        internal static byte Unpremultiply(byte value, int alpha)
        {
            if (alpha == 0) return 0;
            return (byte)Math.Min(255, (value * 255 + alpha / 2) / alpha);
        }
        internal static void EncodeFourColors(ColorRgba32 colorA, ColorRgba32 colorB, ColorRgba32[,] block, byte[] output, int offset, CompressionQuality quality)
        {
            if (quality == CompressionQuality.Fast)
            {
                EncodeFourColors(colorA, colorB, block, output, offset);
                return;
            }

            int passes = quality switch
            {
                CompressionQuality.Balanced => 3,
                CompressionQuality.BestQuality => 6,
                _ => throw new ArgumentOutOfRangeException(nameof(quality))
            };

            byte[] fast = new byte[8];
            EncodeFourColors(colorA, colorB, block, fast, 0);

            ushort fast0 = BinaryPrimitives.ReadUInt16LittleEndian(fast);
            ushort fast1 = BinaryPrimitives.ReadUInt16LittleEndian(fast.AsSpan(2));
            uint fastIndices = BinaryPrimitives.ReadUInt32LittleEndian(fast.AsSpan(4));

            ColorSolution best = new(fast0, fast1, fastIndices, CalculateColorError(block, fast0, fast1, fastIndices));
            ColorSolution candidate = OptimizeColors(block, RGB565(colorA.r, colorA.g, colorA.b), RGB565(colorB.r, colorB.g, colorB.b), passes);

            if (candidate.Error < best.Error)
                best = candidate;

            int minR = 255, minG = 255, minB = 255;
            int maxR = 0, maxG = 0, maxB = 0;
            bool hasVisible = false;

            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    ColorRgba32 px = block[x, y];
                    if (px.a == 0) continue;

                    hasVisible = true;
                    minR = Math.Min(minR, px.r);
                    minG = Math.Min(minG, px.g);
                    minB = Math.Min(minB, px.b);
                    maxR = Math.Max(maxR, px.r);
                    maxG = Math.Max(maxG, px.g);
                    maxB = Math.Max(maxB, px.b);
                }
            }

            if (hasVisible)
            {
                candidate = OptimizeColors(block, RGB565((byte)maxR, (byte)maxG, (byte)maxB), RGB565((byte)minR, (byte)minG, (byte)minB), passes);
                if (candidate.Error < best.Error)
                    best = candidate;
            }

            BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(offset), best.Color0);
            BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(offset + 2), best.Color1);
            BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(offset + 4), best.Indices);
        }

        private readonly struct ColorSolution
        {
            public readonly ushort Color0;
            public readonly ushort Color1;
            public readonly uint Indices;
            public readonly long Error;

            public ColorSolution(ushort c0, ushort c1, uint indices, long error)
            {
                Color0 = c0;
                Color1 = c1;
                Indices = indices;
                Error = error;
            }
        }

        internal static (double A, double B) GetColorWeights(int index)
        {
            return index switch
            {
                0 => (1.0, 0.0),
                1 => (0.0, 1.0),
                2 => (2.0 / 3, 1.0 / 3),
                3 => (1.0 / 3, 2.0 / 3),
                _ => throw new ArgumentOutOfRangeException(nameof(index))
            };
        }
        private static ColorRgba32[] BuildFourColorPalette(ushort c0, ushort c1)
        {
            ColorRgba32 a = From565(c0);
            ColorRgba32 b = From565(c1);

            return new ColorRgba32[] { a, b,
                new ColorRgba32((byte)((2 * a.r + b.r) / 3), (byte)((2 * a.g + b.g) / 3), (byte)((2 * a.b + b.b) / 3), 255),
                new ColorRgba32((byte)((a.r + 2 * b.r) / 3), (byte)((a.g + 2 * b.g) / 3), (byte)((a.b + 2 * b.b) / 3), 255)
            };
        }
        private static (byte First, byte Second) SolveColorChannel(double rhs0, double rhs1, double aa, double ab, double bb, double determinant)
        {
            byte first = ClampByte((rhs0 * bb - rhs1 * ab) / determinant);
            byte second = ClampByte((rhs1 * aa - rhs0 * ab) / determinant);
            return (first, second);
        }
        private static void TryAlphaEndpoints(byte[] alphas, byte a0, byte a1, ref long bestError, ref byte best0, ref byte best1, ref ulong bestBits)
        {
            byte[] palette = BuildAlphaPalette(a0, a1);
            ulong bits = 0;
            long error = 0;

            for (int i = 0; i < 16; i++)
            {
                int bestIndex = 0;
                int minError = int.MaxValue;

                for (int j = 0; j < 8; j++)
                {
                    int delta = alphas[i] - palette[j];
                    int square = delta * delta;

                    if (square < minError)
                    {
                        minError = square;
                        bestIndex = j;
                    }
                }

                error += minError;
                bits |= (ulong)bestIndex << (3 * i);
            }

            if (error < bestError)
            {
                bestError = error;
                best0 = a0;
                best1 = a1;
                bestBits = bits;
            }
        }
        internal static ColorRgba32[,] PremultiplyRGB(ColorRgba32[,] block, byte[] alpha)
        {
            ColorRgba32[,] result = new ColorRgba32[4, 4];

            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    ColorRgba32 px = block[x, y];
                    int a = alpha[y * 4 + x];

                    result[x, y] = new ColorRgba32((byte)((px.r * a + 127) / 255), (byte)((px.g * a + 127) / 255), (byte)((px.b * a + 127) / 255), (byte)a);
                }
            }
            return result;
        }

        internal static void EncodeBC4(byte[] pixels, byte[] output, int offset, CompressionQuality quality)
        {
            if (pixels.Length != 16)
                throw new ArgumentException("Expected 16 channel values.", nameof(pixels));

            int level = quality switch
            {
                CompressionQuality.Fast => 0,
                CompressionQuality.Balanced => 1,
                CompressionQuality.BestQuality => 2,
                _ => throw new ArgumentOutOfRangeException(nameof(quality))
            };

            int min = 255;
            int max = 0;

            for (int i = 0; i < 16; i++)
            {
                min = Math.Min(min, pixels[i]);
                max = Math.Max(max, pixels[i]);
            }

            byte best0 = (byte)max;
            byte best1 = (byte)min;
            ulong bestIndices = 0;
            long bestError = long.MaxValue;


            int[] starts0 = level == 2 ? new[] { max, min, 255, max, 255, 0 } : new[] { max, min };
            int[] starts1 = level == 2 ? new[] { min, max, 0, 0, min, 255 } : new[] { min, max };

            for (int i = 0; i < starts0.Length; i++)
            {
                byte a0 = (byte)starts0[i];
                byte a1 = (byte)starts1[i];

                long error = EvaluateAlpha(pixels, a0, a1, out ulong indices);

                if (error < bestError)
                {
                    bestError = error;
                    best0 = a0;
                    best1 = a1;
                    bestIndices = indices;
                }
            }

            if (level != 0 && bestError != 0)
            {
                int[] steps = level == 2 ? new[] { 32, 16, 8, 4, 2, 1 } : new[] { 16, 8, 4, 2, 1 };

                int repeats = level == 2 ? 3 : 1;

                for (int sweep = 0; sweep < repeats; sweep++)
                {
                    foreach (int step in steps)
                    {
                        bool improved;

                        do
                        {
                            improved = false;

                            for (int endpoint = 0; endpoint < 2; endpoint++)
                            {
                                for (int sign = -1; sign <= 1; sign += 2)
                                {
                                    int a = best0;
                                    int b = best1;

                                    if (endpoint == 0)
                                        a = Math.Clamp(a + sign * step, 0, 255);
                                    else
                                        b = Math.Clamp(b + sign * step, 0, 255);

                                    if (a == best0 && b == best1)
                                        continue;

                                    long error = EvaluateAlpha(pixels, (byte)a, (byte)b, out ulong indices);

                                    if (error < bestError)
                                    {
                                        bestError = error;
                                        best0 = (byte)a;
                                        best1 = (byte)b;
                                        bestIndices = indices;
                                        improved = true;
                                    }
                                }
                            }
                        }
                        while (improved && bestError != 0);
                    }
                }
            }

            output[offset] = best0;
            output[offset + 1] = best1;

            for (int i = 0; i < 6; i++)
                output[offset + 2 + i] = (byte)(bestIndices >> (8 * i));
        }

        private static long EvaluateAlpha(byte[] pixels, byte a0, byte a1, out ulong indices)
        {
            byte[] palette = BuildAlphaPalette(a0, a1);

            long error = 0;
            indices = 0;

            for (int i = 0; i < 16; i++)
            {
                int best = 0;
                int bestError = int.MaxValue;

                for (int j = 0; j < 8; j++)
                {
                    int delta = pixels[i] - palette[j];
                    int candidate = delta * delta;

                    if (candidate < bestError)
                    {
                        bestError = candidate;
                        best = j;
                    }
                }

                indices |= (ulong)best << (3 * i);
                error += bestError;
            }

            return error;
        }
    }
}
