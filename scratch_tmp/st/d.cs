using System;
static class U {
  public static int G(int a) { Func<int,int> f = x => x + a; int H(int y) { return y + a; } return f(1) + H(2); }
  public static int P { get; set; }
  public static event Action E;
  public static T Id<T>(T t) { return t; }
}
class P0 { static void Main() { Console.WriteLine(U.G(1)); } }
