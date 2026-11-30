/*
 *  System.dll
 *
 *  DeflateStream (raw deflate), GZipStream (RFC 1952: the head, the data, the CRC-32 and the size) and ZLibStream (RFC 1950: the head, the data,
 *  Adler-32): a stream of the compressed bytes that is read (CompressionMode.Decompress), or a stream that is written and gives its compressed bytes
 *  to the stream under it when it is closed (CompressionMode.Compress). The names and the members are those of .NET (System.IO.Compression).
 *
 *  The whole input is read when the first byte is asked, and the whole output is written when the stream is closed (Flush does not write): the data is in
 *  the memory.
 */

namespace IO.Compression;

using Collections;
using IO.Hashing;

////////// ////////// ////////// ////////// //////////

// The base of the three streams: the format tells the head and the checksum (0 deflate, 1 gzip, 2 zlib).
public abstract class CompressionStream : Stream
{
    private Stream __inner;
    private CompressionMode __mode;
    private Boolean __leaveOpen;
    private CompressionLevel __level;
    private Int32 __format;
    private Boolean __closed;

    private UInt8[]? __decoded;
    private Int32 __position;
    private List<UInt8> __pending = new List<UInt8>();

    internal CompressionStream(Stream stream, CompressionMode mode, Boolean leaveOpen, CompressionLevel level, Int32 format)
    {
        if (stream == null)
            throw new NullReferenceException();

        if (mode == CompressionMode.Decompress && !stream.CanRead)
            throw new ArgumentException("The stream cannot be read.");

        if (mode == CompressionMode.Compress && !stream.CanWrite)
            throw new ArgumentException("The stream cannot be written.");

        __inner = stream;
        __mode = mode;
        __leaveOpen = leaveOpen;
        __level = level;
        __format = format;
    }

    public Stream BaseStream => __inner;

    public override Boolean CanRead => !__closed && __mode == CompressionMode.Decompress;

    public override Boolean CanWrite => !__closed && __mode == CompressionMode.Compress;

    public override Boolean CanSeek => false;

    public override Int64 Length
    {
        get { throw new NotSupportedException("a compressed stream has no length"); }
    }

    public override Int64 Position
    {
        get { throw new NotSupportedException("a compressed stream has no position"); }
        set { throw new NotSupportedException("a compressed stream has no position"); }
    }

    public override Int64 Seek(Int64 offset, SeekOrigin origin)
    {
        throw new NotSupportedException("a compressed stream cannot seek");
    }

    public override Void SetLength(Int64 value)
    {
        throw new NotSupportedException("a compressed stream has no length");
    }

    // ---- Reading

    public override Int32 Read(UInt8[] buffer, Int32 offset, Int32 count)
    {
        if (__closed)
            throw new ObjectDisposedException("the stream is closed");

        if (__mode != CompressionMode.Decompress)
            throw new NotSupportedException("the stream is for compressing");

        if (offset < 0 || count < 0 || offset + count > buffer.Length)
            throw new OutOfRangeException();

        if (__decoded == null)
            __decoded = __Decode(__ReadAll());

        Int32 n = __decoded.Length - __position;
        if (n > count)
            n = count;

        if (n <= 0)
            return 0;

        Bytes.Copy(__decoded, __position, buffer, offset, n);
        __position += n;
        return n;
    }

    private UInt8[] __ReadAll()
    {
        List<UInt8> all = new List<UInt8>();
        UInt8[] chunk = new UInt8[8192];

        while (true)
        {
            Int32 n = __inner.Read(chunk, 0, chunk.Length);
            if (n <= 0)
                break;

            for (Int32 i = 0; i < n; i++)
                all.Add(chunk[i]);
        }

        return all.ToArray();
    }

    private UInt8[] __Decode(UInt8[] data)
    {
        if (__format == 0)
            return Inflater.Inflate(data);

        if (__format == 2)
            return __DecodeZLib(data);

        // GZip: the members one after the other.
        List<UInt8> result = new List<UInt8>();
        Int32 offset = 0;

        while (offset < data.Length)
        {
            if (data.Length - offset < 18)
                throw new InvalidDataException("The head of the GZip data is cut.");

            UInt8[] member = __DecodeGZipMember(data, ref offset);
            for (Int32 i = 0; i < member.Length; i++)
                result.Add(member[i]);
        }

        return result.ToArray();
    }

    private static UInt8[] __DecodeGZipMember(UInt8[] data, ref Int32 offset)
    {
        if (data[offset] != 0x1F || data[offset + 1] != 0x8B)
            throw new InvalidDataException("The magic number of GZip is not there.");

        if (data[offset + 2] != 8)
            throw new InvalidDataException("The method of compression of GZip is not deflate.");

        Int32 flags = data[offset + 3];
        Int32 p = offset + 10;

        if ((flags & 4) != 0)
        {
            Int32 extra = data[p] | (data[p + 1] << 8);
            p += 2 + extra;
        }

        if ((flags & 8) != 0)
        {
            while (data[p] != 0)
                p++;

            p++;
        }

        if ((flags & 16) != 0)
        {
            while (data[p] != 0)
                p++;

            p++;
        }

        if ((flags & 2) != 0)
            p += 2;

        Int32 used;
        UInt8[] decoded = Inflater.Inflate(data, p, data.Length - p, out used);
        p += used;

        if (p + 8 > data.Length)
            throw new InvalidDataException("The trailer of the GZip data is cut.");

        UInt32 crc = (UInt32)((UInt32)data[p] | ((UInt32)data[p + 1] << 8) | ((UInt32)data[p + 2] << 16) | ((UInt32)data[p + 3] << 24));
        UInt32 size = (UInt32)((UInt32)data[p + 4] | ((UInt32)data[p + 5] << 8) | ((UInt32)data[p + 6] << 16) | ((UInt32)data[p + 7] << 24));

        if (crc != Crc32.HashToUInt32(decoded))
            throw new InvalidDataException("The CRC of the GZip data is not the right one.");

        if (size != (UInt32)decoded.Length)
            throw new InvalidDataException("The size of the GZip data is not the right one.");

        offset = p + 8;
        return decoded;
    }

    private static UInt8[] __DecodeZLib(UInt8[] data)
    {
        if (data.Length < 6)
            throw new InvalidDataException("The ZLib data is cut.");

        Int32 cmf = data[0], flg = data[1];
        if ((cmf & 0x0F) != 8 || ((cmf << 8) | flg) % 31 != 0)
            throw new InvalidDataException("The head of the ZLib data is not valid.");

        Int32 p = 2;
        if ((flg & 0x20) != 0)
            throw new InvalidDataException("A dictionary of ZLib is not supported.");

        Int32 used;
        UInt8[] decoded = Inflater.Inflate(data, p, data.Length - p, out used);
        p += used;

        if (p + 4 > data.Length)
            throw new InvalidDataException("The trailer of the ZLib data is cut.");

        UInt32 adler = (UInt32)(((UInt32)data[p] << 24) | ((UInt32)data[p + 1] << 16) | ((UInt32)data[p + 2] << 8) | (UInt32)data[p + 3]);
        if (adler != Adler32.HashToUInt32(decoded))
            throw new InvalidDataException("The checksum of the ZLib data is not the right one.");

        return decoded;
    }

    // ---- Writing

    public override Void Write(UInt8[] buffer, Int32 offset, Int32 count)
    {
        if (__closed)
            throw new ObjectDisposedException("the stream is closed");

        if (__mode != CompressionMode.Compress)
            throw new NotSupportedException("the stream is for decompressing");

        if (offset < 0 || count < 0 || offset + count > buffer.Length)
            throw new OutOfRangeException();

        for (Int32 i = 0; i < count; i++)
            __pending.Add(buffer[offset + i]);
    }

    public override Void Flush()
    {
        // The compressed bytes are written when the stream is closed.
    }

    public override Void Close()
    {
        if (__closed)
            return;

        if (__mode == CompressionMode.Compress)
        {
            UInt8[] data = __pending.ToArray();
            UInt8[] body = Deflater.Deflate(data, __level);

            if (__format == 1)
            {
                UInt32 crc = Crc32.HashToUInt32(data);
                UInt8[] head = new UInt8[] { 0x1F, 0x8B, 8, 0, 0, 0, 0, 0, 0, 0xFF };
                __inner.Write(head, 0, head.Length);
                __inner.Write(body, 0, body.Length);

                UInt8[] trailer = new UInt8[8];
                for (Int32 k = 0; k < 4; k++)
                {
                    trailer[k] = (UInt8)((crc >> (8 * k)) & 0xFF);
                    trailer[4 + k] = (UInt8)(((UInt32)data.Length >> (8 * k)) & 0xFF);
                }

                __inner.Write(trailer, 0, 8);
            }
            else if (__format == 2)
            {
                UInt32 adler = Adler32.HashToUInt32(data);
                Int32 level = __level == CompressionLevel.Fastest ? 0x01 : __level == CompressionLevel.SmallestSize ? 0xDA : 0x9C;
                UInt8[] head = new UInt8[] { 0x78, (UInt8)level };
                __inner.Write(head, 0, 2);
                __inner.Write(body, 0, body.Length);

                UInt8[] trailer = new UInt8[] { (UInt8)(adler >> 24), (UInt8)(adler >> 16), (UInt8)(adler >> 8), (UInt8)adler };
                __inner.Write(trailer, 0, 4);
            }
            else
            {
                __inner.Write(body, 0, body.Length);
            }

            __inner.Flush();
        }

        __closed = true;

        if (!__leaveOpen)
            __inner.Close();
    }
}

public class DeflateStream : CompressionStream
{
    public DeflateStream(Stream stream, CompressionMode mode) : base(stream, mode, false, CompressionLevel.Optimal, 0)
    {
    }

    public DeflateStream(Stream stream, CompressionMode mode, Boolean leaveOpen) : base(stream, mode, leaveOpen, CompressionLevel.Optimal, 0)
    {
    }

    public DeflateStream(Stream stream, CompressionLevel compressionLevel) : base(stream, CompressionMode.Compress, false, compressionLevel, 0)
    {
    }

    public DeflateStream(Stream stream, CompressionLevel compressionLevel, Boolean leaveOpen) : base(stream, CompressionMode.Compress, leaveOpen, compressionLevel, 0)
    {
    }
}

public class GZipStream : CompressionStream
{
    public GZipStream(Stream stream, CompressionMode mode) : base(stream, mode, false, CompressionLevel.Optimal, 1)
    {
    }

    public GZipStream(Stream stream, CompressionMode mode, Boolean leaveOpen) : base(stream, mode, leaveOpen, CompressionLevel.Optimal, 1)
    {
    }

    public GZipStream(Stream stream, CompressionLevel compressionLevel) : base(stream, CompressionMode.Compress, false, compressionLevel, 1)
    {
    }

    public GZipStream(Stream stream, CompressionLevel compressionLevel, Boolean leaveOpen) : base(stream, CompressionMode.Compress, leaveOpen, compressionLevel, 1)
    {
    }
}

public class ZLibStream : CompressionStream
{
    public ZLibStream(Stream stream, CompressionMode mode) : base(stream, mode, false, CompressionLevel.Optimal, 2)
    {
    }

    public ZLibStream(Stream stream, CompressionMode mode, Boolean leaveOpen) : base(stream, mode, leaveOpen, CompressionLevel.Optimal, 2)
    {
    }

    public ZLibStream(Stream stream, CompressionLevel compressionLevel) : base(stream, CompressionMode.Compress, false, compressionLevel, 2)
    {
    }

    public ZLibStream(Stream stream, CompressionLevel compressionLevel, Boolean leaveOpen) : base(stream, CompressionMode.Compress, leaveOpen, compressionLevel, 2)
    {
    }
}
