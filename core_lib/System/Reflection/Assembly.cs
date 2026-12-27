/*
 *  System.dll
 *
 *  Reflection: an assembly.
 */

namespace Reflection;

////////// ////////// ////////// ////////// //////////

/// <summary>
/// An assembly: the file of the code that a type is defined in. The name of the assembly is
/// <see cref="ReflectionInfo.Name"/>.
/// </summary>
/// <remarks>
/// A program can load an assembly (a file .apl) while it runs: <see cref="Load"/>. The interpreter does it by itself, a program that is
/// run by the JIT of april (<c>april run --jit</c>, the programs of <c>april build --jit</c>) makes the native code of the assembly when it is
/// loaded; a program that is built to an executable (<c>--native</c>) cannot. The types of an assembly can be listed when it was loaded
/// by <see cref="Load"/>; those of the assemblies that the program was made with are not kept by a native program.
/// </remarks>
[Internal]
public sealed class Assembly : ReflectionInfo
{
    /// <summary>
    /// Loads an assembly from its file. The assemblies that it refers to are looked for next to it, and in the directory of the libraries of
    /// april; the ones that the program has are those of the program. An assembly that has the name of one that is loaded is not loaded again.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>The assembly.</returns>
    /// <exception cref="IO.FileNotFoundException">The file cannot be read, or its code cannot be made.</exception>
    public static Assembly Load(String path)
    {
        Assembly? assembly = Internal.Reflection_AssemblyLoad(path);
        if (assembly == null)
            throw new IO.FileNotFoundException(Internal.Reflection_AssemblyLoadError());

        return assembly;
    }

    /// <summary>
    /// Gets the types of the assembly that are not nested in another type, and are not generic (the nested types are in
    /// <see cref="Type.GetNestedTypes"/>).
    /// </summary>
    /// <returns>The types, an empty array if the types of the assembly are not known.</returns>
    public Array<Type> GetTypes()
    {
        Int32 count = Internal.Reflection_AssemblyTypeCount(this);
        Type[] types = new Type[count];

        for (Int32 k = 0; k < count; k++)
            types[k] = Internal.Reflection_AssemblyTypeAt(this, k);

        return types;
    }

    /// <summary>
    /// Gets a type of the assembly by its full name (<see cref="Type.FullName"/>).
    /// </summary>
    /// <param name="fullName">The name, with its namespace: <c>Plugins.Hello</c>.</param>
    /// <returns>The type, or null if the assembly has none of the name.</returns>
    public Type? GetType(String fullName)
    {
        Array<Type> types = GetTypes();
        String prefix = this.Name + ".";

        for (Int32 k = 0; k < types.Length; k++)
        {
            String name = types[k].FullName;
            if (name == fullName)
                return types[k];

            // (the name inside the assembly: Dock for System.Forms.Dock)
            if (name.StartsWith(prefix) && name.Substring(prefix.Length) == fullName)
                return types[k];
        }

        return null;
    }

    /// <summary>
    /// Gets the assemblies that the program has: the ones that it is made of (the libraries that it uses, its own) and the ones that it loaded
    /// (<see cref="Load"/>).
    /// </summary>
    /// <returns>The assemblies; in a program that is trimmed, the ones that have types that it keeps.</returns>
    public static Array<Assembly> GetLoaded()
    {
        Int32 count = Internal.Reflection_AssemblyCount();
        Assembly[] assemblies = new Assembly[count];

        for (Int32 k = 0; k < count; k++)
            assemblies[k] = Internal.Reflection_AssemblyAt(k);

        return assemblies;
    }

    /// <summary>
    /// Gets a loaded assembly by its name (<c>System.Forms</c>).
    /// </summary>
    /// <returns>The assembly, or null if the program has none of the name.</returns>
    public static Assembly? Find(String name)
    {
        Array<Assembly> assemblies = GetLoaded();

        for (Int32 k = 0; k < assemblies.Length; k++)
        {
            if (assemblies[k].Name == name)
                return assemblies[k];
        }

        return null;
    }
}
