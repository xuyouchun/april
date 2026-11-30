/*
 *  System.dll
 *
 *  Deflate (RFC 1951): the decoder (Inflater) and the encoder (Deflater: the matches of LZ77 found by chains of a hash, the codes of Huffman: fixed
 *  or dynamic or none, whichever makes a block shorter). GZip (RFC 1952) and ZLib (RFC 1950) add their head and their checksum.
 *
 *  The data is in the memory: Inflater takes all the compressed bytes and gives all the others; the streams of DeflateStream, GZipStream and
 *  ZLibStream read the whole input when it is first needed, and write the whole output when they are closed.
 */

namespace IO.Compression;

using Collections;
using IO.Hashing;

////////// ////////// ////////// ////////// //////////

public class InvalidDataException : SystemException
{
    public InvalidDataException() : base("The data is not valid.")
    {
    }

    public InvalidDataException(String message) : base(message)
    {
    }
}

public enum CompressionMode
{
    Decompress = 0,
    Compress = 1
}

public enum CompressionLevel
{
    Optimal = 0,
    Fastest = 1,
    NoCompression = 2,
    SmallestSize = 3
}

////////// ////////// ////////// ////////// //////////

internal static class DeflateTables
{
    public static Int32[] LengthBase = new Int32[]
    {
        3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 15, 17, 19, 23, 27, 31, 35, 43, 51, 59, 67, 83, 99, 115, 131, 163, 195, 227, 258
    };

    public static Int32[] LengthExtra = new Int32[]
    {
        0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 0
    };

    public static Int32[] DistanceBase = new Int32[]
    {
        1, 2, 3, 4, 5, 7, 9, 13, 17, 25, 33, 49, 65, 97, 129, 193, 257, 385, 513, 769, 1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577
    };

    public static Int32[] DistanceExtra = new Int32[]
    {
        0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13
    };

    // The order of the lengths of the codes of the lengths in the head of a dynamic block.
    public static Int32[] CodeLengthOrder = new Int32[] { 16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15 };
}

////////// ////////// ////////// ////////// //////////

// A table of Huffman codes to decode: the count of the codes of each length, and the symbols in the order of their codes.
internal class HuffmanTable
{
    public Int32[] Count = new Int32[16];
    public Int32[] Symbol;

    // The table of the lengths (0 is a symbol that has no code). The result is 0 when the lengths are complete, a positive number when they
    // leave codes that are not used, a negative number when they are over-subscribed.
    public Int32 Build(Int32[] lengths, Int32 offset, Int32 n)
    {
        Symbol = new Int32[n];

        for (Int32 i = 0; i < 16; i++)
            Count[i] = 0;

        for (Int32 i = 0; i < n; i++)
            Count[lengths[offset + i]]++;

        if (Count[0] == n)
            return 0;

        Int32 left = 1;
        for (Int32 len = 1; len <= 15; len++)
        {
            left <<= 1;
            left -= Count[len];

            if (left < 0)
                return left;
        }

        Int32[] offsets = new Int32[16];
        for (Int32 len = 1; len < 15; len++)
            offsets[len + 1] = offsets[len] + Count[len];

        for (Int32 i = 0; i < n; i++)
        {
            Int32 length = lengths[offset + i];
            if (length != 0)
            {
                Symbol[offsets[length]] = i;
                offsets[length]++;
            }
        }

        return left;
    }
}

public class Inflater
{
    private UInt8[] __input;
    private Int32 __position;
    private Int32 __end;
    private UInt32 __bitBuffer;
    private Int32 __bitCount;

    private UInt8[] __output = new UInt8[4096];
    private Int32 __outputLength;

    private static HuffmanTable __fixedLiterals;
    private static HuffmanTable __fixedDistances;

    // The number of the bytes of the input that were used (after the last block).
    public Int32 Consumed => __position;

    // The data that the compressed bytes (from the offset) say; the bytes that follow the last block are not read.
    public static UInt8[] Inflate(UInt8[] compressed, Int32 offset, Int32 count, out Int32 used)
    {
        Inflater inflater = new Inflater();
        inflater.__input = compressed;
        inflater.__position = offset;
        inflater.__end = offset + count;

        inflater.__Run();

        used = inflater.__position - offset;

        UInt8[] result = new UInt8[inflater.__outputLength];
        Bytes.Copy(inflater.__output, 0, result, 0, inflater.__outputLength);
        return result;
    }

    public static UInt8[] Inflate(UInt8[] compressed)
    {
        Int32 used;
        return Inflate(compressed, 0, compressed.Length, out used);
    }

    private Int32 __Bits(Int32 need)
    {
        UInt32 value = __bitBuffer;

        while (__bitCount < need)
        {
            if (__position >= __end)
                throw new InvalidDataException("The compressed data ends too soon.");

            value = (UInt32)(value | ((UInt32)__input[__position] << __bitCount));
            __position++;
            __bitCount += 8;
        }

        __bitBuffer = (UInt32)(value >> need);
        __bitCount -= need;

        return (Int32)(value & ((1u << need) - 1));
    }

    private Void __Put(UInt8 value)
    {
        if (__outputLength == __output.Length)
        {
            UInt8[] bigger = new UInt8[__output.Length * 2];
            Bytes.Copy(__output, 0, bigger, 0, __outputLength);
            __output = bigger;
        }

        __output[__outputLength] = value;
        __outputLength++;
    }

    private Int32 __Decode(HuffmanTable table)
    {
        Int32 code = 0, first = 0, index = 0;

        for (Int32 len = 1; len <= 15; len++)
        {
            code |= __Bits(1);
            Int32 count = table.Count[len];

            if (code - count < first)
                return table.Symbol[index + (code - first)];

            index += count;
            first += count;
            first <<= 1;
            code <<= 1;
        }

        throw new InvalidDataException("A code of the compressed data is not valid.");
    }

    private Void __Run()
    {
        Boolean last;

        do
        {
            last = __Bits(1) != 0;
            Int32 type = __Bits(2);

            if (type == 0)
                __Stored();
            else if (type == 1)
                __Codes(__Fixed(true), __Fixed(false));
            else if (type == 2)
                __Dynamic();
            else
                throw new InvalidDataException("The type of a block of the compressed data is not valid.");
        }
        while (!last);

        // The bits that are left of the last byte are given up; the bytes that were read ahead are given back.
        __position -= __bitCount / 8;
        __bitCount = 0;
        __bitBuffer = 0;
    }

    private Void __Stored()
    {
        // The rest of the byte is dropped; the bytes that were read ahead are given back first.
        __position -= __bitCount / 8;
        __bitCount = 0;
        __bitBuffer = 0;

        if (__position + 4 > __end)
            throw new InvalidDataException("The compressed data ends too soon.");

        Int32 length = __input[__position] | (__input[__position + 1] << 8);
        Int32 inverse = __input[__position + 2] | (__input[__position + 3] << 8);
        __position += 4;

        if (length != (~inverse & 0xFFFF))
            throw new InvalidDataException("The length of a stored block is not valid.");

        if (__position + length > __end)
            throw new InvalidDataException("The compressed data ends too soon.");

        for (Int32 i = 0; i < length; i++)
            __Put(__input[__position + i]);

        __position += length;
    }

    private static HuffmanTable __Fixed(Boolean literals)
    {
        if (__fixedLiterals == null)
        {
            Int32[] lengths = new Int32[288];
            for (Int32 i = 0; i < 144; i++)
                lengths[i] = 8;

            for (Int32 i = 144; i < 256; i++)
                lengths[i] = 9;

            for (Int32 i = 256; i < 280; i++)
                lengths[i] = 7;

            for (Int32 i = 280; i < 288; i++)
                lengths[i] = 8;

            __fixedLiterals = new HuffmanTable();
            __fixedLiterals.Build(lengths, 0, 288);

            Int32[] distances = new Int32[30];
            for (Int32 i = 0; i < 30; i++)
                distances[i] = 5;

            __fixedDistances = new HuffmanTable();
            __fixedDistances.Build(distances, 0, 30);
        }

        return literals ? __fixedLiterals : __fixedDistances;
    }

    private Void __Dynamic()
    {
        Int32 literalCount = __Bits(5) + 257;
        Int32 distanceCount = __Bits(5) + 1;
        Int32 codeLengthCount = __Bits(4) + 4;

        if (literalCount > 286 || distanceCount > 30)
            throw new InvalidDataException("The head of a dynamic block is not valid.");

        Int32[] lengths = new Int32[320];
        for (Int32 i = 0; i < codeLengthCount; i++)
            lengths[DeflateTables.CodeLengthOrder[i]] = __Bits(3);

        HuffmanTable lengthTable = new HuffmanTable();
        if (lengthTable.Build(lengths, 0, 19) != 0)
            throw new InvalidDataException("The codes of the lengths are not complete.");

        Int32[] all = new Int32[literalCount + distanceCount];
        Int32 index = 0;

        while (index < literalCount + distanceCount)
        {
            Int32 symbol = __Decode(lengthTable);

            if (symbol < 16)
            {
                all[index] = symbol;
                index++;
            }
            else
            {
                Int32 previous = 0;
                Int32 repeat;

                if (symbol == 16)
                {
                    if (index == 0)
                        throw new InvalidDataException("A length is repeated before there is one.");

                    previous = all[index - 1];
                    repeat = 3 + __Bits(2);
                }
                else if (symbol == 17)
                {
                    repeat = 3 + __Bits(3);
                }
                else
                {
                    repeat = 11 + __Bits(7);
                }

                if (index + repeat > literalCount + distanceCount)
                    throw new InvalidDataException("The lengths of the codes are too many.");

                for (Int32 i = 0; i < repeat; i++)
                {
                    all[index] = previous;
                    index++;
                }
            }
        }

        if (all[256] == 0)
            throw new InvalidDataException("A block has no end code.");

        HuffmanTable literals = new HuffmanTable();
        Int32 r1 = literals.Build(all, 0, literalCount);
        if (r1 < 0 || (r1 > 0 && literalCount - literals.Count[0] != 1))
            throw new InvalidDataException("The codes of the literals are not valid.");

        HuffmanTable distances = new HuffmanTable();
        Int32 r2 = distances.Build(all, literalCount, distanceCount);
        if (r2 < 0 || (r2 > 0 && distanceCount - distances.Count[0] != 1))
            throw new InvalidDataException("The codes of the distances are not valid.");

        __Codes(literals, distances);
    }

    private Void __Codes(HuffmanTable literals, HuffmanTable distances)
    {
        while (true)
        {
            Int32 symbol = __Decode(literals);

            if (symbol < 256)
            {
                __Put((UInt8)symbol);
            }
            else if (symbol == 256)
            {
                return;
            }
            else
            {
                symbol -= 257;
                if (symbol >= 29)
                    throw new InvalidDataException("A length of the compressed data is not valid.");

                Int32 length = DeflateTables.LengthBase[symbol] + __Bits(DeflateTables.LengthExtra[symbol]);

                Int32 d = __Decode(distances);
                if (d >= 30)
                    throw new InvalidDataException("A distance of the compressed data is not valid.");

                Int32 distance = DeflateTables.DistanceBase[d] + __Bits(DeflateTables.DistanceExtra[d]);
                if (distance > __outputLength)
                    throw new InvalidDataException("A distance goes before the start of the data.");

                for (Int32 i = 0; i < length; i++)
                    __Put(__output[__outputLength - distance]);
            }
        }
    }
}

////////// ////////// ////////// ////////// //////////

// The writer of bits: the first bit is the least significant one of the byte.
internal class BitWriter
{
    private List<UInt8> __bytes = new List<UInt8>();
    private UInt32 __buffer;
    private Int32 __count;

    public Int32 BitLength => __bytes.Count * 8 + __count;

    public Void Write(Int32 value, Int32 bits)
    {
        __buffer = (UInt32)(__buffer | ((UInt32)value << __count));
        __count += bits;

        while (__count >= 8)
        {
            __bytes.Add((UInt8)(__buffer & 0xFF));
            __buffer = (UInt32)(__buffer >> 8);
            __count -= 8;
        }
    }

    // A code of Huffman goes with its first bit the most significant one: the bits are reversed.
    public Void WriteCode(Int32 code, Int32 length)
    {
        Int32 reversed = 0;
        for (Int32 i = 0; i < length; i++)
        {
            reversed = (reversed << 1) | (code & 1);
            code >>= 1;
        }

        Write(reversed, length);
    }

    public Void AlignToByte()
    {
        if (__count > 0)
            Write(0, 8 - __count);
    }

    public Void WriteByte(Int32 value)
    {
        __bytes.Add((UInt8)value);
    }

    public UInt8[] ToArray()
    {
        AlignToByte();
        return __bytes.ToArray();
    }
}

public class Deflater
{
    private static Int32 WindowSize => 32768;

    private static Int32 MinMatch => 3;

    private static Int32 MaxMatch => 258;

    private UInt8[] __data;
    private Int32 __length;
    private Int32 __chain;             // How many places of a chain are looked at.
    private Int32 __good;              // A match that long is good enough: the search stops.
    private Boolean __lazy;

    private Int32[] __head;
    private Int32[] __previous;

    // The symbols of the block that is made: a literal (distance 0) or a match (the length and the distance).
    private Int32[] __symbolLength = new Int32[16384];
    private Int32[] __symbolDistance = new Int32[16384];
    private Int32 __symbolCount;
    private Int32 __blockStart;        // The place in the data where the symbols of the block start.

    private BitWriter __writer = new BitWriter();

    // The compressed bytes of the data (only the blocks of deflate).
    public static UInt8[] Deflate(UInt8[] data, CompressionLevel level)
    {
        Deflater deflater = new Deflater();
        deflater.__Run(data, level);
        return deflater.__writer.ToArray();
    }

    public static UInt8[] Deflate(UInt8[] data) => Deflate(data, CompressionLevel.Optimal);

    private Void __Run(UInt8[] data, CompressionLevel level)
    {
        __data = data;
        __length = data.Length;

        if (level == CompressionLevel.NoCompression)
        {
            __WriteStoredBlocks(0, __length, true);
            return;
        }

        switch (level)
        {
            case CompressionLevel.Fastest:
                __chain = 4;
                __good = 16;
                __lazy = false;
                break;

            case CompressionLevel.SmallestSize:
                __chain = 512;
                __good = 258;
                __lazy = true;
                break;

            default:
                __chain = 48;
                __good = 64;
                __lazy = true;
                break;
        }

        __head = new Int32[65536];
        for (Int32 i = 0; i < __head.Length; i++)
            __head[i] = -1;

        __previous = new Int32[WindowSize];

        Int32 position = 0;
        __blockStart = 0;

        while (position < __length)
        {
            Int32 matchLength, matchDistance;
            __FindMatch(position, out matchLength, out matchDistance);

            // A lazy match: when the next place has a longer match, this one is a literal.
            if (__lazy && matchLength >= MinMatch && matchLength < __good && position + 1 < __length)
            {
                Int32 nextLength, nextDistance;
                __Insert(position);
                __FindMatch(position + 1, out nextLength, out nextDistance);

                if (nextLength > matchLength)
                {
                    __AddLiteral(__data[position]);
                    position++;
                    continue;
                }

                // The place is in the chains already.
                __AddMatch(matchLength, matchDistance);
                for (Int32 k = 1; k < matchLength; k++)
                    __Insert(position + k);

                position += matchLength;
            }
            else if (matchLength >= MinMatch)
            {
                __AddMatch(matchLength, matchDistance);
                for (Int32 k = 0; k < matchLength; k++)
                    __Insert(position + k);

                position += matchLength;
            }
            else
            {
                __AddLiteral(__data[position]);
                __Insert(position);
                position++;
            }

            if (__symbolCount >= __symbolLength.Length - 2)
                __FlushBlock(position, false);
        }

        __FlushBlock(position, true);
    }

    private Int32 __Hash(Int32 position)
    {
        return ((__data[position] << 8) ^ (__data[position + 1] << 4) ^ __data[position + 2]) & 0xFFFF;
    }

    private Void __Insert(Int32 position)
    {
        if (position + MinMatch > __length)
            return;

        Int32 h = __Hash(position);
        __previous[position & (WindowSize - 1)] = __head[h];
        __head[h] = position;
    }

    // The longest match for the place in the data that was before it (up to 32 KB), 0 when there is none.
    private Void __FindMatch(Int32 position, out Int32 bestLength, out Int32 bestDistance)
    {
        bestLength = 0;
        bestDistance = 0;

        if (position + MinMatch > __length)
            return;

        Int32 limit = __length - position < MaxMatch ? __length - position : MaxMatch;
        Int32 candidate = __head[__Hash(position)];
        Int32 tries = __chain;

        while (candidate >= 0 && position - candidate <= WindowSize && tries > 0)
        {
            if (candidate < position)
            {
                Int32 length = 0;
                while (length < limit && __data[candidate + length] == __data[position + length])
                    length++;

                if (length > bestLength)
                {
                    bestLength = length;
                    bestDistance = position - candidate;

                    if (length >= limit || length >= __good)
                        break;
                }
            }

            Int32 next = __previous[candidate & (WindowSize - 1)];
            if (next >= candidate)
                break;

            candidate = next;
            tries--;
        }
    }

    private Void __AddLiteral(UInt8 value)
    {
        __symbolLength[__symbolCount] = value;
        __symbolDistance[__symbolCount] = 0;
        __symbolCount++;
    }

    private Void __AddMatch(Int32 length, Int32 distance)
    {
        __symbolLength[__symbolCount] = length;
        __symbolDistance[__symbolCount] = distance;
        __symbolCount++;
    }

    // ---- The blocks

    private static Int32 __LengthSymbol(Int32 length)
    {
        Int32 k = 28;
        while (DeflateTables.LengthBase[k] > length)
            k--;

        return k;
    }

    private static Int32 __DistanceSymbol(Int32 distance)
    {
        Int32 k = 29;
        while (DeflateTables.DistanceBase[k] > distance)
            k--;

        return k;
    }

    // The block of the symbols that were collected: the shortest of the dynamic one, the fixed one and the stored one.
    private Void __FlushBlock(Int32 end, Boolean last)
    {
        Int32 rawLength = end - __blockStart;

        Int32[] literalFrequency = new Int32[286];
        Int32[] distanceFrequency = new Int32[30];

        for (Int32 i = 0; i < __symbolCount; i++)
        {
            if (__symbolDistance[i] == 0)
            {
                literalFrequency[__symbolLength[i]]++;
            }
            else
            {
                literalFrequency[257 + __LengthSymbol(__symbolLength[i])]++;
                distanceFrequency[__DistanceSymbol(__symbolDistance[i])]++;
            }
        }

        literalFrequency[256] = 1;

        Int32[] literalLengths = __CodeLengths(literalFrequency, 15);
        Int32[] distanceLengths = __CodeLengths(distanceFrequency, 15);

        // A table of distances that has no code at all has one of 1 bit, for the decoders that need a code.
        Int32 used = 0;
        for (Int32 i = 0; i < 30; i++)
            if (distanceLengths[i] != 0)
                used++;

        if (used == 0)
            distanceLengths[0] = 1;

        // The sizes in bits.
        Int32 dynamicBits = 3 + __HeadBits(literalLengths, distanceLengths) + __DataBits(literalLengths, distanceLengths);
        Int32 fixedBits = 3 + __DataBits(__FixedLiteralLengths(), __FixedDistanceLengths());
        Int32 storedBits = 3 + 32 + rawLength * 8 + 8 * ((rawLength + 65534) / 65535);

        if (rawLength == 0 && __symbolCount == 0)
        {
            // An empty block that ends the data.
            __writer.Write(last ? 1 : 0, 1);
            __writer.Write(1, 2);
            __writer.WriteCode(0, 7);
        }
        else if (storedBits <= dynamicBits && storedBits <= fixedBits)
        {
            __WriteStoredBlocks(__blockStart, rawLength, last);
        }
        else if (fixedBits <= dynamicBits)
        {
            __writer.Write(last ? 1 : 0, 1);
            __writer.Write(1, 2);
            __WriteSymbols(__FixedLiteralLengths(), __FixedDistanceLengths());
        }
        else
        {
            __writer.Write(last ? 1 : 0, 1);
            __writer.Write(2, 2);
            __WriteHead(literalLengths, distanceLengths);
            __WriteSymbols(literalLengths, distanceLengths);
        }

        __symbolCount = 0;
        __blockStart = end;
    }

    private Void __WriteStoredBlocks(Int32 start, Int32 count, Boolean last)
    {
        Int32 done = 0;

        do
        {
            Int32 n = count - done > 65535 ? 65535 : count - done;
            Boolean final = last && done + n == count;

            __writer.Write(final ? 1 : 0, 1);
            __writer.Write(0, 2);
            __writer.AlignToByte();
            __writer.WriteByte(n & 0xFF);
            __writer.WriteByte(n >> 8);
            __writer.WriteByte(~n & 0xFF);
            __writer.WriteByte((~n >> 8) & 0xFF);

            for (Int32 i = 0; i < n; i++)
                __writer.WriteByte(__data[start + done + i]);

            done += n;
        }
        while (done < count);
    }

    private static Int32[] __fixedLiteralLengths;
    private static Int32[] __fixedDistanceLengths;

    private static Int32[] __FixedLiteralLengths()
    {
        if (__fixedLiteralLengths == null)
        {
            Int32[] lengths = new Int32[288];
            for (Int32 i = 0; i < 144; i++)
                lengths[i] = 8;

            for (Int32 i = 144; i < 256; i++)
                lengths[i] = 9;

            for (Int32 i = 256; i < 280; i++)
                lengths[i] = 7;

            for (Int32 i = 280; i < 288; i++)
                lengths[i] = 8;

            __fixedLiteralLengths = lengths;
        }

        return __fixedLiteralLengths;
    }

    private static Int32[] __FixedDistanceLengths()
    {
        if (__fixedDistanceLengths == null)
        {
            Int32[] lengths = new Int32[30];
            for (Int32 i = 0; i < 30; i++)
                lengths[i] = 5;

            __fixedDistanceLengths = lengths;
        }

        return __fixedDistanceLengths;
    }

    // The bits of the symbols with these codes (with the extra bits and the end code).
    private Int32 __DataBits(Int32[] literalLengths, Int32[] distanceLengths)
    {
        Int32 bits = literalLengths[256];

        for (Int32 i = 0; i < __symbolCount; i++)
        {
            if (__symbolDistance[i] == 0)
            {
                bits += literalLengths[__symbolLength[i]];
            }
            else
            {
                Int32 ls = __LengthSymbol(__symbolLength[i]);
                Int32 ds = __DistanceSymbol(__symbolDistance[i]);
                bits += literalLengths[257 + ls] + DeflateTables.LengthExtra[ls] + distanceLengths[ds] + DeflateTables.DistanceExtra[ds];
            }
        }

        return bits;
    }

    private Void __WriteSymbols(Int32[] literalLengths, Int32[] distanceLengths)
    {
        Int32[] literalCodes = __Codes(literalLengths);
        Int32[] distanceCodes = __Codes(distanceLengths);

        for (Int32 i = 0; i < __symbolCount; i++)
        {
            if (__symbolDistance[i] == 0)
            {
                Int32 symbol = __symbolLength[i];
                __writer.WriteCode(literalCodes[symbol], literalLengths[symbol]);
            }
            else
            {
                Int32 ls = __LengthSymbol(__symbolLength[i]);
                __writer.WriteCode(literalCodes[257 + ls], literalLengths[257 + ls]);
                __writer.Write(__symbolLength[i] - DeflateTables.LengthBase[ls], DeflateTables.LengthExtra[ls]);

                Int32 ds = __DistanceSymbol(__symbolDistance[i]);
                __writer.WriteCode(distanceCodes[ds], distanceLengths[ds]);
                __writer.Write(__symbolDistance[i] - DeflateTables.DistanceBase[ds], DeflateTables.DistanceExtra[ds]);
            }
        }

        __writer.WriteCode(literalCodes[256], literalLengths[256]);
    }

    // The canonical codes of the lengths (RFC 1951, 3.2.2).
    private static Int32[] __Codes(Int32[] lengths)
    {
        Int32[] count = new Int32[16];
        for (Int32 i = 0; i < lengths.Length; i++)
            count[lengths[i]]++;

        count[0] = 0;
        Int32[] next = new Int32[16];
        Int32 code = 0;
        for (Int32 bits = 1; bits <= 15; bits++)
        {
            code = (code + count[bits - 1]) << 1;
            next[bits] = code;
        }

        Int32[] codes = new Int32[lengths.Length];
        for (Int32 i = 0; i < lengths.Length; i++)
        {
            if (lengths[i] != 0)
            {
                codes[i] = next[lengths[i]];
                next[lengths[i]]++;
            }
        }

        return codes;
    }

    // The lengths of the codes of Huffman for the frequencies, none longer than `limit` (the frequencies are halved until the longest code fits).
    private static Int32[] __CodeLengths(Int32[] frequency, Int32 limit)
    {
        Int32 n = frequency.Length;
        Int32[] f = new Int32[n];
        for (Int32 i = 0; i < n; i++)
            f[i] = frequency[i];

        while (true)
        {
            Int32[] lengths = __Huffman(f);
            Int32 longest = 0;
            for (Int32 i = 0; i < n; i++)
                if (lengths[i] > longest)
                    longest = lengths[i];

            if (longest <= limit)
                return lengths;

            for (Int32 i = 0; i < n; i++)
            {
                if (f[i] > 0)
                    f[i] = (f[i] + 1) / 2;
            }
        }
    }

    // The lengths of the codes of Huffman (a symbol that is alone has the length 1).
    private static Int32[] __Huffman(Int32[] frequency)
    {
        Int32 n = frequency.Length;
        Int32[] lengths = new Int32[n];

        // The nodes: the leaves, then the joined ones; the weights, and the parents.
        List<Int32> weight = new List<Int32>();
        List<Int32> parent = new List<Int32>();
        List<Int32> live = new List<Int32>();

        for (Int32 i = 0; i < n; i++)
        {
            weight.Add(frequency[i]);
            parent.Add(-1);

            if (frequency[i] > 0)
                live.Add(i);
        }

        if (live.Count == 0)
            return lengths;

        if (live.Count == 1)
        {
            lengths[live[0]] = 1;
            return lengths;
        }

        while (live.Count > 1)
        {
            // The two nodes that weigh the least.
            Int32 a = 0, b = 1;
            if (weight[live[b]] < weight[live[a]])
            {
                a = 1;
                b = 0;
            }

            for (Int32 k = 2; k < live.Count; k++)
            {
                Int32 w = weight[live[k]];
                if (w < weight[live[a]])
                {
                    b = a;
                    a = k;
                }
                else if (w < weight[live[b]])
                {
                    b = k;
                }
            }

            Int32 first = live[a], second = live[b];
            Int32 joined = weight.Count;
            weight.Add(weight[first] + weight[second]);
            parent.Add(-1);
            parent[first] = joined;
            parent[second] = joined;

            // The two are removed (the higher index first), the new one is added.
            Int32 high = a > b ? a : b, low = a > b ? b : a;
            live.RemoveAt(high);
            live.RemoveAt(low);
            live.Add(joined);
        }

        for (Int32 i = 0; i < n; i++)
        {
            if (frequency[i] == 0)
                continue;

            Int32 depth = 0;
            Int32 node = i;
            while (parent[node] >= 0)
            {
                node = parent[node];
                depth++;
            }

            lengths[i] = depth;
        }

        return lengths;
    }

    // ---- The head of a dynamic block

    // The lengths of the literals and the distances as the symbols of the codes of the lengths: {symbol, extra bits value}.
    private static List<Int32[]> __RunLength(Int32[] all)
    {
        Int32 total = all.Length;

        List<Int32[]> result = new List<Int32[]>();
        Int32 index = 0;

        while (index < total)
        {
            Int32 value = all[index];
            Int32 run = 1;
            while (index + run < total && all[index + run] == value)
                run++;

            if (value == 0 && run >= 3)
            {
                Int32 n = run > 138 ? 138 : run;
                if (n >= 11)
                    result.Add(new Int32[] { 18, n - 11 });
                else
                    result.Add(new Int32[] { 17, n - 3 });

                index += n;
            }
            else if (value != 0 && run >= 4)
            {
                result.Add(new Int32[] { value, 0 });
                Int32 n = run - 1 > 6 ? 6 : run - 1;
                result.Add(new Int32[] { 16, n - 3 });
                index += 1 + n;
            }
            else
            {
                result.Add(new Int32[] { value, 0 });
                index++;
            }
        }

        return result;
    }

    private Int32 __literalCount, __distanceCount;

    private Void __Counts(Int32[] literalLengths, Int32[] distanceLengths)
    {
        __literalCount = 286;
        while (__literalCount > 257 && literalLengths[__literalCount - 1] == 0)
            __literalCount--;

        __distanceCount = 30;
        while (__distanceCount > 1 && distanceLengths[__distanceCount - 1] == 0)
            __distanceCount--;
    }

    private Int32[] __Joined(Int32[] literalLengths, Int32[] distanceLengths)
    {
        Int32[] all = new Int32[__literalCount + __distanceCount];
        for (Int32 i = 0; i < __literalCount; i++)
            all[i] = literalLengths[i];

        for (Int32 i = 0; i < __distanceCount; i++)
            all[__literalCount + i] = distanceLengths[i];

        return all;
    }

    private Int32 __HeadBits(Int32[] literalLengths, Int32[] distanceLengths)
    {
        __Counts(literalLengths, distanceLengths);

        Int32[] all = __Joined(literalLengths, distanceLengths);
        List<Int32[]> symbols = __RunLength(all);

        Int32[] frequency = new Int32[19];
        for (Int32 i = 0; i < symbols.Count; i++)
            frequency[symbols[i][0]]++;

        Int32[] codeLengths = __CodeLengths(frequency, 7);

        Int32 count = 19;
        while (count > 4 && codeLengths[DeflateTables.CodeLengthOrder[count - 1]] == 0)
            count--;

        Int32 bits = 5 + 5 + 4 + count * 3;
        for (Int32 i = 0; i < symbols.Count; i++)
        {
            Int32 symbol = symbols[i][0];
            bits += codeLengths[symbol];

            if (symbol == 16)
                bits += 2;
            else if (symbol == 17)
                bits += 3;
            else if (symbol == 18)
                bits += 7;
        }

        return bits;
    }

    private Void __WriteHead(Int32[] literalLengths, Int32[] distanceLengths)
    {
        __Counts(literalLengths, distanceLengths);

        Int32[] all = __Joined(literalLengths, distanceLengths);
        List<Int32[]> symbols = __RunLength(all);

        Int32[] frequency = new Int32[19];
        for (Int32 i = 0; i < symbols.Count; i++)
            frequency[symbols[i][0]]++;

        Int32[] codeLengths = __CodeLengths(frequency, 7);
        Int32[] codes = __Codes(codeLengths);

        Int32 count = 19;
        while (count > 4 && codeLengths[DeflateTables.CodeLengthOrder[count - 1]] == 0)
            count--;

        __writer.Write(__literalCount - 257, 5);
        __writer.Write(__distanceCount - 1, 5);
        __writer.Write(count - 4, 4);

        for (Int32 i = 0; i < count; i++)
            __writer.Write(codeLengths[DeflateTables.CodeLengthOrder[i]], 3);

        for (Int32 i = 0; i < symbols.Count; i++)
        {
            Int32 symbol = symbols[i][0];
            __writer.WriteCode(codes[symbol], codeLengths[symbol]);

            if (symbol == 16)
                __writer.Write(symbols[i][1], 2);
            else if (symbol == 17)
                __writer.Write(symbols[i][1], 3);
            else if (symbol == 18)
                __writer.Write(symbols[i][1], 7);
        }
    }
}
