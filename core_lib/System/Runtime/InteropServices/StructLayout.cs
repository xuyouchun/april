/*
 *  System.dll
 *
 *  StructLayout and FieldOffset: the layout of a struct that has to be the one of a C struct (memory that is read by Ptr<T>, the structs of a
 *  dynamic library, the trees that the compiler gives to a language of April).
 *
 *      [StructLayout(LayoutKind.Sequential)]                   struct Pair   { public Int8 A; public Int32 B; }            // A at 0, B at 4, size 8
 *      [StructLayout(LayoutKind.Sequential, Pack = 1)]         struct Packed { public Int8 A; public Int32 B; }            // A at 0, B at 1, size 5
 *      [StructLayout(LayoutKind.Explicit, Size = 16)]          struct Union  { [FieldOffset(0)] public Int64 L; [FieldOffset(0)] public Int32 I; }
 *
 *  Without the attribute the fields are arranged by the runtime (by their sizes: not the order of the declaration).
 *
 *  Sequential: the fields are in the order of the declaration, each one is aligned as its type is (at most Pack bytes, the default is 8), the size is a
 *  multiple of the greatest alignment: as the compilers of C do.
 *  Explicit: every field has its offset (FieldOffset); the fields may overlap. The size is the end of the last field, or Size when it is greater, then
 *  it is a multiple of the greatest alignment.
 *
 *  A struct with a layout has no references: its fields are numbers, enums, Ptr, Ptr<T>, inline arrays of them, and structs of the same kind.
 *  A generic struct has no layout.
 */

namespace Runtime.InteropServices;

////////// ////////// ////////// ////////// //////////

// The kinds of layout of a struct.
public enum LayoutKind
{
    Auto       = 0,     // The runtime arranges the fields (the default).
    Sequential = 1,     // The order of the declaration, aligned as C does.
    Explicit   = 2,     // The offsets are those of FieldOffset.
}

////////// ////////// ////////// ////////// //////////

// The layout of a struct.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
public class StructLayoutAttribute : Attribute
{
    // The kind of the layout.
    public LayoutKind Value;

    // The greatest alignment of a field: 0 (the default, 8), 1, 2, 4, 8 or 16.
    public Int32 Pack;

    // The least size of the struct: 0 (the end of the fields).
    public Int32 Size;

    public StructLayoutAttribute(LayoutKind layoutKind) { Value = layoutKind; }
}

////////// ////////// ////////// ////////// //////////

// The offset of a field of a struct that has the layout Explicit.
[AttributeUsage(AttributeTargets.Field)]
public class FieldOffsetAttribute : Attribute
{
    public Int32 Value;

    public FieldOffsetAttribute(Int32 offset) { Value = offset; }
}
