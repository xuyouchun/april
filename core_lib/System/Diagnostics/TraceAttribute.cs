/*
 *  System.dll
 *
 */

////////// ////////// ////////// ////////// //////////

namespace Diagnostics;

// Trace Attribute.
[Internal, AttributeUsage(AttributeTargets.Method | AttributeTargets.Constructor)]
public class TraceAttribute : Attribute
{
    public TraceAttribute()
    {

    }
}
