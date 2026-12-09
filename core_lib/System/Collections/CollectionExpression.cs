/*
 *  System.dll
 *
 *  CollectionExpression: the functions that the compiler calls for a collection expression of the language collections:
 *      List<Int32> list = [1, ..other, 3];     ->  With(WithRange(With(new List<Int32>(), 1), other), 3)
 *      Int32[] array = [1, 2];                 ->  ToArray(With(With(new List<Int32>(), 1), 2))
 *      Dictionary<String, Int32> d = ["a": 1]; ->  WithPair(new Dictionary<String, Int32>(), "a", 1)
 *  Each function adds to the collection that it gets and returns it, so the calls are nested and the items are added in the
 *  order that they are written.
 */

namespace Collections;

////////// ////////// ////////// ////////// //////////

public static class CollectionExpression
{
    // Adds an item.
    public static T With<T, E>(T collection, E item)
        where T : ICollection<E>
    {
        collection.Add(item);
        return collection;
    }

    // Adds the items of a collection (the spread element ..items).
    public static T WithRange<T, E>(T collection, IEnumerable<E> items)
        where T : ICollection<E>
    {
        foreach (E item in items)
            collection.Add(item);

        return collection;
    }

    // Adds an item to a set.
    public static T WithSet<T, E>(T set, E item)
        where T : ISet<E>
    {
        set.Add(item);
        return set;
    }

    // Adds the items of a collection to a set.
    public static T WithSetRange<T, E>(T set, IEnumerable<E> items)
        where T : ISet<E>
    {
        foreach (E item in items)
            set.Add(item);

        return set;
    }

    // Sets a key and a value (a key that is written twice has the last value).
    public static T WithPair<T, K, V>(T dictionary, K key, V value)
        where T : IDictionary<K, V>
    {
        dictionary.Set(key, value);
        return dictionary;
    }

    // Adds the keys and the values of a dictionary (the spread element ..pairs).
    public static T WithPairs<T, K, V>(T dictionary, IEnumerable<KeyValuePair<K, V>> pairs)
        where T : IDictionary<K, V>
    {
        foreach (KeyValuePair<K, V> pair in pairs)
            dictionary.Set(pair.Key, pair.Value);

        return dictionary;
    }

    // The items of the list as an array.
    public static E[] ToArray<E>(List<E> list) => list.ToArray();
}
