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
        public String Support;
    }

    private static String __error = "";
    private static String __messages = "";
    private static Int32 __errorLine;
    private static Int32 __errorColumn;

    // Makes the language of a class (its constructor has no parameters). Null when it cannot be made, see TakeError.
    public static Language? Create(Type type)
    {
        try
        {
            if (!type.IsClass || type.IsAbstract)
                throw new InvalidOperationException("the class " + type.NameInAssembly + " cannot be a language: it is not a class that can be made");

            Array<Method> methods = type.GetMethods();
            for (Int32 k = 0; k < methods.Length; k++)
            {
                Method method = methods[k];
                if (method.IsConstructor && method.GetParameters().Length == 0)
                {
                    Object instance = Activator.NewInstance(method, new Object?[0]);
                    Language? language = instance as Language;
                    if (language == null)
                        throw new InvalidOperationException("the class " + type.NameInAssembly + " is not derived from Language");

                    return language;
                }
            }

            throw new InvalidOperationException("the class " + type.NameInAssembly + " has no constructor without parameters");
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

    // Translates the tree that is in the memory (the address and the size in bytes): the C# text of the block. The context is the text that the compiler
    // writes (LanguageContext.Parse), in the memory too. Null when the language fails (the error is asked by TakeError); the messages that are not the
    // error (warnings, informations, the errors after the first) are asked by TakeMessages.
    public static String? Translate(Language language, Ptr tree, Int32 size, Ptr context, Int32 contextLength)
    {
        LanguageContext? info = null;
        try
        {
            info = LanguageContext.Parse(language, Marshal.PtrToStringUni(context, contextLength));
        }
        catch (Exception e)
        {
            __Fail(e);
            return null;
        }

        return Translate(language, tree, size, info);
    }

    // The same, with a context that was made (the tests make one: LanguageContext.ForTest).
    public static String? Translate(Language language, Ptr tree, Int32 size) => Translate(language, tree, size, LanguageContext.ForTest(language, ""));

    public static String? Translate(Language language, Ptr tree, Int32 size, LanguageContext info)
    {
        try
        {
            Language.SetContext(info);

            String? text = language.Translate(new ParseTree(tree, size), info);
            if (text == null)
                throw new InvalidOperationException("Translate of " + __NameOf(language) + " returned null");

            return __Finish(info, text);
        }
        catch (Exception e)
        {
            // What was told before the exception stays; the exception is one more error.
            LanguageException? error = e as LanguageException;
            info.Add(LanguageLevel.Error, e.Message, error != null? error.Line : 0, error != null? error.Column : 0);
            return __Finish(info, null);
        }
        finally
        {
            Language.SetContext(null);
        }
    }

    // The end of a translation: the first error is the error of the call, the others are messages.
    private static String? __Finish(LanguageContext info, String? text)
    {
        __messages = "";

        Int32 first = -1;
        for (Int32 k = 0; k < info.MessageCount; k++)
        {
            if (info.MessageAt(k).Level == LanguageLevel.Error)
            {
                first = k;
                break;
            }
        }

        StringBuilder builder = new StringBuilder();
        for (Int32 k = 0; k < info.MessageCount; k++)
        {
            if (k == first)
                continue;

            LanguageMessage message = info.MessageAt(k);
            if (builder.Length > 0)
                builder.Append((Char)1);

            builder.Append(message.Level == LanguageLevel.Error? 'E' : (message.Level == LanguageLevel.Warning? 'W' : 'I'));
            builder.Append((Char)2);
            builder.Append(message.Line);
            builder.Append((Char)2);
            builder.Append(message.Column);
            builder.Append((Char)2);
            builder.Append(message.Text);
        }

        __messages = builder.ToString();

        if (first < 0)
            return text;

        LanguageMessage primary = info.MessageAt(first);
        __error = primary.Text;
        __errorLine = primary.Line;
        __errorColumn = primary.Column;
        return null;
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
                    throw new InvalidOperationException("the class " + type.NameInAssembly + " needs one LanguageAttribute");

                LanguageAttribute attribute = (LanguageAttribute)attributes[0];
                String? problem = LanguageNames.Check(attribute.Name, attribute.Aliases);
                if (problem != null)
                    throw new InvalidOperationException("the language " + type.NameInAssembly + ": " + problem);

                Language? language = Create(type);
                if (language == null)
                    return -1;

                __Entry entry = new __Entry();
                entry.Language = language;
                entry.ClassName = type.NameInAssembly;
                entry.Name = attribute.Name;
                entry.Aliases = attribute.Aliases == null? "" : attribute.Aliases;
                entry.Info = attribute.Info == null? "" : attribute.Info;
                entry.Doc = attribute.Doc == null? "" : attribute.Doc;
                entry.Support = attribute.Support == null? "" : attribute.Support;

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

    // What the IDE knows of the language (LanguageAttribute.Support).
    public static String SupportOf(Int32 index) => __entries[index].Support;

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

    // The parameters of a language: the text of GetParams (the key and its values on a line, `key=value1|value2`).
    public static String? ParamsOf(Int32 index)
    {
        try
        {
            String? text = __entries[index].Language.GetParams();
            return text == null? "" : text;
        }
        catch (Exception e)
        {
            __Fail(e);
            return null;
        }
    }

    // The pattern for a combination of the values of the parameters: the number is the one of the combination (the first key changes first; the values are the
    // positions in the line of their key). Null when the language fails.
    public static String? PatternVariantOf(Int32 index, Int32 ordinal)
    {
        try
        {
            Language language = __entries[index].Language;
            Dictionary<String, String> values = new Dictionary<String, String>();

            String text = language.GetParams();
            if (text != null)
            {
                Int32 rest = ordinal;
                foreach (String line in text.Split('\n'))
                {
                    String item = line.Trim();
                    Int32 eq = item.IndexOf('=');
                    if (eq <= 0)
                        continue;

                    String[] options = item.Substring(eq + 1).Split('|');
                    values[item.Substring(0, eq).Trim()] = options[rest % options.Length].Trim();
                    rest = rest / options.Length;
                }
            }

            String? pattern = language.GetPatternFor(values);
            if (pattern == null)
                pattern = language.GetPattern();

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

    public static String? TranslateWith(Int32 index, Ptr tree, Int32 size, Ptr context, Int32 contextLength)
        => Translate(__entries[index].Language, tree, size, context, contextLength);

    // The completion of an editor: what the grammar takes at a place (a line for each, see Language.AdjustCompletion) is given to the language, in the memory (the
    // UTF-16 text and its length). Null when the language fails.
    public static String? CompleteWith(Int32 index, Ptr items, Int32 length)
    {
        try
        {
            String? text = __entries[index].Language.AdjustCompletion(Marshal.PtrToStringUni(items, length));
            if (text == null)
                throw new InvalidOperationException("AdjustCompletion of " + __NameOf(__entries[index].Language) + " returned null");

            return text;
        }
        catch (Exception e)
        {
            __Fail(e);
            return null;
        }
    }

    // The messages of the last translation that are not its error (they are asked after the call, then forgotten): each one is `level`, the line, the column
    // and the text, separated by the character 2 (level: E, W or I); the messages are separated by the character 1.
    public static String TakeMessages()
    {
        String messages = __messages;
        __messages = "";
        return messages;
    }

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

    private static String __NameOf(Language language) => Type.GetType(language).NameInAssembly;
}
