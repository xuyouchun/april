import System;
using System;
using System.Runtime;
using System.Runtime.InteropServices;
using language csharp; using language layout;

/* EXPECT
sizes True True True True
flags 15200 1 5 200
signed -14365 -3 15 3 33 5
mixed 4989 5 -11
packet 3 1073741824 7 9 1073741843
*/

struct Flags { UInt32 ready : 1; UInt32 mode : 3; UInt32 : 4; UInt32 count : 8; }
struct Signed { Int32 a : 3; Int32 b : 5; UInt8 c : 2; UInt8 d : 6; Int32 : 0; Int32 e : 4; }
union Mixed { Int32 whole; UInt32 low : 4; Int32 high : 8; }
struct Packet { Int32 kind; union { Int32 i; Single f; } value; union { Int16 lo; Int16 other; }; Byte tag[4]; }

public class Program
{
    [DllImport("ffi_helper")] static extern Int32 ffi_layout_sizes(Int32 which);
    [DllImport("ffi_helper")] static extern void ffi_layout_flags_fill(Ptr<Flags> f);
    [DllImport("ffi_helper")] static extern Int32 ffi_layout_flags_sum(Ptr<Flags> f);
    [DllImport("ffi_helper")] static extern void ffi_layout_signed_fill(Ptr<Signed> s);
    [DllImport("ffi_helper")] static extern Int32 ffi_layout_signed_sum(Ptr<Signed> s);
    [DllImport("ffi_helper")] static extern Int32 ffi_layout_mixed_read(Ptr<Mixed> m);
    [DllImport("ffi_helper")] static extern void ffi_layout_packet_fill(Ptr<Packet> p);
    [DllImport("ffi_helper")] static extern Int32 ffi_layout_packet_sum(Ptr<Packet> p);

    public static void Main()
    {
        Console.WriteLine("sizes " + (ffi_layout_sizes(0) == Marshal.SizeOf<Flags>()) + " " + (ffi_layout_sizes(1) == Marshal.SizeOf<Signed>())
            + " " + (ffi_layout_sizes(2) == Marshal.SizeOf<Mixed>()) + " " + (ffi_layout_sizes(3) == Marshal.SizeOf<Packet>()));

        // C reads what April wrote, and April reads what C wrote.
        Flags f = new Flags();
        f.ready = 1; f.mode = 5; f.count = 200;
        Console.WriteLine("flags " + ffi_layout_flags_sum(Ptr.AddressOf(ref f)) + " " + f.ready + " " + f.mode + " " + f.count);

        Signed s = new Signed();
        ffi_layout_signed_fill(Ptr.AddressOf(ref s));
        Console.WriteLine("signed " + ffi_layout_signed_sum(Ptr.AddressOf(ref s)) + " " + s.a + " " + s.b + " " + s.c + " " + s.d + " " + s.e);

        Mixed m = new Mixed();
        m.whole = 0x1F5;
        Console.WriteLine("mixed " + ffi_layout_mixed_read(Ptr.AddressOf(ref m)) + " " + m.low + " " + m.high);

        Packet p = new Packet();
        ffi_layout_packet_fill(Ptr.AddressOf(ref p));
        Console.WriteLine("packet " + p.kind + " " + p.value.i + " " + p.lo + " " + p.tag[1] + " " + ffi_layout_packet_sum(Ptr.AddressOf(ref p)));
    }
}
