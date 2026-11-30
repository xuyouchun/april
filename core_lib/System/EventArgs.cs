/*
 *  System.dll
 *
 *  EventArgs: the base of the data that an event gives to its handlers.
 */

////////// ////////// ////////// ////////// //////////

public class EventArgs
{
    // The data of an event that has none.
    public static EventArgs Empty => __empty;

    private static EventArgs __empty = new EventArgs();
}
