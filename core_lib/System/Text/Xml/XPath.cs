/*
 *  System.dll
 *
 *  XPath 1.0 for the nodes of an XmlDocument: SelectNodes, SelectSingleNode and Evaluate. The paths (all the axes but namespace, the node
 *  tests, the predicates, the operators and the functions of the language) are parsed into a tree of expressions, that is evaluated
 *  for a node. A name that has a prefix needs an XmlNamespaceManager that tells the namespace of the prefix (a name that has none is
 *  in no namespace, as the language says).
 */

namespace Text.Xml;

using Collections;

////////// ////////// ////////// ////////// //////////

// A token of a path.
internal class XPathToken
{
    // 'n' name (the text is the name, with the prefix), 'f' number, 's' string, 'o' operator or punctuation.
    public Char Kind;
    public String Text = "";
    public Double Number;
}

internal class XPathContext
{
    public XmlNode Node;
    public Int32 Position;
    public Int32 Size;
    public XmlNamespaceManager? Manager;
}

// The axes.
internal static class XPathAxis
{
    public static Int32 Child => 0;
    public static Int32 Descendant => 1;
    public static Int32 DescendantOrSelf => 2;
    public static Int32 Parent => 3;
    public static Int32 Ancestor => 4;
    public static Int32 AncestorOrSelf => 5;
    public static Int32 FollowingSibling => 6;
    public static Int32 PrecedingSibling => 7;
    public static Int32 Following => 8;
    public static Int32 Preceding => 9;
    public static Int32 Attribute => 10;
    public static Int32 Self => 11;
    public static Int32 Namespace => 12;

    // The axes that go back in the document: their positions are counted from the node.
    public static Boolean IsReverse(Int32 axis)
    {
        return axis == Ancestor || axis == AncestorOrSelf || axis == PrecedingSibling || axis == Preceding;
    }

    public static Int32 Parse(String name)
    {
        switch (name)
        {
            case "child": return Child;
            case "descendant": return Descendant;
            case "descendant-or-self": return DescendantOrSelf;
            case "parent": return Parent;
            case "ancestor": return Ancestor;
            case "ancestor-or-self": return AncestorOrSelf;
            case "following-sibling": return FollowingSibling;
            case "preceding-sibling": return PrecedingSibling;
            case "following": return Following;
            case "preceding": return Preceding;
            case "attribute": return Attribute;
            case "self": return Self;
            case "namespace": return Namespace;
            default: return -1;
        }
    }
}

////////// ////////// ////////// ////////// //////////

// The values of the language: a set of nodes (List<XmlNode>), a number (Double), a string, a Boolean.
internal static class XPathValue
{
    public static String StringOf(XmlNode node)
    {
        switch (node.NodeType)
        {
            case XmlNodeType.Element:
            case XmlNodeType.Document:
                return node.InnerText;

            default:
                String? v = node.Value;
                return v == null ? "" : v;
        }
    }

    public static Double ParseNumber(String text)
    {
        String t = text.Trim();

        if (t.Length == 0)
            return Double.NaN;

        // The language has no exponent, no plus sign and no infinity.
        for (Int32 k = 0; k < t.Length; k++)
        {
            Char c = t[k];

            if (!((c >= '0' && c <= '9') || c == '.' || (c == '-' && k == 0)))
                return Double.NaN;
        }

        Double d;
        return Double.TryParse(t, out d) ? d : Double.NaN;
    }

    public static String NumberToString(Double d)
    {
        if (Double.IsNaN(d))
            return "NaN";

        if (Double.IsPositiveInfinity(d))
            return "Infinity";

        if (Double.IsNegativeInfinity(d))
            return "-Infinity";

        if (d == 0)
            return "0";

        String s = d.ToString();

        // No exponent.
        if (s.IndexOf('E') >= 0)
            s = ((Decimal)d).ToString();

        return s;
    }

    public static String ToStringValue(Object v)
    {
        if (v is String)
            return (String)v;

        if (v is Boolean)
            return (Boolean)v ? "true" : "false";

        if (v is Double)
            return NumberToString((Double)v);

        List<XmlNode> set = (List<XmlNode>)v;
        return set.Count == 0 ? "" : StringOf(set[0]);
    }

    public static Double ToNumber(Object v)
    {
        if (v is Double)
            return (Double)v;

        if (v is Boolean)
            return (Boolean)v ? 1.0 : 0.0;

        return ParseNumber(ToStringValue(v));
    }

    public static Boolean ToBoolean(Object v)
    {
        if (v is Boolean)
            return (Boolean)v;

        if (v is Double)
        {
            Double d = (Double)v;
            return d != 0 && !Double.IsNaN(d);
        }

        if (v is String)
            return ((String)v).Length > 0;

        return ((List<XmlNode>)v).Count > 0;
    }

    public static Boolean IsSet(Object v) => v is List<XmlNode>;

    // ---- The order of the document

    // The place of a node in the document: the indexes of its ancestors and its own, the first to the last. The attributes of an
    // element are before its children.
    private static List<Int32> __Key(XmlNode n)
    {
        List<Int32> key = new List<Int32>();
        XmlNode? cur = n;

        while (cur != null)
        {
            XmlNode? parent;
            Int32 index = 0;

            if (cur.NodeType == XmlNodeType.Attribute)
            {
                XmlElement? owner = ((XmlAttribute)cur).OwnerElement;
                parent = owner;

                if (owner != null)
                {
                    XmlAttributeCollection attrs = owner.Attributes;

                    for (Int32 k = 0; k < attrs.Count; k++)
                    {
                        if (attrs[k] == cur)
                            index = k;
                    }

                    index = index - 1000000;
                }
            }
            else
            {
                parent = cur.NodeParent;

                for (XmlNode? p = cur.NodePrev; p != null; p = p.NodePrev)
                    index++;
            }

            if (parent == null)
                break;

            key.Add(index);
            cur = parent;
        }

        // The key is made from the node up to the root: it is read from the root.
        List<Int32> forward = new List<Int32>();

        for (Int32 k = key.Count - 1; k >= 0; k--)
            forward.Add(key[k]);

        return forward;
    }

    private static Int32 __CompareKeys(List<Int32> a, List<Int32> b)
    {
        Int32 n = a.Count < b.Count ? a.Count : b.Count;

        for (Int32 k = 0; k < n; k++)
        {
            if (a[k] != b[k])
                return a[k] < b[k] ? -1 : 1;
        }

        return a.Count == b.Count ? 0 : (a.Count < b.Count ? -1 : 1);
    }

    // The nodes in the order of the document, each of them once.
    public static List<XmlNode> Sorted(List<XmlNode> nodes)
    {
        if (nodes.Count < 2)
            return nodes;

        List<XPathKeyed> keyed = new List<XPathKeyed>();

        for (Int32 k = 0; k < nodes.Count; k++)
        {
            XPathKeyed item = new XPathKeyed();
            item.Node = nodes[k];
            item.Key = __Key(nodes[k]);
            keyed.Add(item);
        }

        keyed.Sort((x, y) => __CompareKeys(x.Key, y.Key));

        List<XmlNode> result = new List<XmlNode>();

        for (Int32 k = 0; k < keyed.Count; k++)
        {
            if (k == 0 || keyed[k].Node != keyed[k - 1].Node)
                result.Add(keyed[k].Node);
        }

        return result;
    }
}

internal class XPathKeyed
{
    public XmlNode Node;
    public List<Int32> Key;
}

////////// ////////// ////////// ////////// //////////

// An expression of a path.
internal abstract class XPathExpr
{
    public abstract Object Eval(XPathContext c);
}

internal class XPathLiteralExpr : XPathExpr
{
    public XPathLiteralExpr(Object value)
    {
        __value = value;
    }

    public override Object Eval(XPathContext c) => __value;

    private Object __value;
}

internal class XPathNegateExpr : XPathExpr
{
    public XPathNegateExpr(XPathExpr inner)
    {
        __inner = inner;
    }

    public override Object Eval(XPathContext c) => -XPathValue.ToNumber(__inner.Eval(c));

    private XPathExpr __inner;
}

internal class XPathBinaryExpr : XPathExpr
{
    public XPathBinaryExpr(String op, XPathExpr left, XPathExpr right)
    {
        __op = op;
        __left = left;
        __right = right;
    }

    public override Object Eval(XPathContext c)
    {
        switch (__op)
        {
            case "or":
                return XPathValue.ToBoolean(__left.Eval(c)) || XPathValue.ToBoolean(__right.Eval(c));

            case "and":
                return XPathValue.ToBoolean(__left.Eval(c)) && XPathValue.ToBoolean(__right.Eval(c));

            case "=":
            case "!=":
            case "<":
            case "<=":
            case ">":
            case ">=":
                return __Compare(__op, __left.Eval(c), __right.Eval(c));

            default:
                break;
        }

        Double a = XPathValue.ToNumber(__left.Eval(c));
        Double b = XPathValue.ToNumber(__right.Eval(c));

        switch (__op)
        {
            case "+":
                return a + b;

            case "-":
                return a - b;

            case "*":
                return a * b;

            case "div":
                return a / b;

            default:
                // mod: the sign is the one of the dividend.
                if (Double.IsNaN(a) || Double.IsNaN(b) || Double.IsInfinity(a) || b == 0)
                    return Double.NaN;

                if (Double.IsInfinity(b))
                    return a;

                return a - b * Math.Truncate(a / b);
        }
    }

    private static Boolean __Cmp(String op, Double a, Double b)
    {
        switch (op)
        {
            case "=": return a == b;
            case "!=": return a != b;
            case "<": return a < b;
            case "<=": return a <= b;
            case ">": return a > b;
            default: return a >= b;
        }
    }

    private static Boolean __CmpText(String op, String a, String b) => op == "=" ? a == b : a != b;

    private static Boolean __Compare(String op, Object a, Object b)
    {
        Boolean equality = op == "=" || op == "!=";
        Boolean aSet = XPathValue.IsSet(a);
        Boolean bSet = XPathValue.IsSet(b);

        if (aSet && bSet)
        {
            List<XmlNode> setA = (List<XmlNode>)a;
            List<XmlNode> setB = (List<XmlNode>)b;

            for (Int32 i = 0; i < setA.Count; i++)
            {
                String sa = XPathValue.StringOf(setA[i]);

                for (Int32 j = 0; j < setB.Count; j++)
                {
                    String sb = XPathValue.StringOf(setB[j]);

                    if (equality ? __CmpText(op, sa, sb) : __Cmp(op, XPathValue.ParseNumber(sa), XPathValue.ParseNumber(sb)))
                        return true;
                }
            }

            return false;
        }

        if (aSet || bSet)
        {
            // The set against a value: the set is a Boolean, or each of its nodes is compared.
            List<XmlNode> set = aSet ? (List<XmlNode>)a : (List<XmlNode>)b;
            Object other = aSet ? b : a;

            if (other is Boolean && equality)
                return aSet ? __CmpBool(op, XPathValue.ToBoolean(set), (Boolean)other) : __CmpBool(op, (Boolean)other, XPathValue.ToBoolean(set));

            for (Int32 k = 0; k < set.Count; k++)
            {
                String text = XPathValue.StringOf(set[k]);
                Boolean r;

                if (other is String && equality)
                    r = aSet ? __CmpText(op, text, (String)other) : __CmpText(op, (String)other, text);
                else if (aSet)
                    r = __Cmp(op, XPathValue.ParseNumber(text), XPathValue.ToNumber(other));
                else
                    r = __Cmp(op, XPathValue.ToNumber(other), XPathValue.ParseNumber(text));

                if (r)
                    return true;
            }

            return false;
        }

        if (equality)
        {
            if (a is Boolean || b is Boolean)
                return __CmpBool(op, XPathValue.ToBoolean(a), XPathValue.ToBoolean(b));

            if (a is Double || b is Double)
                return __Cmp(op, XPathValue.ToNumber(a), XPathValue.ToNumber(b));

            return __CmpText(op, XPathValue.ToStringValue(a), XPathValue.ToStringValue(b));
        }

        return __Cmp(op, XPathValue.ToNumber(a), XPathValue.ToNumber(b));
    }

    private static Boolean __CmpBool(String op, Boolean a, Boolean b) => op == "=" ? a == b : a != b;

    private String __op;
    private XPathExpr __left;
    private XPathExpr __right;
}

internal class XPathUnionExpr : XPathExpr
{
    public XPathUnionExpr(List<XPathExpr> parts)
    {
        __parts = parts;
    }

    public override Object Eval(XPathContext c)
    {
        List<XmlNode> all = new List<XmlNode>();

        for (Int32 k = 0; k < __parts.Count; k++)
        {
            Object v = __parts[k].Eval(c);

            if (!XPathValue.IsSet(v))
                throw new XmlException("The operands of '|' are not node sets.");

            all.AddRange((List<XmlNode>)v);
        }

        return XPathValue.Sorted(all);
    }

    private List<XPathExpr> __parts;
}

// A step: the axis, the test of the nodes, the predicates.
internal class XPathStep
{
    public Int32 Axis;

    // 0 name, 1 any name (*), 2 any name of a prefix (p:*), 3 text(), 4 comment(), 5 processing-instruction(), 6 node().
    public Int32 Test;
    public String Prefix = "";
    public String Local = "";
    public List<XPathExpr> Predicates = new List<XPathExpr>();
}

// A path: where it starts (the root, a node set that an expression is, the context node) and its steps.
internal class XPathPathExpr : XPathExpr
{
    public XPathPathExpr(Boolean absolute, XPathExpr? start, List<XPathStep> steps)
    {
        __absolute = absolute;
        __start = start;
        __steps = steps;
    }

    public override Object Eval(XPathContext c)
    {
        List<XmlNode> current = new List<XmlNode>();

        if (__start != null)
        {
            Object v = __start.Eval(c);

            if (!XPathValue.IsSet(v))
                throw new XmlException("The expression before '/' is not a node set.");

            current = (List<XmlNode>)v;
        }
        else if (__absolute)
        {
            XmlNode root = c.Node;

            while (true)
            {
                XmlNode? up = root.NodeType == XmlNodeType.Attribute ? ((XmlAttribute)root).OwnerElement : root.NodeParent;

                if (up == null)
                    break;

                root = up;
            }

            current.Add(root);
        }
        else
        {
            current.Add(c.Node);
        }

        for (Int32 k = 0; k < __steps.Count; k++)
            current = __Step(__steps[k], current, c);

        return current;
    }

    private List<XmlNode> __Step(XPathStep step, List<XmlNode> input, XPathContext c)
    {
        List<XmlNode> result = new List<XmlNode>();
        Boolean reverse = XPathAxis.IsReverse(step.Axis);

        for (Int32 i = 0; i < input.Count; i++)
        {
            List<XmlNode> axis = new List<XmlNode>();
            XPathAxes.Collect(step.Axis, input[i], axis);

            List<XmlNode> selected = new List<XmlNode>();

            for (Int32 k = 0; k < axis.Count; k++)
            {
                if (__Matches(step, axis[k], c))
                    selected.Add(axis[k]);
            }

            for (Int32 p = 0; p < step.Predicates.Count; p++)
                selected = __Filter(step.Predicates[p], selected, c);

            result.AddRange(selected);
        }

        // The nodes of the steps are in the order of the document, once each.
        if (input.Count > 1 || reverse || step.Axis == XPathAxis.Following || step.Axis == XPathAxis.Descendant || step.Axis == XPathAxis.DescendantOrSelf)
            return XPathValue.Sorted(result);

        return result;
    }

    // The nodes that a predicate keeps: a number is the position, the others are true or false.
    public static List<XmlNode> __Filter(XPathExpr predicate, List<XmlNode> nodes, XPathContext c)
    {
        List<XmlNode> kept = new List<XmlNode>();

        for (Int32 k = 0; k < nodes.Count; k++)
        {
            XPathContext inner = new XPathContext();
            inner.Node = nodes[k];
            inner.Position = k + 1;
            inner.Size = nodes.Count;
            inner.Manager = c.Manager;

            Object v = predicate.Eval(inner);
            Boolean keep = v is Double ? (Double)v == (Double)(k + 1) : XPathValue.ToBoolean(v);

            if (keep)
                kept.Add(nodes[k]);
        }

        return kept;
    }

    private Boolean __Matches(XPathStep step, XmlNode node, XPathContext c)
    {
        XmlNodeType t = node.NodeType;

        switch (step.Test)
        {
            case 6:
                return true;

            case 3:
                return t == XmlNodeType.Text || t == XmlNodeType.CDATA || t == XmlNodeType.Whitespace || t == XmlNodeType.SignificantWhitespace;

            case 4:
                return t == XmlNodeType.Comment;

            case 5:
                return t == XmlNodeType.ProcessingInstruction && (step.Local.Length == 0 || node.Name == step.Local);

            default:
                break;
        }

        // The nodes that a name or * selects are those of the type that the axis is about.
        XmlNodeType principal = step.Axis == XPathAxis.Attribute ? XmlNodeType.Attribute : XmlNodeType.Element;

        if (t != principal)
            return false;

        if (step.Test == 1)
            return true;

        String ns = "";

        if (step.Prefix.Length > 0)
        {
            if (c.Manager == null)
                throw new XmlException("Namespace Manager or XsltContext needed. This query has a prefix, variable, or user-defined function.");

            String? uri = c.Manager.LookupNamespace(step.Prefix);

            if (uri == null)
                throw new XmlException("Namespace prefix '" + step.Prefix + "' is not defined.");

            ns = uri;
        }

        if (node.NamespaceURI != ns)
            return false;

        return step.Test == 2 || node.LocalName == step.Local;
    }

    private Boolean __absolute;
    private XPathExpr? __start;
    private List<XPathStep> __steps;
}

// A primary expression that has predicates: (expression)[1].
internal class XPathFilterExpr : XPathExpr
{
    public XPathFilterExpr(XPathExpr inner, List<XPathExpr> predicates)
    {
        __inner = inner;
        __predicates = predicates;
    }

    public override Object Eval(XPathContext c)
    {
        Object v = __inner.Eval(c);

        if (!XPathValue.IsSet(v))
            throw new XmlException("A predicate needs a node set.");

        List<XmlNode> nodes = (List<XmlNode>)v;

        for (Int32 p = 0; p < __predicates.Count; p++)
            nodes = XPathPathExpr.__Filter(__predicates[p], nodes, c);

        return nodes;
    }

    private XPathExpr __inner;
    private List<XPathExpr> __predicates;
}

////////// ////////// ////////// ////////// //////////

// The nodes of an axis, in the order of the axis (the nearest first for the axes that go back).
internal static class XPathAxes
{
    public static Void Collect(Int32 axis, XmlNode n, List<XmlNode> into)
    {
        switch (axis)
        {
            case 0:
                for (XmlNode? c = n.NodeFirst; c != null; c = c.NodeNext)
                    into.Add(c);

                break;

            case 1:
                __Descendants(n, into);
                break;

            case 2:
                into.Add(n);
                __Descendants(n, into);
                break;

            case 3:
            {
                XmlNode? p = __Parent(n);

                if (p != null)
                    into.Add(p);

                break;
            }

            case 4:
                for (XmlNode? a = __Parent(n); a != null; a = __Parent(a))
                    into.Add(a);

                break;

            case 5:
                for (XmlNode? a = n; a != null; a = __Parent(a))
                    into.Add(a);

                break;

            case 6:
                if (n.NodeType != XmlNodeType.Attribute)
                {
                    for (XmlNode? s = n.NodeNext; s != null; s = s.NodeNext)
                        into.Add(s);
                }

                break;

            case 7:
                if (n.NodeType != XmlNodeType.Attribute)
                {
                    for (XmlNode? s = n.NodePrev; s != null; s = s.NodePrev)
                        into.Add(s);
                }

                break;

            case 8:
            {
                // The attributes have their element's descendants after them.
                XmlNode? cur = n;

                if (n.NodeType == XmlNodeType.Attribute)
                {
                    cur = ((XmlAttribute)n).OwnerElement;

                    if (cur != null)
                        __Descendants(cur, into);
                }

                for (XmlNode? a = cur; a != null; a = __Parent(a))
                {
                    for (XmlNode? s = a.NodeNext; s != null; s = s.NodeNext)
                    {
                        into.Add(s);
                        __Descendants(s, into);
                    }
                }

                break;
            }

            case 9:
            {
                XmlNode? cur = n.NodeType == XmlNodeType.Attribute ? ((XmlAttribute)n).OwnerElement : n;

                for (XmlNode? a = cur; a != null; a = __Parent(a))
                {
                    for (XmlNode? s = a.NodePrev; s != null; s = s.NodePrev)
                        __SubtreeBackwards(s, into);
                }

                break;
            }

            case 10:
                if (n.NodeType == XmlNodeType.Element)
                {
                    XmlAttributeCollection attrs = n.Attributes;

                    // The declarations of the namespaces are not attributes for the language.
                    for (Int32 k = 0; k < attrs.Count; k++)
                    {
                        if (attrs[k].NamespaceURI != XmlNames.Xmlns)
                            into.Add(attrs[k]);
                    }
                }

                break;

            case 11:
                into.Add(n);
                break;

            default:
                break;
        }
    }

    private static XmlNode? __Parent(XmlNode n)
    {
        return n.NodeType == XmlNodeType.Attribute ? ((XmlAttribute)n).OwnerElement : n.NodeParent;
    }

    private static Void __Descendants(XmlNode n, List<XmlNode> into)
    {
        for (XmlNode? c = n.NodeFirst; c != null; c = c.NodeNext)
        {
            into.Add(c);
            __Descendants(c, into);
        }
    }

    // The node and its descendants, the last of the document first.
    private static Void __SubtreeBackwards(XmlNode n, List<XmlNode> into)
    {
        for (XmlNode? c = n.NodeLast; c != null; c = c.NodePrev)
            __SubtreeBackwards(c, into);

        into.Add(n);
    }
}

////////// ////////// ////////// ////////// //////////

internal class XPathFunctionExpr : XPathExpr
{
    public XPathFunctionExpr(String name, List<XPathExpr> args)
    {
        __name = name;
        __args = args;
    }

    private String __Arg(XPathContext c, Int32 index) => XPathValue.ToStringValue(__args[index].Eval(c));

    private Double __Num(XPathContext c, Int32 index) => XPathValue.ToNumber(__args[index].Eval(c));

    // The string of the argument, the string of the context node when there is none.
    private String __ArgOrNode(XPathContext c) => __args.Count == 0 ? XPathValue.StringOf(c.Node) : __Arg(c, 0);

    private Void __Count(Int32 min, Int32 max)
    {
        if (__args.Count < min || __args.Count > max)
            throw new XmlException("Function '" + __name + "' has a wrong number of arguments.");
    }

    // The first node of the set that the argument is, or the context node.
    private XmlNode? __NodeArg(XPathContext c)
    {
        if (__args.Count == 0)
            return c.Node;

        Object v = __args[0].Eval(c);

        if (!XPathValue.IsSet(v))
            throw new XmlException("Function '" + __name + "' needs a node set.");

        List<XmlNode> set = (List<XmlNode>)v;
        return set.Count == 0 ? null : XPathValue.Sorted(set)[0];
    }

    public override Object Eval(XPathContext c)
    {
        switch (__name)
        {
            case "last":
                __Count(0, 0);
                return (Double)c.Size;

            case "position":
                __Count(0, 0);
                return (Double)c.Position;

            case "count":
            {
                __Count(1, 1);
                Object v = __args[0].Eval(c);

                if (!XPathValue.IsSet(v))
                    throw new XmlException("Function 'count' needs a node set.");

                return (Double)((List<XmlNode>)v).Count;
            }

            case "local-name":
            {
                __Count(0, 1);
                XmlNode? n = __NodeArg(c);
                return n == null || n.NodeType == XmlNodeType.Text ? "" : (n.NodeType == XmlNodeType.ProcessingInstruction ? n.Name : n.LocalName);
            }

            case "namespace-uri":
            {
                __Count(0, 1);
                XmlNode? n = __NodeArg(c);
                return n == null ? "" : n.NamespaceURI;
            }

            case "name":
            {
                __Count(0, 1);
                XmlNode? n = __NodeArg(c);
                return n == null || n.NodeType == XmlNodeType.Text || n.NodeType == XmlNodeType.Comment ? "" : n.Name;
            }

            case "string":
                __Count(0, 1);
                return __ArgOrNode(c);

            case "concat":
            {
                if (__args.Count < 2)
                    throw new XmlException("Function 'concat' has a wrong number of arguments.");

                StringBuilder sb = new StringBuilder();

                for (Int32 k = 0; k < __args.Count; k++)
                    sb.Append(__Arg(c, k));

                return sb.ToString();
            }

            case "starts-with":
                __Count(2, 2);
                return __Arg(c, 0).StartsWith(__Arg(c, 1));

            case "contains":
                __Count(2, 2);
                return __Arg(c, 0).IndexOf(__Arg(c, 1)) >= 0;

            case "substring-before":
            {
                __Count(2, 2);
                String s = __Arg(c, 0);
                Int32 at = s.IndexOf(__Arg(c, 1));
                return at < 0 ? "" : s.Substring(0, at);
            }

            case "substring-after":
            {
                __Count(2, 2);
                String s = __Arg(c, 0);
                String t = __Arg(c, 1);
                Int32 at = s.IndexOf(t);
                return at < 0 ? "" : s.Substring(at + t.Length);
            }

            case "substring":
                __Count(2, 3);
                return __Substring(c);

            case "string-length":
                __Count(0, 1);
                return (Double)__ArgOrNode(c).Length;

            case "normalize-space":
            {
                __Count(0, 1);
                String s = __ArgOrNode(c);
                StringBuilder sb = new StringBuilder();
                Boolean pending = false;

                for (Int32 k = 0; k < s.Length; k++)
                {
                    if (XmlConvert.IsWhitespaceChar(s[k]))
                    {
                        pending = sb.Length > 0;
                    }
                    else
                    {
                        if (pending)
                            sb.Append(' ');

                        pending = false;
                        sb.Append(s[k]);
                    }
                }

                return sb.ToString();
            }

            case "translate":
            {
                __Count(3, 3);
                String s = __Arg(c, 0);
                String source = __Arg(c, 1);
                String to = __Arg(c, 2);
                StringBuilder sb = new StringBuilder();

                for (Int32 k = 0; k < s.Length; k++)
                {
                    Int32 at = source.IndexOf(s[k]);

                    if (at < 0)
                        sb.Append(s[k]);
                    else if (at < to.Length)
                        sb.Append(to[at]);
                }

                return sb.ToString();
            }

            case "boolean":
                __Count(1, 1);
                return XPathValue.ToBoolean(__args[0].Eval(c));

            case "not":
                __Count(1, 1);
                return !XPathValue.ToBoolean(__args[0].Eval(c));

            case "true":
                __Count(0, 0);
                return true;

            case "false":
                __Count(0, 0);
                return false;

            case "number":
            {
                __Count(0, 1);
                return __args.Count == 0 ? XPathValue.ParseNumber(XPathValue.StringOf(c.Node)) : XPathValue.ToNumber(__args[0].Eval(c));
            }

            case "sum":
            {
                __Count(1, 1);
                Object v = __args[0].Eval(c);

                if (!XPathValue.IsSet(v))
                    throw new XmlException("Function 'sum' needs a node set.");

                List<XmlNode> set = (List<XmlNode>)v;
                Double total = 0;

                for (Int32 k = 0; k < set.Count; k++)
                    total += XPathValue.ParseNumber(XPathValue.StringOf(set[k]));

                return total;
            }

            case "floor":
                __Count(1, 1);
                return Math.Floor(__Num(c, 0));

            case "ceiling":
                __Count(1, 1);
                return Math.Ceiling(__Num(c, 0));

            case "round":
            {
                __Count(1, 1);
                Double d = __Num(c, 0);
                return Double.IsNaN(d) || Double.IsInfinity(d) ? d : Math.Floor(d + 0.5);
            }

            default:
                throw new XmlException("XPath function '" + __name + "' is not supported.");
        }
    }

    // substring(s, start, length): the characters whose positions (from 1) are from the rounded start, as many as the rounded length.
    private Object __Substring(XPathContext c)
    {
        String s = __Arg(c, 0);
        Double start = __Round(__Num(c, 1));
        Double end = Double.PositiveInfinity;

        if (__args.Count == 3)
            end = start + __Round(__Num(c, 2));

        if (Double.IsNaN(start) || Double.IsNaN(end))
            return "";

        StringBuilder sb = new StringBuilder();

        for (Int32 k = 0; k < s.Length; k++)
        {
            Double position = k + 1;

            if (position >= start && position < end)
                sb.Append(s[k]);
        }

        return sb.ToString();
    }

    private static Double __Round(Double d) => Double.IsNaN(d) || Double.IsInfinity(d) ? d : Math.Floor(d + 0.5);

    private String __name;
    private List<XPathExpr> __args;
}

////////// ////////// ////////// ////////// //////////

// The parser of a path: the text is tokens, the tokens are an expression.
internal class XPathParser
{
    public XPathParser(String text)
    {
        __text = text;
        __tokens = new List<XPathToken>();
        __Lex();
    }

    public static XPathExpr Parse(String text)
    {
        if (text == null)
            throw new ArgumentException("xpath");

        XPathParser parser = new XPathParser(text);
        XPathExpr e = parser.__Or();

        if (parser.__pos < parser.__tokens.Count)
            throw parser.__Error("Unexpected token '" + parser.__tokens[parser.__pos].Text + "'");

        return e;
    }

    private XmlException __Error(String what)
    {
        return new XmlException("'" + __text + "' has an invalid token: " + what + ".");
    }

    // ---- The tokens

    private XPathToken __Add(Char kind, String text)
    {
        XPathToken t = new XPathToken();
        t.Kind = kind;
        t.Text = text;
        __tokens.Add(t);
        return t;
    }

    // An operator may follow the last token (the name that comes is the name of an operator, and * is the multiplication).
    private Boolean __OperatorExpected()
    {
        if (__tokens.Count == 0)
            return false;

        XPathToken last = __tokens[__tokens.Count - 1];

        if (last.Kind != 'o')
            return true;

        switch (last.Text)
        {
            case ")":
            case "]":
            case ".":
            case "..":
                return true;

            default:
                return false;
        }
    }

    private Void __Lex()
    {
        Int32 p = 0;

        while (p < __text.Length)
        {
            Char c = __text[p];

            if (XmlConvert.IsWhitespaceChar(c))
            {
                p++;
                continue;
            }

            if (c == '"' || c == '\'')
            {
                Int32 close = __text.IndexOf(c, p + 1);

                if (close < 0)
                    throw __Error("a string is not closed");

                __Add('s', __text.Substring(p + 1, close - p - 1));
                p = close + 1;
                continue;
            }

            if ((c >= '0' && c <= '9') || (c == '.' && p + 1 < __text.Length && __text[p + 1] >= '0' && __text[p + 1] <= '9'))
            {
                Int32 start = p;

                while (p < __text.Length && __text[p] >= '0' && __text[p] <= '9')
                    p++;

                if (p < __text.Length && __text[p] == '.')
                {
                    p++;

                    while (p < __text.Length && __text[p] >= '0' && __text[p] <= '9')
                        p++;
                }

                XPathToken n = __Add('f', __text.Substring(start, p - start));
                n.Number = Double.Parse(n.Text);
                continue;
            }

            if (XmlConvert.IsStartNCNameChar(c))
            {
                Int32 start = p;

                while (p < __text.Length && XmlConvert.IsNCNameChar(__text[p]))
                    p++;

                String name = __text.Substring(start, p - start);

                // prefix:name, prefix:* (not the :: of an axis).
                if (p + 1 < __text.Length && __text[p] == ':' && __text[p + 1] != ':')
                {
                    if (__text[p + 1] == '*')
                    {
                        name += ":*";
                        p += 2;
                    }
                    else if (XmlConvert.IsStartNCNameChar(__text[p + 1]))
                    {
                        Int32 q = p + 1;

                        while (q < __text.Length && XmlConvert.IsNCNameChar(__text[q]))
                            q++;

                        name = __text.Substring(start, q - start);
                        p = q;
                    }
                }

                if (__OperatorExpected() && (name == "and" || name == "or" || name == "mod" || name == "div"))
                    __Add('o', name);
                else
                    __Add('n', name);

                continue;
            }

            // The operators and the punctuation.
            String two = p + 1 < __text.Length ? __text.Substring(p, 2) : "";

            if (two == "//" || two == "::" || two == "!=" || two == "<=" || two == ">=" || two == "..")
            {
                __Add('o', two);
                p += 2;
                continue;
            }

            switch (c)
            {
                case '/':
                case '(':
                case ')':
                case '[':
                case ']':
                case '.':
                case '@':
                case ',':
                case '|':
                case '+':
                case '-':
                case '=':
                case '<':
                case '>':
                    __Add('o', c.ToString());
                    break;

                case '*':
                    // A name test or the multiplication.
                    __Add(__OperatorExpected() ? 'o' : 'n', "*");
                    break;

                default:
                    throw __Error("'" + c + "' is not a valid character");
            }

            p++;
        }
    }

    // ---- The grammar

    private Boolean __Is(String op) => __pos < __tokens.Count && __tokens[__pos].Kind == 'o' && __tokens[__pos].Text == op;

    private Boolean __Eat(String op)
    {
        if (!__Is(op))
            return false;

        __pos++;
        return true;
    }

    private Void __Expect(String op)
    {
        if (!__Eat(op))
            throw __Error("'" + op + "' is expected");
    }

    private XPathExpr __Or()
    {
        XPathExpr left = __And();

        while (__Eat("or"))
            left = new XPathBinaryExpr("or", left, __And());

        return left;
    }

    private XPathExpr __And()
    {
        XPathExpr left = __Equality();

        while (__Eat("and"))
            left = new XPathBinaryExpr("and", left, __Equality());

        return left;
    }

    private XPathExpr __Equality()
    {
        XPathExpr left = __Relational();

        while (true)
        {
            if (__Eat("="))
                left = new XPathBinaryExpr("=", left, __Relational());
            else if (__Eat("!="))
                left = new XPathBinaryExpr("!=", left, __Relational());
            else
                return left;
        }

        return left;
    }

    private XPathExpr __Relational()
    {
        XPathExpr left = __Additive();

        while (true)
        {
            if (__Eat("<"))
                left = new XPathBinaryExpr("<", left, __Additive());
            else if (__Eat("<="))
                left = new XPathBinaryExpr("<=", left, __Additive());
            else if (__Eat(">"))
                left = new XPathBinaryExpr(">", left, __Additive());
            else if (__Eat(">="))
                left = new XPathBinaryExpr(">=", left, __Additive());
            else
                return left;
        }

        return left;
    }

    private XPathExpr __Additive()
    {
        XPathExpr left = __Multiplicative();

        while (true)
        {
            if (__Eat("+"))
                left = new XPathBinaryExpr("+", left, __Multiplicative());
            else if (__Eat("-"))
                left = new XPathBinaryExpr("-", left, __Multiplicative());
            else
                return left;
        }

        return left;
    }

    private XPathExpr __Multiplicative()
    {
        XPathExpr left = __Unary();

        while (true)
        {
            if (__Eat("*"))
                left = new XPathBinaryExpr("*", left, __Unary());
            else if (__Eat("div"))
                left = new XPathBinaryExpr("div", left, __Unary());
            else if (__Eat("mod"))
                left = new XPathBinaryExpr("mod", left, __Unary());
            else
                return left;
        }

        return left;
    }

    private XPathExpr __Unary()
    {
        if (__Eat("-"))
            return new XPathNegateExpr(__Unary());

        return __Union();
    }

    private XPathExpr __Union()
    {
        XPathExpr first = __PathExpr();

        if (!__Is("|"))
            return first;

        List<XPathExpr> parts = new List<XPathExpr>();
        parts.Add(first);

        while (__Eat("|"))
            parts.Add(__PathExpr());

        return new XPathUnionExpr(parts);
    }

    // A path, or a primary expression that has predicates and steps after it.
    private XPathExpr __PathExpr()
    {
        if (__pos >= __tokens.Count)
            throw __Error("the expression is not complete");

        XPathToken t = __tokens[__pos];
        Boolean primary = t.Kind == 'f' || t.Kind == 's' || (t.Kind == 'o' && t.Text == "(");

        // A function call: a name that is not a node type and has a parenthesis after it.
        if (t.Kind == 'n' && __pos + 1 < __tokens.Count && __tokens[__pos + 1].Kind == 'o' && __tokens[__pos + 1].Text == "("
                && !__IsNodeType(t.Text))
            primary = true;

        if (!primary)
            return __LocationPath();

        XPathExpr e = __Primary();

        if (__Is("["))
        {
            List<XPathExpr> predicates = new List<XPathExpr>();

            while (__Is("["))
                predicates.Add(__Predicate());

            e = new XPathFilterExpr(e, predicates);
        }

        if (__Is("/") || __Is("//"))
        {
            List<XPathStep> steps = new List<XPathStep>();
            __RelativeSteps(steps, true);
            return new XPathPathExpr(false, e, steps);
        }

        return e;
    }

    private static Boolean __IsNodeType(String name) => name == "node" || name == "text" || name == "comment" || name == "processing-instruction";

    private XPathExpr __Primary()
    {
        XPathToken t = __tokens[__pos];

        if (t.Kind == 'f')
        {
            __pos++;
            return new XPathLiteralExpr(t.Number);
        }

        if (t.Kind == 's')
        {
            __pos++;
            return new XPathLiteralExpr(t.Text);
        }

        if (__Eat("("))
        {
            XPathExpr inner = __Or();
            __Expect(")");
            return inner;
        }

        // name ( arguments )
        __pos += 2;
        List<XPathExpr> args = new List<XPathExpr>();

        if (!__Is(")"))
        {
            args.Add(__Or());

            while (__Eat(","))
                args.Add(__Or());
        }

        __Expect(")");
        return new XPathFunctionExpr(t.Text, args);
    }

    private XPathExpr __Predicate()
    {
        __Expect("[");
        XPathExpr e = __Or();
        __Expect("]");
        return e;
    }

    // A path of steps: /a/b, a//b, //a, / .
    private XPathExpr __LocationPath()
    {
        List<XPathStep> steps = new List<XPathStep>();

        if (__Is("/") || __Is("//"))
        {
            Boolean deep = __Is("//");
            __pos++;

            if (deep)
            {
                steps.Add(__DescendantStep());
                __Step(steps);
            }
            else if (__pos < __tokens.Count && __StartsStep())
            {
                __Step(steps);
            }

            __RelativeSteps(steps, false);
            return new XPathPathExpr(true, null, steps);
        }

        __Step(steps);
        __RelativeSteps(steps, false);
        return new XPathPathExpr(false, null, steps);
    }

    private Boolean __StartsStep()
    {
        XPathToken t = __tokens[__pos];
        return t.Kind == 'n' || (t.Kind == 'o' && (t.Text == "." || t.Text == ".." || t.Text == "@"));
    }

    // The steps that follow a first one: /b, //c (when the first one is already read) or, from a primary expression, the / or the //.
    private Void __RelativeSteps(List<XPathStep> steps, Boolean required)
    {
        Boolean first = required;

        while (__Is("/") || __Is("//"))
        {
            Boolean deep = __Is("//");
            __pos++;

            if (deep)
                steps.Add(__DescendantStep());

            __Step(steps);
            first = false;
        }
    }

    // //  is /descendant-or-self::node()/ .
    private XPathStep __DescendantStep()
    {
        XPathStep s = new XPathStep();
        s.Axis = XPathAxis.DescendantOrSelf;
        s.Test = 6;
        return s;
    }

    // One step: axis::test[predicates], @name, ., .. .
    private Void __Step(List<XPathStep> steps)
    {
        if (__pos >= __tokens.Count)
            throw __Error("a step is expected");

        XPathStep step = new XPathStep();
        XPathToken t = __tokens[__pos];

        if (__Eat("."))
        {
            step.Axis = XPathAxis.Self;
            step.Test = 6;
            steps.Add(step);
            return;
        }

        if (__Eat(".."))
        {
            step.Axis = XPathAxis.Parent;
            step.Test = 6;
            steps.Add(step);
            return;
        }

        step.Axis = XPathAxis.Child;

        if (__Eat("@"))
        {
            step.Axis = XPathAxis.Attribute;
        }
        else if (t.Kind == 'n' && __pos + 1 < __tokens.Count && __tokens[__pos + 1].Kind == 'o' && __tokens[__pos + 1].Text == "::")
        {
            Int32 axis = XPathAxis.Parse(t.Text);

            if (axis < 0)
                throw __Error("'" + t.Text + "' is not an axis");

            step.Axis = axis;
            __pos += 2;
        }

        // The test of the nodes.
        if (__pos >= __tokens.Count || __tokens[__pos].Kind != 'n')
            throw __Error("a name is expected");

        XPathToken test = __tokens[__pos];
        __pos++;

        if (__IsNodeType(test.Text) && __Is("("))
        {
            __pos++;

            switch (test.Text)
            {
                case "node":
                    step.Test = 6;
                    break;

                case "text":
                    step.Test = 3;
                    break;

                case "comment":
                    step.Test = 4;
                    break;

                default:
                    step.Test = 5;

                    if (__pos < __tokens.Count && __tokens[__pos].Kind == 's')
                    {
                        step.Local = __tokens[__pos].Text;
                        __pos++;
                    }

                    break;
            }

            __Expect(")");
        }
        else if (test.Text == "*")
        {
            step.Test = 1;
        }
        else
        {
            Int32 colon = test.Text.IndexOf(':');

            if (colon < 0)
            {
                step.Test = 0;
                step.Local = test.Text;
            }
            else
            {
                step.Prefix = test.Text.Substring(0, colon);
                String rest = test.Text.Substring(colon + 1);

                if (rest == "*")
                {
                    step.Test = 2;
                }
                else
                {
                    step.Test = 0;
                    step.Local = rest;
                }
            }
        }

        while (__Is("["))
            step.Predicates.Add(__Predicate());

        steps.Add(step);
    }

    private String __text;
    private List<XPathToken> __tokens;
    private Int32 __pos;
}
