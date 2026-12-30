/*
 *  System.Resources.dll
 *
 *  ResourceItem: one resource of a `.res` file, as the class Resources of the code that the language `res` makes tells it (Resources.Get(name), Resources.GetAll()).
 *  The value is made when it is first read (the Lazy of the property of the class Resources is the one that this reads: both give the same object).
 */

using System;

// What a resource is: a text, an image (a Bitmap) or bytes (a byte[]).
public enum ResourceKind : int
{
    String = 0,
    Image = 1,
    Bytes = 2,
}

public sealed class ResourceItem
{
    private String __name;
    private String __variable;
    private ResourceKind __kind;
    private Delegate<Object> __source;

    public ResourceItem(String name, String variable, ResourceKind kind, Delegate<Object> source)
    {
        __name = name;
        __variable = variable;
        __kind = kind;
        __source = source;
    }

    // The name of the resource, as it is written in the file.
    public String Name => __name;

    // The name that the code has for it (Resources.logo).
    public String Variable => __variable;

    public ResourceKind Kind => __kind;

    // The value: a String, a Bitmap or a byte[] (by Kind); it is made the first time that it is read.
    public Object Value => __source();
}
