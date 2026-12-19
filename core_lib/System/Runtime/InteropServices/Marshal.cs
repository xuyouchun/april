/*
 *  System.dll
 *
 *  Marshal: the memory that is not collected (AllocHGlobal), the reading and writing of values in it, the copy between it and the arrays,
 *  and the text of the strings in it (UTF-8, UTF-16, ANSI: it is UTF-8 too).
 *
 *  The pointers are Ptr and Ptr<T> (there is no IntPtr). The delegates are not made function pointers (GetFunctionPointerForDelegate), and there
 *  are no attributes of the marshaling of the structs; a struct is read and written through a pointer to it (Ptr<T>.Value), and there are no
 *  StructureToPtr and PtrToStructure (the value that a pointer to a generic param points to is not supported).
 */

using Text;

namespace Runtime.InteropServices;

////////// ////////// ////////// ////////// //////////

public static partial class Marshal
{
    // The size of a character of the strings that are in the memory as UTF-16.
    public static Int32 SystemDefaultCharSize => 2;

    // The memory of the bytes (not cleared); an OutOfMemoryException when there is not enough. FreeHGlobal gives it back.
    public static Ptr AllocHGlobal(Int32 size) => AllocHGlobal((Int64)size);

    public static Ptr AllocHGlobal(Int64 size)
    {
        if (size < 0)
            throw new OutOfRangeException();

        Ptr ptr = NativeMemory.Alloc(size == 0? 1 : size);
        if (ptr.IsNull)
            throw new InvalidOperationException("there is not enough memory");

        return ptr;
    }

    public static Void FreeHGlobal(Ptr ptr) => NativeMemory.Free(ptr);

    public static Ptr AllocCoTaskMem(Int32 size) => AllocHGlobal((Int64)size);

    public static Void FreeCoTaskMem(Ptr ptr) => NativeMemory.Free(ptr);

    // The size of a value of the type in the memory (a struct has the layout of the language: the fields in order, aligned).
    public static Int32 SizeOf<T>() where T : unmanaged => (Int32)NativeMemory.SizeOf<T>();

    ////////// ////////// ////////// ////////// //////////
    // Reading and writing (the offset is in bytes)

    public static UInt8 ReadByte(Ptr ptr, Int32 offset) => ((Ptr<UInt8>)(ptr + (Int64)offset)).Value;

    public static Int16 ReadInt16(Ptr ptr, Int32 offset) => ((Ptr<Int16>)(ptr + (Int64)offset)).Value;

    public static Int32 ReadInt32(Ptr ptr, Int32 offset) => ((Ptr<Int32>)(ptr + (Int64)offset)).Value;

    public static Int64 ReadInt64(Ptr ptr, Int32 offset) => ((Ptr<Int64>)(ptr + (Int64)offset)).Value;

    public static Ptr ReadPtr(Ptr ptr, Int32 offset) => Ptr.FromInt64(ReadInt64(ptr, offset));

    public static UInt8 ReadByte(Ptr ptr) => ReadByte(ptr, 0);

    public static Int16 ReadInt16(Ptr ptr) => ReadInt16(ptr, 0);

    public static Int32 ReadInt32(Ptr ptr) => ReadInt32(ptr, 0);

    public static Int64 ReadInt64(Ptr ptr) => ReadInt64(ptr, 0);

    public static Void WriteByte(Ptr ptr, Int32 offset, UInt8 value)
    {
        ((Ptr<UInt8>)(ptr + (Int64)offset)).Value = value;
    }

    public static Void WriteInt16(Ptr ptr, Int32 offset, Int16 value)
    {
        ((Ptr<Int16>)(ptr + (Int64)offset)).Value = value;
    }

    public static Void WriteInt32(Ptr ptr, Int32 offset, Int32 value)
    {
        ((Ptr<Int32>)(ptr + (Int64)offset)).Value = value;
    }

    public static Void WriteInt64(Ptr ptr, Int32 offset, Int64 value)
    {
        ((Ptr<Int64>)(ptr + (Int64)offset)).Value = value;
    }

    public static Void WritePtr(Ptr ptr, Int32 offset, Ptr value) => WriteInt64(ptr, offset, value.ToInt64());

    public static Void WriteByte(Ptr ptr, UInt8 value) => WriteByte(ptr, 0, value);

    public static Void WriteInt16(Ptr ptr, Int16 value) => WriteInt16(ptr, 0, value);

    public static Void WriteInt32(Ptr ptr, Int32 value) => WriteInt32(ptr, 0, value);

    public static Void WriteInt64(Ptr ptr, Int64 value) => WriteInt64(ptr, 0, value);

    ////////// ////////// ////////// ////////// //////////
    // Copy between the memory and the arrays

    public static Void Copy(UInt8[] source, Int32 startIndex, Ptr destination, Int32 length)
    {
        __CheckRange(source.Length, startIndex, length);
        if (length > 0)
            NativeMemory.Copy(destination, Ptr.AddressOf<UInt8>(source, startIndex).ToPtr(), (Int64)length);
    }

    public static Void Copy(Ptr source, UInt8[] destination, Int32 startIndex, Int32 length)
    {
        __CheckRange(destination.Length, startIndex, length);
        if (length > 0)
            NativeMemory.Copy(Ptr.AddressOf<UInt8>(destination, startIndex).ToPtr(), source, (Int64)length);
    }

    public static Void Copy(Int16[] source, Int32 startIndex, Ptr destination, Int32 length)
    {
        __CheckRange(source.Length, startIndex, length);
        if (length > 0)
            NativeMemory.Copy(destination, Ptr.AddressOf<Int16>(source, startIndex).ToPtr(), (Int64)length * 2);
    }

    public static Void Copy(Ptr source, Int16[] destination, Int32 startIndex, Int32 length)
    {
        __CheckRange(destination.Length, startIndex, length);
        if (length > 0)
            NativeMemory.Copy(Ptr.AddressOf<Int16>(destination, startIndex).ToPtr(), source, (Int64)length * 2);
    }

    public static Void Copy(Int32[] source, Int32 startIndex, Ptr destination, Int32 length)
    {
        __CheckRange(source.Length, startIndex, length);
        if (length > 0)
            NativeMemory.Copy(destination, Ptr.AddressOf<Int32>(source, startIndex).ToPtr(), (Int64)length * 4);
    }

    public static Void Copy(Ptr source, Int32[] destination, Int32 startIndex, Int32 length)
    {
        __CheckRange(destination.Length, startIndex, length);
        if (length > 0)
            NativeMemory.Copy(Ptr.AddressOf<Int32>(destination, startIndex).ToPtr(), source, (Int64)length * 4);
    }

    public static Void Copy(Int64[] source, Int32 startIndex, Ptr destination, Int32 length)
    {
        __CheckRange(source.Length, startIndex, length);
        if (length > 0)
            NativeMemory.Copy(destination, Ptr.AddressOf<Int64>(source, startIndex).ToPtr(), (Int64)length * 8);
    }

    public static Void Copy(Ptr source, Int64[] destination, Int32 startIndex, Int32 length)
    {
        __CheckRange(destination.Length, startIndex, length);
        if (length > 0)
            NativeMemory.Copy(Ptr.AddressOf<Int64>(destination, startIndex).ToPtr(), source, (Int64)length * 8);
    }

    public static Void Copy(Double[] source, Int32 startIndex, Ptr destination, Int32 length)
    {
        __CheckRange(source.Length, startIndex, length);
        if (length > 0)
            NativeMemory.Copy(destination, Ptr.AddressOf<Double>(source, startIndex).ToPtr(), (Int64)length * 8);
    }

    public static Void Copy(Ptr source, Double[] destination, Int32 startIndex, Int32 length)
    {
        __CheckRange(destination.Length, startIndex, length);
        if (length > 0)
            NativeMemory.Copy(Ptr.AddressOf<Double>(destination, startIndex).ToPtr(), source, (Int64)length * 8);
    }

    public static Void Copy(Char[] source, Int32 startIndex, Ptr destination, Int32 length)
    {
        __CheckRange(source.Length, startIndex, length);
        if (length > 0)
            NativeMemory.Copy(destination, Ptr.AddressOf<Char>(source, startIndex).ToPtr(), (Int64)length * 2);
    }

    public static Void Copy(Ptr source, Char[] destination, Int32 startIndex, Int32 length)
    {
        __CheckRange(destination.Length, startIndex, length);
        if (length > 0)
            NativeMemory.Copy(Ptr.AddressOf<Char>(destination, startIndex).ToPtr(), source, (Int64)length * 2);
    }

    private static Void __CheckRange(Int32 arrayLength, Int32 startIndex, Int32 length)
    {
        if (startIndex < 0 || length < 0 || startIndex > arrayLength || length > arrayLength - startIndex)
            throw new OutOfRangeException();
    }

    ////////// ////////// ////////// ////////// //////////
    // Strings

    // The string in the memory as UTF-8 with a 0 at the end (StringToHGlobalAnsi is the same: the system uses UTF-8). Give it back with FreeHGlobal.
    public static Ptr StringToHGlobalUTF8(String? s) => __ToMemory(s, Encoding.UTF8);

    public static Ptr StringToHGlobalAnsi(String? s) => __ToMemory(s, Encoding.UTF8);

    public static Ptr StringToCoTaskMemUTF8(String? s) => __ToMemory(s, Encoding.UTF8);

    public static Ptr StringToCoTaskMemAnsi(String? s) => __ToMemory(s, Encoding.UTF8);

    // The string in the memory as UTF-16 with a 0 at the end.
    public static Ptr StringToHGlobalUni(String? s)
    {
        if (s == null)
            return Ptr.Null;

        Ptr ptr = AllocHGlobal((Int64)(s.Length + 1) * 2);
        for (Int32 k = 0; k < s.Length; k++)
            ((Ptr<UInt16>)(ptr + (Int64)k * 2)).Value = (UInt16)s[k];

        ((Ptr<UInt16>)(ptr + (Int64)s.Length * 2)).Value = 0;
        return ptr;
    }

    public static Ptr StringToCoTaskMemUni(String? s) => StringToHGlobalUni(s);

    public static Ptr StringToHGlobalAuto(String? s) => StringToHGlobalUni(s);

    // The string of the UTF-8 that is in the memory up to the 0 (a null pointer is a null string), or of `length` bytes.
    public static String? PtrToStringUTF8(Ptr ptr)
    {
        if (ptr.IsNull)
            return null;

        Int32 length = 0;
        while (((Ptr<UInt8>)(ptr + (Int64)length)).Value != 0)
            length++;

        return PtrToStringUTF8(ptr, length);
    }

    public static String PtrToStringUTF8(Ptr ptr, Int32 length)
    {
        if (length < 0)
            throw new OutOfRangeException();

        UInt8[] bytes = new UInt8[length];
        if (length > 0)
            Copy(ptr, bytes, 0, length);

        return Encoding.UTF8.GetString(bytes, 0, length);
    }

    public static String? PtrToStringAnsi(Ptr ptr) => PtrToStringUTF8(ptr);

    public static String PtrToStringAnsi(Ptr ptr, Int32 length) => PtrToStringUTF8(ptr, length);

    // The string of the UTF-16 that is in the memory up to the 0, or of `length` characters.
    public static String? PtrToStringUni(Ptr ptr)
    {
        if (ptr.IsNull)
            return null;

        Int32 length = 0;
        while (((Ptr<UInt16>)(ptr + (Int64)length * 2)).Value != 0)
            length++;

        return PtrToStringUni(ptr, length);
    }

    public static String PtrToStringUni(Ptr ptr, Int32 length)
    {
        if (length < 0)
            throw new OutOfRangeException();

        Char[] chars = new Char[length];
        if (length > 0)
            Copy(ptr, chars, 0, length);

        return String.FromChars(chars);
    }

    public static String? PtrToStringAuto(Ptr ptr) => PtrToStringUni(ptr);

    public static String PtrToStringAuto(Ptr ptr, Int32 length) => PtrToStringUni(ptr, length);

    private static Ptr __ToMemory(String? s, Encoding encoding)
    {
        if (s == null)
            return Ptr.Null;

        UInt8[] bytes = encoding.GetBytes(s);
        Ptr ptr = AllocHGlobal((Int64)bytes.Length + 1);

        if (bytes.Length > 0)
            Copy(bytes, 0, ptr, bytes.Length);

        ((Ptr<UInt8>)(ptr + (Int64)bytes.Length)).Value = 0;
        return ptr;
    }
}
