/*
 *  System.dll
 *
 */

////////// ////////// ////////// ////////// //////////

namespace Diagnostics;

// A call of a method that has it (the method returns void) is left out when the symbol is not defined for the file that has the call:
// the option -D DEBUG, <defines><define>DEBUG</define></defines> of the project. The arguments of the call are checked, but not run.
// With more than one [Conditional], the call is kept when any of the symbols is defined.
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public class ConditionalAttribute : Attribute
{
    public String ConditionString { get; private set; }

    public ConditionalAttribute(String conditionString)
    {
        ConditionString = conditionString;
    }
}
