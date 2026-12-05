/*
 *  System.dll
 *
 *  LanguageHost: the methods that the compiler (C++) calls to use a language that is written in April.
 *
 *  The compiler passes plain values only: the Type of the class (found in the metadata of the assembly), the language that Create made, strings,
 *  the address and the size of a tree. A call that fails returns null, and the error is asked by TakeError (the exceptions are not
 *  thrown through the compiler).
 */

using Collections;
using Reflection;
using Runtime;
using Runtime.InteropServices;
using Text;

namespace Compiler.Languages;

////////// ////////// ////////// ////////// //////////

public static class LanguageHost
{
    // The languages that Discover found, in the order of their finding: the compiler uses the index.
    private static List<__Entry> __entries = new List<__Entry>();

    private sealed class __Entry
    {
        public Language Language;
        public String ClassName;
        public String Name;
        public String Aliases;
        public String Info;
        public String Doc;
    }

    private static String __error = "";
    private static Int32 __errorLine;
    private static Int32 __errorColumn;

    // Makes the language of a class (its constructor has no parameters). Null when it cannot be made, see TakeError.
    public static Language? Create(Type type)
    {
        try
        {
            if (!type.IsClass || type.IsAbstract)
                throw new InvalidOperationException("the class " + type.FullName + " cannot be a language: it is not a class that can be made");

            Array<Method> methods = type.GetMethods();
            for (Int32 k = 0; k < methods.Length; k++)
            {
                Method method = methods[k];
                if (method.IsConstructor && method.GetParameters().Length == 0)
                {
                    Object instance = method.NewInstance(new Object?[0]);
                    Language? language = instance as Language;
                    if (language == null)
                        throw new InvalidOperationException("the class " + type.FullName + " is not derived from Language");

                    return language;
                }
            }

            throw new InvalidOperationException("the class " + type.FullName + " has no constructor without parameters");
        }
        catch (Exception e)
        {
            __Fail(e);
            return null;
        }
    }

    // The pattern of the language. Null when the language fails.
    public static String? GetPattern(Language language)
    {
        try
        {
            String? pattern = language.GetPattern();
            if (pattern == null)
                throw new InvalidOperationException("GetPattern of " + __NameOf(language) + " returned null");

            return pattern;
        }
        catch (Exception e)
        {
            __Fail(e);
            return null;
        }
    }

    // The lexicon of the language. Null when the language fails.
    public static String? GetLexicon(Language language)
    {
        try
        {
            String? lexicon = language.GetLexicon();
            if (lexicon == null)
                throw new InvalidOperationException("GetLexicon of " + __NameOf(language) + " returned null");

            return lexicon;
        }
        catch (Exception e)
        {
            __Fail(e);
            return null;
        }
    }

    // Translates the tree that is in the memory (the address and the size in bytes): the C# text of the block. Null when the language fails.
    public static String? Translate(Language language, Ptr tree, Int32 size)
    {
        try
        {
            String? text = language.Translate(new ParseTree(tree, size));
            if (text == null)
                throw new InvalidOperationException("Translate of " + __NameOf(language) + " returned null");

            return text;
        }
        catch (Exception e)
        {
            __Fail(e);
            return null;
        }
    }

    // Finds the languages of an assembly (the marks LanguageClassAttribute that the compiler wrote), makes them and keeps them: the
    // number of the languages that it found (an assembly that was seen is not seen again: 0), or -1 when a language is wrong, see TakeError.
    public static Int32 Discover(Assembly assembly)
    {
        try
        {
            for (Int32 k = 0; k < __assemblies.Count; k++)
            {
                if (__assemblies[k] == assembly)
                    return 0;
            }

            __assemblies.Add(assembly);

            Array<Attribute> marks = assembly.GetAttributes(typeof(LanguageClassAttribute));
            Int32 found = 0;

            for (Int32 k = 0; k < marks.Length; k++)
            {
                Type type = ((LanguageClassAttribute)marks[k]).Class;
                Array<Attribute> attributes = type.GetAttributes(typeof(LanguageAttribute));
                if (attributes.Length != 1)
                    throw new InvalidOperationException("the class " + type.FullName + " needs one LanguageAttribute");

                LanguageAttribute attribute = (LanguageAttribute)attributes[0];
                String? problem = LanguageNames.Check(attribute.Name, attribute.Aliases);
                if (problem != null)
                    throw new InvalidOperationException("the language " + type.FullName + ": " + problem);

                Language? language = Create(type);
                if (language == null)
                    return -1;

                __Entry entry = new __Entry();
                entry.Language = language;
                entry.ClassName = type.FullName;
                entry.Name = attribute.Name;
                entry.Aliases = attribute.Aliases == null? "" : attribute.Aliases;
                entry.Info = attribute.Info == null? "" : attribute.Info;
                entry.Doc = attribute.Doc == null? "" : attribute.Doc;

                __entries.Add(entry);
                found++;
            }

            return found;
        }
        catch (Exception e)
        {
            __Fail(e);
            return -1;
        }
    }

    private static List<Assembly> __assemblies = new List<Assembly>();

    // The number of the languages that were found.
    public static Int32 Count() => __entries.Count;

    // The full name of the class of a language, its name, its aliases (as they were written) and its info.
    public static String ClassNameOf(Int32 index) => __entries[index].ClassName;

    public static String NameOf(Int32 index) => __entries[index].Name;

    public static String AliasesOf(Int32 index) => __entries[index].Aliases;

    public static String InfoOf(Int32 index) => __entries[index].Info;

    // The documents of a language (see LanguageAttribute.Doc), and the text of one of them: the resource of the entry (the entries of Doc are
    // separated by `;`, from 0). Null when the language has no such entry, or the assembly has no such resource.
    public static String DocOf(Int32 index) => __entries[index].Doc;

    public static String? DocumentOf(Int32 index, Int32 entry)
    {
        try
        {
            String doc = __entries[index].Doc;
            Int32 start = 0;

            for (Int32 k = 0; start <= doc.Length; k++)
            {
                Int32 end = doc.IndexOf(';', start);
                if (end < 0)
                    end = doc.Length;

                if (k == entry)
                {
                    String item = doc.Substring(start, end - start).Trim();
                    Int32 eq = item.IndexOf('=');
                    String name = eq < 0? item : item.Substring(eq + 1).Trim();

                    if (name.Length == 0 || !Resource.Exists(name))
                        return null;

                    return Encoding.UTF8.GetString(Resource.GetBytes(name));
                }

                start = end + 1;
            }

            return null;
        }
        catch (Exception e)
        {
            __Fail(e);
            return null;
        }
    }

    // The pattern and the lexicon of a language that was found, and the translation of a tree: like the ones of its class (null: see TakeError).
    public static String? PatternOf(Int32 index) => GetPattern(__entries[index].Language);

    public static String? LexiconOf(Int32 index) => GetLexicon(__entries[index].Language);

    public static String? TranslateWith(Int32 index, Ptr tree, Int32 size) => Translate(__entries[index].Language, tree, size);

    // The error of the last call that failed, then it is forgotten: the message.
    public static String TakeError()
    {
        String error = __error;
        __error = "";
        return error;
    }

    // The place of that error: the line and the column in the code of the block (0 when it is not known). Call it before TakeError.
    public static Int32 ErrorLine() => __errorLine;

    public static Int32 ErrorColumn() => __errorColumn;

    private static Void __Fail(Exception e)
    {
        LanguageException? error = e as LanguageException;

        __error = e.Message;
        __errorLine = error != null? error.Line : 0;
        __errorColumn = error != null? error.Column : 0;
    }

    private static String __NameOf(Language language) => Type.GetType(language).FullName;
}
