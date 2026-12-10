/*
 *  System.dll
 *
 *  Delegates.
 */

using Reflection;

////////// ////////// ////////// ////////// //////////

// Delegate<TReturn, TArgs ...>
[Internal]
public struct Delegate<out TReturn, in TArgs ...>
{
    // Constructor.
    private Delegate(Object instance, Method method)
    {
        Internal.Delegate_Init();
    }

    private Delegate(Object instance, Method method, Int32 callType)
    {
        Internal.Delegate_InitWithCallType();
    }

    private readonly Object __instance;
    private readonly Method __method;

    public TReturn Invoke(TArgs ... args)
    {
        return Internal.Delegate_Invoke<TReturn>(); 
    }

    /// <summary>
    /// Gets whether another delegate calls the same method of the same object. Two delegates of
    /// a lambda that is made twice are not equal: each of them has its own closure.
    /// </summary>
    /// <param name="other">The other delegate.</param>
    /// <returns>True if they call the same method on the same object.</returns>
    public Boolean Equals(Delegate<TReturn, TArgs ...> other)
    {
        return Utilities.ObjectUtility.ReferenceEquals(__instance, other.__instance)
            && Utilities.ObjectUtility.ReferenceEquals(__method, other.__method);
    }

    /// <summary>Gets the object that the method is called on, null for a static method; the list of a delegate that has many.</summary>
    public Object Target => __instance;

    /// <summary>
    /// Gets whether the delegate is null: it has no method (<c>Action a = null;</c>, <c>default</c>). The compiler uses it for
    /// <c>a?.Invoke()</c>.
    /// </summary>
    public Boolean IsNull => __method == null;

    /// <summary>
    /// Makes a delegate that calls the two delegates one after another (<c>a + b</c>, <c>a += b</c>); a null delegate is
    /// not a part of it. The delegates are not changed.
    /// </summary>
    public static Delegate<TReturn, TArgs ...> operator +(Delegate<TReturn, TArgs ...> left, Delegate<TReturn, TArgs ...> right)
    {
        if (left.__method == null)
            return right;

        if (right.__method == null)
            return left;

        return MulticastDelegate<TReturn, TArgs ...>.Combine(left, right);
    }

    /// <summary>
    /// Makes a delegate that is the first one without the last delegate that is equal to the second one (<c>a - b</c>,
    /// <c>a -= b</c>): the same delegate if it does not have it; null if it has no delegate after it.
    /// </summary>
    public static Delegate<TReturn, TArgs ...> operator -(Delegate<TReturn, TArgs ...> left, Delegate<TReturn, TArgs ...> right)
    {
        return MulticastDelegate<TReturn, TArgs ...>.Remove(left, right);
    }

    /// <summary>Gets whether two delegates call the same method of the same object (two null delegates are equal).</summary>
    public static Boolean operator ==(Delegate<TReturn, TArgs ...> left, Delegate<TReturn, TArgs ...> right)
    {
        return left.Equals(right);
    }

    public static Boolean operator !=(Delegate<TReturn, TArgs ...> left, Delegate<TReturn, TArgs ...> right)
    {
        return !left.Equals(right);
    }
}

/// <summary>
/// The handlers of an event: a list of delegates that are called one after another. It is read
/// only: adding or removing a delegate (<c>+</c> and <c>-</c>) makes a new list, so a list that is
/// being called is never changed by a handler that is added or removed meanwhile. A list that has
/// no delegate is null, not an empty list.
/// </summary>
/// <remarks>
/// The type of an event is <c>Delegate&lt;TReturn, TArgs ...&gt;</c>; the handlers of it are kept in
/// a <c>MulticastDelegate</c> of the same type arguments.
/// </remarks>
[Internal]
public sealed class MulticastDelegate<TReturn, TArgs ...>
{
    private MulticastDelegate(Delegate<TReturn, TArgs ...>[] delegates)
    {
        __delegates = delegates;
    }

    public typedef Self = MulticastDelegate<TReturn, TArgs ...>;
    public typedef Delegate = Delegate<TReturn, TArgs ...>;

    private readonly Delegate[] __delegates;

    /// <summary>Gets the number of the delegates of the list.</summary>
    public Int32 Count => __delegates.Length;

    /// <summary>Gets the delegate at an index of the list, the first one is called first.</summary>
    public Delegate this[Int32 index] => __delegates[index];

    /// <summary>
    /// Makes a list that has the delegates of a list and a delegate after them.
    /// </summary>
    /// <param name="list">The list, or null if there is none.</param>
    /// <param name="item">The delegate that is added.</param>
    /// <returns>A new list; the list is not changed.</returns>
    public static MulticastDelegate<TReturn, TArgs ...> operator +(MulticastDelegate<TReturn, TArgs ...>? list, Delegate item)
    {
        Int32 count = list == null? 0 : list.__delegates.Length;
        Delegate[] items = new Delegate[count + 1];

        for (Int32 k = 0; k < count; k++)
            items[k] = list.__delegates[k];

        items[count] = item;
        return new Self(items);
    }

    /// <summary>
    /// Makes a list that has the delegates of a list without the last delegate that is equal to
    /// the one given (<see cref="Delegate.Equals"/>).
    /// </summary>
    /// <param name="list">The list, or null if there is none.</param>
    /// <param name="item">The delegate that is removed.</param>
    /// <returns>
    /// A new list; the same list if it does not have the delegate; null if it has no delegate
    /// after it.
    /// </returns>
    public static MulticastDelegate<TReturn, TArgs ...>? operator -(MulticastDelegate<TReturn, TArgs ...>? list, Delegate item)
    {
        if (list == null)
            return null;

        Int32 count = list.__delegates.Length;
        Int32 found = -1;

        for (Int32 k = count - 1; k >= 0 && found < 0; k--)
        {
            if (list.__delegates[k].Equals(item))
                found = k;
        }

        if (found < 0)
            return list;

        if (count == 1)
            return null;

        Delegate[] items = new Delegate[count - 1];
        for (Int32 k = 0; k < found; k++)
            items[k] = list.__delegates[k];

        for (Int32 k = found + 1; k < count; k++)
            items[k - 1] = list.__delegates[k];

        return new Self(items);
    }

    // The delegates that a delegate calls: its list if it has many, or itself.
    private static Delegate[] __Items(Delegate value)
    {
        Self list = value.Target as Self;
        if (list != null)
            return list.__delegates;

        Delegate[] one = new Delegate[1];
        one[0] = value;
        return one;
    }

    // The delegate that calls the delegates of both, in order (neither is null).
    internal static Delegate Combine(Delegate left, Delegate right)
    {
        Delegate[] first = __Items(left);
        Delegate[] second = __Items(right);
        Delegate[] items = new Delegate[first.Length + second.Length];

        for (Int32 k = 0; k < first.Length; k++)
            items[k] = first[k];

        for (Int32 k = 0; k < second.Length; k++)
            items[first.Length + k] = second[k];

        Self list = new Self(items);
        Delegate result = list.Invoke;
        return result;
    }

    // The delegate that is the first without the last one that is equal to the second (null if nothing is left).
    internal static Delegate Remove(Delegate left, Delegate right)
    {
        Delegate none = default(Delegate);
        if (left.IsNull)
            return none;

        Self list = left.Target as Self;
        if (list == null)
            return left.Equals(right)? none : left;

        Self rest = list - right;
        if (rest == null)
            return none;

        if (Utilities.ObjectUtility.ReferenceEquals(rest, list))
            return left;

        if (rest.Count == 1)
            return rest[0];

        Delegate result = rest.Invoke;
        return result;
    }

    /// <summary>
    /// Calls the delegates one after another, in the order that they were added in. An exception of
    /// a delegate goes out of the call: the delegates after it are not called.
    /// </summary>
    /// <param name="args">The arguments that every delegate is called with.</param>
    /// <returns>The result of the last delegate.</returns>
    public TReturn Invoke(TArgs ... args)
    {
        Int32 last = __delegates.Length - 1;

        for (Int32 k = 0; k < last; k++)
        {
            Delegate item = __delegates[k];
            item(args ...);
        }

        Delegate lastItem = __delegates[last];
        return lastItem(args ...);
    }
}
