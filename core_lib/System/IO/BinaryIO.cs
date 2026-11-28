/*
 *  System.dll
 *
 *  BinaryWriter and BinaryReader: the values of the types as bytes in a stream (the numbers are little endian; a string has the count of
 *  its bytes before it, in the 7 bit form that has the bit 7 set when a byte follows, and the bytes of UTF-8), FileInfo and
 *  DirectoryInfo: a path as an object.
 */

using Text;

namespace IO;

////////// ////////// ////////// ////////// //////////

public class BinaryWriter : IDisposable
{
    public BinaryWriter(Stream output)
    {
        if (output == null || !output.CanWrite)
            throw new ArgumentException();

        __stream = output;
    }

    public Stream BaseStream => __stream;

    public Void Write(Boolean value) => __stream.WriteByte(value? (UInt8)1 : (UInt8)0);

    public Void Write(UInt8 value) => __stream.WriteByte(value);

    public Void Write(Int8 value) => __stream.WriteByte((UInt8)value);

    public Void Write(Int16 value) => __Bytes(BitConverter.GetBytes(value));

    public Void Write(UInt16 value) => __Bytes(BitConverter.GetBytes(value));

    public Void Write(Int32 value) => __Bytes(BitConverter.GetBytes(value));

    public Void Write(UInt32 value) => __Bytes(BitConverter.GetBytes(value));

    public Void Write(Int64 value) => __Bytes(BitConverter.GetBytes(value));

    public Void Write(UInt64 value) => __Bytes(BitConverter.GetBytes(value));

    public Void Write(Single value) => __Bytes(BitConverter.GetBytes(value));

    public Void Write(Double value) => __Bytes(BitConverter.GetBytes(value));

    public Void Write(Char value) => __Bytes(BitConverter.GetBytes(value));

    public Void Write(UInt8[] buffer) => __stream.Write(buffer, 0, buffer.Length);

    public Void Write(UInt8[] buffer, Int32 index, Int32 count) => __stream.Write(buffer, index, count);

    // The count of the bytes of UTF-8, and the bytes.
    public Void Write(String value)
    {
        UInt8[] bytes = Encoding.UTF8.GetBytes(value);
        UInt32 n = (UInt32)bytes.Length;

        while (n >= 128)
        {
            __stream.WriteByte((UInt8)((n & 127) | 128));
            n = n >> 7;
        }

        __stream.WriteByte((UInt8)n);
        __stream.Write(bytes, 0, bytes.Length);
    }

    public Void Flush() => __stream.Flush();

    public Void Close() => __stream.Close();

    public Void Dispose()
    {
        Close();
    }

    private Void __Bytes(UInt8[] bytes) => __stream.Write(bytes, 0, bytes.Length);

    private Stream __stream;
}

////////// ////////// ////////// ////////// //////////

// Reads what BinaryWriter wrote; an EndOfStreamException when the stream ends before the value.
public class BinaryReader : IDisposable
{
    public BinaryReader(Stream input)
    {
        if (input == null || !input.CanRead)
            throw new ArgumentException();

        __stream = input;
    }

    public Stream BaseStream => __stream;

    public Boolean ReadBoolean() => ReadByte() != 0;

    public UInt8 ReadByte()
    {
        Int32 b = __stream.ReadByte();
        if (b < 0)
            throw new EndOfStreamException();

        return (UInt8)b;
    }

    public Int8 ReadSByte() => (Int8)ReadByte();

    public Int16 ReadInt16() => BitConverter.ToInt16(ReadBytes(2), 0);

    public UInt16 ReadUInt16() => BitConverter.ToUInt16(ReadBytes(2), 0);

    public Int32 ReadInt32() => BitConverter.ToInt32(ReadBytes(4), 0);

    public UInt32 ReadUInt32() => BitConverter.ToUInt32(ReadBytes(4), 0);

    public Int64 ReadInt64() => BitConverter.ToInt64(ReadBytes(8), 0);

    public UInt64 ReadUInt64() => BitConverter.ToUInt64(ReadBytes(8), 0);

    public Single ReadSingle() => BitConverter.ToSingle(ReadBytes(4), 0);

    public Double ReadDouble() => BitConverter.ToDouble(ReadBytes(8), 0);

    public Char ReadChar() => BitConverter.ToChar(ReadBytes(2), 0);

    // The count of bytes (fewer at the end of the stream).
    public UInt8[] ReadBytes(Int32 count)
    {
        if (count < 0)
            throw new OutOfRangeException();

        UInt8[] buffer = new UInt8[count];
        Int32 n = 0;

        while (n < count)
        {
            Int32 read = __stream.Read(buffer, n, count - n);
            if (read <= 0)
                break;

            n += read;
        }

        if (n == count)
            return buffer;

        // The stream ended: the bytes of a number are not all there.
        if (__strict)
            throw new EndOfStreamException();

        UInt8[] shorter = new UInt8[n];
        for (Int32 k = 0; k < n; k++)
            shorter[k] = buffer[k];

        return shorter;
    }

    public String ReadString()
    {
        UInt32 length = 0;
        Int32 shift = 0;

        while (true)
        {
            UInt8 b = ReadByte();
            length = length | ((UInt32)(b & 127) << shift);

            if ((b & 128) == 0)
                break;

            shift += 7;
            if (shift > 28)
                throw new FormatException();
        }

        UInt8[] bytes = ReadBytes((Int32)length);
        if (bytes.Length != (Int32)length)
            throw new EndOfStreamException();

        return Encoding.UTF8.GetString(bytes, 0, bytes.Length);
    }

    // The next byte that is not read: -1 at the end (the stream must seek).
    public Int32 PeekChar()
    {
        if (!__stream.CanSeek)
            return -1;

        Int32 b = __stream.ReadByte();
        if (b >= 0)
            __stream.Position = __stream.Position - 1;

        return b;
    }

    public Void Close() => __stream.Close();

    public Void Dispose()
    {
        Close();
    }

    private Stream __stream;
    private Boolean __strict = true;
}

////////// ////////// ////////// ////////// //////////

// A file as an object: the path, and what the system knows about it.
public class FileInfo
{
    public FileInfo(String path)
    {
        if (path == null || path.Length == 0)
            throw new ArgumentException();

        __path = path;
    }

    public String FullName => Path.GetFullPath(__path);

    public String Name => Path.GetFileName(__path);

    public String Extension => Path.GetExtension(__path);

    public String? DirectoryName => Path.GetDirectoryName(FullName);

    public DirectoryInfo? Directory
    {
        get
        {
            String? name = DirectoryName;
            return name == null? null : new DirectoryInfo(name);
        }
    }

    public Boolean Exists => File.Exists(__path);

    // The size in bytes (FileNotFoundException if there is no file).
    public Int64 Length
    {
        get
        {
            Int64 size = Internal.File_Size(__path);
            if (size < 0)
                throw new FileNotFoundException("could not find the file '" + __path + "'");

            return size;
        }
    }

    public DateTime LastWriteTimeUtc => File.GetLastWriteTimeUtc(__path);

    public FileStream Open(FileMode mode) => File.Open(__path, mode);

    public FileStream OpenRead() => File.OpenRead(__path);

    public FileStream OpenWrite() => File.OpenWrite(__path);

    public FileStream Create() => File.Create(__path);

    public StreamReader OpenText() => new StreamReader(__path);

    public StreamWriter CreateText() => new StreamWriter(__path);

    public StreamWriter AppendText() => new StreamWriter(__path, true);

    public Void Delete() => File.Delete(__path);

    public FileInfo CopyTo(String destination) => CopyTo(destination, false);

    public FileInfo CopyTo(String destination, Boolean overwrite)
    {
        File.Copy(__path, destination, overwrite);
        return new FileInfo(destination);
    }

    public Void MoveTo(String destination)
    {
        File.Move(__path, destination);
        __path = destination;
    }

    public String ToString() => __path;

    private String __path;
}

// A directory as an object.
public class DirectoryInfo
{
    public DirectoryInfo(String path)
    {
        if (path == null || path.Length == 0)
            throw new ArgumentException();

        __path = path;
    }

    public String FullName => Path.GetFullPath(__path);

    public String Name => Path.GetFileName(FullName.TrimEnd(new Char[] { '/', '\\' }));

    public DirectoryInfo? Parent
    {
        get
        {
            String? name = Path.GetDirectoryName(FullName.TrimEnd(new Char[] { '/', '\\' }));
            return name == null || name.Length == 0? null : new DirectoryInfo(name);
        }
    }

    public Boolean Exists => IO.Directory.Exists(__path);

    public Void Create() => IO.Directory.CreateDirectory(__path);

    public Void Delete() => IO.Directory.Delete(__path);

    public Void Delete(Boolean recursive) => IO.Directory.Delete(__path, recursive);

    public FileInfo[] GetFiles()
    {
        String[] paths = IO.Directory.GetFiles(__path);
        FileInfo[] files = new FileInfo[paths.Length];

        for (Int32 k = 0; k < paths.Length; k++)
            files[k] = new FileInfo(paths[k]);

        return files;
    }

    public DirectoryInfo[] GetDirectories()
    {
        String[] paths = IO.Directory.GetDirectories(__path);
        DirectoryInfo[] directories = new DirectoryInfo[paths.Length];

        for (Int32 k = 0; k < paths.Length; k++)
            directories[k] = new DirectoryInfo(paths[k]);

        return directories;
    }

    public String ToString() => __path;

    private String __path;
}
