
#include "common_token_chars.h"

namespace X_ROOT_NS::modules::compile {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

        // Initialize code char property.
    void __code_char_property_t::init(enumerator_t & e)
    {
        typedef __code_char_flag_t f_t;
        set_flag(e, 'a', 'z', f_t::name_prefix);
        set_flag(e, 'A', 'Z', f_t::name_prefix);
        set_flag(e, '_',      f_t::name_prefix);

        set_flag(e, '0', '9', f_t::numeric_prefix);
        set_flag(e, '.',      f_t::numeric_prefix);
    }

    const __code_char_properties_t __code_char_properties;

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::compile
