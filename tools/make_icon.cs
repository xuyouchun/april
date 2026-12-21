/*
 *  make_icon: makes os/windows/april.ico, the icon of april.exe and of the programs that april makes (their launchers), from the AppLogo of System.Forms (the PNG images of
 *  16 ... 256 pixels in one .ico). Run again when the logo changes:
 *      april run tools/make_icon.cs bin/lib/System.Drawing.apl bin/lib/System.Forms.apl -- os/windows/april.ico [preview.png]
 *  (with bin/lib/System.Drawing.apl and bin/lib/System.Forms.apl built).
 */

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Forms;
using System.IO;

class MakeIcon
{
    static void PutInt(byte[] data, Int32 at, Int32 value, Int32 bytes)
    {
        for (Int32 i = 0; i < bytes; i++)
            data[at + i] = (byte)((value >> (8 * i)) & 255);
    }

    [EntryPoint]
    public static Int32 Main(String[] args)
    {
        if (args.Length < 1)
        {
            Console.WriteLine("usage: make_icon out.ico [preview.png]");
            return 2;
        }

        Int32[] sizes = new Int32[] { 16, 24, 32, 48, 64, 128, 256 };
        byte[][] images = new byte[sizes.Length][];
        Int32 total = 6 + 16 * sizes.Length;

        for (Int32 i = 0; i < sizes.Length; i++)
        {
            Bitmap bitmap = new Bitmap(sizes[i], sizes[i]);
            Graphics g = new Graphics(bitmap);
            Icons.Draw(g, IconKind.AppLogo, 0, 0, sizes[i], Color.White);
            images[i] = Png.Encode(bitmap);
            total += images[i].Length;
        }

        byte[] ico = new byte[total];
        PutInt(ico, 2, 1, 2);
        PutInt(ico, 4, sizes.Length, 2);

        Int32 offset = 6 + 16 * sizes.Length;
        for (Int32 i = 0; i < sizes.Length; i++)
        {
            Int32 e = 6 + 16 * i;
            ico[e] = (byte)(sizes[i] >= 256 ? 0 : sizes[i]);
            ico[e + 1] = ico[e];
            PutInt(ico, e + 4, 1, 2);
            PutInt(ico, e + 6, 32, 2);
            PutInt(ico, e + 8, images[i].Length, 4);
            PutInt(ico, e + 12, offset, 4);

            for (Int32 k = 0; k < images[i].Length; k++)
                ico[offset + k] = images[i][k];

            offset += images[i].Length;
        }

        File.WriteAllBytes(args[0], ico);
        Console.WriteLine("saved " + args[0] + " " + ico.Length + " bytes");

        if (args.Length > 1)
        {
            Bitmap sheet = new Bitmap(520, 280);
            Graphics g = new Graphics(sheet);
            g.FillRectangle(Color.White, 0, 0, 520, 280);
            Icons.Draw(g, IconKind.AppLogo, 10, 10, 256, Color.White);
            Int32 x = 280;
            for (Int32 i = 0; i < 5; i++)
            {
                Icons.Draw(g, IconKind.AppLogo, x, 10, sizes[i], Color.White);
                x += sizes[i] + 10;
            }

            Png.Save(sheet, args[1]);
        }

        return 0;
    }
}
