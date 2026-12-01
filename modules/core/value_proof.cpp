/*
 *  value_proof.cpp
 *
 *  The proof that the condition of a generic declaration that has params that are constants holds for the arguments of an instance that is written in
 *  another generic declaration (Pair<N, M> in the code of Outer<Int32 N, Int32 M>): the arguments are params, not values, and the conditions of the
 *  declaration that has them (where N <= M) are the facts. The proof is sound (it says yes only when it is) and not complete: it is made of
 *    - the conditions that are the same (a fact is the goal),
 *    - the differences of two params and of a param and a constant (a <= b, a < b + 2, a == 3), with the transitivity (a <= b, b <= c: a <= c),
 *    - the congruences (N % 4 == 0: N % 2 == 0),
 *    - the values of the params that are in a small range (where N >= 0 and N <= 100): they are all tried.
 */

#include <core.h>

#include <map>
#include <set>

namespace X_ROOT_NS::modules::core {

    namespace
    {
        typedef value_constraint_node_t         __node_t;
        typedef value_constraint_node_t::kind_t __kind_t;
        typedef value_proof_t::arg_t            __arg_t;

        const int64_t __inf = INT64_MAX / 4;

        struct __view_t;

        // The argument of a param of a condition: a constant, or a param of an enclosing declaration (a var, by its index), or an expression of them
        // (N + 1: the view of its nodes and its root).
        struct __binding_t
        {
            bool                        is_var = false;
            int64_t                     value = 0;
            int                         var = -1;
            std::shared_ptr<__view_t>   expr;
            int                         expr_root = -1;
        };

        // A condition with the arguments of its params.
        struct __view_t
        {
            const value_constraint_t *          constraint;
            std::vector<__binding_t>            bindings;
            std::shared_ptr<value_constraint_t> owned;      // The condition that is made of the nodes of an expression.
        };

        // A node of a condition.
        struct __term_t
        {
            const __view_t *    view;
            int                 node;

            const __node_t & get() const { return view->constraint->nodes[node]; }
            __term_t left() const  { return __term_t { view, get().left }; }
            __term_t right() const { return __term_t { view, get().right }; }

            // A param whose argument is an expression is the root of the expression.
            __term_t resolved() const
            {
                const __node_t & node = get();
                if (node.kind == __kind_t::param)
                {
                    const __binding_t & binding = view->bindings[node.param];
                    if (binding.expr != nullptr)
                        return __term_t { binding.expr.get(), binding.expr_root }.resolved();
                }

                return *this;
            }
        };

        // A difference: x - y <= w (a var that is -1 is the zero).
        struct __diff_t
        {
            int         x;
            int         y;
            int64_t     w;
        };

        class __prover_t
        {
        public:
            std::vector<value_proof_t::var_t>   vars;
            std::map<value_proof_t::var_t, int> var_map;
            std::map<value_proof_t::var_t, string_t> names;
            std::vector<std::tuple<int, int64_t, int64_t>> ranges;

            int var_index(value_proof_t::var_t var)
            {
                auto it = var_map.find(var);
                if (it != var_map.end())
                    return it->second;

                int index = (int)vars.size();
                vars.push_back(var);
                var_map[var] = index;
                return index;
            }

            // The facts and the goal are views of conditions.
            std::vector<std::shared_ptr<__view_t>>  fact_views;
            std::shared_ptr<__view_t>               goal_view;

            std::vector<__term_t>   facts;          // The conjuncts of the facts.
            std::vector<std::vector<int64_t>> dist; // The closure of the differences.
            bool                    dist_ready = false;
            bool                    inconsistent = false;
            std::set<string_t>      fact_texts;

            struct __congruence_t { int var; int64_t modulus; int64_t remainder; };
            std::vector<__congruence_t> congruences;

            //-------- ---------- ---------- ---------- ----------

            bool has_vars(const __term_t & t0) const
            {
                const __term_t t = t0.resolved();
                const __node_t & node = t.get();

                switch (node.kind)
                {
                    case __kind_t::constant:
                        return false;

                    case __kind_t::param:
                        return t.view->bindings[node.param].is_var;

                    case __kind_t::unary:
                        return has_vars(t.left());

                    case __kind_t::binary:
                        return has_vars(t.left()) || has_vars(t.right());
                }

                return false;
            }

            void collect_vars(const __term_t & t0, std::set<int> & out) const
            {
                const __term_t t = t0.resolved();
                const __node_t & node = t.get();

                switch (node.kind)
                {
                    case __kind_t::constant:
                        break;

                    case __kind_t::param:
                        if (t.view->bindings[node.param].is_var)
                            out.insert(t.view->bindings[node.param].var);
                        break;

                    case __kind_t::unary:
                        collect_vars(t.left(), out);
                        break;

                    case __kind_t::binary:
                        collect_vars(t.left(), out);
                        collect_vars(t.right(), out);
                        break;
                }
            }

            // Evaluates a node with the values of the vars.
            bool eval(const __term_t & t0, const std::vector<int64_t> & values, int64_t & result) const
            {
                const __term_t t = t0.resolved();
                const __node_t & node = t.get();

                switch (node.kind)
                {
                    case __kind_t::constant:
                        result = node.value;
                        return true;

                    case __kind_t::param: {
                        const __binding_t & binding = t.view->bindings[node.param];
                        if (!binding.is_var)
                            return result = binding.value, true;

                        if (binding.var < 0 || binding.var >= (int)values.size())
                            return false;

                        result = values[binding.var];
                        return true;
                    }

                    case __kind_t::unary: {
                        int64_t operand;
                        return eval(t.left(), values, operand) && evaluate_value_operator(node.op, operand, result);
                    }

                    case __kind_t::binary: {
                        int64_t a, b;
                        if (!eval(t.left(), values, a))
                            return false;

                        if (node.op == operator_t::logic_and && a == 0)
                            return result = 0, true;

                        if (node.op == operator_t::logic_or && a != 0)
                            return result = 1, true;

                        return eval(t.right(), values, b) && evaluate_value_operator(node.op, a, b, result);
                    }
                }

                return false;
            }

            void flatten(const __term_t & t, std::vector<__term_t> & out) const
            {
                const __node_t & node = t.get();

                if (node.kind == __kind_t::binary && node.op == operator_t::logic_and)
                {
                    flatten(t.left(), out);
                    flatten(t.right(), out);
                }
                else
                {
                    out.push_back(t);
                }
            }

            //-------- ---------- ---------- ---------- ----------
            // The text, and a text that is the same for the conditions that are the same.

            string_t var_name(int var) const
            {
                auto it = names.find(vars[var]);
                return it != names.end()? it->second : _F(_T("v%1%"), var);
            }

            static const char_t * op_text(operator_t op)
            {
                switch (op)
                {
                    case operator_t::add: return _T("+");           case operator_t::sub: return _T("-");
                    case operator_t::mul: return _T("*");           case operator_t::div: return _T("/");
                    case operator_t::mod: return _T("%");           case operator_t::left_shift: return _T("<<");
                    case operator_t::right_shift: return _T(">>");  case operator_t::bit_and: return _T("&");
                    case operator_t::bit_or: return _T("|");        case operator_t::bit_xor: return _T("^");
                    case operator_t::equal: return _T("==");        case operator_t::not_equal: return _T("!=");
                    case operator_t::less: return _T("<");          case operator_t::less_equal: return _T("<=");
                    case operator_t::greater: return _T(">");       case operator_t::greater_equal: return _T(">=");
                    case operator_t::logic_and: return _T("&&");    case operator_t::logic_or: return _T("||");
                    default: return _T("?");
                }
            }

            // The text of a condition; with canonical true, the conditions that mean the same have the same text (a > b is b < a, a == b is b == a).
            string_t text(const __term_t & t0, bool canonical) const
            {
                const __term_t t = t0.resolved();
                const __node_t & node = t.get();

                switch (node.kind)
                {
                    case __kind_t::constant:
                        return _F(_T("%1%"), node.value);

                    case __kind_t::param: {
                        const __binding_t & binding = t.view->bindings[node.param];
                        return binding.is_var? var_name(binding.var) : _F(_T("%1%"), binding.value);
                    }

                    case __kind_t::unary: {
                        const char_t * op = node.op == operator_t::minus? _T("-") : node.op == operator_t::bit_not? _T("~")
                                          : node.op == operator_t::logic_not? _T("!") : _T("+");
                        return string_t(op) + _T("(") + text(t.left(), canonical) + _T(")");
                    }

                    case __kind_t::binary: {
                        operator_t op = node.op;
                        string_t a = text(t.left(), canonical), b = text(t.right(), canonical);

                        if (canonical)
                        {
                            if (op == operator_t::greater)          { op = operator_t::less;        std::swap(a, b); }
                            else if (op == operator_t::greater_equal) { op = operator_t::less_equal; std::swap(a, b); }
                            else if ((op == operator_t::equal || op == operator_t::not_equal || op == operator_t::add || op == operator_t::mul
                                    || op == operator_t::bit_and || op == operator_t::bit_or || op == operator_t::bit_xor
                                    || op == operator_t::logic_and || op == operator_t::logic_or) && b < a)
                            {
                                std::swap(a, b);
                            }
                        }

                        return _T("(") + a + _T(" ") + op_text(op) + _T(" ") + b + _T(")");
                    }
                }

                return string_t();
            }

            //-------- ---------- ---------- ---------- ----------
            // The differences.

            // The value of a side of a comparison: a var plus a constant, or a constant (the var is -1): a, a + 3, 3 + a, a - 3, 3.
            bool side(const __term_t & t0, int & var, int64_t & offset) const
            {
                const __term_t t = t0.resolved();
                if (!has_vars(t))
                {
                    std::vector<int64_t> none;
                    var = -1;
                    return eval(t, none, offset);
                }

                const __node_t & node = t.get();

                if (node.kind == __kind_t::param)
                {
                    const __binding_t & binding = t.view->bindings[node.param];
                    var = binding.var;
                    offset = 0;
                    return true;
                }

                if (node.kind == __kind_t::binary && (node.op == operator_t::add || node.op == operator_t::sub))
                {
                    __term_t a = t.left(), b = t.right();

                    if (!has_vars(b))
                    {
                        std::vector<int64_t> none;
                        int64_t constant;
                        if (!eval(b, none, constant) || !side(a, var, offset))
                            return false;

                        offset += node.op == operator_t::add? constant : -constant;
                        return true;
                    }

                    if (node.op == operator_t::add && !has_vars(a))
                    {
                        std::vector<int64_t> none;
                        int64_t constant;
                        if (!eval(a, none, constant) || !side(b, var, offset))
                            return false;

                        offset += constant;
                        return true;
                    }
                }

                return false;
            }

            // The differences that a comparison says (a == b is two); false when it is not one that can be said as them (a != b is not).
            bool diffs(const __term_t & t, std::vector<__diff_t> & out, bool * not_equal = nullptr) const
            {
                const __node_t & node = t.get();
                if (node.kind != __kind_t::binary)
                    return false;

                operator_t op = node.op;
                if (op != operator_t::less && op != operator_t::less_equal && op != operator_t::greater && op != operator_t::greater_equal
                        && op != operator_t::equal && op != operator_t::not_equal)
                    return false;

                int a, b;
                int64_t ka, kb;
                if (!side(t.left(), a, ka) || !side(t.right(), b, kb))
                    return false;

                int n = (int)vars.size();
                int x = a < 0? n : a, y = b < 0? n : b;

                if (not_equal != nullptr)
                    *not_equal = op == operator_t::not_equal;

                switch (op)
                {
                    case operator_t::less_equal:    out.push_back({ x, y, kb - ka }); break;
                    case operator_t::less:          out.push_back({ x, y, kb - ka - 1 }); break;
                    case operator_t::greater_equal: out.push_back({ y, x, ka - kb }); break;
                    case operator_t::greater:       out.push_back({ y, x, ka - kb - 1 }); break;
                    case operator_t::equal:         out.push_back({ x, y, kb - ka }); out.push_back({ y, x, ka - kb }); break;
                    case operator_t::not_equal:     out.push_back({ x, y, kb - ka - 1 }); out.push_back({ y, x, ka - kb - 1 }); break;
                    default: return false;
                }

                return true;
            }

            // The range that a condition gives to a var: an atom (N >= 3), both of an and, the hull of an or (N == 3 or N == 5: 3 to 5).
            void bounds(const __term_t & t, int var, int64_t & low, int64_t & high) const
            {
                low = -__inf;
                high = __inf;

                const __node_t & node = t.get();
                int n = (int)vars.size();

                if (node.kind == __kind_t::binary && (node.op == operator_t::logic_and || node.op == operator_t::logic_or))
                {
                    int64_t low1, high1, low2, high2;
                    bounds(t.left(), var, low1, high1);
                    bounds(t.right(), var, low2, high2);

                    if (node.op == operator_t::logic_and)
                        low = std::max(low1, low2), high = std::min(high1, high2);
                    else
                        low = std::min(low1, low2), high = std::max(high1, high2);

                    return;
                }

                std::vector<__diff_t> items;
                bool not_equal = false;
                if (!diffs(t, items, &not_equal) || not_equal)
                    return;

                for (const __diff_t & item : items)
                {
                    if (item.x == var && item.y == n)
                        high = std::min(high, item.w);
                    else if (item.y == var && item.x == n)
                        low = std::max(low, -item.w);
                }
            }

            // The closure of the differences of the facts (and of the ranges).
            void make_closure()
            {
                if (dist_ready)
                    return;

                dist_ready = true;
                int n = (int)vars.size();
                if (n > 60)
                    return;

                dist.assign(n + 1, std::vector<int64_t>(n + 1, __inf));
                for (int i = 0; i <= n; i++)
                    dist[i][i] = 0;

                auto add = [&](int x, int y, int64_t w) { dist[x][y] = std::min(dist[x][y], w); };

                for (auto & range : ranges)
                {
                    add(std::get<0>(range), n, std::get<2>(range));         // x - 0 <= high.
                    add(n, std::get<0>(range), -std::get<1>(range));        // 0 - x <= -low.
                }

                // The facts that are an or (N == 3 or N == 5) give the range that all their parts are in.
                for (const __term_t & fact : facts)
                {
                    const __node_t & node = fact.get();
                    if (node.kind != __kind_t::binary || node.op != operator_t::logic_or)
                        continue;

                    std::set<int> used;
                    collect_vars(fact, used);

                    for (int var : used)
                    {
                        int64_t low, high;
                        bounds(fact, var, low, high);

                        if (high < __inf)
                            add(var, n, high);

                        if (low > -__inf)
                            add(n, var, -low);
                    }
                }

                for (const __term_t & fact : facts)
                {
                    std::vector<__diff_t> items;
                    bool not_equal = false;

                    // a != b is not a difference that holds: it is one of two.
                    if (diffs(fact, items, &not_equal) && !not_equal)
                    {
                        for (const __diff_t & item : items)
                            add(item.x, item.y, item.w);
                    }
                }

                for (int k = 0; k <= n; k++)
                {
                    for (int i = 0; i <= n; i++)
                    {
                        if (dist[i][k] >= __inf)
                            continue;

                        for (int j = 0; j <= n; j++)
                        {
                            if (dist[k][j] >= __inf)
                                continue;

                            dist[i][j] = std::min(dist[i][j], dist[i][k] + dist[k][j]);
                        }
                    }
                }

                // A difference of a var to itself that is less than 0: the facts cannot be true at once.
                for (int i = 0; i <= n; i++)
                {
                    if (dist[i][i] < 0)
                        inconsistent = true;
                }
            }

            //-------- ---------- ---------- ---------- ----------

            // The range of a var, from the closure: low, high.
            bool range_of(int var, int64_t & low, int64_t & high)
            {
                make_closure();
                if (dist.empty())
                    return false;

                int n = (int)vars.size();
                high = dist[var][n];
                low  = dist[n][var] >= __inf? -__inf : -dist[n][var];
                return high < __inf && low > -__inf;
            }

            // The condition is true when the values of its vars are those of every assignment of the facts that use the same vars (they are all tried).
            // Without a goal: true when no assignment fits the facts.
            bool try_all(const __term_t * goal)
            {
                std::set<int> used;
                if (goal != nullptr)
                    collect_vars(*goal, used);
                else
                    for (const __term_t & fact : facts)
                        collect_vars(fact, used);

                if ((goal != nullptr && used.empty()) || used.size() > 6)
                    return false;

                std::vector<int> list(used.begin(), used.end());
                std::vector<int64_t> low(list.size()), high(list.size());
                int64_t total = 1;

                for (size_t k = 0; k < list.size(); k++)
                {
                    if (!range_of(list[k], low[k], high[k]) || high[k] < low[k])
                        return high_empty(list[k]);

                    total *= (high[k] - low[k] + 1);
                    if (total > 65536)
                        return false;
                }

                // The facts that use only these vars.
                std::vector<__term_t> usable;
                for (const __term_t & fact : facts)
                {
                    std::set<int> fact_vars;
                    collect_vars(fact, fact_vars);

                    bool inside = true;
                    for (int var : fact_vars)
                        inside = inside && used.count(var) > 0;

                    if (inside)
                        usable.push_back(fact);
                }

                std::vector<int64_t> values(vars.size(), 0);
                std::vector<int64_t> current(low);

                while (true)
                {
                    for (size_t k = 0; k < list.size(); k++)
                        values[list[k]] = current[k];

                    bool facts_hold = true;
                    for (const __term_t & fact : usable)
                    {
                        int64_t r;
                        if (!eval(fact, values, r) || r == 0)
                        {
                            facts_hold = false;
                            break;
                        }
                    }

                    if (facts_hold)
                    {
                        int64_t r;
                        if (goal == nullptr || !eval(*goal, values, r) || r == 0)
                            return false;
                    }

                    size_t k = 0;
                    for (; k < list.size(); k++)
                    {
                        if (current[k] < high[k])
                        {
                            current[k]++;
                            break;
                        }

                        current[k] = low[k];
                    }

                    if (k == list.size())
                        break;
                }

                return true;
            }

            // A var that has no value that fits the facts: nothing is to be proved for it.
            bool high_empty(int var)
            {
                make_closure();
                int n = (int)vars.size();
                return !dist.empty() && dist[var][n] < __inf && dist[n][var] < __inf && dist[var][n] < -dist[n][var];
            }

            // The congruences: N % 4 == 0 tells N % 2 == 0.
            bool congruence_of(const __term_t & t, int & var, int64_t & modulus, int64_t & remainder) const
            {
                const __node_t & node = t.get();
                if (node.kind != __kind_t::binary || node.op != operator_t::equal)
                    return false;

                for (int swap = 0; swap < 2; swap++)
                {
                    __term_t a = swap? t.right() : t.left(), b = swap? t.left() : t.right();
                    const __node_t & an = a.get();

                    if (an.kind != __kind_t::binary || an.op != operator_t::mod || has_vars(b))
                        continue;

                    int v;
                    int64_t offset;
                    std::vector<int64_t> none;
                    int64_t m, r;

                    if (!side(a.left(), v, offset) || v < 0 || offset != 0 || has_vars(a.right())
                            || !eval(a.right(), none, m) || !eval(b, none, r) || m <= 0)
                        continue;

                    var = v;
                    modulus = m;
                    remainder = ((r % m) + m) % m;
                    return true;
                }

                return false;
            }

            bool prove_congruence(const __term_t & goal)
            {
                int var;
                int64_t modulus, remainder;

                if (!congruence_of(goal, var, modulus, remainder))
                    return false;

                for (const __congruence_t & fact : congruences)
                {
                    if (fact.var == var && fact.modulus % modulus == 0 && fact.remainder % modulus == remainder)
                        return true;
                }

                return false;
            }

            bool prove_differences(const __term_t & goal)
            {
                std::vector<__diff_t> items;
                bool not_equal = false;

                if (!diffs(goal, items, &not_equal))
                    return false;

                make_closure();
                if (dist.empty())
                    return false;

                int n = (int)vars.size();
                for (const __diff_t & item : items)
                {
                    if (item.x > n || item.y > n)
                        return false;
                }

                if (not_equal)      // a != b: a < b or a > b.
                    return dist[items[0].x][items[0].y] <= items[0].w || dist[items[1].x][items[1].y] <= items[1].w;

                for (const __diff_t & item : items)
                {
                    if (dist[item.x][item.y] > item.w)
                        return false;
                }

                return true;
            }

            //-------- ---------- ---------- ---------- ----------
            // The sums: linear conditions over many vars (a + b <= 100, 2 * a + 1 <= b), by the elimination of Fourier and Motzkin with the
            // tightening of the integers. What is not linear (a * b, a % 4, a & 7) is a var of its own whose range is that of the interval
            // arithmetic of its parts; the same part is the same var.

            struct __row_t
            {
                std::map<int, int64_t>  coef;       // sum(coef * var) + c <= 0.
                int64_t                 c = 0;
            };

            static const int64_t __limit = 1000000000000000LL;      // The numbers that are larger give up the proof.

            std::map<string_t, int>     aux_map;
            std::vector<__row_t>        aux_rows;
            int                         aux_next = 1 << 20;

            static bool fits(__int128 value) { return value <= __limit && value >= -__limit; }

            static int64_t clamp_inf(__int128 value)
            {
                return value >= __inf? __inf : value <= -__inf? -__inf : (int64_t)value;
            }

            // The text of a node that tells the vars by their indexes: the same node is the same text.
            string_t key_of(const __term_t & t)
            {
                std::map<value_proof_t::var_t, string_t> saved;
                saved.swap(names);
                string_t result = text(t, true);
                saved.swap(names);
                return result;
            }

            // The values that a node can have: [lo, hi] (the infinities when it is not known).
            void interval(const __term_t & t0, int64_t & lo, int64_t & hi)
            {
                const __term_t t = t0.resolved();
                lo = -__inf;
                hi = __inf;

                if (!has_vars(t))
                {
                    std::vector<int64_t> none;
                    int64_t value;
                    if (eval(t, none, value))
                        lo = hi = value;

                    return;
                }

                const __node_t & node = t.get();

                switch (node.kind)
                {
                    case __kind_t::constant:
                        return;

                    case __kind_t::param: {
                        make_closure();

                        int n = (int)vars.size();
                        int var = t.view->bindings[node.param].var;
                        if (!dist.empty() && var >= 0 && var < n)
                        {
                            hi = dist[var][n];
                            lo = dist[n][var] >= __inf? -__inf : -dist[n][var];
                        }
                        return;
                    }

                    case __kind_t::unary: {
                        int64_t l, h;
                        interval(t.left(), l, h);

                        switch (node.op)
                        {
                            case operator_t::minus:     lo = clamp_inf(-(__int128)h), hi = clamp_inf(-(__int128)l); break;
                            case operator_t::positive:      lo = l, hi = h; break;
                            case operator_t::bit_not:   lo = clamp_inf(-(__int128)h - 1), hi = clamp_inf(-(__int128)l - 1); break;
                            case operator_t::logic_not: lo = 0, hi = 1; break;
                            default: break;
                        }

                        return;
                    }

                    case __kind_t::binary: {
                        int64_t l1, h1, l2, h2;
                        interval(t.left(), l1, h1);
                        interval(t.right(), l2, h2);

                        switch (node.op)
                        {
                            case operator_t::add:
                                lo = clamp_inf((__int128)l1 + l2), hi = clamp_inf((__int128)h1 + h2);
                                break;

                            case operator_t::sub:
                                lo = clamp_inf((__int128)l1 - h2), hi = clamp_inf((__int128)h1 - l2);
                                break;

                            case operator_t::mul: {
                                __int128 corners[4] = { (__int128)l1 * l2, (__int128)l1 * h2, (__int128)h1 * l2, (__int128)h1 * h2 };
                                __int128 a = corners[0], b = corners[0];
                                for (__int128 v : corners)
                                    a = std::min(a, v), b = std::max(b, v);

                                lo = clamp_inf(a), hi = clamp_inf(b);
                                break;
                            }

                            case operator_t::div:
                                if (l2 == h2 && l2 > 0)     // The division that truncates is monotone.
                                {
                                    lo = l1 <= -__inf? -__inf : l1 / l2;
                                    hi = h1 >= __inf? __inf : h1 / l2;
                                }
                                break;

                            case operator_t::mod:
                                if (l2 == h2 && l2 > 0)
                                {
                                    lo = l1 >= 0? 0 : -(l2 - 1);
                                    hi = l2 - 1;
                                    if (l1 >= 0 && h1 < hi)
                                        hi = h1;
                                    if (h1 <= 0 && lo < l1)
                                        lo = l1, hi = 0;
                                }
                                break;

                            case operator_t::bit_and:
                                if (l1 >= 0 && l2 >= 0)
                                    lo = 0, hi = std::min(h1, h2);
                                else if (l2 == h2 && l2 >= 0)
                                    lo = 0, hi = l2;
                                else if (l1 == h1 && l1 >= 0)
                                    lo = 0, hi = l1;
                                break;

                            case operator_t::bit_or: case operator_t::bit_xor:
                                if (l1 >= 0 && l2 >= 0 && h1 < __inf && h2 < __inf)
                                {
                                    int64_t m = std::max(h1, h2), p = 1;
                                    while (p <= m)
                                        p <<= 1;

                                    lo = 0, hi = p - 1;
                                }
                                break;

                            case operator_t::right_shift:
                                if (l2 == h2 && l2 >= 0 && l2 < 63)
                                {
                                    lo = l1 <= -__inf? -__inf : (l1 >> l2);
                                    hi = h1 >= __inf? __inf : (h1 >> l2);
                                }
                                break;

                            case operator_t::left_shift:
                                if (l2 == h2 && l2 >= 0 && l2 < 40)
                                {
                                    lo = clamp_inf((__int128)l1 * ((__int128)1 << l2));
                                    hi = clamp_inf((__int128)h1 * ((__int128)1 << l2));
                                }
                                break;

                            case operator_t::equal: case operator_t::not_equal: case operator_t::less: case operator_t::less_equal:
                            case operator_t::greater: case operator_t::greater_equal: case operator_t::logic_and: case operator_t::logic_or:
                                lo = 0, hi = 1;
                                break;

                            default:
                                break;
                        }

                        return;
                    }
                }
            }

            // The var of a node that is not linear.
            int aux_of(const __term_t & t)
            {
                string_t key = key_of(t);

                auto it = aux_map.find(key);
                if (it != aux_map.end())
                    return it->second;

                int id = aux_next++;
                aux_map[key] = id;

                int64_t lo, hi;
                interval(t, lo, hi);

                if (hi < __inf)     // id - hi <= 0.
                {
                    __row_t row;
                    row.coef[id] = 1, row.c = -hi;
                    aux_rows.push_back(row);
                }

                if (lo > -__inf)    // lo - id <= 0.
                {
                    __row_t row;
                    row.coef[id] = -1, row.c = lo;
                    aux_rows.push_back(row);
                }

                return id;
            }

            // Adds scale * node to the sum.
            bool linearize(const __term_t & t0, std::map<int, int64_t> & coef, int64_t & c, int64_t scale)
            {
                const __term_t t = t0.resolved();
                if (!has_vars(t))
                {
                    std::vector<int64_t> none;
                    int64_t value;
                    if (!eval(t, none, value) || !fits((__int128)value * scale + c))
                        return false;

                    c += value * scale;
                    return true;
                }

                const __node_t & node = t.get();

                auto add_var = [&](int var) {
                    __int128 sum = (__int128)coef[var] + scale;
                    if (!fits(sum))
                        return false;

                    coef[var] = (int64_t)sum;
                    return true;
                };

                switch (node.kind)
                {
                    case __kind_t::param:
                        return add_var(t.view->bindings[node.param].var);

                    case __kind_t::unary:
                        if (node.op == operator_t::minus)
                            return linearize(t.left(), coef, c, -scale);

                        if (node.op == operator_t::positive)
                            return linearize(t.left(), coef, c, scale);

                        break;

                    case __kind_t::binary:
                        if (node.op == operator_t::add)
                            return linearize(t.left(), coef, c, scale) && linearize(t.right(), coef, c, scale);

                        if (node.op == operator_t::sub)
                            return linearize(t.left(), coef, c, scale) && linearize(t.right(), coef, c, -scale);

                        if (node.op == operator_t::mul)
                        {
                            for (int side = 0; side < 2; side++)
                            {
                                __term_t constant = side == 0? t.left() : t.right(), other = side == 0? t.right() : t.left();
                                if (has_vars(constant))
                                    continue;

                                std::vector<int64_t> none;
                                int64_t k;
                                if (!eval(constant, none, k) || !fits((__int128)k * scale))
                                    return false;

                                return linearize(other, coef, c, k * scale);
                            }
                        }

                        break;

                    default:
                        break;
                }

                int id = aux_of(t);
                __int128 sum = (__int128)coef[id] + scale;
                if (!fits(sum))
                    return false;

                coef[id] = (int64_t)sum;
                return true;
            }

            // A comparison as the sum left - right and its operator.
            bool compare_of(const __term_t & t, operator_t & op, __row_t & sum)
            {
                const __node_t & node = t.get();
                if (node.kind != __kind_t::binary)
                    return false;

                op = node.op;
                if (op != operator_t::less && op != operator_t::less_equal && op != operator_t::greater && op != operator_t::greater_equal
                        && op != operator_t::equal && op != operator_t::not_equal)
                    return false;

                sum = __row_t();
                return linearize(t.left(), sum.coef, sum.c, 1) && linearize(t.right(), sum.coef, sum.c, -1);
            }

            static __row_t negated(const __row_t & row, int64_t extra)
            {
                __row_t result;
                for (auto & item : row.coef)
                    result.coef[item.first] = -item.second;

                result.c = -row.c + extra;
                return result;
            }

            static __row_t shifted(const __row_t & row, int64_t extra)
            {
                __row_t result = row;
                result.c += extra;
                return result;
            }

            // The rows that a comparison that holds says.
            static void rows_of_fact(operator_t op, const __row_t & sum, std::vector<__row_t> & out)
            {
                switch (op)
                {
                    case operator_t::less_equal:    out.push_back(sum); break;
                    case operator_t::less:          out.push_back(shifted(sum, 1)); break;
                    case operator_t::greater_equal: out.push_back(negated(sum, 0)); break;
                    case operator_t::greater:       out.push_back(negated(sum, 1)); break;
                    case operator_t::equal:         out.push_back(sum); out.push_back(negated(sum, 0)); break;
                    default: break;
                }
            }

            // The rows of the facts: the comparisons, the ranges of the vars, the ranges of the parts that are not linear.
            void fact_rows(std::vector<__row_t> & rows)
            {
                make_closure();

                for (const __term_t & fact : facts)
                {
                    operator_t op;
                    __row_t sum;
                    if (compare_of(fact, op, sum))
                        rows_of_fact(op, sum, rows);
                }

                for (auto & range : ranges)
                {
                    __row_t high, low;
                    high.coef[std::get<0>(range)] = 1, high.c = -std::get<2>(range);
                    low.coef[std::get<0>(range)] = -1, low.c = std::get<1>(range);
                    rows.push_back(high);
                    rows.push_back(low);
                }

                for (const __row_t & row : aux_rows)
                    rows.push_back(row);
            }

            static int64_t gcd_of(int64_t a, int64_t b)
            {
                a = a < 0? -a : a;
                b = b < 0? -b : b;

                while (b != 0)
                {
                    int64_t t = a % b;
                    a = b;
                    b = t;
                }

                return a;
            }

            static int64_t ceil_div(int64_t a, int64_t b)       // b > 0.
            {
                int64_t q = a / b;
                return (a % b != 0 && a > 0)? q + 1 : q;
            }

            // Whether no integers fit all the rows; false is "not known".
            static bool infeasible(std::vector<__row_t> rows)
            {
                for (int round = 0; round < 400; round++)
                {
                    // Tighten, find the contradictions, keep the strongest row of the same sums.
                    std::map<std::map<int, int64_t>, int64_t> best;

                    for (__row_t & row : rows)
                    {
                        for (auto it = row.coef.begin(); it != row.coef.end(); )
                            it = it->second == 0? row.coef.erase(it) : std::next(it);

                        if (row.coef.empty())
                        {
                            if (row.c > 0)
                                return true;

                            continue;
                        }

                        int64_t g = 0;
                        for (auto & item : row.coef)
                            g = gcd_of(g, item.second);

                        if (g > 1)
                        {
                            for (auto & item : row.coef)
                                item.second /= g;

                            row.c = ceil_div(row.c, g);
                        }

                        auto it = best.find(row.coef);
                        if (it == best.end() || it->second < row.c)
                            best[row.coef] = row.c;
                    }

                    rows.clear();
                    std::map<int, std::pair<int, int>> counts;      // var: (positive, negative)

                    for (auto & item : best)
                    {
                        __row_t row;
                        row.coef = item.first;
                        row.c = item.second;
                        rows.push_back(row);

                        for (auto & term : row.coef)
                        {
                            if (term.second > 0)
                                counts[term.first].first++;
                            else
                                counts[term.first].second++;
                        }
                    }

                    if (counts.empty())
                        return false;

                    // The var that makes the fewest rows.
                    int pick = -1;
                    int64_t cost = 0;
                    for (auto & item : counts)
                    {
                        int64_t c = (int64_t)item.second.first * item.second.second;
                        if (item.second.first == 0 || item.second.second == 0)
                            c = -1;

                        if (pick < 0 || c < cost)
                            pick = item.first, cost = c;
                    }

                    std::vector<__row_t> next, positive, negative;
                    for (const __row_t & row : rows)
                    {
                        auto it = row.coef.find(pick);
                        if (it == row.coef.end())
                            next.push_back(row);
                        else if (it->second > 0)
                            positive.push_back(row);
                        else
                            negative.push_back(row);
                    }

                    for (const __row_t & p : positive)
                    {
                        for (const __row_t & q : negative)
                        {
                            int64_t a = p.coef.at(pick), b = -q.coef.at(pick);      // a > 0, b > 0: b * p + a * q.
                            __row_t row;
                            __int128 c = (__int128)b * p.c + (__int128)a * q.c;
                            if (!fits(c))
                                return false;

                            row.c = (int64_t)c;
                            for (auto & item : p.coef)
                                if (item.first != pick)
                                {
                                    __int128 v = (__int128)b * item.second;
                                    if (!fits(v))
                                        return false;

                                    row.coef[item.first] += (int64_t)v;
                                }

                            for (auto & item : q.coef)
                                if (item.first != pick)
                                {
                                    __int128 v = (__int128)a * item.second;
                                    if (!fits(v))
                                        return false;

                                    row.coef[item.first] += (int64_t)v;
                                }

                            for (auto & item : row.coef)
                                if (!fits(item.second))
                                    return false;

                            next.push_back(row);
                            if (next.size() > 4000)
                                return false;
                        }
                    }

                    rows.swap(next);
                }

                return false;
            }

            // Proves a comparison by the sums: what denies it cannot hold with the facts.
            bool prove_linear(const __term_t & goal)
            {
                operator_t op;
                __row_t sum;
                if (!compare_of(goal, op, sum))
                    return false;

                std::vector<__row_t> base;
                fact_rows(base);

                // The denial is one or more cases; each of them must be impossible.
                std::vector<std::vector<__row_t>> cases;

                switch (op)
                {
                    case operator_t::less_equal:    cases.push_back({ negated(sum, 1) }); break;
                    case operator_t::less:          cases.push_back({ negated(sum, 0) }); break;
                    case operator_t::greater_equal: cases.push_back({ shifted(sum, 1) }); break;
                    case operator_t::greater:       cases.push_back({ sum }); break;
                    case operator_t::equal:         cases.push_back({ shifted(sum, 1) }); cases.push_back({ negated(sum, 1) }); break;
                    case operator_t::not_equal:     cases.push_back({ sum, negated(sum, 0) }); break;
                    default: return false;
                }

                for (auto & denial : cases)
                {
                    std::vector<__row_t> rows = base;
                    for (const __row_t & row : denial)
                        rows.push_back(row);

                    if (!infeasible(rows))
                        return false;
                }

                return true;
            }

            // Whether the facts cannot hold at once.
            bool contradicts()
            {
                make_closure();
                if (inconsistent)
                    return true;

                std::vector<__row_t> rows;
                fact_rows(rows);
                if (infeasible(rows))
                    return true;

                return try_all(nullptr);
            }

            // Proves a conjunct of the goal.
            bool prove_term(const __term_t & goal)
            {
                const __node_t & node = goal.get();

                if (!has_vars(goal))
                {
                    std::vector<int64_t> none;
                    int64_t r;
                    return eval(goal, none, r) && r != 0;
                }

                make_closure();
                if (inconsistent)
                    return true;

                if (fact_texts.count(text(goal, true)) > 0)
                    return true;

                if (node.kind == __kind_t::binary && node.op == operator_t::logic_and)
                    return prove_term(goal.left()) && prove_term(goal.right());

                if (node.kind == __kind_t::binary && node.op == operator_t::logic_or)
                {
                    if (prove_term(goal.left()) || prove_term(goal.right()))
                        return true;
                }
                else if (prove_differences(goal) || prove_congruence(goal) || prove_linear(goal))
                {
                    return true;
                }

                return try_all(&goal);
            }
        };
    }

    ////////// ////////// ////////// ////////// //////////
    // value_proof_t

    struct value_proof_t::__impl_t : __prover_t { };

    value_proof_t::value_proof_t() : __impl(new __impl_t()) { }

    value_proof_t::~value_proof_t() { delete __impl; }

    // Names a var for the reason.
    void value_proof_t::set_name(var_t var, const string_t & name)
    {
        __impl->var_index(var);
        __impl->names[var] = name;
    }

    // Whether the conditions that are told cannot hold at once.
    bool value_proof_t::contradicts()
    {
        return __impl->contradicts();
    }

    // The range of the values of a var.
    void value_proof_t::set_range(var_t var, int64_t low, int64_t high)
    {
        __impl->ranges.push_back(std::make_tuple(__impl->var_index(var), low, high));
    }

    // A condition that holds.
    void value_proof_t::add_fact(const value_constraint_t * constraint, const std::vector<var_t> & vars)
    {
        if (constraint == nullptr || constraint->empty())
            return;

        auto view = std::make_shared<__view_t>();
        view->constraint = constraint;

        for (var_t var : vars)
        {
            __binding_t binding;
            binding.is_var = var != nullptr;
            binding.var = var != nullptr? __impl->var_index(var) : -1;
            view->bindings.push_back(binding);
        }

        __impl->fact_views.push_back(view);

        std::vector<__term_t> parts;
        __impl->flatten(__term_t { view.get(), (int)constraint->nodes.size() - 1 }, parts);

        for (const __term_t & part : parts)
        {
            __impl->facts.push_back(part);
            __impl->fact_texts.insert(__impl->text(part, true));

            int var;
            int64_t modulus, remainder;
            if (__impl->congruence_of(part, var, modulus, remainder))
                __impl->congruences.push_back({ var, modulus, remainder });
        }
    }

    // Proves the condition for the arguments.
    bool value_proof_t::prove(const value_constraint_t * goal, const std::vector<arg_t> & args, string_t * reason)
    {
        if (goal == nullptr || goal->empty())
            return true;

        auto view = std::make_shared<__view_t>();
        view->constraint = goal;

        for (const arg_t & arg : args)
        {
            __binding_t binding;
            binding.is_var = arg.is_var;
            binding.value = arg.value;
            binding.var = arg.is_var? __impl->var_index(arg.var) : -1;

            // An expression of the vars (N + 1): its nodes are another view.
            if (!arg.nodes.empty())
            {
                auto expr = std::make_shared<__view_t>();
                expr->owned = std::make_shared<value_constraint_t>();
                expr->owned->nodes = arg.nodes;
                expr->constraint = expr->owned.get();

                for (var_t var : arg.vars)
                {
                    __binding_t item;
                    item.is_var = true;
                    item.var = __impl->var_index(var);
                    expr->bindings.push_back(item);
                }

                binding.expr = expr;
                binding.expr_root = (int)arg.nodes.size() - 1;
            }

            view->bindings.push_back(binding);
        }

        __impl->goal_view = view;

        std::vector<__term_t> parts;
        __impl->flatten(__term_t { view.get(), (int)goal->nodes.size() - 1 }, parts);

        for (const __term_t & part : parts)
        {
            if (!__impl->prove_term(part))
            {
                if (reason != nullptr)
                    *reason = __impl->text(part, false);

                return false;
            }
        }

        return true;
    }

}   // namespace X_ROOT_NS::modules::core
