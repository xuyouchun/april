/*
 *  System.dll
 *
 *  XNamespace, XName: the names of the elements and of the attributes of LINQ to XML. A name is a local name in a namespace; the same name is the
 *  same object ("{http://ns}local"), so the names are compared by reference.
 */

using Collections;

namespace Text.Xml.Linq;

////////// ////////// ////////// ////////// //////////

// A namespace: the text of its address. XNamespace.None is the absence of a namespace; ns + "name" is the name in it.
public sealed class XNamespace : IStringable
{
    private XNamespace(String name)
    {
        __name = name;
    }

    // The namespace of an address (the same object each time).
    public static XNamespace Get(String namespaceName)
    {
        if (namespaceName == null)
            throw new ArgumentException();

        if (__cache == null)
            __cache = new Dictionary<String, XNamespace>();

        XNamespace found;
        lock (__cache)
        {
            if (!__cache.TryGetValue(namespaceName, out found))
            {
                found = new XNamespace(namespaceName);
                __cache[namespaceName] = found;
            }
        }

        return found;
    }

    public static implicit operator XNamespace(String namespaceName) => namespaceName == null? null : Get(namespaceName);

    // No namespace.
    public static XNamespace None => Get("");

    // The namespace of the attributes xml:lang, xml:space.
    public static XNamespace Xml => Get("http://www.w3.org/XML/1998/namespace");

    // The namespace of the declarations xmlns:prefix.
    public static XNamespace Xmlns => Get("http://www.w3.org/2000/xmlns/");

    public String NamespaceName => __name;

    public XName GetName(String localName) => XName.Get(localName, __name);

    // The name of a namespace and of a local name: ns + "name".
    public static XName operator +(XNamespace ns, String localName) => XName.Get(localName, ns.__name);

    public String ToString() => __name;

    private String __name;

    private static Dictionary<String, XNamespace>? __cache;
}

////////// ////////// ////////// ////////// //////////

// The name of an element or of an attribute. A String is a name ("a", or "{http://ns}a" with the namespace).
public sealed class XName : IStringable
{
    private XName(String localName, XNamespace ns)
    {
        __local = localName;
        __namespace = ns;
    }

    // The name of a local name in a namespace (the same object each time).
    public static XName Get(String localName, String namespaceName)
    {
        if (localName == null || localName.Length == 0)
            throw new ArgumentException("the local name is empty");

        if (namespaceName == null)
            namespaceName = "";

        for (Int32 k = 0; k < localName.Length; k++)
        {
            Char c = localName[k];
            if (c == '{' || c == '}' || c == ' ' || c == '<' || c == '>' || c == ':')
                throw new ArgumentException("the local name '" + localName + "' is not valid");
        }

        if (__cache == null)
            __cache = new Dictionary<String, XName>();

        String key = namespaceName.Length == 0? localName : "{" + namespaceName + "}" + localName;
        XName found;

        lock (__cache)
        {
            if (!__cache.TryGetValue(key, out found))
            {
                found = new XName(localName, XNamespace.Get(namespaceName));
                __cache[key] = found;
            }
        }

        return found;
    }

    // The name of "local" or "{namespace}local".
    public static XName Get(String expandedName)
    {
        if (expandedName == null || expandedName.Length == 0)
            throw new ArgumentException("the name is empty");

        if (expandedName[0] != '{')
            return Get(expandedName, "");

        Int32 close = expandedName.IndexOf('}');
        if (close < 2 || close == expandedName.Length - 1)
            throw new ArgumentException("the name '" + expandedName + "' is not valid");

        return Get(expandedName.Substring(close + 1), expandedName.Substring(1, close - 1));
    }

    public static implicit operator XName(String expandedName) => expandedName == null? null : Get(expandedName);

    public String LocalName => __local;

    public XNamespace Namespace => __namespace;

    public String NamespaceName => __namespace.NamespaceName;

    // "local", or "{namespace}local".
    public String ToString() => __namespace.NamespaceName.Length == 0? __local : "{" + __namespace.NamespaceName + "}" + __local;

    public Boolean Equals(Object? obj) => Utilities.ObjectUtility.ReferenceEquals(this, obj);

    public Int32 GetHashCode() => ToString().GetHashCode();

    public static Boolean operator ==(XName? left, XName? right) => Utilities.ObjectUtility.ReferenceEquals(left, right);

    public static Boolean operator !=(XName? left, XName? right) => !Utilities.ObjectUtility.ReferenceEquals(left, right);

    private String __local;

    private XNamespace __namespace;

    private static Dictionary<String, XName>? __cache;
}
