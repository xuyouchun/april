/*
 *  System.Forms.dll
 *
 *  PropertyAttribute: what a designer's property editor shows about a property (or an event) of a control or of a component: its text under the rows, its group, whether it is
 *  listed, whether it can be edited, its name, and its default value. A property that has none is listed, in the group Misc, with no text.
 *
 *      [Property("The width of the control, in pixels.", Category = "Layout", Default = 100)]
 *      public int Width { get; set; }
 *
 *      [Property(Visible = false)]
 *      public object? Tag { get; set; }
 *
 *  A property that overrides another one takes the attribute of the property that it overrides, when it has none.
 */

using System;

// Whether the property editor lets a value be edited.
public enum ReadOnlyMode
{
    Auto,       // by the code: a property that has no public setter (or only an init one) is read only
    Yes,        // read only, even when the property can be set
    No          // it can be edited, even when the code has no public setter (the designer writes it itself)
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Event, AllowMultiple = false, Inherited = true)]
public class PropertyAttribute : Attribute
{
    // The text that the box under the rows shows when the property is selected.
    public string? Description;

    // The group of the property in the property editor: a new name makes a new group. Null is Misc.
    public string? Category;

    // Whether the property editor lists it.
    public bool Visible = true;

    // Whether it is shown but cannot be edited: it is drawn as a disabled row.
    public ReadOnlyMode ReadOnly;

    // The name that the property editor shows, when it is not the one of the property.
    public string? DisplayName;

    // The value that the property has when the form file does not set it: a value that is not it makes the row bold. A number is compared as a number, the case of a text
    // does not matter; the value of an enum is its name as a text (Default = "None"): an enum constant in an attribute is its number.
    public object? Default;

    public PropertyAttribute()
    {
    }

    public PropertyAttribute(string? description)
    {
        Description = description;
    }
}
