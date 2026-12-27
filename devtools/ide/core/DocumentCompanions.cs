/*
 *  April.Ide.Core.dll
 *
 *  DocumentCompanions: what is shown beside the code of a document: a library (the designer of forms) adds a factory, and every editor view asks the factories for the
 *  control of its document. A factory gets the document and the text box of its code (to move the caret and to select) and answers the control, or null when the
 *  document is not one that it knows.
 */

using System;
using System.Collections;
using System.Forms;

public static class DocumentCompanions
{
    public static List<Func<Control?, Document, TextBox>> Factories = new List<Func<Control?, Document, TextBox>>();

    public static void Add(Func<Control?, Document, TextBox> factory)
    {
        Factories.Add(factory);
    }

    // The control of the first factory that knows the document; null when there is none.
    public static Control? Create(Document document, TextBox code)
    {
        for (int i = 0; i < Factories.Count; i++)
        {
            Control? c = Factories[i](document, code);
            if (c != null)
                return c;
        }

        return null;
    }
}
