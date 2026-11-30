/*
 *  System.dll
 *
 *  BufferedStream: a stream that holds the bytes of another one in a buffer, so that many small reads and writes are a few big ones of
 *  the stream under it. The buffer is either for reading (the bytes that were read and not asked for yet) or for writing (the bytes that
 *  were written and not given to the stream under it yet): a read after a write gives the written bytes first, a write after a read goes
 *  back to the place that the reader is at.
 */

namespace IO;

////////// ////////// ////////// ////////// //////////

public class BufferedStream : Stream
{
    private Stream __stream;
    private UInt8[] __buffer;
    private Int32 __readPosition;      // The next byte of the buffer that is read.
    private Int32 __readLength;        // The bytes of the buffer that have been read from the stream under.
    private Int32 __writeLength;       // The bytes of the buffer that are written and not given to the stream under.
    private Boolean __closed;

    public BufferedStream(Stream stream) : this(stream, 4096)
    {
    }

    public BufferedStream(Stream stream, Int32 bufferSize)
    {
        if (stream == null)
            throw new NullReferenceException();

        if (bufferSize <= 0)
            throw new OutOfRangeException("The size of the buffer must be more than 0.");

        __stream = stream;
        __buffer = new UInt8[bufferSize];
    }

    // The stream that the buffer is for.
    public Stream UnderlyingStream => __stream;

    public Int32 BufferSize => __buffer.Length;

    public override Boolean CanRead => !__closed && __stream.CanRead;

    public override Boolean CanWrite => !__closed && __stream.CanWrite;

    public override Boolean CanSeek => !__closed && __stream.CanSeek;

    public override Int64 Length
    {
        get
        {
            __CheckOpen();
            __FlushWrite();
            return __stream.Length;
        }
    }

    public override Int64 Position
    {
        get
        {
            __CheckOpen();
            if (!__stream.CanSeek)
                throw new NotSupportedException();

            return __stream.Position - (__readLength - __readPosition) + __writeLength;
        }

        set
        {
            Seek(value, SeekOrigin.Begin);
        }
    }

    public override Int32 Read(UInt8[] buffer, Int32 offset, Int32 count)
    {
        __CheckOpen();

        if (offset < 0 || count < 0 || offset + count > buffer.Length)
            throw new OutOfRangeException();

        __FlushWrite();

        Int32 total = 0;

        // The bytes that are in the buffer.
        Int32 available = __readLength - __readPosition;
        if (available > 0)
        {
            Int32 n = available < count ? available : count;
            Bytes.Copy(__buffer, __readPosition, buffer, offset, n);
            __readPosition += n;
            total = n;

            if (total == count)
                return total;

            offset += n;
            count -= n;
        }

        // A read that is as big as the buffer goes to the stream under it.
        if (count >= __buffer.Length)
            return total + __stream.Read(buffer, offset, count);

        __readPosition = 0;
        __readLength = __stream.Read(__buffer, 0, __buffer.Length);

        Int32 got = __readLength < count ? __readLength : count;
        Bytes.Copy(__buffer, 0, buffer, offset, got);
        __readPosition = got;

        return total + got;
    }

    public override Void Write(UInt8[] buffer, Int32 offset, Int32 count)
    {
        __CheckOpen();

        if (offset < 0 || count < 0 || offset + count > buffer.Length)
            throw new OutOfRangeException();

        // The bytes that were read and not asked for are given up: the writer is at the place that the reader is.
        __DiscardRead();

        while (count > 0)
        {
            // A write that is as big as the buffer, and the buffer is empty, goes to the stream under it.
            if (__writeLength == 0 && count >= __buffer.Length)
            {
                __stream.Write(buffer, offset, count);
                return;
            }

            Int32 room = __buffer.Length - __writeLength;
            Int32 n = room < count ? room : count;

            Bytes.Copy(buffer, offset, __buffer, __writeLength, n);
            __writeLength += n;
            offset += n;
            count -= n;

            if (__writeLength == __buffer.Length)
                __FlushWrite();
        }
    }

    public override Void Flush()
    {
        __CheckOpen();
        __FlushWrite();
        __stream.Flush();
    }

    public override Int64 Seek(Int64 offset, SeekOrigin origin)
    {
        __CheckOpen();
        if (!__stream.CanSeek)
            throw new NotSupportedException();

        __FlushWrite();

        // The place that the stream under it is at is after the bytes that were read ahead.
        if (origin == SeekOrigin.Current)
            offset -= __readLength - __readPosition;

        __readPosition = 0;
        __readLength = 0;

        return __stream.Seek(offset, origin);
    }

    public override Void SetLength(Int64 value)
    {
        __CheckOpen();
        __FlushWrite();
        __DiscardRead();
        __stream.SetLength(value);
    }

    public override Void Close()
    {
        if (__closed)
            return;

        __FlushWrite();
        __closed = true;
        __stream.Close();
    }

    // The bytes that are written are given to the stream under it.
    private Void __FlushWrite()
    {
        if (__writeLength > 0)
        {
            Int32 length = __writeLength;
            __writeLength = 0;
            __stream.Write(__buffer, 0, length);
        }
    }

    // The bytes that were read ahead are given up, and the stream under it goes back to the place that the reader is at.
    private Void __DiscardRead()
    {
        Int32 ahead = __readLength - __readPosition;
        __readPosition = 0;
        __readLength = 0;

        if (ahead > 0 && __stream.CanSeek)
            __stream.Seek(-ahead, SeekOrigin.Current);
    }

    private Void __CheckOpen()
    {
        if (__closed)
            throw new ObjectDisposedException("the stream is closed");
    }
}
