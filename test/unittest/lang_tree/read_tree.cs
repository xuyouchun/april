// Reads the tree that the C++ code of the compiler wrote (make_lang_tree_sample: `april dump lang-tree-sample`), with the views of ParseTree.
// The path of the block is the first argument of the program.

import System; using language literals;

using System;
using System.Compiler.Languages;
using System.IO;
using System.Runtime.InteropServices;

class Program
{
    // The text with the characters that are not ASCII as \uXXXX: the output does not depend on the code page of the console.
    static String Ascii(String text)
    {
        String result = "";
        for (Int32 k = 0; k < text.Length; k++)
        {
            Int32 c = (Int32)text[k];
            result += c < 127? text[k].ToString() : "\\u" + c.ToString("x4");
        }

        return result;
    }

    static void Print(ParseNode node, Int32 depth)
    {
        String indent = "";
        for (Int32 k = 0; k < depth; k++)
            indent += "  ";
        Console.WriteLine(indent + node.Rule + " " + node.Line + ":" + node.Column + " @" + node.Offset + "+" + node.Length);

        for (Int32 i = 0; i < node.ChildCount; i++)
        {
            ParseElement child = node[i];
            if (child.IsToken)
            {
                ParseToken token = child.Token;
                Console.WriteLine(indent + "  " + token.Kind + " '" + Ascii(token.Text) + "' " + token.Line + ":" + token.Column + " @" + token.Offset);
            }
            else
            {
                Print(child.Node, depth + 1);
            }
        }
    }

    [EntryPoint]
    public static Int32 Main(String[] args)
    {
        UInt8[] bytes = File.ReadAllBytes(args[0]);
        Ptr memory = Marshal.AllocHGlobal(bytes.Length);
        Marshal.Copy(bytes, 0, memory, bytes.Length);

        ParseTree tree = new ParseTree(memory, bytes.Length);
        Console.WriteLine(tree.NodeCount + " " + tree.TokenCount + " " + tree.NameCount + " " + tree.Size);

        ParseNode root = tree.Root;
        Print(root, 0);

        Console.WriteLine(Ascii(root.Text));
        Console.WriteLine(root.IndexOf("assign") + " " + root.IndexOf("none"));
        Console.WriteLine(root.Node(0).Node(2).Text);

        // A token that has a character that is out of the BMP: the length is in UTF-16 units.
        String wide = root[1].Token.Text;
        Console.WriteLine(wide.Length + " " + (Int32)wide[0] + " " + (Int32)wide[1] + " " + (Int32)wide[2]);

        // The errors of a wrong block and of a wrong index.
        try { root.Node(0).Node(0); }
        catch (InvalidOperationException e) { Console.WriteLine("error: " + e.Message); }

        try { Console.WriteLine(root[5]); }
        catch (OutOfRangeException e) { Console.WriteLine("error: " + e.Message); }

        bytes[0] = 0;
        Marshal.Copy(bytes, 0, memory, bytes.Length);
        try { new ParseTree(memory, bytes.Length); }
        catch (ArgumentException e) { Console.WriteLine("error: " + e.Message); }

        return 0;
    }
}
