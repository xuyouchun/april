/*
 *  System.dll
 *
 *  StreamReader, StreamWriter: the text of a stream.
 */

using Text;
using Threading.Tasks;

namespace IO;

////////// ////////// ////////// ////////// //////////

// Reads the text of a stream. A stream of UTF-8 (the default) is read in chunks as the text is asked: a line is given when its end has come, so
// a pipe or a socket can be read while the other side still writes (a character that is made of many bytes is never cut: the bytes that are not a
// whole character wait for the next chunk). The other encodings are read when the first read is made (all the bytes that are left are decoded
// at once). A Unicode mark at the beginning is not part of the text.
public class StreamReader : TextReader
{
    private Stream __stream;
    private Encoding __encoding;
    private String __text = "";
    private Int32 __position;
    private Boolean __eof;
    private Boolean __incremental;
    private Boolean __started;
    private UInt8[] __rest = new UInt8[0];

    public StreamReader(Stream stream) : this(stream, Encoding.UTF8)
    {
    }

    public StreamReader(Stream stream, Encoding encoding)
    {
        __stream = stream;
        __encoding = encoding;
        __incremental = encoding is UTF8Encoding;
    }

    public StreamReader(String path) : this(new FileStream(path, FileMode.Open, FileAccess.Read), Encoding.UTF8)
    {
    }

    // Whether all the text was read.
    public Boolean EndOfStream
    {
        get
        {
            __Need(1);
            return __position >= __text.Length;
        }
    }

    // The next character, -1 at the end.
    public override Int32 Read()
    {
        __Need(1);
        return __Next();
    }

    // The next character that is not read, -1 at the end.
    public override Int32 Peek()
    {
        __Need(1);
        return __position >= __text.Length? -1 : (Int32)__text[__position];
    }

    // The next line without its end (\n or \r\n), null at the end.
    public override String? ReadLine()
    {
        while (!__HasLine() && !__eof)
            __Fill();

        return __Line();
    }

    // All the text that is left.
    public override String ReadToEnd()
    {
        while (!__eof)
            __Fill();

        return __Rest();
    }

    public Task<String?> ReadLineAsync()
    {
        while (!__HasLine() && !__eof)
            await __FillAsync();

        return __Line();
    }

    public Task<String> ReadToEndAsync()
    {
        while (!__eof)
            await __FillAsync();

        return __Rest();
    }

    public override Void Close()
    {
        __stream.Close();
    }

    // At least `count` characters are in the text that is not read, or the end of the stream has come.
    private Void __Need(Int32 count)
    {
        while (__text.Length - __position < count && !__eof)
            __Fill();
    }

    private Int32 __Next()
    {
        if (__position >= __text.Length)
            return -1;

        Int32 c = (Int32)__text[__position];
        __position = __position + 1;

        return c;
    }

    // Whether the text that is not read has a whole line: its end is there and it is not a \r that may be followed by a \n that is not yet read.
    private Boolean __HasLine()
    {
        for (Int32 k = __position; k < __text.Length; k++)
        {
            Char c = __text[k];
            if (c == '\n')
                return true;

            if (c == '\r')
                return k + 1 < __text.Length;
        }

        return false;
    }

    private String? __Line()
    {
        String text = __text;
        if (__position >= text.Length)
            return null;

        Int32 end = __position;
        while (end < text.Length && text[end] != '\n' && text[end] != '\r')
            end = end + 1;

        String line = text.Substring(__position, end - __position);

        if (end < text.Length && text[end] == '\r' && end + 1 < text.Length && text[end + 1] == '\n')
            end = end + 1;

        __position = end < text.Length ? end + 1 : end;
        return line;
    }

    private String __Rest()
    {
        String rest = __text.Substring(__position, __text.Length - __position);
        __position = __text.Length;

        return rest;
    }

    // Reads the next chunk of the stream (the whole stream for the encodings that are not UTF-8).
    private Void __Fill()
    {
        if (__eof)
            return;

        if (!__incremental)
        {
            MemoryStream bytes = new MemoryStream();
            __stream.CopyTo(bytes);

            __Decode(bytes.ToArray(), true);
            return;
        }

        UInt8[] chunk = new UInt8[4096];
        Int32 n = __stream.Read(chunk, 0, chunk.Length);

        __Take(chunk, n);
    }

    private Task __FillAsync()
    {
        if (__eof)
            return;

        if (!__incremental)
        {
            MemoryStream bytes = new MemoryStream();
            await __stream.CopyToAsync(bytes);

            __Decode(bytes.ToArray(), true);
            return;
        }

        UInt8[] chunk = new UInt8[4096];
        Int32 n = await __stream.ReadAsync(chunk, 0, chunk.Length);

        __Take(chunk, n);
    }

    // The bytes that were read: they are decoded with the ones that were left.
    private Void __Take(UInt8[] chunk, Int32 n)
    {
        if (n <= 0)
        {
            // The end: the bytes that are not a whole character are decoded as they are (the characters of replacement).
            __Decode(__rest, true);
            __rest = new UInt8[0];
            return;
        }

        UInt8[] data = new UInt8[__rest.Length + n];
        for (Int32 k = 0; k < __rest.Length; k++)
            data[k] = __rest[k];

        for (Int32 k = 0; k < n; k++)
            data[__rest.Length + k] = chunk[k];

        // The mark of UTF-16 or UTF-32 at the beginning of a text that is read as UTF-8: the text is in that encoding, and it is read to its end.
        if (!__started && __encoding is UTF8Encoding)
        {
            Encoding? marked = __MarkedEncoding(data, out Int32 markLength);
            if (marked != null)
            {
                MemoryStream all = new MemoryStream();
                all.Write(data, markLength, data.Length - markLength);
                __stream.CopyTo(all);

                __encoding = marked;
                __incremental = false;
                __started = true;
                __rest = new UInt8[0];

                __Decode(all.ToArray(), true);
                return;
            }
        }

        // The last whole character: a sequence of UTF-8 that is not finished waits for the next bytes.
        Int32 keep = __IncompleteTail(data);
        UInt8[] whole = new UInt8[data.Length - keep];
        for (Int32 k = 0; k < whole.Length; k++)
            whole[k] = data[k];

        __rest = new UInt8[keep];
        for (Int32 k = 0; k < keep; k++)
            __rest[k] = data[whole.Length + k];

        __Decode(whole, false);
    }

    // The encoding that the byte order mark at the beginning of the data tells (UTF-16, UTF-32), null if it is not one of them; length is the size of the mark.
    private static Encoding? __MarkedEncoding(UInt8[] data, out Int32 length)
    {
        length = 0;

        if (data.Length >= 4 && data[0] == 255 && data[1] == 254 && data[2] == 0 && data[3] == 0)
        {
            length = 4;
            return new UTF32Encoding(false);
        }

        if (data.Length >= 2 && data[0] == 255 && data[1] == 254)
        {
            length = 2;
            return new UnicodeEncoding(false);
        }

        if (data.Length >= 2 && data[0] == 254 && data[1] == 255)
        {
            length = 2;
            return new UnicodeEncoding(true);
        }

        return null;
    }

    // The number of bytes at the end that start a sequence of UTF-8 that is not complete.
    private static Int32 __IncompleteTail(UInt8[] data)
    {
        Int32 n = data.Length;

        // A sequence is at most 4 bytes: look at the last 3 for its first byte.
        for (Int32 back = 1; back <= 3 && back <= n; back++)
        {
            Int32 b = (Int32)data[n - back];

            if (b >= 128 && b < 192)
                continue;                   // a byte of the middle

            Int32 length = b >= 240? 4 : (b >= 224? 3 : (b >= 192? 2 : 1));
            return back < length? back : 0;
        }

        return 0;
    }

    private Void __Decode(UInt8[] data, Boolean end)
    {
        Int32 start = 0;

        // The mark of UTF-8 (EF BB BF) at the beginning of the stream.
        if (!__started && data.Length > 0)
        {
            if (data.Length >= 3 && data[0] == 239 && data[1] == 187 && data[2] == 191)
                start = 3;

            __started = true;
        }

        String decoded = __encoding.GetString(data, start, data.Length - start);

        if (__position >= __text.Length)
            __text = decoded;
        else
            __text = __text.Substring(__position) + decoded;

        __position = 0;

        if (end)
            __eof = true;
    }
}

////////// ////////// ////////// ////////// //////////

// Writes text to a stream: the text is kept until Flush (or Close), when it is encoded and written.
public class StreamWriter : TextWriter
{
    private Stream __stream;
    private Encoding __encoding;
    private StringBuilder __buffer = new StringBuilder();
    private Boolean __autoFlush;

    public StreamWriter(Stream stream) : this(stream, Encoding.UTF8)
    {
    }

    public StreamWriter(Stream stream, Encoding encoding)
    {
        __stream = stream;
        __encoding = encoding;
    }

    public StreamWriter(String path) : this(new FileStream(path, FileMode.Create, FileAccess.Write), Encoding.UTF8)
    {
    }

    public StreamWriter(String path, Boolean append)
        : this(new FileStream(path, append ? FileMode.Append : FileMode.Create, FileAccess.Write), Encoding.UTF8)
    {
    }

    // Flush after each Write.
    public Boolean AutoFlush
    {
        get { return __autoFlush; }
        set { __autoFlush = value; }
    }

    public override Void Write(String? value)
    {
        if (value != null)
            __buffer.Append(value);

        if (__autoFlush)
            Flush();
    }

    public override Void WriteLine(String? value)
    {
        __buffer.Append(value == null ? "" : value);
        __buffer.Append("\n");

        if (__autoFlush)
            Flush();
    }

    // Encodes the text that was written and writes it to the stream.
    public override Void Flush()
    {
        if (__buffer.Length > 0)
        {
            UInt8[] bytes = __encoding.GetBytes(__buffer.ToString());
            __buffer.Clear();

            __stream.Write(bytes, 0, bytes.Length);
        }

        __stream.Flush();
    }

    public Task WriteAsync(String? value)
    {
        if (value != null)
            __buffer.Append(value);

        await FlushAsync();
    }

    public Task WriteLineAsync(String? value)
    {
        __buffer.Append(value == null ? "" : value);
        __buffer.Append("\n");

        await FlushAsync();
    }

    public Task FlushAsync()
    {
        if (__buffer.Length > 0)
        {
            UInt8[] bytes = __encoding.GetBytes(__buffer.ToString());
            __buffer.Clear();

            await __stream.WriteAsync(bytes, 0, bytes.Length);
        }

        await __stream.FlushAsync();
    }

    public override Void Close()
    {
        Flush();
        __stream.Close();
    }
}
