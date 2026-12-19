/*
 *  System.Forms.dll
 *
 *  Theme: the colors, the sizes and the fonts of the controls. A window has one; it is made for a scale (device pixels for a pixel of 96 dpi) and for a light or dark
 *  mode. The controls draw themselves with it, so a theme is all that changes the look.
 */

import System;
import System.Drawing;

using System;
using System.Drawing;
using System.Forms.Platform;

public class Theme
{
    public Boolean Dark;
    public Single Scale = 1.0f;

    public Color Window, Text, TextDisabled, Border, BorderFocus, Panel;
    public Color ButtonFace, ButtonHover, ButtonPressed, ButtonBorder, ButtonDisabled;
    public Color Field, FieldDisabled, Selection, SelectionInactive, SelectionText, Caret, Accent, AccentText;
    public Color ScrollTrack, ScrollThumb, ScrollThumbHover;
    public Color Composition;

    public Font Font;               // the font of the interface
    public Font MonoFont;           // the font of the code

    // The metrics, device pixels.
    public Int32 Radius, Padding, Spacing, CaretWidth, BorderWidth, ScrollBarWidth;

    // true: the built-in bitmap font of System.Drawing is used (the same pixels on every system: the tests set it).
    public static Boolean UseBuiltinFont = false;

    public Int32 Px(Int32 value) => (Int32)(value * Scale + 0.5f);

    // The theme of the system (light or dark) for the scale.
    public static Theme Create(Boolean dark, Single scale)
    {
        Theme t = new Theme();
        t.Dark = dark;
        t.Scale = scale;

        if (dark)
        {
            t.Window = Color.FromArgb(31, 31, 31);
            t.Panel = Color.FromArgb(37, 37, 38);
            t.Text = Color.FromArgb(230, 230, 230);
            t.TextDisabled = Color.FromArgb(120, 120, 120);
            t.Border = Color.FromArgb(70, 70, 70);
            t.BorderFocus = Color.FromArgb(0, 120, 212);
            t.ButtonFace = Color.FromArgb(55, 55, 58);
            t.ButtonHover = Color.FromArgb(70, 70, 74);
            t.ButtonPressed = Color.FromArgb(45, 45, 48);
            t.ButtonBorder = Color.FromArgb(90, 90, 94);
            t.ButtonDisabled = Color.FromArgb(40, 40, 42);
            t.Field = Color.FromArgb(24, 24, 24);
            t.FieldDisabled = Color.FromArgb(40, 40, 40);
            t.Selection = Color.FromArgb(38, 79, 120);
            t.SelectionInactive = Color.FromArgb(60, 60, 60);
            t.SelectionText = Color.FromArgb(255, 255, 255);
            t.Caret = Color.FromArgb(235, 235, 235);
            t.Accent = Color.FromArgb(0, 120, 212);
            t.AccentText = Color.FromArgb(255, 255, 255);
            t.ScrollTrack = Color.FromArgb(37, 37, 38);
            t.ScrollThumb = Color.FromArgb(90, 90, 92);
            t.ScrollThumbHover = Color.FromArgb(120, 120, 122);
        }
        else
        {
            t.Window = Color.FromArgb(243, 243, 243);
            t.Panel = Color.FromArgb(249, 249, 249);
            t.Text = Color.FromArgb(27, 27, 27);
            t.TextDisabled = Color.FromArgb(150, 150, 150);
            t.Border = Color.FromArgb(200, 200, 200);
            t.BorderFocus = Color.FromArgb(0, 103, 192);
            t.ButtonFace = Color.FromArgb(253, 253, 253);
            t.ButtonHover = Color.FromArgb(246, 246, 246);
            t.ButtonPressed = Color.FromArgb(235, 235, 235);
            t.ButtonBorder = Color.FromArgb(205, 205, 205);
            t.ButtonDisabled = Color.FromArgb(245, 245, 245);
            t.Field = Color.FromArgb(255, 255, 255);
            t.FieldDisabled = Color.FromArgb(240, 240, 240);
            t.Selection = Color.FromArgb(173, 214, 255);
            t.SelectionInactive = Color.FromArgb(220, 220, 220);
            t.SelectionText = Color.FromArgb(0, 0, 0);
            t.Caret = Color.FromArgb(20, 20, 20);
            t.Accent = Color.FromArgb(0, 103, 192);
            t.AccentText = Color.FromArgb(255, 255, 255);
            t.ScrollTrack = Color.FromArgb(240, 240, 240);
            t.ScrollThumb = Color.FromArgb(190, 190, 190);
            t.ScrollThumbHover = Color.FromArgb(150, 150, 150);
        }

        t.Composition = t.Accent;
        t.Radius = t.Px(4);
        t.Padding = t.Px(6);
        t.Spacing = t.Px(6);
        t.CaretWidth = Math.Max(1, t.Px(1));
        t.BorderWidth = Math.Max(1, t.Px(1));
        t.ScrollBarWidth = t.Px(14);

        if (UseBuiltinFont)
        {
            t.Font = Font.Builtin(Math.Max(9, t.Px(9)));
            t.MonoFont = t.Font;
        }
        else
        {
            t.Font = new Font("Segoe UI", t.Px(14));
            t.MonoFont = new Font("Consolas", t.Px(14));
        }

        return t;
    }

    // The theme that follows the mode of the system.
    public static Theme ForSystem(Single scale)
    {
        Boolean dark = Host.IsInitialized && Host.Info.Dark;
        return Create(dark, scale);
    }
}
