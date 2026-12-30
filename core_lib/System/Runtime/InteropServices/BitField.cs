/*
 *  System.dll
 *
 *  BitField: a property that is some bits of a field (the bit fields of C).
 *
 *      struct Flags
 *      {
 *          UInt32 bits;
 *          [BitField("bits", 0, 3)] public UInt32 Mode { get; set; }       // the bits 0..2 of `bits`
 *          [BitField("bits", 3, 5)] public Int32  Delta { get; set; }      // the bits 3..7, with their sign
 *      }
 *
 *  The compiler makes the accessors: the property has no field of its own, the bits are those of the field that the attribute names (it is a field of the
 *  type that has the property, of any integer type; a property of a signed type reads its bits with the sign). A value that is wider than the bits is cut.
 *  The place of the bits is given by the program; the language `layout` arranges them as a compiler of C does (`UInt32 mode : 3;`).
 *  A bit field is a property, so it cannot be passed as `ref` or `out`, and it has no address.
 */

namespace Runtime.InteropServices;

////////// ////////// ////////// ////////// //////////

// The property is `width` bits of the field `storage`, from the bit `shift` (the lowest bit is 0).
[AttributeUsage(AttributeTargets.Property)]
public class BitFieldAttribute : Attribute
{
    public String Storage;
    public Int32 Shift;
    public Int32 Width;

    public BitFieldAttribute(String storage, Int32 shift, Int32 width)
    {
        Storage = storage;
        Shift = shift;
        Width = width;
    }
}
