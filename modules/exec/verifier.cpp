
#include "verifier.h"
#include "parser.h"
#include <cstdlib>
#include <cstring>
#include <array>
#include <iostream>
#include <map>

namespace X_ROOT_NS::modules::exec {

    using namespace core;

    ////////// ////////// ////////// ////////// //////////

    verify_level_t verify_level()
    {
        static const verify_level_t level = []() {
            const char * value = std::getenv("APRIL_VERIFY");
            if (value != nullptr && std::strcmp(value, "none") == 0)
                return verify_level_t::none;

            if (value != nullptr && (std::strcmp(value, "full") == 0 || std::strcmp(value, "1") == 0))
                return verify_level_t::full;

            return verify_level_t::full;
        }();

        return level;
    }

    namespace {

        // The depth of the stack is not known (a xil that the verifier does not model is behind).
        const int __unknown = -1;

        std::string __at(size_t index, const std::string & text)
        {
            return "xil " + std::to_string(index) + ": " + text;
        }

        // The effect of a xil on the depth of the stack: it takes `pops` values (they must be there) and puts `pushes`.
        // known = false: the verifier does not know it.
        const uint8_t __any = 0xFF;
        const uint8_t __nothing = 0xFE;      // A method that returns no value on the stack (void, or a struct that is written at an address).

        struct __effect_t
        {
            std::vector<uint8_t> expect;    // The types that the values taken must have, from the top.
            uint8_t result = __any;
            bool known  = false;
            int  pops   = 0;
            int  pushes = 0;
        };

        __effect_t __fx(int pops, int pushes) { __effect_t e; e.known = true; e.pops = pops; e.pushes = pushes; return e; }

        __effect_t __call_fx(const verify_call_effect_t & call_effect, const xil_base_t * xil)
        {
            int pops = 0, pushes = 0;
            std::vector<uint8_t> expect;
            uint8_t result = __any;
            if (!call_effect || !call_effect(xil, pops, pushes, expect, result))
                return __effect_t();

            __effect_t e = __fx(pops, pushes);
            e.expect = expect;
            e.result = result;
            return e;
        }

        // The type of a value on the stack (an xil_type_t), or not known.
        uint8_t __type_byte(xil_type_t type)
        {
            return type == xil_type_t::empty? __any : (uint8_t)type;
        }

        // The types that a xil asks the values at the top to have (expect[0] is the top), and the type of the value that it leaves.
        struct __typing_t
        {
            std::vector<uint8_t> expect = { __any, __any };
            uint8_t result      = __any;
            bool    duplicate   = false;        // Leaves the value that it found.
        };

        // What a value is on the stack: the integers of up to 32 bits are widened to one slot, 64 bits and the integers of the width of the
        // machine are the other (a pointer is added to an int64: the compiler writes it so). The others stand for themselves.
        uint8_t __stack_class(uint8_t type)
        {
            switch ((xil_type_t)type)
            {
                case xil_type_t::int8:  case xil_type_t::uint8:  case xil_type_t::int16:
                case xil_type_t::uint16: case xil_type_t::int32: case xil_type_t::uint32:
                    return (uint8_t)xil_type_t::int32;

                case xil_type_t::int64: case xil_type_t::uint64: case xil_type_t::arch_int: case xil_type_t::arch_uint:
                    return (uint8_t)xil_type_t::int64;

                default:
                    return type;
            }
        }

        std::string __type_name(uint8_t type)
        {
            string_t text = _str(xil_type_t((byte_t)type));
            return std::string(text.begin(), text.end());
        }

        bool __is_xil_type(xil_type_t type)
        {
            return type >= xil_type_t::int8 && type <= xil_type_t::object;
        }

        __typing_t __typing_of(const xil_base_t * xil)
        {
            __typing_t typing;

            switch (xil->command())
            {
                case xil_command_t::push: {
                    const push_xil_t * push = (const push_xil_t *)xil;
                    switch (push->stype())
                    {
                        case xil_storage_type_t::constant:
                        case xil_storage_type_t::local:
                        case xil_storage_type_t::argument:
                        case xil_storage_type_t::local_content:
                        case xil_storage_type_t::argument_content:
                            typing.result = __type_byte(push->dtype());
                            break;

                        case xil_storage_type_t::duplicate:
                            typing.duplicate = true;
                            break;

                        case xil_storage_type_t::convert:
                        case xil_storage_type_t::checked_convert:
                            typing.expect[0] = __type_byte(push->dtype());
                            typing.result = __type_byte(push->dtype2());
                            break;

                        default:
                            break;
                    }
                }   break;

                case xil_command_t::pop: {
                    const pop_xil_t * pop = (const pop_xil_t *)xil;
                    if (pop->stype() == xil_storage_type_t::local || pop->stype() == xil_storage_type_t::argument)
                        typing.expect[0] = __type_byte(pop->dtype());
                }   break;

                case xil_command_t::al: {
                    const al_xil_t * al = (const al_xil_t *)xil;
                    typing.result = __type_byte(al->dtype1());

                    switch (al->cmd())
                    {
                        case xil_al_command_t::minus:
                        case xil_al_command_t::positive:
                        case xil_al_command_t::checked_minus:
                            typing.expect[0] = __type_byte(al->dtype1());
                            break;

                        case xil_al_command_t::empty:
                            typing.result = __any;
                            break;

                        default:
                            typing.expect[0] = __is_xil_type(al->dtype2())? __type_byte(al->dtype2()) : __type_byte(al->dtype1());
                            typing.expect[1] = __type_byte(al->dtype1());

                            // The two types differ: the one that the calculation has is not told.
                            if (al->dtype2() != al->dtype1() && __is_xil_type(al->dtype2()))
                                typing.result = __any;
                            break;
                    }
                }   break;

                case xil_command_t::cmp: {
                    const cmp_xil_t * cmp = (const cmp_xil_t *)xil;
                    if (cmp->cmd() != xil_cmp_command_t::empty)
                    {
                        typing.expect[0] = __type_byte(cmp->dtype2());
                        typing.expect[1] = __type_byte(cmp->dtype1());
                    }
                }   break;

                default:
                    break;
            }

            return typing;
        }

        __effect_t __effect_of(const xil_base_t * xil, const verify_call_effect_t & call_effect)
        {
            switch (xil->command())
            {
                case xil_command_t::push: {
                    switch (((const push_xil_t *)xil)->stype())
                    {
                        case xil_storage_type_t::constant:
                        case xil_storage_type_t::string:
                        case xil_storage_type_t::type_size:
                        case xil_storage_type_t::type_value:
                        case xil_storage_type_t::local:
                        case xil_storage_type_t::argument:
                        case xil_storage_type_t::local_addr:
                        case xil_storage_type_t::argument_addr:
                        case xil_storage_type_t::local_content:
                        case xil_storage_type_t::argument_content:
                        case xil_storage_type_t::object:
                            return __fx(0, 1);

                        case xil_storage_type_t::duplicate:
                            return __fx(1, 2);

                        case xil_storage_type_t::ptr_content:
                        case xil_storage_type_t::convert:
                        case xil_storage_type_t::checked_convert:
                        case xil_storage_type_t::field:             // The object is replaced by the value (or by its address).
                        case xil_storage_type_t::field_addr:
                            return __fx(1, 1);

                        case xil_storage_type_t::array_element:     // The array and the indices are replaced by the item (or by its address).
                        case xil_storage_type_t::array_element_addr: {
                            return __call_fx(call_effect, xil);
                        }

                        case xil_storage_type_t::unbox:             // The object is replaced by its value (or by the address of it).
                            return __fx(1, 1);

                        case xil_storage_type_t::box:               // pop: the value is replaced by the object; pick: it stays.
                            return ((const push_xil_t *)xil)->get_box_type() == xil_box_type_t::pick? __fx(1, 2) : __fx(1, 1);

                        default:
                            return __effect_t();
                    }
                }

                case xil_command_t::pop: {
                    switch (((const pop_xil_t *)xil)->stype())
                    {
                        case xil_storage_type_t::local:
                        case xil_storage_type_t::argument:
                            return __fx(1, 0);

                        case xil_storage_type_t::field:             // The value and the object.
                        case xil_storage_type_t::ptr_content:       // The value and the address.
                            return __fx(2, 0);

                        case xil_storage_type_t::argument_addr:     // Stores through the address that the argument is.
                            return __fx(1, 0);

                        case xil_storage_type_t::array_element: {   // The value, the indices and the array.
                            return __call_fx(call_effect, xil);
                        }

                        case xil_storage_type_t::empty:             // Drops the value at the top (a pop of a struct, or of a result of a call, is another matter).
                            return ((const pop_xil_t *)xil)->dtype() != xil_type_t::empty? __fx(1, 0) : __effect_t();

                        default:
                            return __effect_t();
                    }
                }

                case xil_command_t::new_: {
                    switch (((const new_xil_t *)xil)->new_type())
                    {
                        case xil_new_type_t::stack_alloc:       // The region of a struct stays on the stack, and its address is put above it.
                            return __fx(0, 2);

                        case xil_new_type_t::default_: {    // An object of a class (what the new of a struct does is another matter).
                            return __call_fx(call_effect, xil);
                        }

                        case xil_new_type_t::array: {       // The lengths of the dimensions are replaced by the array.
                            return __call_fx(call_effect, xil);
                        }

                        default:
                            return __effect_t();
                    }
                }

                case xil_command_t::call: {
                    return __call_fx(call_effect, xil);
                }

                case xil_command_t::init: {         // The array stays at the stack (begin, end); an item is taken from the stack.
                    switch (((const init_xil_t *)xil)->init_type())
                    {
                        case xil_init_type_t::array_begin:
                        case xil_init_type_t::array_end:
                            return __fx(0, 0);

                        case xil_init_type_t::array_element:
                            return __fx(1, 0);

                        default:
                            return __effect_t();
                    }
                }

                case xil_command_t::cast:           // The object is replaced by the cast of it (or by the answer of is / as).
                    return __fx(1, 1);

                case xil_command_t::copy: {
                    // What a copy of a generic param does is not the same for each argument for some kinds (ret, store, call_ret: a struct is written at an
                    // address, a reference or a number is a value). The kinds that take and put the same number of values for each argument are known.
                    if (((const copy_xil_t *)xil)->copy_type() == xil_copy_type_t::generic_copy)
                    {
                        switch (((const copy_xil_t *)xil)->copy_kind())
                        {
                            case xil_copy_kind_t::box:          // The object at the address (a reference is loaded, a value is boxed).
                            case xil_copy_kind_t::unbox:
                            case xil_copy_kind_t::receiver:     // The object of a call: the value, or the address of the struct.
                                return __fx(1, 1);

                            case xil_copy_kind_t::zero:
                                return __fx(1, 0);

                            case xil_copy_kind_t::default_:
                            case xil_copy_kind_t::reverse:
                                return __fx(2, 0);

                            default:
                                return __effect_t();
                        }
                    }

                    switch (((const copy_xil_t *)xil)->copy_kind())
                    {
                        case xil_copy_kind_t::zero:
                            return __fx(1, 0);

                        case xil_copy_kind_t::default_:     // Both addresses are taken.
                        case xil_copy_kind_t::reverse:
                            return __fx(2, 0);

                        default:
                            return __effect_t();
                    }
                }

                case xil_command_t::pick: {
                    switch (((const pick_xil_t *)xil)->stype())
                    {
                        case xil_storage_type_t::local:
                        case xil_storage_type_t::argument:
                            return __fx(1, 1);

                        default:
                            return __effect_t();
                    }
                }

                case xil_command_t::al: {
                    switch (((const al_xil_t *)xil)->cmd())
                    {
                        case xil_al_command_t::minus:
                        case xil_al_command_t::positive:
                        case xil_al_command_t::checked_minus:
                            return __fx(1, 1);

                        case xil_al_command_t::empty:
                            return __effect_t();

                        default:
                            return __fx(2, 1);
                    }
                }

                case xil_command_t::cmp:
                    return ((const cmp_xil_t *)xil)->cmd() == xil_cmp_command_t::empty? __effect_t() : __fx(2, 1);

                case xil_command_t::logic: {
                    switch (((const logic_xil_t *)xil)->cmd())
                    {
                        case xil_logic_command_t::not_:
                            return __fx(1, 1);

                        case xil_logic_command_t::and_:
                        case xil_logic_command_t::or_:
                            return __fx(2, 1);

                        default:
                            return __effect_t();
                    }
                }

                case xil_command_t::bit:
                    return ((const bit_xil_t *)xil)->cmd() == xil_bit_command_t::bit_not? __fx(1, 1) : __fx(2, 1);

                case xil_command_t::jmp: {
                    switch (((const jmp_xil_t *)xil)->model())
                    {
                        case xil_jmp_model_t::true_:
                        case xil_jmp_model_t::false_:
                        case xil_jmp_model_t::switch_:
                            return __fx(1, 0);

                        default:
                            return __fx(0, 0);
                    }
                }

                case xil_command_t::smp: {
                    switch (((const smp_xil_t *)xil)->smp())
                    {
                        case xil_smp_t::label:
                        case xil_smp_t::ret:            // The flow ends (what the stack has is not asked).
                        case xil_smp_t::throw_:
                        case xil_smp_t::rethrow:
                            return __fx(0, 0);

                        default:
                            return __effect_t();
                    }
                }

                default:
                    return __effect_t();
            }
        }

        // A flow ends at a xil: it does not go to the xil that follows.
        bool __ends_flow(const xil_base_t * xil)
        {
            if (xil->command() == xil_command_t::smp)
            {
                switch (((const smp_xil_t *)xil)->smp())
                {
                    case xil_smp_t::ret:
                    case xil_smp_t::throw_:
                    case xil_smp_t::rethrow:
                    case xil_smp_t::end_finally:
                        return true;

                    default:
                        return false;
                }
            }

            if (xil->command() == xil_command_t::jmp)
            {
                switch (((const jmp_xil_t *)xil)->model())
                {
                    case xil_jmp_model_t::none:
                    case xil_jmp_model_t::switch_:
                    case xil_jmp_model_t::leave:
                        return true;

                    default:
                        return false;
                }
            }

            return false;
        }

        // The state of the flow at a xil. The flows are kept apart when they differ by the constants that they know (the value at the top
        // of the stack, the local variables that were set to a constant): a jump or a switch that tests such a value goes one way only
        // ("x is T t && ..." leaves a constant false on the paths where t has no value; a switch on a local that a case set).
        struct __state_t
        {
            int                         depth   = __unknown;
            std::vector<uint8_t>        types;          // The types of the values on the stack (when the depth is known: as many as the depth).
            std::vector<uint64_t>       assigned;       // The local variables (by their slot) that have a value on all the paths.
            std::map<long, int64_t>     consts;         // slot -> the value; __top is the value at the top of the stack.
        };

        const long __top = -1;
        const size_t __max_states = 24;                 // The flows that one xil keeps apart: more are joined.

        class __verifier_t
        {
        public:
            __verifier_t(const verify_body_t & body, verify_stats_t * stats) : __body(body), __stats(stats) { }

            std::string run()
            {
                const size_t count = __body.xils.size();

                if (__stats != nullptr)
                {
                    __stats->xils   = count;
                    __stats->locals = __body.variables.size();
                }

                if (count == 0)
                    return "the method has no xil";

                std::string error = __check_structure();
                if (!error.empty())
                    return error;

                // (The table is sorted by the identity that the xils use: the position of a variable is its identity.)
                __words = (__body.variables.size() + 63) / 64;
                __states.assign(count + 1, std::vector<__state_t>());

                __state_t entry;
                entry.depth = 0;
                entry.assigned.assign(__words, 0);
                __merge(0, entry, 0);

                while (!__work.empty() && __error.empty())
                {
                    size_t index = __work.back();
                    __work.pop_back();
                    __queued[index] = false;

                    // The states can grow while they are walked.
                    for (size_t k = 0; k < __states[index].size() && __error.empty(); k++)
                    {
                        __state_t state = __states[index][k];
                        __step(index, state);

                        for (const method_xil_block_t & block : __body.blocks)
                        {
                            if (block.xil_start != index)
                                continue;

                            __state_t handler = state;
                            handler.consts.clear();
                            __merge(block.entry_point, handler, index, true);
                        }
                    }
                }

                if (__stats != nullptr)
                {
                    for (size_t k = 0; k < count; k++)
                    {
                        for (const __state_t & state : __states[k])
                        {
                            if (state.depth != __unknown)
                            {
                                __stats->known_depth++;
                                break;
                            }
                        }
                    }
                }

                return __error;
            }

        private:
            const verify_body_t &                   __body;
            verify_stats_t *                        __stats;
            std::string                             __error;
            std::vector<std::vector<__state_t>>     __states;
            std::vector<size_t>                     __work;
            std::map<size_t, bool>                  __queued;
            size_t                                  __words = 0;

            // The structure of the body.
            std::string __check_structure()
            {
                const long long count = (long long)__body.xils.size();

                for (const method_xil_block_t & block : __body.blocks)
                {
                    if (block.xil_start > block.xil_end || (long long)block.xil_end > count || (long long)block.entry_point >= count)
                    {
                        return "a protected block [" + std::to_string(block.xil_start) + ", " + std::to_string(block.xil_end)
                            + ") with the entry " + std::to_string(block.entry_point) + " is out of the " + std::to_string(count) + " xils";
                    }
                }

                for (long long k = 0; k < count; k++)
                {
                    const xil_base_t * xil = __body.xils[k];

                    if (xil->command() != xil_command_t::jmp)
                        continue;

                    const jmp_xil_t * jmp = (const jmp_xil_t *)xil;

                    switch (jmp->model())
                    {
                        case xil_jmp_model_t::switch_: {
                            int32_t table = jmp->tbl();
                            if (table < 0 || (size_t)table >= __body.tables.size())
                                return __at(k, "the switch table " + std::to_string(table) + " does not exist");

                            for (auto & row : __body.tables[table])
                            {
                                long long target = k + (long long)row.second;
                                if (target < 0 || target > count)
                                    return __at(k, "a row of the switch table goes to " + std::to_string(target));
                            }

                            long long target = k + (long long)__body.table_defaults[table];
                            if (target < 0 || target > count)
                                return __at(k, "the default of the switch table goes to " + std::to_string(target));
                        }   break;

                        case xil_jmp_model_t::leave:
                            if (jmp->step() == 0)       // A return.
                                break;
                            // fall through

                        default: {
                            long long target = k + (long long)jmp->step();
                            if (target < 0 || target > count)
                                return __at(k, "the jump goes to " + std::to_string(target) + ", out of 0 - " + std::to_string(count));
                        }   break;
                    }
                }

                return std::string();
            }

            // Brings a state to a xil. The state that knows the same constants is joined with it (what both have in common is kept).
            void __merge(size_t target, const __state_t & from, size_t source, bool handler = false)
            {
                if (target >= __states.size() - 1)
                {
                    // The flow runs out of the method (a method ends with ret, throw or a jump).
                    if (__error.empty())
                        __error = __at(source, "the flow goes out of the end of the method");
                    return;
                }

                std::vector<__state_t> & list = __states[target];
                __state_t incoming = from;
                if (handler)
                {
                    incoming.depth = __unknown;
                    incoming.types.clear();
                }

                __state_t * to = nullptr;
                for (__state_t & state : list)
                {
                    if (state.consts == incoming.consts)
                    {
                        to = &state;
                        break;
                    }
                }

                // Too many flows: they are joined with the first one, the constants are what all of them know.
                if (to == nullptr && list.size() >= __max_states)
                {
                    to = &list[0];
                    for (auto it = to->consts.begin(); it != to->consts.end(); )
                    {
                        auto other = incoming.consts.find(it->first);
                        if (other == incoming.consts.end() || other->second != it->second)
                            it = to->consts.erase(it);
                        else
                            ++it;
                    }

                    // The constants of the first one were fewer: the others that stayed are joined into it too.
                    for (size_t k = 1; k < list.size(); k++)
                        __join(list[0], list[k], source, target);

                    list.resize(1);
                    __join(list[0], incoming, source, target);
                    __enqueue(target);
                    return;
                }

                if (to == nullptr)
                {
                    list.push_back(incoming);
                    __enqueue(target);
                    return;
                }

                if (__join(*to, incoming, source, target))
                    __enqueue(target);
            }

            void __enqueue(size_t target)
            {
                if (!__queued[target])
                {
                    __queued[target] = true;
                    __work.push_back(target);
                }
            }

            // Joins the state `from` into `to`. Returns whether `to` changed.
            bool __join(__state_t & to, const __state_t & from, size_t source, size_t target)
            {
                bool changed = false;

                if (to.depth != __unknown && from.depth != __unknown && to.depth != from.depth)
                {
                    __error = __at(target, "the paths that meet here have the stack depth " + std::to_string(to.depth)
                                   + " and " + std::to_string(from.depth) + " (the one from xil " + std::to_string(source) + ")");
                    return false;
                }

                if (to.depth != __unknown && from.depth == __unknown)
                {
                    to.depth = __unknown;
                    to.types.clear();
                    changed = true;
                }
                else if (to.depth != __unknown && to.types.size() == from.types.size())
                {
                    for (size_t k = 0; k < to.types.size(); k++)
                    {
                        if (to.types[k] != from.types[k] && to.types[k] != __any)
                        {
                            to.types[k] = __any;
                            changed = true;
                        }
                    }
                }

                for (size_t w = 0; w < __words; w++)
                {
                    uint64_t value = to.assigned[w] & from.assigned[w];
                    if (value != to.assigned[w])
                    {
                        to.assigned[w] = value;
                        changed = true;
                    }
                }

                for (auto it = to.consts.begin(); it != to.consts.end(); )
                {
                    auto other = from.consts.find(it->first);
                    if (other == from.consts.end() || other->second != it->second)
                    {
                        it = to.consts.erase(it);
                        changed = true;
                    }
                    else
                        ++it;
                }

                return changed;
            }

            std::string __defined() const
            {
                std::string text = " (the table has " + std::to_string(__body.variables.size()) + " variables)";
                return text;
            }

            bool __is_assigned(const __state_t & state, size_t slot) const
            {
                return (state.assigned[slot / 64] >> (slot % 64)) & 1;
            }

            void __assign(__state_t & state, size_t slot) const
            {
                state.assigned[slot / 64] |= (uint64_t)1 << (slot % 64);
            }

            // Whether a variable of the xil exists. Reports it when it does not.
            bool __defined_at(size_t index, uint16_t identity)
            {
                if (identity < __body.variables.size())
                    return true;

                __error = __at(index, "the local variable " + std::to_string(identity) + " is not defined" + __defined());
                return false;
            }

            // A variable is read: it has a value on all the paths.
            void __read(size_t index, const __state_t & state, uint16_t identity, xil_type_t dtype)
            {
                if (!__defined_at(index, identity))
                    return;

                // A pointer is not asked to have a value (unsafe code). Its xil type is an arch_uint (NUInt has it too).
                if (dtype == xil_type_t::arch_uint)
                    return;

                if (!__is_assigned(state, identity))
                    __error = __at(index, "the local variable " + std::to_string(identity) + " is read before it is assigned");
            }

            // The constant that a xil pushes (a number of a type that the verifier knows), if it is one.
            static bool __constant_of(const push_xil_t * push, int64_t & value)
            {
                if (push->stype() != xil_storage_type_t::constant)
                    return false;

                switch (push->dtype())
                {
                    case xil_type_t::int8:   value = push->get_extra<int8_t>();   return true;
                    case xil_type_t::uint8:  value = push->get_extra<uint8_t>();  return true;
                    case xil_type_t::int16:  value = push->get_extra<int16_t>();  return true;
                    case xil_type_t::uint16: value = push->get_extra<uint16_t>(); return true;
                    case xil_type_t::int32:  value = push->get_extra<int32_t>();  return true;
                    case xil_type_t::uint32: value = push->get_extra<uint32_t>(); return true;
                    default:                 return false;
                }
            }

            void __step(size_t index, __state_t state)
            {
                const xil_base_t * xil = __body.xils[index];

                static const bool trace = std::getenv("APRIL_VERIFY_TRACE") != nullptr;
                if (trace)
                    std::cerr << "verify " << index << " depth " << state.depth << "\n";

                // The value that was at the top of the stack when the xil began.
                bool top_known = state.consts.count(__top) != 0;
                int64_t top_value = top_known? state.consts[__top] : 0;
                state.consts.erase(__top);

                // The variables and the constants.
                switch (xil->command())
                {
                    case xil_command_t::push: {
                        const push_xil_t * push = (const push_xil_t *)xil;
                        int64_t value;

                        switch (push->stype())
                        {
                            case xil_storage_type_t::constant:
                                if (!__is_xil_type(push->dtype()))
                                {
                                    __error = __at(index, "a constant has no type");
                                    return;
                                }

                                if (__constant_of(push, value))
                                    state.consts[__top] = value;
                                break;

                            case xil_storage_type_t::local:
                            case xil_storage_type_t::local_content: {
                                __read(index, state, push->get_identity(), push->dtype());
                                auto it = state.consts.find(push->get_identity());
                                if (push->stype() == xil_storage_type_t::local && it != state.consts.end())
                                    state.consts[__top] = it->second;
                            }   break;

                            case xil_storage_type_t::local_addr:        // The address is for a write (or a read of a struct): it is a value then.
                                if (__defined_at(index, push->get_identity()))
                                {
                                    __assign(state, push->get_identity());
                                    state.consts.erase(push->get_identity());       // It can be written through the address.
                                }
                                break;

                            case xil_storage_type_t::duplicate:
                                if (top_known)
                                    state.consts[__top] = top_value;
                                break;

                            default:
                                break;
                        }
                    }   break;

                    case xil_command_t::pop: {
                        const pop_xil_t * pop = (const pop_xil_t *)xil;
                        switch (pop->stype())
                        {
                            case xil_storage_type_t::local:
                                if (__defined_at(index, pop->get_identity()))
                                {
                                    __assign(state, pop->get_identity());
                                    if (top_known)
                                        state.consts[pop->get_identity()] = top_value;
                                    else
                                        state.consts.erase(pop->get_identity());
                                }
                                break;

                            case xil_storage_type_t::local_content:
                                __read(index, state, pop->get_identity(), pop->dtype());
                                break;

                            default:
                                break;
                        }
                    }   break;

                    case xil_command_t::pick: {
                        // The value stays at the top: the variable has it too.
                        const pick_xil_t * pick = (const pick_xil_t *)xil;
                        switch (pick->stype())
                        {
                            case xil_storage_type_t::local:
                                if (__defined_at(index, pick->get_identity()))
                                {
                                    __assign(state, pick->get_identity());
                                    if (top_known)
                                        state.consts[pick->get_identity()] = top_value;
                                    else
                                        state.consts.erase(pick->get_identity());
                                }
                                break;

                            case xil_storage_type_t::local_content:
                                __read(index, state, pick->get_identity(), pick->dtype());
                                break;

                            default:
                                break;
                        }

                        if (top_known)
                            state.consts[__top] = top_value;
                    }   break;

                    case xil_command_t::logic:
                        // !constant is a constant.
                        if (((const logic_xil_t *)xil)->cmd() == xil_logic_command_t::not_ && top_known)
                            state.consts[__top] = top_value == 0? 1 : 0;
                        break;

                    case xil_command_t::smp:
                        // A label lets the value at the top pass.
                        if (((const smp_xil_t *)xil)->smp() == xil_smp_t::label && top_known)
                            state.consts[__top] = top_value;
                        break;

                    case xil_command_t::jmp:
                        if (((const jmp_xil_t *)xil)->model() == xil_jmp_model_t::none && top_known)
                            state.consts[__top] = top_value;
                        break;

                    default:
                        break;
                }

                if (!__error.empty())
                    return;

                // The refs that the xil holds are rows of their tables.
                if (__body.ref_check)
                {
                    std::string text = __body.ref_check(xil);
                    if (!text.empty())
                    {
                        __error = __at(index, text);
                        return;
                    }
                }

                // A return: a method that returns a value leaves one at the top (of the type that it returns), another one (a void method, or a struct
                // that is written at an address) leaves nothing.
                if (xil->command() == xil_command_t::smp && ((const smp_xil_t *)xil)->smp() == xil_smp_t::ret && state.depth != __unknown
                    && __body.return_type != __any)
                {
                    const int wanted = __body.return_type == __nothing? 0 : 1;
                    if (state.depth != wanted)
                    {
                        __error = __at(index, std::string("the method returns ") + (wanted == 0? "nothing" : "a value") + ", the stack has "
                                       + std::to_string(state.depth) + " values at the return");
                        return;
                    }

                    if (wanted == 1 && (size_t)state.depth == state.types.size())
                    {
                        uint8_t found = state.types.back();
                        if (found != __any && __stack_class(found) != __stack_class(__body.return_type))
                        {
                            __error = __at(index, "the method returns " + __type_name(__body.return_type) + ", the value at the top of the stack is "
                                           + __type_name(found));
                            return;
                        }
                    }
                }

                // The stack.
                __effect_t effect = __effect_of(xil, __body.call_effect);
                if (effect.known)
                {
                    if (state.depth != __unknown)
                    {
                        if (state.depth < effect.pops)
                        {
                            __error = __at(index, "the stack has " + std::to_string(state.depth) + " values, the xil takes "
                                           + std::to_string(effect.pops));
                            return;
                        }

                        // The types.
                        __typing_t typing = __typing_of(xil);
                        state.types.resize(state.depth, __any);

                        if (!effect.expect.empty())
                            typing.expect = effect.expect;

                        if (effect.result != __any)
                            typing.result = effect.result;

                        for (int k = 0; k < (int)typing.expect.size() && k < effect.pops; k++)
                        {
                            uint8_t found = state.types[state.depth - 1 - k];
                            if (typing.expect[k] != __any && found != __any && __stack_class(found) != __stack_class(typing.expect[k]))
                            {
                                __error = __at(index, "the value " + std::to_string(k) + " from the top of the stack is " + __type_name(found)
                                               + ", the xil takes " + __type_name(typing.expect[k]));
                                return;
                            }
                        }

                        uint8_t top_type = state.depth > 0? state.types[state.depth - 1] : __any;
                        state.types.resize(state.depth - effect.pops);

                        for (int k = 0; k < effect.pushes; k++)
                            state.types.push_back(k + 1 == effect.pushes? (typing.duplicate? top_type : typing.result) : (typing.duplicate? top_type : __any));

                        state.depth = state.depth - effect.pops + effect.pushes;
                    }
                }
                else
                {
                    if (state.depth != __unknown && __stats != nullptr)
                    {
                        string_t text = xil_to_text(xil, 0);
                        std::string kind(text.begin(), text.end());
                        size_t first = kind.find(' ');
                        size_t second = first == std::string::npos? first : kind.find(' ', first + 1);
                        __stats->unknown[kind.substr(0, second)]++;
                    }

                    state.depth = __unknown;
                    state.types.clear();
                }

                // The successors.
                const long long next = (long long)index + 1;

                if (xil->command() == xil_command_t::jmp)
                {
                    const jmp_xil_t * jmp = (const jmp_xil_t *)xil;

                    switch (jmp->model())
                    {
                        case xil_jmp_model_t::switch_: {
                            int32_t table = jmp->tbl();
                            bool taken = false;

                            // The value is known: only the row of it, or the default, is the way.
                            for (auto & row : __body.tables[table])
                            {
                                if (!top_known || (int64_t)row.first == top_value)
                                {
                                    __merge((size_t)((long long)index + row.second), state, index);
                                    taken = taken || top_known;
                                }
                            }

                            if (!top_known || !taken)
                                __merge((size_t)((long long)index + __body.table_defaults[table]), state, index);
                        }   return;

                        case xil_jmp_model_t::leave:
                            if (jmp->step() != 0)
                                __merge((size_t)((long long)index + jmp->step()), state, index);
                            return;

                        case xil_jmp_model_t::none:        // The constant at the top goes through.
                            __merge((size_t)((long long)index + jmp->step()), state, index);
                            return;

                        default: {
                            // The jump goes when the boolean is true (true_) or false (false_).
                            bool goes_when_true = jmp->model() == xil_jmp_model_t::true_;
                            bool jumps = !top_known || (top_value != 0) == goes_when_true;
                            bool falls = !top_known || (top_value != 0) != goes_when_true;

                            // After a duplicate, the value that is left at the top is the one that the jump tested.
                            bool kept = index > 0 && __body.xils[index - 1]->command() == xil_command_t::push
                                && ((const push_xil_t *)__body.xils[index - 1])->stype() == xil_storage_type_t::duplicate;

                            if (jumps)
                            {
                                __state_t edge = state;
                                if (kept)
                                    edge.consts[__top] = goes_when_true? 1 : 0;

                                __merge((size_t)((long long)index + jmp->step()), edge, index);
                            }

                            if (falls)
                            {
                                __state_t edge = state;
                                if (kept)
                                    edge.consts[__top] = goes_when_true? 0 : 1;

                                __merge((size_t)next, edge, index);
                            }
                        }   return;
                    }
                }

                if (__ends_flow(xil))
                    return;

                __merge((size_t)next, state, index);
            }
        };

    }   // anonymous namespace

    ////////// ////////// ////////// ////////// //////////

    namespace {

        // The xil type of a value of a type (a struct that is written to an address, a generic param: not known).
        uint8_t __xil_of(analyzer_env_t & env, rt_type_t * type)
        {
            if (type == nullptr || type->get_kind() == rt_type_kind_t::place_holder || is_custom_struct(env, type))
                return __any;

            return __type_byte(to_xil_type(type->get_vtype(env)));
        }

    }

    verify_ref_check_t make_ref_check(assembly_analyzer_t & analyzer)
    {
        return [&analyzer](const xil_base_t * xil) -> std::string {
            rt_assembly_t * assembly = analyzer.current;

            auto rows_of = [&](mt_table_index_t table, ref_t ref, const char * what) -> std::string {
                size_t rows = assembly->get_table_rows(table);
                if (rows != (size_t)-1 && (size_t)ref.index >= rows)
                    return std::string("the ") + what + " " + std::to_string(ref.index) + " is out of the " + std::to_string(rows) + " rows";

                return std::string();
            };

            // The ref of a type: its `extra` tells the table.
            auto check_type = [&](ref_t ref) -> std::string {
                switch ((mt_type_extra_t)ref.extra)
                {
                    case mt_type_extra_t::general:          return rows_of(mt_table_index_t::type, ref, "type");
                    case mt_type_extra_t::type_ref:         return rows_of(mt_table_index_t::type_ref, ref, "type ref");
                    case mt_type_extra_t::generic:          return rows_of(mt_table_index_t::generic_type, ref, "generic type");
                    case mt_type_extra_t::array:            return rows_of(mt_table_index_t::array_type, ref, "array type");
                    case mt_type_extra_t::generic_param:    return rows_of(mt_table_index_t::generic_param, ref, "generic param");
                    case mt_type_extra_t::type_def_param:   return rows_of(mt_table_index_t::type_def_param, ref, "typedef param");
                    case mt_type_extra_t::const_value:      return rows_of(mt_table_index_t::const_value_type, ref, "constant type");
                    case mt_type_extra_t::generic_param_index:
                        return std::string();

                    default:
                        return "the type ref has the kind " + std::to_string((int)ref.extra);
                }
            };

            auto check_method = [&](ref_t ref) -> std::string {
                switch ((mt_member_extra_t)ref.extra)
                {
                    case mt_member_extra_t::internal:   return rows_of(mt_table_index_t::method, ref, "method");
                    case mt_member_extra_t::import:     return rows_of(mt_table_index_t::method_ref, ref, "method ref");
                    case mt_member_extra_t::generic:    return rows_of(mt_table_index_t::generic_method, ref, "generic method");
                    default:                            return "the method ref has the kind " + std::to_string((int)ref.extra);
                }
            };

            auto check_field = [&](ref_t ref) -> std::string {
                switch ((mt_member_extra_t)ref.extra)
                {
                    case mt_member_extra_t::internal:   return rows_of(mt_table_index_t::field, ref, "field");
                    case mt_member_extra_t::import:     return rows_of(mt_table_index_t::field_ref, ref, "field ref");
                    case mt_member_extra_t::generic:    return rows_of(mt_table_index_t::generic_field, ref, "generic field");
                    case mt_member_extra_t::position:   return rows_of(mt_table_index_t::position_field, ref, "position field");
                    default:                            return "the field ref has the kind " + std::to_string((int)ref.extra);
                }
            };

            switch (xil->command())
            {
                case xil_command_t::call: {
                    const call_xil_t * call = (const call_xil_t *)xil;
                    switch (call->call_type())
                    {
                        case xil_call_type_t::static_:
                        case xil_call_type_t::instance:
                        case xil_call_type_t::virtual_:
                            if (call->method_ref().empty())
                                return "the method that is called is not given";

                            return check_method(call->method_ref());

                        default:
                            return std::string();
                    }
                }

                case xil_command_t::new_:       return check_type(((const new_xil_t *)xil)->type_ref());
                case xil_command_t::cast:       return check_type(((const cast_xil_t *)xil)->type_ref());

                case xil_command_t::push: {
                    const push_xil_t * push = (const push_xil_t *)xil;
                    switch (push->stype())
                    {
                        case xil_storage_type_t::field:
                        case xil_storage_type_t::field_addr:
                            return check_field(push->get_ref());

                        case xil_storage_type_t::array_element:
                        case xil_storage_type_t::array_element_addr:
                        case xil_storage_type_t::box:
                            return check_type(push->get_ref());

                        default:
                            return std::string();
                    }
                }

                case xil_command_t::pop: {
                    const pop_xil_t * pop = (const pop_xil_t *)xil;
                    switch (pop->stype())
                    {
                        case xil_storage_type_t::field:
                            return check_field(pop->get_ref());

                        case xil_storage_type_t::array_element:
                            return check_type(pop->get_ref());

                        default:
                            return std::string();
                    }
                }

                default:
                    return std::string();
            }
        };
    }

    namespace {

        // Why a call has no known effect (APRIL_VERIFY_STATS=1 prints the counts when the program ends).
        bool __why(int reason)
        {
            static const char * names[] = {
                "array item: the type is not an array", "new: the type is unknown or a struct", "new array: the type is not an array",
                "call: not a static, instance or virtual call", "call: the method is not found", "call: a generic method or a method of a generic type",
                "call: the host is not a general type", "call: no method", "call: params or extends", "call: returns a struct or a generic param",
                "call: the constructor of a struct" };

            struct counter_t
            {
                std::map<int, size_t> counts;
                bool on = std::getenv("APRIL_VERIFY_STATS") != nullptr;
                ~counter_t()
                {
                    for (auto & item : counts)
                        std::cerr << "  no effect: " << item.second << "  " << (item.first < 11? names[item.first] : "?") << "\n";
                }
            };

            static counter_t counter;
            if (counter.on)
                counter.counts[reason]++;

            return false;
        }

    }

    uint8_t verify_return_type(analyzer_env_t & env, rt_method_base_t * method)
    {
        if (method == nullptr)
            return __any;

        rt_type_t * ret = method->get_return_type(env);
        if (ret != nullptr && (ret->get_vtype(env) == vtype_t::void_ || (ret->get_kind() != rt_type_kind_t::place_holder && is_custom_struct(env, ret))))
            return __nothing;

        return __xil_of(env, ret);
    }


    namespace {

        // What a type ref is for the stack, without the arguments of the generics: nothing (void), a value, a struct (written at an address), or not known.
        enum class __ret_kind_t { unknown, nothing, value, custom_struct };

        __ret_kind_t __ret_kind(analyzer_env_t & env, assembly_analyzer_t & analyzer, ref_t ref)
        {
            if (ref.empty() && ref.index == 0)
                return __ret_kind_t::nothing;

            auto of_type = [&](rt_type_t * type) -> __ret_kind_t {
                if (type == nullptr || type->get_kind() == rt_type_kind_t::place_holder)
                    return __ret_kind_t::unknown;

                if (type->get_vtype(env) == vtype_t::void_)
                    return __ret_kind_t::nothing;

                return is_custom_struct(env, type)? __ret_kind_t::custom_struct : __ret_kind_t::value;
            };

            switch ((mt_type_extra_t)ref.extra)
            {
                case mt_type_extra_t::general:
                case mt_type_extra_t::type_ref:
                    return of_type(analyzer.get_type(ref));

                case mt_type_extra_t::array:
                    return __ret_kind_t::value;

                case mt_type_extra_t::generic: {        // List<T>: what the template is (a struct is a struct for each argument).
                    ref_t template_;
                    if (!analyzer.current->get_generic_type_template(ref, &template_))
                        return __ret_kind_t::unknown;

                    if ((mt_type_extra_t)template_.extra != mt_type_extra_t::general && (mt_type_extra_t)template_.extra != mt_type_extra_t::type_ref)
                        return __ret_kind_t::unknown;

                    return of_type(analyzer.get_type(template_));
                }

                default:        // A generic param: a struct or not.
                    return __ret_kind_t::unknown;
            }
        }

    }

    namespace {

        // The xil type of a value of the type that a ref is (not known for a generic param or a struct).
        uint8_t __value_type_byte(analyzer_env_t & env, assembly_analyzer_t & analyzer, ref_t ref)
        {
            if (__ret_kind(env, analyzer, ref) != __ret_kind_t::value)
                return __any;

            switch ((mt_type_extra_t)ref.extra)
            {
                case mt_type_extra_t::general:
                case mt_type_extra_t::type_ref:
                    return __xil_of(env, analyzer.get_type(ref));

                case mt_type_extra_t::generic: {        // Ptr<T> is a pointer, List<T> an object: what the template is.
                    ref_t template_;
                    if (!analyzer.current->get_generic_type_template(ref, &template_))
                        return __any;

                    return __xil_of(env, analyzer.get_type(template_));
                }

                default:        // An array.
                    return (uint8_t)xil_type_t::object;
            }
        }

    }

    // The effect of the xils in the body of a generic method, or of a method of a generic type: the arguments of the generics are not known, so
    // the types are not resolved; the counts come from the metadata of the method that is called.
    verify_call_effect_t make_generic_call_effect(analyzer_env_t & env, assembly_analyzer_t & analyzer)
    {
        return [&env, &analyzer](const xil_base_t * xil, int & pops, int & pushes, std::vector<uint8_t> & expect, uint8_t & result) -> bool {
            rt_assembly_t * assembly = analyzer.current;

            if (xil->command() == xil_command_t::push || xil->command() == xil_command_t::pop)
            {
                bool push = xil->command() == xil_command_t::push;
                ref_t ref = push? ((const push_xil_t *)xil)->get_ref() : ((const pop_xil_t *)xil)->get_ref();
                if ((mt_type_extra_t)ref.extra != mt_type_extra_t::array)
                    return false;

                int rank = assembly->get_array_dimension(ref);
                if (rank < 0)
                    return false;

                pops = push? rank + 1 : rank + 2;
                pushes = push? 1 : 0;
                return true;
            }

            if (xil->command() == xil_command_t::new_)
            {
                ref_t ref = ((const new_xil_t *)xil)->type_ref();

                if (((const new_xil_t *)xil)->new_type() == xil_new_type_t::array)
                {
                    if ((mt_type_extra_t)ref.extra != mt_type_extra_t::array)
                        return false;

                    int rank = assembly->get_array_dimension(ref);
                    if (rank < 0)
                        return false;

                    pops = rank;
                    pushes = 1;
                    return true;
                }

                // The new of a class (what the new of a struct, or of a generic param, does is another matter).
                if (((const new_xil_t *)xil)->new_type() != xil_new_type_t::default_ || __ret_kind(env, analyzer, ref) != __ret_kind_t::value)
                    return false;

                pops = 0;
                pushes = 1;
                return true;
            }

            if (xil->command() != xil_command_t::call)
                return false;

            const call_xil_t * call = (const call_xil_t *)xil;
            bool has_this;

            switch (call->call_type())
            {
                case xil_call_type_t::static_:      has_this = false; break;
                case xil_call_type_t::instance:
                case xil_call_type_t::virtual_:     has_this = true; break;
                default:                            return false;
            }

            rt_assembly_t::method_shape_t shape = assembly->get_method_shape(call->method_ref());
            if (!shape.ok)
                return false;

            __ret_kind_t kind = __ret_kind(env, analyzer, shape.ret_type);
            if (kind == __ret_kind_t::unknown || (kind == __ret_kind_t::custom_struct && shape.generic_instance))
                return false;

            pops = shape.param_count + (has_this? 1 : 0) + (kind == __ret_kind_t::custom_struct? 1 : 0);
            pushes = kind == __ret_kind_t::value? 1 : 0;

            // The types of the arguments, from the top (the params of a generic method are those of its arguments: they are not asked).
            if (!shape.generic_instance && (int)shape.param_types.size() == shape.param_count)
            {
                for (int k = shape.param_count - 1; k >= 0; k--)
                {
                    if (shape.param_ptypes[k] == param_type_t::params || shape.param_ptypes[k] == param_type_t::extends)
                    {
                        expect.clear();
                        break;
                    }

                    expect.push_back(is_addr_param(shape.param_ptypes[k])? (uint8_t)xil_type_t::arch_uint
                                                                         : __value_type_byte(env, analyzer, shape.param_types[k]));
                }
            }

            if (kind == __ret_kind_t::value && !shape.generic_instance)
                result = __value_type_byte(env, analyzer, shape.ret_type);

            return true;
        };
    }

    uint8_t verify_generic_return_type(analyzer_env_t & env, assembly_analyzer_t & analyzer, rt_method_base_t * method)
    {
        if (method == nullptr || method->this_type() != rt_member_type_t::general)
            return __any;

        ref_t ref = (*(rt_method_t *)method)->type;

        switch (__ret_kind(env, analyzer, ref))
        {
            case __ret_kind_t::nothing:
            case __ret_kind_t::custom_struct:
                return __nothing;

            case __ret_kind_t::value:
                switch ((mt_type_extra_t)ref.extra)
                {
                    case mt_type_extra_t::general:
                    case mt_type_extra_t::type_ref:
                        return __xil_of(env, analyzer.get_type(ref));

                    case mt_type_extra_t::generic: {        // Ptr<T> is a pointer, List<T> an object: what the template is.
                        ref_t template_;
                        if (!analyzer.current->get_generic_type_template(ref, &template_))
                            return __any;

                        return __xil_of(env, analyzer.get_type(template_));
                    }

                    default:        // An array.
                        return (uint8_t)xil_type_t::object;
                }

            default:
                return __any;
        }
    }

    verify_call_effect_t make_call_effect(analyzer_env_t & env, assembly_analyzer_t & analyzer)
    {
        return [&env, &analyzer](const xil_base_t * xil, int & pops, int & pushes, std::vector<uint8_t> & expect, uint8_t & result) -> bool {
            // An item of an array: an index for each dimension.
            if (xil->command() == xil_command_t::push || xil->command() == xil_command_t::pop)
            {
                bool push = xil->command() == xil_command_t::push;
                ref_t ref = push? ((const push_xil_t *)xil)->get_ref() : ((const pop_xil_t *)xil)->get_ref();

                rt_type_t * type = analyzer.get_type(ref);
                if (type == nullptr || type->get_kind() != rt_type_kind_t::array)
                    return __why(0);

                int rank = (int)((rt_array_type_t *)type)->dimension;
                pops = push? rank + 1 : rank + 2;
                pushes = push? 1 : 0;
                return true;
            }

            // The new of a class takes nothing, and puts the object.
            if (xil->command() == xil_command_t::new_ && ((const new_xil_t *)xil)->new_type() == xil_new_type_t::default_)
            {
                rt_type_t * type = analyzer.get_type(((const new_xil_t *)xil)->type_ref());
                if (type == nullptr || is_custom_struct(env, type))
                    return __why(1);

                pops = 0;
                pushes = 1;
                return true;
            }

            // A new array: a length for each dimension.
            if (xil->command() == xil_command_t::new_)
            {
                rt_type_t * type = analyzer.get_type(((const new_xil_t *)xil)->type_ref());
                if (type == nullptr || type->get_kind() != rt_type_kind_t::array)
                    return __why(2);

                pops = (int)((rt_array_type_t *)type)->dimension;
                pushes = 1;
                return true;
            }

            const call_xil_t * call = (const call_xil_t *)xil;

            switch (call->call_type())
            {
                case xil_call_type_t::static_:
                case xil_call_type_t::instance:
                case xil_call_type_t::virtual_:
                case xil_call_type_t::internal:
                    break;

                default:
                    return __why(3);
            }

            rt_method_base_t * base = analyzer.get_method(call->method_ref());
            if (base == nullptr)
                return __why(4);

            rt_method_t * method = nullptr;
            bool instance_of_generic = false;
            switch (base->this_type())
            {
                case rt_member_type_t::general:
                    method = (rt_method_t *)base;
                    break;

                case rt_member_type_t::generic:     // A generic method, or a method of a generic type: the count of the params is the template's.
                    method = ((rt_generic_method_t *)base)->template_;
                    instance_of_generic = true;
                    break;

                default:
                    return __why(5);
            }

            if (method == nullptr)
                return __why(7);

            rt_type_t * host = method->get_host_type();
            if (!instance_of_generic && (host == nullptr || host->get_kind() != rt_type_kind_t::general))
                return __why(6);

            if (method == nullptr)
                return __why(7);

            int count = 0;
            bool simple = true;
            assembly_analyzer_t callee(env, method->get_assembly());
            std::vector<uint8_t> types;
            bool typed = !instance_of_generic && method->generic_param_count() == 0;     // The types of a generic method are those of its arguments.
            method->get_assembly()->each_params((*method)->params, [&](int, mt_param_t & param) {
                count++;
                if (!typed)
                    types.push_back(__any);
                else
                    types.push_back(is_addr_param(param.param_type)? (uint8_t)xil_type_t::arch_uint : __xil_of(env, callee.get_type(param.type)));
                if (param.param_type == param_type_t::extends)
                    simple = false;

                return true;
            });

            if (!simple)
                return __why(8);

            // The type that the method returns: nothing, or a value of one place. A custom struct is written to an address that the caller gives;
            // a generic param is what its argument is.
            rt_type_t * ret = base->get_return_type(env);
            bool has_value = false, struct_ret = false;
            if (ret != nullptr && ret->get_vtype(env) != vtype_t::void_)
            {
                if (ret->get_kind() == rt_type_kind_t::place_holder)
                    return __why(9);

                // A struct is written at the address that the caller gives (the region that stack_alloc made): the address is one more argument.
                if (is_custom_struct(env, ret))
                {
                    // (The instance of a generic method does not write it so: the value is left at the stack.)
                    if (instance_of_generic)
                        return __why(9);

                    struct_ret = true;
                }
                else
                    has_value = true;
            }

            bool is_static = ((decorate_value_t)(*method)->decorate).is_static;
            pops = count + (is_static? 0 : 1) + (struct_ret? 1 : 0);
            pushes = has_value? 1 : 0;

            // The arguments from the top (the object, when there is one, is not asked).
            expect.assign(types.rbegin(), types.rend());
            result = has_value && typed? __xil_of(env, ret) : __any;

            // The constructor of a struct leaves the struct when its place was made by stack_alloc, and does not when the place is an address (a
            // variable): the xil does not tell.
            return true;
        };
    }

    std::string verify_method(const verify_body_t & body, verify_stats_t * stats)
    {
        return __verifier_t(body, stats).run();
    }

    std::string verify_method_body(const byte_t * bytes, size_t length, memory_t * memory, verify_stats_t * stats,
                                   const verify_call_effect_t & call_effect, uint8_t return_type,
                                   const verify_ref_check_t & ref_check)
    {
        verify_body_t body;
        body.ref_check = ref_check;
        body.call_effect = call_effect;
        body.return_type = return_type;

        try
        {
            method_reader_t reader(bytes, length, memory);

            reader.each_variable([&body](local_variable_defination_t & def) { body.variables.push_back(def); });

            reader.each_switch_table([&body](exec_switch_table_t * table) {
                std::vector<std::pair<int32_t, int32_t>> rows;
                for (int k = 0; k < table->row_count; k++)
                    rows.push_back({ table->rows[k].value, table->rows[k].step });

                body.tables.push_back(std::move(rows));
                body.table_defaults.push_back(table->default_step);
            });

            reader.each_xil_block([&body](method_xil_block_t & block) { body.blocks.push_back(block); });

            // The xils are checked one by one (a wrong command has no size).
            reader.each_xil_checked([&body](const xil_base_t * xil) { body.xils.push_back(xil); });
        }
        catch (...)
        {
            return "the body is cut short";
        }

        return verify_method(body, stats);
    }

}
