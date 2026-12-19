
/*
 *  System.dll
 *
 *  The names of the common delegates. They are aliases of Delegate<TReturn, TArgs ...> (the return type is the first one):
 *  Action<Int32, String> is Delegate<Void, Int32, String>, Func<Int32, String> is Delegate<Int32, String>.
 */


////////// ////////// ////////// ////////// //////////


// The names of the bytes.
public typedef Byte = UInt8;
public typedef SByte = Int8;

// A delegate that returns nothing: Action, Action<T>, Action<T1, T2> ...
public typedef Action<TArgs ...> = Delegate<Void, TArgs arg ...>;

// A delegate that returns a value: Func<TRet>, Func<TRet, T>, Func<TRet, T1, T2> ... (the first argument is the one that it returns).
public typedef Func<TRet, TArgs ...> = Delegate<TRet, TArgs arg ...>;

// A delegate that orders two values: a negative number if the first one is before the second one, zero if they are equal, a positive
// number otherwise.
public typedef Comparison<T> = Delegate<Int32, T x, T y>;

// A delegate that tells whether a value is accepted.
public typedef Predicate<T> = Delegate<Boolean, T obj>;
