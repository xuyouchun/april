/* EXPECT
start D
explorer left V([ex]:20 D:80)
output bottom H(V([ex]:20 D:80):70 [out]:30)
tabs H(V([ex]:20 D:80):70 [out,prob,sea]:30) active 2
search under explorer H(V(H([ex]:60 [sea]:40):20 D:80):70 [out,prob]:30)
problems right of documents H(V(H([ex]:60 [sea]:40):20 D:56 [prob]:24):70 [out]:30)
text SH[7000;3000]{SV[2000;5600;2400]{SH[6000;4000]{G[0]{ex},G[0]{sea}},D,G[0]{prob}},G[0]{out}}|
hide search H(V([ex]:20 D:56 [prob]:24):70 [out]:30) hidden sea shown False
show search V([sea]:40 H(V([ex]:20 D:56 [prob]:24):70 [out]:30):60) hidden []
hide both H(V(D:70 [prob]:30):70 [out]:30)
show search alone V([sea]:40 H(V(D:70 [prob]:30):70 [out]:30):60)
restore True H(V(H([ex]:60 [sea]:40):20 D:56 [prob]:24):70 [out]:30) same True
bad text False False True
unknown V([ex]:20 D:80) hidden []
self V(D:70 [a,b]:30) -> V(D:70 [a]:15 [b]:15)
split own group V(D:82 H([b]:50 [a]:50):18)
all hidden D
auto start H(V([qa,qb]:25 D:75):70 [qc]:30)
auto hide H(D:70 [qc]:30) left qb,qa a True shown True group True
auto text SH[7000;3000]{D,G[0]{qc}}||L=qb,qa
pin V([qa,qb]:25 H(D:70 [qc]:30):75) left [] active qa
auto bottom V([qa,qb]:25 D:75) bottom qc SV[2500;7500]{G[0]{qa,qb},D}||B=qc
auto restore True V([qa,qb]:25 D:75) bottom qc same True
hide auto qb|qc hidden qa False True
dock auto V([qa]:13 [qc]:13 D:75) bottom []
float one H(V([wa]:25 D:75):70 [wc]:30) floats 1 True shown True True
float group V([wa]:25 D:75) floats 2
float text SV[2500;7500]{G[0]{wa},D}||F=wb@100,120,300,200,0;wc@10,20,400,250,0
float restore True V([wa]:25 D:75) floats 2 100,300 same True
unfloat V([wa,wb]:25 D:75) floats 1
hide floating 0 hidden wc False
tab into window 1 3 D
no split in window 3
documents 2 V([wa]:25 D:45 D:30)
text SV[2500;4500]{G[0]{wa},D}|
removed 1 V([wa]:36 D:64)
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;

class DockLayoutTest
{
    static String Show(DockNode n)
    {
        DockGroupNode g = n as DockGroupNode;
        if (g != null)
        {
            if (g.IsDocument)
                return "D";

            String s = "[";
            for (Int32 i = 0; i < g.Panels.Count; i++)
                s += (i > 0 ? "," : "") + g.Panels[i].Id;

            return s + "]";
        }

        DockSplitNode sp = (DockSplitNode)n;
        String r = (sp.Orientation == Orientation.Vertical ? "V" : "H") + "(";
        for (Int32 i = 0; i < sp.Children.Count; i++)
            r += (i > 0 ? " " : "") + Show(sp.Children[i]) + ":" + (Int32)(sp.Weights[i] * 100 + 0.5f);

        return r + ")";
    }

    static String Hidden(DockLayout l)
    {
        String s = "";
        for (Int32 i = 0; i < l.Hidden.Count; i++)
            s += (i > 0 ? "," : "") + l.Hidden[i].Id;

        return s;
    }

    static String Auto(DockLayout l, DockSide side)
    {
        List<DockPanel> list = l.AutoHiddenAt(side);
        String s = "";
        for (Int32 i = 0; i < list.Count; i++)
            s += (i > 0 ? "," : "") + list[i].Id;

        return s;
    }

    static Boolean Same(DockLayout a, DockLayout b) => a.Serialize() == b.Serialize();

    public static void Main()
    {
        Application.Initialize("dock", "null");

        Panel doc = new Panel();
        DockLayout l = new DockLayout(doc);
        DockPanel ex = new DockPanel("ex", "Explorer"), outp = new DockPanel("out", "Output"), prob = new DockPanel("prob", "Problems"), sea = new DockPanel("sea", "Search");
        List<DockPanel> all = new List<DockPanel>();
        all.Add(ex); all.Add(outp); all.Add(prob); all.Add(sea);

        Console.WriteLine("start " + Show(l.Root));

        l.AddToEdge(ex, DockSide.Left, 0.2f);
        Console.WriteLine("explorer left " + Show(l.Root));

        l.AddToEdge(outp, DockSide.Bottom, 0.3f);
        Console.WriteLine("output bottom " + Show(l.Root));

        l.Dock(prob, l.GroupOf(outp), DockPosition.Center, 0.5f);
        l.Dock(sea, l.GroupOf(outp), DockPosition.Center, 0.5f);
        Console.WriteLine("tabs " + Show(l.Root) + " active " + l.GroupOf(outp).Active);

        l.Dock(sea, l.GroupOf(ex), DockPosition.Bottom, 0.4f);
        Console.WriteLine("search under explorer " + Show(l.Root));

        l.Dock(prob, l.Documents, DockPosition.Right, 0.3f);
        Console.WriteLine("problems right of documents " + Show(l.Root));

        String text = l.Serialize();
        Console.WriteLine("text " + text);

        l.Hide(sea);
        Console.WriteLine("hide search " + Show(l.Root) + " hidden " + Hidden(l) + " shown " + l.IsShown(sea));

        l.Show(sea);
        Console.WriteLine("show search " + Show(l.Root) + " hidden [" + Hidden(l) + "]");

        l.Hide(ex);
        l.Hide(sea);
        Console.WriteLine("hide both " + Show(l.Root));
        l.Show(sea);
        Console.WriteLine("show search alone " + Show(l.Root));

        // Back to the text.
        DockLayout m = new DockLayout(new Panel());
        Boolean ok = m.Restore(text, all);
        Console.WriteLine("restore " + ok + " " + Show(m.Root) + " same " + (m.Serialize() == text));

        Console.WriteLine("bad text " + m.Restore("garbage", all) + " " + m.Restore("SV[5000;5000]{G[0]{ex},G[0]{out}}|", all) + " " + (m.Serialize() == text));

        DockLayout n = new DockLayout(new Panel());
        List<DockPanel> some = new List<DockPanel>();
        some.Add(ex);
        n.Restore("SV[2000;8000]{G[0]{ex,zz},SH[7000;3000]{D,G[0]{gone}}}|out", some);
        Console.WriteLine("unknown " + Show(n.Root) + " hidden [" + Hidden(n) + "]");

        // A group dropped on itself does nothing.
        DockLayout p = new DockLayout(new Panel());
        DockPanel a = new DockPanel("a", "A"), b = new DockPanel("b", "B");
        p.AddToEdge(a, DockSide.Right, 0.3f);
        p.Dock(b, p.GroupOf(a), DockPosition.Center, 0.5f);
        String before = Show(p.Root);
        p.Dock(b, p.GroupOf(a), DockPosition.Center, 0.5f);
        p.Dock(a, p.GroupOf(a), DockPosition.Left, 0.5f);
        Console.WriteLine("self " + before + " -> " + Show(p.Root));

        p.Dock(a, p.GroupOf(b), DockPosition.Bottom, 0.5f);
        Console.WriteLine("split own group " + Show(p.Root));
        p.Hide(a);
        p.Hide(b);
        Console.WriteLine("all hidden " + Show(p.Root));

        // Auto-hide: the group goes to the strip of its edge, with its panels; a pin brings the group back.
        DockLayout q = new DockLayout(new Panel());
        DockPanel qa = new DockPanel("qa", "A"), qb = new DockPanel("qb", "B"), qc = new DockPanel("qc", "C");
        List<DockPanel> qall = new List<DockPanel>();
        qall.Add(qa); qall.Add(qb); qall.Add(qc);
        q.AddToEdge(qa, DockSide.Left, 0.25f);
        q.Dock(qb, q.GroupOf(qa), DockPosition.Center, 0.5f);
        q.AddToEdge(qc, DockSide.Bottom, 0.3f);
        Console.WriteLine("auto start " + Show(q.Root));

        q.AutoHide(qa);
        Console.WriteLine("auto hide " + Show(q.Root) + " left " + Auto(q, DockSide.Left) + " a " + q.IsAutoHidden(qa) + " shown " + q.IsShown(qa) + " group " + (q.GroupOf(qa) == null));

        String autoText = q.Serialize();
        Console.WriteLine("auto text " + autoText);

        q.Pin(qa);
        Console.WriteLine("pin " + Show(q.Root) + " left [" + Auto(q, DockSide.Left) + "] active " + q.GroupOf(qa).ActivePanel.Id);

        q.AutoHide(qc);
        Console.WriteLine("auto bottom " + Show(q.Root) + " bottom " + Auto(q, DockSide.Bottom) + " " + q.Serialize());

        DockLayout r = new DockLayout(new Panel());
        Console.WriteLine("auto restore " + r.Restore(q.Serialize(), qall) + " " + Show(r.Root) + " bottom " + Auto(r, DockSide.Bottom) + " same " + (r.Serialize() == q.Serialize()));

        r.AutoHide(qa);
        r.Hide(qa);
        Console.WriteLine("hide auto " + Auto(r, DockSide.Left) + "|" + Auto(r, DockSide.Bottom) + " hidden " + Hidden(r) + " " + r.IsShown(qa) + " " + r.IsShown(qb));
        r.Show(qa);
        r.Dock(qc, r.GroupOf(qa), DockPosition.Right, 0.5f);
        Console.WriteLine("dock auto " + Show(r.Root) + " bottom [" + Auto(r, DockSide.Bottom) + "]");

        // Windows: a panel (or a group) goes into a window of its own; unfloat brings it back.
        DockLayout w = new DockLayout(new Panel());
        DockPanel wa = new DockPanel("wa", "A"), wb = new DockPanel("wb", "B"), wc = new DockPanel("wc", "C");
        List<DockPanel> wall = new List<DockPanel>();
        wall.Add(wa); wall.Add(wb); wall.Add(wc);
        w.AddToEdge(wa, DockSide.Left, 0.25f);
        w.Dock(wb, w.GroupOf(wa), DockPosition.Center, 0.5f);
        w.AddToEdge(wc, DockSide.Bottom, 0.3f);
        w.Float(wb, new Rectangle(100, 120, 300, 200), false);
        Console.WriteLine("float one " + Show(w.Root) + " floats " + w.Floats.Count + " " + w.IsFloating(wb) + " shown " + w.IsShown(wb) + " " + (w.GroupOf(wb) == null));
        w.Float(wc, new Rectangle(10, 20, 400, 250), true);
        Console.WriteLine("float group " + Show(w.Root) + " floats " + w.Floats.Count);
        String wtext = w.Serialize();
        Console.WriteLine("float text " + wtext);

        DockLayout w2 = new DockLayout(new Panel());
        Console.WriteLine("float restore " + w2.Restore(wtext, wall) + " " + Show(w2.Root) + " floats " + w2.Floats.Count + " " + w2.Floats[0].Bounds.X + "," + w2.Floats[0].Bounds.Width + " same " + (w2.Serialize() == wtext));

        w.Unfloat(wb);
        Console.WriteLine("unfloat " + Show(w.Root) + " floats " + w.Floats.Count);
        w.Hide(wc);
        Console.WriteLine("hide floating " + w.Floats.Count + " hidden " + Hidden(w) + " " + w.IsShown(wc));
        w.Show(wc);
        w.Float(wa, new Rectangle(0, 0, 100, 100), true);
        w.Dock(wc, w.Floats[0].Group, DockPosition.Center, 0.5f);
        Console.WriteLine("tab into window " + w.Floats.Count + " " + w.Floats[0].Group.Panels.Count + " " + Show(w.Root));
        w.Dock(wc, w.Floats[0].Group, DockPosition.Left, 0.5f);
        Console.WriteLine("no split in window " + w.Floats[0].Group.Panels.Count);

        // Groups of documents.
        DockLayout d = new DockLayout(new Panel());
        d.AddToEdge(wa, DockSide.Left, 0.25f);
        DockGroupNode second = d.SplitDocument(d.Documents, DockPosition.Right, new Panel(), 0.4f);
        Console.WriteLine("documents " + d.DocumentGroups().Count + " " + Show(d.Root));
        Console.WriteLine("text " + d.Serialize());
        d.RemoveDocumentGroup(d.Documents);
        d.RemoveDocumentGroup(second);
        Console.WriteLine("removed " + d.DocumentGroups().Count + " " + Show(d.Root));
        Application.Shutdown();
    }
}
