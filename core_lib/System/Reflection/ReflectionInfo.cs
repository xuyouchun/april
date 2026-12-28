/*
 *  System.dll
 *
 *  Reflection: the base of the objects of reflection.
 */

namespace Reflection;

////////// ////////// ////////// ////////// //////////

/// <summary>
/// The base of the objects of reflection: types, assemblies, members, parameters and generic
/// parameters. All of them have a name and attributes.
/// </summary>
/// <remarks>
/// The objects of reflection are handles of the tables of the runtime, they are not objects of
/// the heap: they are never collected, and two objects that stand for the same thing are the same
/// object (<c>type.GetField("x") == type.GetField("x")</c> is true).
/// </remarks>
[Internal]
public abstract class ReflectionInfo : IStringable
{
    /// <summary>
    /// Gets the name of the object: the name of a member, the name of a parameter, the name of an
    /// assembly, the name of a type (with the names of the parameters of a generic type:
    /// <c>Dictionary&lt;TKey,TValue&gt;</c>; a nested type has the name of its host type before its
    /// own). It does not have the namespace, or the host type of a member.
    /// </summary>
    public String Name => Internal.Reflection_IsMember(this) != 0? Internal.Reflection_GetInfoName(this)
                                                                   : Internal.Reflection_GetTypeName(this);

    /// <summary>
    /// Gets the text of the object: the full name of a type (<c>Collections.Dictionary&lt;String,Int32&gt;</c>), the name of a member.
    /// The object is a handle of the tables of the runtime, not an object of the heap: a call of this method, and the text of a value
    /// of the static type <c>Type</c> or <c>ReflectionInfo</c> (<c>Console.WriteLine(x.GetType())</c>, <c>$"{type}"</c>), are made without
    /// asking the object for its type (as an <c>Object</c> does).
    /// </summary>
    public String ToString() => Internal.Reflection_IsMember(this) != 0? Internal.Reflection_GetInfoName(this)
                                                                       : Internal.Reflection_GetTypeFullName(this);

    /// <summary>
    /// Gets the attributes of the object: the ones of a type, a field, a method, a property, an
    /// event, a parameter, a generic parameter or an assembly. Each of them is made with the
    /// constructor and the arguments that were written, as <c>[Author("ann", 3)]</c>; the named
    /// arguments (<c>[Author("ann", Level = 3)]</c>) assign the fields and the properties of the
    /// attribute after that.
    /// </summary>
    /// <returns>The attributes, in the order that they were written; empty if there is none.</returns>
    public Array<Attribute> GetAttributes()
    {
        Boolean member = Internal.Reflection_IsMember(this) != 0;

        Int32 count = member? Internal.Reflection_GetAttributeCount(this)
                            : Internal.Reflection_GetTypeAttributeCount(this);
        Attribute[] attributes = new Attribute[count];

        for (Int32 k = 0; k < count; k++)
        {
            Method constructor = member? Internal.Reflection_GetAttributeConstructor(this, k)
                                       : Internal.Reflection_GetTypeAttributeConstructor(this, k);
            Int32 length = member? Internal.Reflection_GetAttributeArgumentCount(this, k)
                                 : Internal.Reflection_GetTypeAttributeArgumentCount(this, k);
            Object?[] args = new Object?[length];

            for (Int32 i = 0; i < length; i++)
            {
                args[i] = member? Internal.Reflection_GetAttributeArgument(this, k, i)
                                : Internal.Reflection_GetTypeAttributeArgument(this, k, i);
            }

            // A param of a nullable value type (Boolean?) gets the box of Nullable<Boolean>: the argument is the value.
            Array<Parameter> parameters = constructor.GetParameters();
            for (Int32 i = 0; i < length && i < parameters.Length; i++)
                args[i] = __ToNullable(parameters[i].ParameterType, args[i]);

            Attribute attribute = (Attribute)Activator.NewInstance(constructor, args);

            // The named arguments assign the fields and the properties.
            Int32 named = member? Internal.Reflection_GetAttributeNamedCount(this, k)
                                : Internal.Reflection_GetTypeAttributeNamedCount(this, k);

            for (Int32 i = 0; i < named; i++)
            {
                String name = member? Internal.Reflection_GetAttributeNamedName(this, k, i)
                                    : Internal.Reflection_GetTypeAttributeNamedName(this, k, i);
                Object? value = member? Internal.Reflection_GetAttributeNamedValue(this, k, i)
                                      : Internal.Reflection_GetTypeAttributeNamedValue(this, k, i);

                __Assign(attribute, name, value);
            }

            attributes[k] = attribute;
        }

        return attributes;
    }

    // Assigns the field or the property of an attribute that has the name.
    private static Void __Assign(Object obj, String name, Object? value)
    {
        for (Type? t = Type.GetType(obj); t != null; t = t.BaseType)
        {
            Field? field = t.GetField(name);
            if (field != null)
            {
                if (value == null && __IsNullable(field.FieldType))
                    return;

                field.SetValue(obj, __ToNullable(field.FieldType, value));
                return;
            }

            Property? property = t.GetProperty(name);
            if (property != null)
            {
                if (value == null && __IsNullable(property.PropertyType))
                    return;

                property.SetValue(obj, __ToNullable(property.PropertyType, value));
                return;
            }
        }
    }

    // Whether the name is that of a Nullable<T> (the program that is built to native has no namespace in it).
    private static Boolean __IsNullableName(String name)
    {
        return name.StartsWith("System.Nullable<") || name.StartsWith("Nullable<");
    }

    // Whether the type is Nullable<T> (Boolean?).
    private static Boolean __IsNullable(Type? type)
    {
        return type != null && type.IsStruct && __IsNullableName(type.FullName);
    }

    // The value of an argument of an attribute for a Nullable<T> (Boolean?) member or param: the box of the argument is T, not Nullable<T>.
    private static Object? __ToNullable(Type? type, Object? value)
    {
        if (!__IsNullable(type) || (value != null && __IsNullableName(Type.GetType(value).FullName)))
            return value;

        // The box of the struct is made by its constructor without params, then its fields are written: null is the one without value.
        Object? box = null;
        Array<Method> methods = type.GetMethods();
        for (Int32 k = 0; k < methods.Length && box == null; k++)
        {
            if (methods[k].IsConstructor && methods[k].GetParameters().Length == 0)
                box = Activator.NewInstance(methods[k], new Object?[0]);
        }

        if (box == null)
            return value;

        if (value != null)
        {
            type.GetField("__hasValue").SetValue(box, true);
            type.GetField("__value").SetValue(box, value);
        }

        return box;
    }


    /// <summary>
    /// Gets the attributes of the object that are of a type (or of a type that is derived from it).
    /// </summary>
    /// <param name="attributeType">The type of the attributes.</param>
    /// <returns>The attributes, in the order that they were written; empty if there is none.</returns>
    public Array<Attribute> GetAttributes(Type attributeType)
    {
        Array<Attribute> attributes = this.GetAttributes();
        Int32 found = 0;

        for (Int32 k = 0; k < attributes.Length; k++)
        {
            if (__IsOfType(attributes[k], attributeType))
                found++;
        }

        Attribute[] result = new Attribute[found];
        found = 0;

        for (Int32 k = 0; k < attributes.Length; k++)
        {
            if (__IsOfType(attributes[k], attributeType))
                result[found++] = attributes[k];
        }

        return result;
    }

    /// <summary>
    /// Gets the attributes of the object, and, for a type, those of the types that it derives from when their AttributeUsage says that they are inherited
    /// (<c>Inherited</c>, true by default): an attribute that does not allow multiple is not repeated when the type has it already.
    /// </summary>
    /// <param name="inherit">Whether the attributes of the base types are taken.</param>
    /// <returns>The attributes of the type, then those of its base type, and so on.</returns>
    public Array<Attribute> GetAttributes(Boolean inherit)
    {
        Array<Attribute> own = this.GetAttributes();
        if (!inherit || !(this is Type))
            return own;

        Collections.List<Attribute> result = new Collections.List<Attribute>();
        for (Int32 k = 0; k < own.Length; k++)
            result.Add(own[k]);

        for (Type? b = ((Type)this).BaseType; b != null; b = b.BaseType)
        {
            Array<Attribute> inherited = b.GetAttributes();
            for (Int32 k = 0; k < inherited.Length; k++)
            {
                Type attributeType = Type.GetType(inherited[k]);
                AttributeUsageAttribute? usage = __UsageOf(attributeType);

                if (usage != null && !usage.Inherited)
                    continue;

                if ((usage == null || !usage.AllowMultiple) && __Has(result, attributeType))
                    continue;

                result.Add(inherited[k]);
            }
        }

        Attribute[] array = new Attribute[result.Count];
        for (Int32 k = 0; k < array.Length; k++)
            array[k] = result[k];

        return array;
    }

    /// <summary>
    /// Gets the attributes of the object that are of a type (or of a type that is derived from it), with those that a type inherits when inherit is true.
    /// </summary>
    public Array<Attribute> GetAttributes(Type attributeType, Boolean inherit)
    {
        Array<Attribute> attributes = this.GetAttributes(inherit);
        Collections.List<Attribute> result = new Collections.List<Attribute>();

        for (Int32 k = 0; k < attributes.Length; k++)
        {
            if (__IsOfType(attributes[k], attributeType))
                result.Add(attributes[k]);
        }

        Attribute[] array = new Attribute[result.Count];
        for (Int32 k = 0; k < array.Length; k++)
            array[k] = result[k];

        return array;
    }

    // The AttributeUsage of an attribute class: its own, or the one of the nearest class that it derives from (null: there is none).
    private static AttributeUsageAttribute? __UsageOf(Type attributeType)
    {
        for (Type? t = attributeType; t != null; t = t.BaseType)
        {
            Array<Attribute> own = t.GetAttributes();
            for (Int32 k = 0; k < own.Length; k++)
            {
                AttributeUsageAttribute? usage = own[k] as AttributeUsageAttribute;
                if (usage != null)
                    return usage;
            }
        }

        return null;
    }

    private static Boolean __Has(Collections.List<Attribute> attributes, Type attributeType)
    {
        for (Int32 k = 0; k < attributes.Count; k++)
        {
            if (Type.GetType(attributes[k]).Equals(attributeType))
                return true;
        }

        return false;
    }

    private static Boolean __IsOfType(Object obj, Type type)
    {
        for (Type? t = Type.GetType(obj); t != null; t = t.BaseType)
        {
            if (t.Equals(type))
                return true;
        }

        return false;
    }
}
