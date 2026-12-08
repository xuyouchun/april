
#include <arch.h>
#include <common.h>
#include <algorithm.h>
#include <os_system.h>

namespace X_ROOT_NS::arch {

    ////////// ////////// ////////// ////////// //////////

    // Prints current execute stack.
    X_NO_INLINE void print_call_stack(int trim)
    {
        // One frame more: the one of the function of the system layer.
        os::print_call_stack(trim + 1);
    }

    // Returns a string of current stack.
    X_NO_INLINE string_t call_stack(int trim)
    {
        _A(trim >= 0);

        std::string text = os::call_stack_text(trim + 1);
        return text.empty()? string_t(_T("")) : string_convert<char, char_t>(text);
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::arch

