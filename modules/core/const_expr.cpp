/*
 *  const_expr.cpp
 *
 *  The arguments of generic params that are constants and are calculated from the params of the declaration that has the instance:
 *  Pair<N, (N + 1)> in Outer<Int32 N>. The expression is kept in a canonical form, so that the expressions that mean the same are the same type:
 *    - it is a polynomial: a sum of terms, a term is an integer times a product of atoms, the atoms of a product are sorted, the terms that are
 *      alike are one, the terms are sorted (the products of more atoms first, then by their names, the constant is the last);
 *    - an atom is a param, or an operation that is not of a polynomial (a division, a remainder, a shift, a bit operation) whose operands are
 *      polynomials in the canonical form; one that has constants only is calculated.
 *  N + 1, 1 + N, N + 2 - 1 are the same, N + 1 - 1 is N, and (N + 1) / 2 is (1 + N) / 2. What is equal but not by these rules (N / 2 * 2 and
 *  N - N % 2) is another type: the rules join the expressions that are equal, they never join two that are not.
 *  The numbers are the integers of mathematics (they have no overflow of 32 bits in the middle of a calculation): the result must fit the type of
 *  the param, and every number in the calculation is less than 2^62.
 */

#include <core.h>

#include <algorithm>
#include <map>

namespace X_ROOT_NS::modules::core {

    namespace
    {
        const int64_t __limit = (int64_t)1 << 50;       // The largest number of a coefficient of the canonical form.
        const int64_t __eval_limit = (int64_t)1 << 62;  // The largest number of a calculation.

        typedef std::vector<string_t> __monomial_t;

        bool __fit(__int128 value)
        {
            return value <= __limit && value >= -__limit;
        }
    }

    // An atom of the canonical form: a param, or an operation that is not of a polynomial.
    struct __const_expr_atom_t
    {
        type_t *            param = nullptr;
        operator_t          op = (operator_t)0;
        bool                is_unary = false;
        const_expr_value_t  left, right;
    };

    class const_expr_poly_t
    {
    public:
        std::map<__monomial_t, int64_t>             terms;      // The products of atoms (sorted by their keys) and their integers.
        std::map<string_t, __const_expr_atom_t>     atoms;      // The atoms by their keys: the text that is their name.
    };

    namespace
    {
        typedef const_expr_poly_t __poly_t;

        const char_t * __op_text(operator_t op)
        {
            switch (op)
            {
                case operator_t::div: return _T("/");           case operator_t::mod: return _T("%");
                case operator_t::left_shift: return _T("<<");   case operator_t::right_shift: return _T(">>");
                case operator_t::bit_and: return _T("&");       case operator_t::bit_or: return _T("|");
                case operator_t::bit_xor: return _T("^");       case operator_t::bit_not: return _T("~");
                default: return _T("?");
            }
        }

        // The terms in the order of the canonical form.
        std::vector<std::pair<__monomial_t, int64_t>> __sorted_terms(const __poly_t & poly)
        {
            std::vector<std::pair<__monomial_t, int64_t>> list(poly.terms.begin(), poly.terms.end());

            std::sort(list.begin(), list.end(), [](const std::pair<__monomial_t, int64_t> & a, const std::pair<__monomial_t, int64_t> & b) {
                if (a.first.size() != b.first.size())
                    return a.first.size() > b.first.size();

                return a.first < b.first;
            });

            return list;
        }

        string_t __text(const __poly_t & poly)
        {
            if (poly.terms.empty())
                return _T("0");

            string_t text;
            bool first = true;

            for (auto & term : __sorted_terms(poly))
            {
                bool negative = term.second < 0;
                int64_t number = negative? -term.second : term.second;

                if (first)
                    text += negative? _T("-") : _T("");
                else
                    text += negative? _T(" - ") : _T(" + ");

                first = false;

                if (term.first.empty())
                {
                    text += _F(_T("%1%"), number);
                    continue;
                }

                if (number != 1)
                    text += _F(_T("%1%*"), number);

                for (size_t k = 0; k < term.first.size(); k++)
                    text += (k == 0? string_t() : string_t(_T("*"))) + term.first[k];
            }

            return text;
        }

        // The text as an operand: the sums and the negatives have parentheses.
        string_t __operand_text(const __poly_t & poly)
        {
            string_t text = __text(poly);

            bool simple = poly.terms.empty()
                || (poly.terms.size() == 1 && poly.terms.begin()->second == 1 && poly.terms.begin()->first.size() == 1)
                || (poly.terms.size() == 1 && poly.terms.begin()->first.empty() && poly.terms.begin()->second >= 0);

            return simple? text : _T("(") + text + _T(")");
        }

        const_expr_value_t __new_poly()
        {
            return std::make_shared<__poly_t>();
        }

        const_expr_value_t __constant(int64_t value)
        {
            auto poly = __new_poly();
            if (value != 0)
                poly->terms[__monomial_t()] = value;

            return __fit(value)? poly : nullptr;
        }

        bool __is_constant(const __poly_t & poly, int64_t & number)
        {
            if (poly.terms.empty())
                return number = 0, true;

            if (poly.terms.size() == 1 && poly.terms.begin()->first.empty())
                return number = poly.terms.begin()->second, true;

            return false;
        }

        // a + sign * b.
        const_expr_value_t __add(const const_expr_value_t & a, const const_expr_value_t & b, int sign)
        {
            if (a == nullptr || b == nullptr)
                return nullptr;

            auto result = std::make_shared<__poly_t>(*a);
            result->atoms.insert(b->atoms.begin(), b->atoms.end());

            for (auto & term : b->terms)
            {
                __int128 sum = (__int128)result->terms[term.first] + (__int128)sign * term.second;
                if (!__fit(sum))
                    return nullptr;

                if (sum == 0)
                    result->terms.erase(term.first);
                else
                    result->terms[term.first] = (int64_t)sum;
            }

            return result;
        }

        const_expr_value_t __multiply(const const_expr_value_t & a, const const_expr_value_t & b)
        {
            if (a == nullptr || b == nullptr)
                return nullptr;

            auto result = __new_poly();
            result->atoms = a->atoms;
            result->atoms.insert(b->atoms.begin(), b->atoms.end());

            for (auto & ta : a->terms)
            {
                for (auto & tb : b->terms)
                {
                    __monomial_t monomial = ta.first;
                    monomial.insert(monomial.end(), tb.first.begin(), tb.first.end());
                    std::sort(monomial.begin(), monomial.end());

                    __int128 product = (__int128)ta.second * tb.second;
                    __int128 sum = (__int128)result->terms[monomial] + product;
                    if (!__fit(sum) || monomial.size() > 8)
                        return nullptr;

                    if (sum == 0)
                        result->terms.erase(monomial);
                    else
                        result->terms[monomial] = (int64_t)sum;
                }

                if (result->terms.size() > 256)
                    return nullptr;
            }

            return result;
        }

        const_expr_value_t __atom(const string_t & key, const __const_expr_atom_t & atom)
        {
            auto poly = __new_poly();
            poly->atoms[key] = atom;
            poly->terms[__monomial_t { key }] = 1;
            return poly;
        }

        const_expr_value_t __param(type_t * param)
        {
            __const_expr_atom_t atom;
            atom.param = param;

            return __atom(_str(((generic_param_t *)param)->name), atom);
        }

        // An operation that is not of a polynomial.
        const_expr_value_t __opaque(operator_t op, const const_expr_value_t & a, const const_expr_value_t & b)
        {
            if (a == nullptr || (b == nullptr && op != operator_t::bit_not))
                return nullptr;

            int64_t x, y;
            bool unary = op == operator_t::bit_not;

            if (unary)
            {
                if (__is_constant(*a, x))
                {
                    int64_t result;
                    return evaluate_value_operator(op, x, result)? __constant(result) : nullptr;
                }
            }
            else
            {
                bool ca = __is_constant(*a, x), cb = __is_constant(*b, y);

                if (ca && cb)
                {
                    int64_t result;
                    return evaluate_value_operator(op, x, y, result)? __constant(result) : nullptr;
                }

                switch (op)
                {
                    case operator_t::div:
                        if (cb && y == 0)  return nullptr;
                        if (cb && y == 1)  return a;
                        break;

                    case operator_t::mod:
                        if (cb && y == 0)  return nullptr;
                        if (cb && (y == 1 || y == -1))  return __constant(0);
                        break;

                    case operator_t::left_shift: case operator_t::right_shift:
                        if (cb && y == 0)  return a;
                        break;

                    case operator_t::bit_and:
                        if ((ca && x == 0) || (cb && y == 0))  return __constant(0);
                        break;

                    case operator_t::bit_or: case operator_t::bit_xor:
                        if (ca && x == 0)  return b;
                        if (cb && y == 0)  return a;
                        break;

                    default:
                        break;
                }
            }

            const_expr_value_t left = a, right = b;

            // The operations whose operands can be exchanged have them in the order of their texts.
            if (!unary && (op == operator_t::bit_and || op == operator_t::bit_or || op == operator_t::bit_xor)
                    && __operand_text(*right) < __operand_text(*left))
                std::swap(left, right);

            __const_expr_atom_t atom;
            atom.op = op;
            atom.is_unary = unary;
            atom.left = left;
            atom.right = right;

            string_t key = unary? _T("(") + string_t(__op_text(op)) + __operand_text(*left) + _T(")")
                : _T("(") + __operand_text(*left) + _T(" ") + __op_text(op) + _T(" ") + __operand_text(*right) + _T(")");

            return __atom(key, atom);
        }

        //-------- ---------- ---------- ---------- ----------
        // The nodes of a canonical form.

        void __collect_params(const __poly_t & poly, std::map<string_t, type_t *> & out)
        {
            for (auto & item : poly.atoms)
            {
                if (item.second.param != nullptr)
                    out[item.first] = item.second.param;
                else
                {
                    __collect_params(*item.second.left, out);

                    if (item.second.right != nullptr)
                        __collect_params(*item.second.right, out);
                }
            }
        }

        int __emit(const __poly_t & poly, const std::map<string_t, int> & indexes, std::vector<value_constraint_node_t> & nodes);

        int __push(std::vector<value_constraint_node_t> & nodes, const value_constraint_node_t & node)
        {
            nodes.push_back(node);
            return (int)nodes.size() - 1;
        }

        int __emit_atom(const string_t & key, const __poly_t & poly, const std::map<string_t, int> & indexes,
                                                                std::vector<value_constraint_node_t> & nodes)
        {
            const __const_expr_atom_t & atom = poly.atoms.at(key);
            value_constraint_node_t node;

            if (atom.param != nullptr)
            {
                node.kind = value_constraint_node_t::kind_t::param;
                node.param = indexes.at(key);
                return __push(nodes, node);
            }

            int left = __emit(*atom.left, indexes, nodes);
            int right = atom.is_unary? -1 : __emit(*atom.right, indexes, nodes);

            node.kind = atom.is_unary? value_constraint_node_t::kind_t::unary : value_constraint_node_t::kind_t::binary;
            node.op = atom.op;
            node.left = left;
            node.right = right;
            return __push(nodes, node);
        }

        int __emit(const __poly_t & poly, const std::map<string_t, int> & indexes, std::vector<value_constraint_node_t> & nodes)
        {
            typedef value_constraint_node_t::kind_t kind_t;

            auto constant = [&nodes](int64_t value) {
                value_constraint_node_t node;
                node.kind = kind_t::constant;
                node.value = value;
                return __push(nodes, node);
            };

            auto binary = [&nodes](operator_t op, int left, int right) {
                value_constraint_node_t node;
                node.kind = kind_t::binary;
                node.op = op;
                node.left = left;
                node.right = right;
                return __push(nodes, node);
            };

            if (poly.terms.empty())
                return constant(0);

            int total = -1;

            for (auto & term : __sorted_terms(poly))
            {
                bool negative = term.second < 0;
                int64_t number = negative? -term.second : term.second;

                int product = -1;
                if (number != 1 || term.first.empty())
                    product = constant(number);

                for (const string_t & key : term.first)
                {
                    int atom = __emit_atom(key, poly, indexes, nodes);
                    product = product < 0? atom : binary(operator_t::mul, product, atom);
                }

                if (total < 0)
                {
                    if (negative)
                    {
                        value_constraint_node_t node;
                        node.kind = kind_t::unary;
                        node.op = operator_t::minus;
                        node.left = product;
                        total = __push(nodes, node);
                    }
                    else
                    {
                        total = product;
                    }
                }
                else
                {
                    total = binary(negative? operator_t::sub : operator_t::add, total, product);
                }
            }

            return total;
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // The calculation.

    // Returns whether the value fits the type of numbers.
    bool const_value_fits(vtype_t value_vtype, int64_t value)
    {
        if (value_vtype == vtype_t::bool_)
            return value == 0 || value == 1;

        int bits = (int)get_vtype_size(value_vtype) * 8;
        if (bits <= 0 || bits >= 64)
            return true;

        if (is_unsigned_vtype(value_vtype))
            return value >= 0 && value < ((int64_t)1 << bits);

        return value >= -((int64_t)1 << (bits - 1)) && value < ((int64_t)1 << (bits - 1));
    }

    namespace
    {
        bool __evaluate(const std::vector<value_constraint_node_t> & nodes, int index, const std::vector<int64_t> & values, __int128 & result)
        {
            typedef value_constraint_node_t::kind_t kind_t;

            if (index < 0 || index >= (int)nodes.size())
                return false;

            const value_constraint_node_t & node = nodes[index];

            switch (node.kind)
            {
                case kind_t::constant:
                    result = node.value;
                    return true;

                case kind_t::param:
                    if (node.param < 0 || node.param >= (int)values.size())
                        return false;

                    result = values[node.param];
                    return true;

                case kind_t::unary: {
                    __int128 x;
                    if (!__evaluate(nodes, node.left, values, x))
                        return false;

                    if (node.op == operator_t::minus)
                        return result = -x, true;

                    if (node.op == operator_t::positive)
                        return result = x, true;

                    int64_t r;
                    if (!evaluate_value_operator(node.op, (int64_t)x, r))
                        return false;

                    return result = r, true;
                }

                case kind_t::binary: {
                    __int128 x, y;
                    if (!__evaluate(nodes, node.left, values, x) || !__evaluate(nodes, node.right, values, y))
                        return false;

                    if (x > __eval_limit || x < -__eval_limit || y > __eval_limit || y < -__eval_limit)
                        return false;

                    switch (node.op)
                    {
                        case operator_t::add: result = x + y; break;
                        case operator_t::sub: result = x - y; break;
                        case operator_t::mul: result = x * y; break;

                        default: {
                            int64_t r;
                            if (!evaluate_value_operator(node.op, (int64_t)x, (int64_t)y, r))
                                return false;

                            result = r;
                            break;
                        }
                    }

                    return result <= __eval_limit && result >= -__eval_limit;
                }
            }

            return false;
        }
    }

    // Calculates the nodes of an expression of integers.
    bool evaluate_const_expr(vtype_t value_vtype, const std::vector<value_constraint_node_t> & nodes, const std::vector<int64_t> & values, int64_t & result)
    {
        __int128 value;
        if (nodes.empty() || !__evaluate(nodes, (int)nodes.size() - 1, values, value))
            return false;

        if (value > __eval_limit || value < -__eval_limit || !const_value_fits(value_vtype, (int64_t)value))
            return false;

        result = (int64_t)value;
        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // const_expr

    namespace const_expr
    {
        const_expr_value_t constant(int64_t value)
        {
            return __constant(value);
        }

        const_expr_value_t param(type_t * generic_param)
        {
            return __param(generic_param);
        }

        const_expr_value_t unary(operator_t op, const_expr_value_t operand)
        {
            if (operand == nullptr)
                return nullptr;

            switch (op)
            {
                case operator_t::minus:     return __multiply(operand, __constant(-1));
                case operator_t::positive:  return operand;
                case operator_t::bit_not:   return __opaque(op, operand, nullptr);
                default:                    return nullptr;
            }
        }

        const_expr_value_t binary(operator_t op, const_expr_value_t left, const_expr_value_t right)
        {
            switch (op)
            {
                case operator_t::add:       return __add(left, right, 1);
                case operator_t::sub:       return __add(left, right, -1);
                case operator_t::mul:       return __multiply(left, right);

                case operator_t::div: case operator_t::mod: case operator_t::left_shift: case operator_t::right_shift:
                case operator_t::bit_and: case operator_t::bit_or: case operator_t::bit_xor:
                    return __opaque(op, left, right);

                default:
                    return nullptr;
            }
        }

        const_expr_value_t of_type(type_t * type, const std::function<type_t * (type_t *)> & replace)
        {
            typedef value_constraint_node_t::kind_t kind_t;

            if (type == nullptr)
                return nullptr;

            switch (type->this_gtype())
            {
                case gtype_t::const_value:
                    return __constant(((const_value_type_t *)type)->value);

                case gtype_t::generic_param: {
                    type_t * other = replace? replace(type) : nullptr;
                    if (other != nullptr && other != type)
                        return of_type(other, nullptr);

                    return ((generic_param_t *)type)->is_value()? __param(type) : nullptr;
                }

                case gtype_t::const_expr:
                    return of_nodes(((const_expr_type_t *)type)->nodes, ((const_expr_type_t *)type)->params, replace);

                default:
                    return nullptr;
            }
        }

        const_expr_value_t of_nodes(const std::vector<value_constraint_node_t> & nodes, const std::vector<type_t *> & params,
                                    const std::function<type_t * (type_t *)> & replace)
        {
            typedef value_constraint_node_t::kind_t kind_t;

            std::vector<const_expr_value_t> results(nodes.size());

            for (size_t k = 0; k < nodes.size(); k++)
            {
                const value_constraint_node_t & node = nodes[k];

                switch (node.kind)
                {
                    case kind_t::constant:
                        results[k] = __constant(node.value);
                        break;

                    case kind_t::param:
                        results[k] = node.param >= 0 && node.param < (int)params.size()? of_type(params[node.param], replace) : nullptr;
                        break;

                    case kind_t::unary:
                        results[k] = node.left >= 0 && node.left < (int)k? unary(node.op, results[node.left]) : nullptr;
                        break;

                    case kind_t::binary:
                        results[k] = node.left >= 0 && node.left < (int)k && node.right >= 0 && node.right < (int)k?
                                        binary(node.op, results[node.left], results[node.right]) : nullptr;
                        break;
                }

                if (results[k] == nullptr)
                    return nullptr;
            }

            return results.empty()? nullptr : results.back();
        }

        bool is_constant(const const_expr_value_t & value, int64_t & number)
        {
            return value != nullptr && __is_constant(*value, number);
        }

        type_t * single_param(const const_expr_value_t & value)
        {
            if (value == nullptr || value->terms.size() != 1)
                return nullptr;

            auto & term = *value->terms.begin();
            if (term.second != 1 || term.first.size() != 1)
                return nullptr;

            return value->atoms.at(term.first[0]).param;
        }

        type_t * to_type(const const_expr_value_t & value, vtype_t value_vtype)
        {
            if (value == nullptr)
                return nullptr;

            int64_t number;
            if (__is_constant(*value, number))
                return const_value_fits(value_vtype, number)? __XPool.new_const_value_type(value_vtype, number) : nullptr;

            if (type_t * param = single_param(value))
                return param;

            std::map<string_t, type_t *> found;
            __collect_params(*value, found);

            std::map<string_t, int> indexes;
            std::vector<type_t *> params;

            for (auto & item : found)
            {
                indexes[item.first] = (int)params.size();
                params.push_back(item.second);
            }

            std::vector<value_constraint_node_t> nodes;
            __emit(*value, indexes, nodes);

            return __XPool.new_const_expr_type(value_vtype, nodes, params, __text(*value));
        }

        string_t to_text(const const_expr_value_t & value)
        {
            return value == nullptr? string_t() : __text(*value);
        }
    }

    // Returns the type of a constant that is calculated from generic params.
    const_expr_type_t * xpool_t::new_const_expr_type(vtype_t value_vtype, const std::vector<value_constraint_node_t> & nodes,
                                                     const std::vector<type_t *> & params, const string_t & text)
    {
        // The params of two declarations can have the same name: they are a part of the identity.
        string_t identity = text;
        for (type_t * param : params)
            identity += _F(_T("#%1%"), (const void *)param);

        auto key = std::make_pair((int)value_vtype, identity);

        auto it = __const_expr_types.find(key);
        if (it != __const_expr_types.end())
            return it->second;

        const_expr_type_t * type = memory_t::new_obj<const_expr_type_t>(memory, value_vtype, nodes, params, text);
        __const_expr_types[key] = type;

        append_new_type(type);
        return type;
    }

}   // namespace X_ROOT_NS::modules::core
