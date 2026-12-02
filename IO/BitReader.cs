// BC7 encoding implementation.
//
// Based in part on BCnEncoder.NET by Nomi Lakkala.
// Original project: https://github.com/Nominom/BCnEncoder.NET
//
// Original code licensed under the MIT License.
// See THIRD_PARTY_NOTICES.md for copyright and license details.
//
// Modified and integrated into ChihiroImage.

using System.Buffers.Binary;

namespace ChihiroImage.Stream;

struct BitReader
{
    ulong _lo;
    ulong _hi;

    BitReader(ulong lo, ulong hi)
    {
        _lo = lo;
        _hi = hi;
    }

    internal static BitReader From(ReadOnlySpan<byte> array)
    {
        var lo = BinaryPrimitives.ReadUInt64LittleEndian(array);
        var hi = BinaryPrimitives.ReadUInt64LittleEndian(array[8..]);
        return new BitReader(lo, hi);
    }

    internal long Get64(int count)
    {
        var bits = _lo & ((1UL << count) - 1);
        _lo = (_lo >> count) | (_hi << (64 - count));
        _hi = (_hi >> count);
        return (long)bits;
    }
    internal static BitReader From(byte[] array)
    {
        if (array.Length < 16) throw new ArgumentException("The array must be at least 16 bytes.", nameof(array));

        var lo = BinaryPrimitives.ReadUInt64LittleEndian(array.AsSpan(0, 8));
        var hi = BinaryPrimitives.ReadUInt64LittleEndian(array.AsSpan(8, 8));
        return new BitReader(lo, hi);
    }
    internal int Get(int count)
    {
        return (int)Get64(count);
    }
    internal int Get1()
    {
        return Get(1);
    }
}

