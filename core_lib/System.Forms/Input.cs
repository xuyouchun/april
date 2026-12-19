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
    public int X, Y;
    public MouseButton Button;
    public int Clicks;                // 1 or 2 (a double click)
    public Modifiers Modifiers;
    public int DeltaX, DeltaY;        // the wheel: 120 for a notch
    public bool Handled;             // the wheel goes to the parents of a control that does not set it

    public MouseEvent(int x, int y, MouseButton button, int clicks, Modifiers modifiers)
    {
        X = x; Y = y; Button = button; Clicks = clicks; Modifiers = modifiers;
    }
}

public class KeyEvent
{
    public Key Key;
    public Modifiers Modifiers;
    public bool Repeat;
    public bool Handled;             // a control that used the key sets it so that the parents do not see it

    public KeyEvent(Key key, Modifiers modifiers, bool repeat)
    {
        Key = key; Modifiers = modifiers; Repeat = repeat;
    }

    public bool Control => (Modifiers & Modifiers.Control) != 0 && (Modifiers & Modifiers.Alt) == 0;
    public bool Shift => (Modifiers & Modifiers.Shift) != 0;
}
