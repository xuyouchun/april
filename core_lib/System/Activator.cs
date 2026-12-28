/*
 *  System.dll
 *
 *  Activator: makes the objects of a type that is known when the program runs.
 */

using Reflection;

////////// ////////// ////////// ////////// //////////

/// <summary>
/// Makes objects of a type that is a generic argument: <c>new T()</c> of a param that has the
/// <c>new()</c> constraint is <c>Activator.CreateInstance&lt;T&gt;()</c> (the compiler writes it).
/// </summary>
public static class Activator
{
    /// <summary>
    /// Makes an object of the type, with its constructor that has no parameters.
    /// </summary>
    /// <typeparam name="T">The type: a class that has a constructor without parameters, or a struct.</typeparam>
    /// <returns>
    /// The new object of a class; the default value of a struct, a number or a string (the
    /// constructor of a struct that is declared is not run).
    /// </returns>
    /// <exception cref="InvalidOperationException">The class has no constructor without parameters.</exception>
    public static T CreateInstance<T>()
    {
        Type type = typeof(T);

        if (type.IsClass)
        {
            Method? ctor = type.GetDefaultConstructor();

            if (ctor != null)
                return (T)NewInstance(ctor, new Object?[0]);

            throw new InvalidOperationException("The type has no constructor without parameters.");
        }

        return default(T);
    }

    /// <summary>
    /// Makes an object of the class (or the box of the struct) that has the constructor, and runs the constructor.
    /// </summary>
    /// <param name="constructor">The constructor of a class.</param>
    /// <param name="args">The arguments of the constructor, as <see cref="Method.Invoke"/> says.</param>
    /// <returns>The new object.</returns>
    /// <exception cref="InvalidOperationException">The method is not a constructor of a class or of a struct.</exception>
    /// <exception cref="ArgumentException">The count of the arguments is not that of the parameters.</exception>
    /// <exception cref="InvalidCastException">An argument is not of the type of its parameter.</exception>
    public static Object NewInstance(Method constructor, Array<Object?> args)
    {
        if (!constructor.IsConstructor || !(constructor.DeclaringType.IsClass || constructor.DeclaringType.IsStruct))
            throw new InvalidOperationException("The method is not the constructor of a class or of a struct.");

        Object obj = Internal.Reflection_NewObject(constructor.DeclaringType);
        constructor.Invoke(obj, args);

        return obj;
    }
}
