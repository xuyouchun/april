/*
 *  System.dll
 *
 *  ParseTree: the tree that the compiler gives to a language that is written in April (System.Compiler.Languages). The compiler writes the
 *  tree as one block of memory, with no pointers (modules/compile/lang_tree.cpp, the layout of the structs is in ParseTreeData.cs), and the
 *  language reads it where it is: nothing is copied but the strings that are asked for.
 *
 *      ParseTree tree = new ParseTree(address, size);          // the block is checked once, every index in it is in range
 *      ParseNode root = tree.Root;
 *      if (root.Is("assign"))
 *      {
 *          ParseElement first = root[0];                       // an element is a node or a token
 *          String name = first.Token.Text;
 *      }
 *
 *  A node has the name of its rule, its children (nodes and tokens, in the order of the code), and its place in the code of the block. A token has the
 *  name of its kind (name, number, string ... or the text of a keyword or a punctuator, as `+` or `for`), and its text. Lines and columns start from 1.
 *  The block must live while the views of the tree (ParseNode, ParseToken, ParseElement) are used.
 */

using System.Runtime.InteropServices;
using System.Text;

namespace Compiler.Languages;

////////// ////////// ////////// ////////// //////////

// A tree of a block of memory.
public sealed class ParseTree
{
    private Ptr __base;
    private Int32 __size;
    private ParseTreeHeaderData __header;
    private String?[] __names;

    // Reads the tree of the block at the address. The size is the size of the block in bytes; an error is thrown when the block is not a tree
    // of this version, or when a number in it is out of the block.
    public ParseTree(Ptr address, Int32 size)
    {
        if (address.IsNull)
            throw new ArgumentException("the address of the tree is null");

        if (size < 56)
            throw new ArgumentException("the block is too small to be a tree: " + size);

        __base = address;
        __size = size;
        __header = address.As<ParseTreeHeaderData>().Value;

        if (__header.Magic != ParseTreeFormat.Magic)
            throw new ArgumentException("the block is not a tree of a language");

        if (__header.Version != ParseTreeFormat.Version)
            throw new ArgumentException("the version of the tree is " + __header.Version + ", expected " + ParseTreeFormat.Version);

        if (__header.TotalSize > size)
            throw new ArgumentException("the tree is longer than its block: " + __header.TotalSize + " > " + size);

        __CheckArray("nodes", __header.NodesOffset, __header.NodeCount, 28);
        __CheckArray("tokens", __header.TokensOffset, __header.TokenCount, 24);
        __CheckArray("children", __header.ChildrenOffset, __header.ChildCount, 8);
        __CheckArray("names", __header.NamesOffset, __header.NameCount, 8);
        __CheckArray("text", __header.TextOffset, __header.TextLength, 2);

        if (__header.Root < 0 || __header.Root >= __header.NodeCount)
            throw new ArgumentException("the root of the tree is out of the nodes: " + __header.Root);

        __names = new String?[__header.NameCount];
        __CheckItems();
    }

    // The root node.
    public ParseNode Root => new ParseNode(this, __header.Root);

    // The number of nodes, tokens and names.
    public Int32 NodeCount => __header.NodeCount;

    public Int32 TokenCount => __header.TokenCount;

    public Int32 NameCount => __header.NameCount;

    // The size of the block in bytes.
    public Int32 Size => __header.TotalSize;

    ////////// ////////// ////////// ////////// //////////

    private void __CheckArray(String what, Int32 offset, Int32 count, Int32 itemSize)
    {
        if (count < 0 || offset < 0 || (offset & 3) != 0 && what != "text" || (Int64)offset + (Int64)count * itemSize > (Int64)__header.TotalSize)
            throw new ArgumentException("the " + what + " of the tree are out of its block");
    }

    // Checks the numbers of the arrays once: nodes, tokens, children and names point inside the arrays and the text, so the reads that follow need no check.
    private void __CheckItems()
    {
        for (Int32 i = 0; i < __header.NodeCount; i++)
        {
            ParseTreeNodeData node = NodeData(i);
            if (node.Rule < 0 || node.Rule >= __header.NameCount)
                throw new ArgumentException("the rule of the node " + i + " is out of the names");

            if (node.ChildCount < 0 || node.FirstChild < 0 || (Int64)node.FirstChild + node.ChildCount > __header.ChildCount)
                throw new ArgumentException("the children of the node " + i + " are out of the children");
        }

        for (Int32 i = 0; i < __header.ChildCount; i++)
        {
            ParseTreeChildData child = ChildData(i);
            if (child.Kind == 0)
            {
                if (child.Index < 0 || child.Index >= __header.NodeCount)
                    throw new ArgumentException("the child " + i + " is out of the nodes");
            }
            else if (child.Kind == 1)
            {
                if (child.Index < 0 || child.Index >= __header.TokenCount)
                    throw new ArgumentException("the child " + i + " is out of the tokens");
            }
            else
            {
                throw new ArgumentException("the kind of the child " + i + " is unknown: " + child.Kind);
            }
        }

        for (Int32 i = 0; i < __header.TokenCount; i++)
        {
            ParseTreeTokenData token = TokenData(i);
            if (token.Kind < 0 || token.Kind >= __header.NameCount)
                throw new ArgumentException("the kind of the token " + i + " is out of the names");

            __CheckText(token.TextOffset, token.TextLength, "the text of the token " + i);
        }

        for (Int32 i = 0; i < __header.NameCount; i++)
        {
            ParseTreeNameData name = NameData(i);
            __CheckText(name.TextOffset, name.TextLength, "the name " + i);
        }
    }

    private void __CheckText(Int32 offset, Int32 length, String what)
    {
        if (offset < 0 || length < 0 || (Int64)offset + length > __header.TextLength)
            throw new ArgumentException(what + " is out of the text");
    }

    ////////// ////////// ////////// ////////// //////////

    internal ParseTreeNodeData NodeData(Int32 index) => (__base + ((Int64)__header.NodesOffset + (Int64)index * 28)).As<ParseTreeNodeData>().Value;

    internal ParseTreeTokenData TokenData(Int32 index) => (__base + ((Int64)__header.TokensOffset + (Int64)index * 24)).As<ParseTreeTokenData>().Value;

    internal ParseTreeChildData ChildData(Int32 index) => (__base + ((Int64)__header.ChildrenOffset + (Int64)index * 8)).As<ParseTreeChildData>().Value;

    internal ParseTreeNameData NameData(Int32 index) => (__base + ((Int64)__header.NamesOffset + (Int64)index * 8)).As<ParseTreeNameData>().Value;

    // The text of the tree at a place of the text area.
    internal String TextAt(Int32 offset, Int32 length)
    {
        if (length == 0)
            return "";

        return Marshal.PtrToStringUni(__base + ((Int64)__header.TextOffset + (Int64)offset * 2), length);
    }

    // The name at the index (the names are made once).
    internal String NameAt(Int32 index)
    {
        String? name = __names[index];
        if (name == null)
        {
            ParseTreeNameData data = NameData(index);
            name = TextAt(data.TextOffset, data.TextLength);
            __names[index] = name;
        }

        return name;
    }

    // Checks that the index of a node, a token or a child is in the range.
    internal static void CheckIndex(Int32 index, Int32 count, String what)
    {
        if (index < 0 || index >= count)
            throw new OutOfRangeException(what + " " + index + " is out of the range 0.." + count);
    }
}

////////// ////////// ////////// ////////// //////////

// A node: the rule that matched, and its children.
public struct ParseNode
{
    private ParseTree __tree;
    private Int32 __index;

    internal ParseNode(ParseTree tree, Int32 index)
    {
        __tree = tree;
        __index = index;
    }

    // The tree of the node.
    public ParseTree Tree => __tree;

    // The index of the node in the nodes of the tree.
    public Int32 Index => __index;

    // The name of its rule.
    public String Rule => __tree.NameAt(__tree.NodeData(__index).Rule);

    // Whether it is of the rule.
    public Boolean Is(String rule) => Rule == rule;

    // The place of its code: the line and the column of its first character from 1 (0 when it has no code), the offset and the length in the code of the block.
    public Int32 Line => __tree.NodeData(__index).Line;

    public Int32 Column => __tree.NodeData(__index).Column;

    public Int32 Offset => __tree.NodeData(__index).Offset;

    public Int32 Length => __tree.NodeData(__index).Length;

    // The number of children.
    public Int32 ChildCount => __tree.NodeData(__index).ChildCount;

    // The child: a node or a token.
    public ParseElement this[Int32 index]
    {
        get
        {
            ParseTreeNodeData data = __tree.NodeData(__index);
            ParseTree.CheckIndex(index, data.ChildCount, "the child");

            ParseTreeChildData child = __tree.ChildData(data.FirstChild + index);
            return child.Kind == 1? new ParseElement(new ParseToken(__tree, child.Index)) : new ParseElement(new ParseNode(__tree, child.Index));
        }
    }

    // Whether the child is a token.
    public Boolean IsToken(Int32 index)
    {
        ParseTreeNodeData data = __tree.NodeData(__index);
        ParseTree.CheckIndex(index, data.ChildCount, "the child");

        ParseTreeChildData child = __tree.ChildData(data.FirstChild + index);
        return child.Kind == 1;
    }

    // The child as a node, or as a token (an error when it is not).
    public ParseNode Node(Int32 index)
    {
        ParseElement element = this[index];
        return element.Node;
    }

    public ParseToken Token(Int32 index)
    {
        ParseElement element = this[index];
        return element.Token;
    }

    // The children, in order.
    public ParseElement[] Children
    {
        get
        {
            Int32 count = ChildCount;
            ParseElement[] result = new ParseElement[count];
            for (Int32 i = 0; i < count; i++)
                result[i] = this[i];

            return result;
        }
    }

    // The first child that is a node of the rule (the index, or -1).
    public Int32 IndexOf(String rule)
    {
        Int32 count = ChildCount;
        for (Int32 i = 0; i < count; i++)
        {
            ParseElement child = this[i];
            if (!child.IsToken && child.Node.Is(rule))
                return i;
        }

        return -1;
    }

    // The text of its tokens (the ones of its children, and of theirs), separated by a space.
    public String Text
    {
        get
        {
            StringBuilder builder = new StringBuilder();
            __AppendText(builder);
            return builder.ToString();
        }
    }

    internal void __AppendText(StringBuilder builder)
    {
        Int32 count = ChildCount;
        for (Int32 i = 0; i < count; i++)
        {
            ParseElement child = this[i];
            if (child.IsToken)
            {
                if (builder.Length > 0)
                    builder.Append(' ');

                builder.Append(child.Token.Text);
            }
            else
            {
                child.Node.__AppendText(builder);
            }
        }
    }

    public String ToString() => Rule + "(" + ChildCount + ")";
}

////////// ////////// ////////// ////////// //////////

// A token: the text of the code, and its kind.
public struct ParseToken
{
    private ParseTree __tree;
    private Int32 __index;

    internal ParseToken(ParseTree tree, Int32 index)
    {
        __tree = tree;
        __index = index;
    }

    // The name of its kind: name, number, string, ... or the text of a keyword or a punctuator.
    public String Kind => __tree.NameAt(__tree.TokenData(__index).Kind);

    // Whether it is of the kind.
    public Boolean Is(String kind) => Kind == kind;

    // Its text.
    public String Text
    {
        get
        {
            ParseTreeTokenData data = __tree.TokenData(__index);
            return __tree.TextAt(data.TextOffset, data.TextLength);
        }
    }

    // Its place: the line and the column from 1, the offset in the code of the block.
    public Int32 Line => __tree.TokenData(__index).Line;

    public Int32 Column => __tree.TokenData(__index).Column;

    public Int32 Offset => __tree.TokenData(__index).Offset;

    public String ToString() => Kind + " " + Text;
}

////////// ////////// ////////// ////////// //////////

// A child of a node: a node or a token.
public struct ParseElement
{
    private ParseNode __node;
    private ParseToken __token;
    private Boolean __isToken;

    internal ParseElement(ParseNode node)
    {
        __node = node;
        __token = default(ParseToken);
        __isToken = false;
    }

    internal ParseElement(ParseToken token)
    {
        __node = default(ParseNode);
        __token = token;
        __isToken = true;
    }

    // Whether it is a token.
    public Boolean IsToken => __isToken;

    // As a node: an error when it is a token.
    public ParseNode Node
    {
        get
        {
            if (__isToken)
                throw new InvalidOperationException("the element is a token");

            return __node;
        }
    }

    // As a token: an error when it is a node.
    public ParseToken Token
    {
        get
        {
            if (!__isToken)
                throw new InvalidOperationException("the element is a node");

            return __token;
        }
    }

    // The text of the token, or the text of the tokens of the node.
    public String Text => __isToken? __token.Text : __node.Text;

    public String ToString() => __isToken? __token.ToString() : __node.ToString();
}
