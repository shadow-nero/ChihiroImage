// BC7 encoding implementation.
//
// Based in part on BCnEncoder.NET by Nomi Lakkala.
// Original project: https://github.com/Nominom/BCnEncoder.NET
//
// Original code licensed under the MIT License.
// See THIRD_PARTY_NOTICES.md for copyright and license details.
//
// Modified and integrated into ChihiroImage.

using System;

namespace ChihiroImage;

internal static class BC7Encoder
{
    private static readonly int[] W2 = { 0, 21, 43, 64 };
    private static readonly int[] W3 = { 0, 9, 18, 27, 37, 46, 55, 64 };
    private static readonly int[] W4 = { 0, 4, 9, 13, 17, 21, 26, 30, 34, 38, 43, 47, 51, 55, 60, 64 };

    public static byte[] Encode(byte[] rgba, int width, int height, int qualityLevel = 1)
    {
        if (rgba == null) throw new ArgumentNullException(nameof(rgba));
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (rgba.Length != checked(checked(width * height) * 4))
            throw new ArgumentException("Expected tightly packed RGBA8888 input.", nameof(rgba));

        int blocksX = (width + 3) / 4, blocksY = (height + 3) / 4;
        byte[] output = new byte[checked(checked(blocksX * blocksY) * 16)];
        byte[] pixels = new byte[64];
        byte[] candidate = new byte[16], best = new byte[16];
        int offset = 0;

        // 0 = fast (mode 6), 1 = balanced (modes 5/6), 2 = best (modes 4/5/6).
        int level = Math.Max(0, Math.Min(2, qualityLevel));
        int iterations = level == 0 ? 2 : level == 1 ? 5 : 10;

        for (int by = 0; by < blocksY; by++)
        for (int bx = 0; bx < blocksX; bx++)
        {
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
            {
                int px = Math.Min(width - 1, bx * 4 + x);
                int py = Math.Min(height - 1, by * 4 + y);
                Buffer.BlockCopy(rgba, (py * width + px) * 4, pixels, (y * 4 + x) * 4, 4);
            }

            double bestError = EncodeMode6(pixels, best, iterations);
            if (level >= 1)
            {
                double error = EncodeSeparate(pixels, candidate, 5, iterations);
                if (error < bestError) { bestError = error; Buffer.BlockCopy(candidate, 0, best, 0, 16); }
            }
            if (level >= 2)
            {
                double error = EncodeSeparate(pixels, candidate, 4, iterations);
                if (error < bestError) { bestError = error; Buffer.BlockCopy(candidate, 0, best, 0, 16); }
            }
            Buffer.BlockCopy(best, 0, output, offset, 16);
            offset += 16;
        }
        return output;
    }

    private static double EncodeMode6(byte[] pixels, byte[] output, int iterations)
    {
        double[] e0 = new double[4], e1 = new double[4];
        byte[] q0 = new byte[4], q1 = new byte[4];
        int[] index = new int[16];
        InitEndpoints(pixels, 0, 4, e0, e1);

        for (int pass = 0; pass < iterations; pass++)
        {
            QuantizeMode6(e0, q0, out _);
            QuantizeMode6(e1, q1, out _);
            Assign(pixels, 0, 4, q0, q1, index, W4);
            Refine(pixels, 0, 4, index, W4, e0, e1);
        }
        QuantizeMode6(e0, q0, out int p0);
        QuantizeMode6(e1, q1, out int p1);
        Assign(pixels, 0, 4, q0, q1, index, W4);

        // BC7 fix-up: anchor pixel 0 has one fewer index bit.
        if (index[0] >= 8)
        {
            Swap(q0, q1, 4);
            (p0, p1) = (p1, p0);
            for (int i = 0; i < 16; i++) index[i] = 15 - index[i];
        }

        Array.Clear(output, 0, 16);
        int bit = 0;
        Write(output, ref bit, 1u << 6, 7);
        for (int c = 0; c < 4; c++)
        {
            Write(output, ref bit, (uint)(q0[c] >> 1), 7);
            Write(output, ref bit, (uint)(q1[c] >> 1), 7);
        }
        Write(output, ref bit, (uint)p0, 1);
        Write(output, ref bit, (uint)p1, 1);
        WriteIndices(output, ref bit, index, 4);
        if (bit != 128) throw new InvalidOperationException("Mode 6 bit count is not 128.");
        return Error(pixels, 0, 4, q0, q1, index, W4);
    }

    private static double EncodeSeparate(byte[] pixels, byte[] output, int mode, int iterations)
    {
        // Mode 4: RGB=5 bits, A=6 bits, color indices=2 bits, alpha indices=3 bits.
        // Mode 5: RGB=7 bits, A=8 bits, color indices=2 bits, alpha indices=2 bits.
        // Rotation 0, mode-4 index selection 0.
        int colorBits = mode == 4 ? 5 : 7;
        int alphaBits = mode == 4 ? 6 : 8;
        int[] alphaWeights = mode == 4 ? W3 : W2;
        double[] c0 = new double[4], c1 = new double[4];
        byte[] q0 = new byte[4], q1 = new byte[4];
        int[] ci = new int[16], ai = new int[16];
        InitEndpoints(pixels, 0, 3, c0, c1);
        InitEndpoints(pixels, 3, 1, c0, c1);

        for (int pass = 0; pass < iterations; pass++)
        {
            for (int c = 0; c < 3; c++)
            {
                q0[c] = Quantize(c0[c], colorBits);
                q1[c] = Quantize(c1[c], colorBits);
            }
            q0[3] = Quantize(c0[3], alphaBits);
            q1[3] = Quantize(c1[3], alphaBits);
            Assign(pixels, 0, 3, q0, q1, ci, W2);
            Assign(pixels, 3, 1, q0, q1, ai, alphaWeights);
            Refine(pixels, 0, 3, ci, W2, c0, c1);
            Refine(pixels, 3, 1, ai, alphaWeights, c0, c1);
        }

        for (int c = 0; c < 3; c++)
        {
            q0[c] = Quantize(c0[c], colorBits);
            q1[c] = Quantize(c1[c], colorBits);
        }
        q0[3] = Quantize(c0[3], alphaBits);
        q1[3] = Quantize(c1[3], alphaBits);
        Assign(pixels, 0, 3, q0, q1, ci, W2);
        Assign(pixels, 3, 1, q0, q1, ai, alphaWeights);

        // Color and alpha streams independently reverse their respective endpoints.
        if (ci[0] >= 2)
        {
            Swap(q0, q1, 3);
            for (int i = 0; i < 16; i++) ci[i] = 3 - ci[i];
        }
        if (ai[0] >= (alphaWeights.Length / 2))
        {
            (q0[3], q1[3]) = (q1[3], q0[3]);
            for (int i = 0; i < 16; i++) ai[i] = alphaWeights.Length - 1 - ai[i];
        }

        Array.Clear(output, 0, 16);
        int bit = 0;
        Write(output, ref bit, 1u << mode, mode + 1);
        Write(output, ref bit, 0, 2); // component rotation = 0
        if (mode == 4) Write(output, ref bit, 0, 1); // idxMode = 0
        for (int c = 0; c < 3; c++)
        {
            Write(output, ref bit, (uint)Pack(q0[c], colorBits), colorBits);
            Write(output, ref bit, (uint)Pack(q1[c], colorBits), colorBits);
        }
        Write(output, ref bit, (uint)Pack(q0[3], alphaBits), alphaBits);
        Write(output, ref bit, (uint)Pack(q1[3], alphaBits), alphaBits);
        WriteIndices(output, ref bit, ci, 2);
        WriteIndices(output, ref bit, ai, mode == 4 ? 3 : 2);
        if (bit != 128) throw new InvalidOperationException("Separate mode bit count is not 128.");

        return Error(pixels, 0, 3, q0, q1, ci, W2)
             + Error(pixels, 3, 1, q0, q1, ai, alphaWeights);
    }

    private static void InitEndpoints(byte[] p, int first, int count, double[] e0, double[] e1)
    {
        for (int c = first; c < first + count; c++)
        {
            int min = 255, max = 0;
            for (int i = 0; i < 16; i++)
            {
                int v = p[i * 4 + c];
                if (v < min) min = v;
                if (v > max) max = v;
            }
            e0[c] = min;
            e1[c] = max;
        }
    }

    private static void QuantizeMode6(double[] endpoint, byte[] result, out int pbit)
    {
        double best = double.MaxValue;
        pbit = 0;
        for (int p = 0; p <= 1; p++)
        {
            double error = 0;
            byte[] trial = new byte[4];
            for (int c = 0; c < 4; c++)
            {
                int v = Clamp((int)Math.Round((endpoint[c] - p) / 2.0), 0, 127);
                trial[c] = (byte)((v << 1) | p);
                double d = endpoint[c] - trial[c];
                error += d * d;
            }
            if (error < best)
            {
                best = error;
                pbit = p;
                Buffer.BlockCopy(trial, 0, result, 0, 4);
            }
        }
    }

    private static byte Quantize(double value, int bits)
    {
        int limit = (1 << bits) - 1;
        int target = Clamp((int)Math.Round(value), 0, 255);
        int bestPacked = 0, bestDistance = int.MaxValue;
        for (int p = 0; p <= limit; p++)
        {
            int candidate = Expand(p, bits);
            int d = Math.Abs(target - candidate);
            if (d < bestDistance) { bestDistance = d; bestPacked = p; }
        }
        return (byte)Expand(bestPacked, bits);
    }

    private static int Pack(byte expanded, int bits)
    {
        if (bits == 8) return expanded;
        int limit = (1 << bits) - 1;
        int best = 0, distance = int.MaxValue;
        for (int p = 0; p <= limit; p++)
        {
            int d = Math.Abs(expanded - Expand(p, bits));
            if (d < distance) { distance = d; best = p; }
        }
        return best;
    }

    private static int Expand(int v, int bits)
    {
        if (bits == 8) return v;
        int result = v << (8 - bits);
        return result | (v >> (2 * bits - 8)); // BC7 bit replication for 5/6/7 bits
    }

    private static void Assign(byte[] p, int first, int count, byte[] e0, byte[] e1,
        int[] indices, int[] weights)
    {
        for (int i = 0; i < 16; i++)
        {
            int bestIndex = 0;
            double bestError = double.MaxValue;
            for (int idx = 0; idx < weights.Length; idx++)
            {
                double err = 0;
                int w = weights[idx];
                for (int c = first; c < first + count; c++)
                {
                    int reconstructed = ((64 - w) * e0[c] + w * e1[c] + 32) >> 6;
                    int d = p[i * 4 + c] - reconstructed;
                    err += d * d;
                }
                if (err < bestError) { bestError = err; bestIndex = idx; }
            }
            indices[i] = bestIndex;
        }
    }

    private static double Error(byte[] p, int first, int count, byte[] e0, byte[] e1,
        int[] indices, int[] weights)
    {
        double error = 0;
        for (int i = 0; i < 16; i++)
        {
            int w = weights[indices[i]];
            for (int c = first; c < first + count; c++)
            {
                int decoded = ((64 - w) * e0[c] + w * e1[c] + 32) >> 6;
                int d = p[i * 4 + c] - decoded;
                error += d * d;
            }
        }
        return error;
    }

    private static void Refine(byte[] p, int first, int count, int[] indices,
        int[] weights, double[] e0, double[] e1)
    {
        double aa = 0, ab = 0, bb = 0;
        for (int i = 0; i < 16; i++)
        {
            double b = weights[indices[i]] / 64.0, a = 1 - b;
            aa += a * a;
            ab += a * b;
            bb += b * b;
        }
        double determinant = aa * bb - ab * ab;
        if (Math.Abs(determinant) < 1e-10) return;
        for (int c = first; c < first + count; c++)
        {
            double ap = 0, bp = 0;
            for (int i = 0; i < 16; i++)
            {
                double b = weights[indices[i]] / 64.0, a = 1 - b;
                ap += a * p[i * 4 + c];
                bp += b * p[i * 4 + c];
            }
            e0[c] = Math.Max(0, Math.Min(255, (ap * bb - bp * ab) / determinant));
            e1[c] = Math.Max(0, Math.Min(255, (bp * aa - ap * ab) / determinant));
        }
    }

    private static void Swap(byte[] a, byte[] b, int count)
    {
        for (int c = 0; c < count; c++) (a[c], b[c]) = (b[c], a[c]);
    }

    private static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;

    private static void WriteIndices(byte[] block, ref int bit, int[] indices, int bitsPerIndex)
    {
        for (int i = 0; i < 16; i++)
            Write(block, ref bit, (uint)indices[i], i == 0 ? bitsPerIndex - 1 : bitsPerIndex);
    }

    private static void Write(byte[] block, ref int bit, uint value, int count)
    {
        if (bit + count > 128) throw new InvalidOperationException("BC7 block overflow.");
        for (int i = 0; i < count; i++)
            if (((value >> i) & 1u) != 0)
                block[(bit + i) >> 3] |= (byte)(1 << ((bit + i) & 7));
        bit += count;
    }
}
