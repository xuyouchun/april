/*
 *  System.Forms.dll
 *
 *  StatusSection: one part of a StatusBar as a form file says it (`StatusSection s (text: "Ready", width: 120)` inside the `StatusBar`). Width 0 takes what is left.
 */

using System;
using System.Collections;
using System.Drawing;

public class StatusSection : Component
{
    private string __text = "";
    private int __width;

    [Property("The text of the part.", Category = "Appearance")]
    public string Text
    {
        get => __text;
        set { __text = value == null ? "" : value; }
    }

    [Property("The width of the part in pixels; 0 takes what the others leave.", Category = "Layout", Default = 0)]
    public int Width
    {
        get => __width;
        set { __width = value; }
    }
}
