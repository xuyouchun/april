/*
 *  System.Forms.dll
 *
 *  The input that the controls get: mouse, keys, typed text. The coordinates of the mouse are the ones of the control that gets the event.
 */

import System;

using System;
using System.Forms.Platform;

public class MouseEvent
{
    public Int32 X, Y;
    public MouseButton Button;
    public Int32 Clicks;                // 1 or 2 (a double click)
    public Modifiers Modifiers;
    public Int32 DeltaX, DeltaY;        // the wheel: 120 for a notch
    public Boolean Handled;             // the wheel goes to the parents of a control that does not set it

    public MouseEvent(Int32 x, Int32 y, MouseButton button, Int32 clicks, Modifiers modifiers)
    {
        X = x; Y = y; Button = button; Clicks = clicks; Modifiers = modifiers;
    }
}

public class KeyEvent
{
    public Key Key;
    public Modifiers Modifiers;
    public Boolean Repeat;
    public Boolean Handled;             // a control that used the key sets it so that the parents do not see it

    public KeyEvent(Key key, Modifiers modifiers, Boolean repeat)
    {
        Key = key; Modifiers = modifiers; Repeat = repeat;
    }

    public Boolean Control => (Modifiers & Modifiers.Control) != 0 && (Modifiers & Modifiers.Alt) == 0;
    public Boolean Shift => (Modifiers & Modifiers.Shift) != 0;
}
