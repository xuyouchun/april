#include <debug.h>

// The headers of the system come after those of april (windows.h defines macros that the others use: near, far, interface).
#include <os_socket.h>

#include <condition_variable>
#include <cstring>
#include <iostream>
#include <memory>
#include <mutex>
#include <set>
#include <sstream>
#include <thread>
#include <unordered_map>

// The debugger: see debug.h. The protocol is a line of JSON for each message, over a TCP connection to the local machine:
//
//   requests  {"id":1,"cmd":"setBreakpoints","source":"C:\\a.cs","lines":[12,15]}   {"cmd":"run","stopOnEntry":true}   {"cmd":"continue"}
//             {"cmd":"next"} {"cmd":"stepIn"} {"cmd":"stepOut"} {"cmd":"stackTrace"} {"cmd":"scopes","frame":0} {"cmd":"variables","reference":3}
//             {"cmd":"disconnect"}
//   responses {"id":1,"ok":true, ...} or {"id":1,"ok":false,"error":"..."}
//   events    {"event":"stopped","reason":"breakpoint|step|entry"}  {"event":"terminated","exitCode":0}
namespace X_ROOT_NS::modules::debug {

    namespace {

        ////////// ////////// ////////// ////////// //////////
        // A small JSON: the objects of the protocol are flat (strings, numbers, booleans, arrays of them).

        struct __json_t
        {
            std::map<std::string, std::string>                  values;     // strings (unescaped), numbers and booleans as the text
            std::map<std::string, std::vector<std::string>>     arrays;

            std::string get(const std::string & key, const std::string & def = std::string()) const
            {
                auto it = values.find(key);
                return it == values.end()? def : it->second;
            }

            int get_int(const std::string & key, int def = 0) const
            {
                auto it = values.find(key);
                return it == values.end()? def : std::atoi(it->second.c_str());
            }

            bool get_bool(const std::string & key) const
            {
                return get(key) == "true";
            }
        };

        typedef std::string::size_type __pos_t;

        void __skip(const std::string & s, __pos_t & i)
        {
            while (i < s.size() && (s[i] == ' ' || s[i] == '\t' || s[i] == '\r' || s[i] == '\n'))
                i++;
        }

        bool __read_string(const std::string & s, __pos_t & i, std::string & out)
        {
            if (i >= s.size() || s[i] != '"')
                return false;

            i++;
            out.clear();
            while (i < s.size() && s[i] != '"')
            {
                char c = s[i++];
                if (c == '\\' && i < s.size())
                {
                    char e = s[i++];
                    switch (e)
                    {
                        case 'n': out += '\n'; break;
                        case 't': out += '\t'; break;
                        case 'r': out += '\r'; break;
                        case 'u':
                            if (i + 4 <= s.size())
                            {
                                unsigned code = (unsigned)std::strtoul(s.substr(i, 4).c_str(), nullptr, 16);
                                i += 4;

                                // UTF-8.
                                if (code < 0x80) out += (char)code;
                                else if (code < 0x800) { out += (char)(0xC0 | (code >> 6)); out += (char)(0x80 | (code & 0x3F)); }
                                else { out += (char)(0xE0 | (code >> 12)); out += (char)(0x80 | ((code >> 6) & 0x3F)); out += (char)(0x80 | (code & 0x3F)); }
                            }
                            break;
                        default: out += e; break;
                    }
                }
                else
                    out += c;
            }

            if (i >= s.size())
                return false;

            i++;
            return true;
        }

        // A value that is not an array: a string, or the text of a number or of a boolean.
        bool __read_scalar(const std::string & s, __pos_t & i, std::string & out)
        {
            if (i < s.size() && s[i] == '"')
                return __read_string(s, i, out);

            __pos_t start = i;
            while (i < s.size() && s[i] != ',' && s[i] != '}' && s[i] != ']' && s[i] != ' ')
                i++;

            out = s.substr(start, i - start);
            return !out.empty();
        }

        bool __parse_json(const std::string & s, __json_t & json)
        {
            __pos_t i = 0;
            __skip(s, i);
            if (i >= s.size() || s[i] != '{')
                return false;

            i++;
            for (;;)
            {
                __skip(s, i);
                if (i < s.size() && s[i] == '}')
                    return true;

                std::string key, value;
                if (!__read_string(s, i, key))
                    return false;

                __skip(s, i);
                if (i >= s.size() || s[i] != ':')
                    return false;

                i++;
                __skip(s, i);

                if (i < s.size() && s[i] == '[')
                {
                    i++;
                    std::vector<std::string> items;
                    for (;;)
                    {
                        __skip(s, i);
                        if (i < s.size() && s[i] == ']')
                        {
                            i++;
                            break;
                        }

                        if (!__read_scalar(s, i, value))
                            return false;

                        items.push_back(value);
                        __skip(s, i);
                        if (i < s.size() && s[i] == ',')
                            i++;
                    }

                    json.arrays[key] = std::move(items);
                }
                else
                {
                    if (!__read_scalar(s, i, value))
                        return false;

                    json.values[key] = value;
                }

                __skip(s, i);
                if (i < s.size() && s[i] == ',')
                    i++;
            }
        }

        std::string __quote(const std::string & text)
        {
            std::string out = "\"";
            for (unsigned char c : text)
            {
                switch (c)
                {
                    case '"': out += "\\\""; break;
                    case '\\': out += "\\\\"; break;
                    case '\n': out += "\\n"; break;
                    case '\r': out += "\\r"; break;
                    case '\t': out += "\\t"; break;
                    default:
                        if (c < 0x20)
                        {
                            char buffer[8];
                            std::snprintf(buffer, sizeof(buffer), "\\u%04x", c);
                            out += buffer;
                        }
                        else
                            out += (char)c;
                }
            }

            return out + "\"";
        }

        std::string __narrow(const string_t & text)
        {
            return string_convert<char_t, char>(text);
        }

        string_t __wide(const std::string & text)
        {
            return string_convert<char, char_t>(text);
        }

        // The source paths are compared in one form: / and lower case.
        std::string __normalize(std::string path)
        {
            for (char & c : path)
            {
                if (c == '\\')
                    c = '/';
                else if (c >= 'A' && c <= 'Z')
                    c = (char)(c - 'A' + 'a');
            }

            return path;
        }

    }   // namespace

    ////////// ////////// ////////// ////////// //////////
    // The debug information (the text of the compiler: compile_debug.h).

    struct method_info_t
    {
        string_t                name;
        string_t                source;
        void *                  handle = nullptr;
        std::vector<point_t *>  points;                     // By xil.

        struct named_t { int index; string_t name, type; };
        std::vector<named_t>    locals;                     // The variables of the code (not the temporary ones), by slot.
        std::vector<named_t>    params;                     // By index (0 is this of an instance method).
    };

    namespace {

        struct __apdb_point_t { uint32_t xil; int line, column, end_line, end_column; };

        struct __apdb_method_t
        {
            string_t                        source;
            std::vector<__apdb_point_t>     points;
            std::vector<method_info_t::named_t> locals, params;
        };

        typedef std::map<string_t, __apdb_method_t> __apdb_t;

        // `<index> <name> : <type>` (and, for a local, `var` or `temp` before the name).
        bool __parse_named(const std::string & text, bool local, method_info_t::named_t & out)
        {
            std::istringstream in(text);
            std::string kind, name;
            int index;
            if (!(in >> index))
                return false;

            if (local)
            {
                in >> kind;
                if (kind != "var")
                    return false;
            }

            if (!(in >> name))
                return false;

            std::string colon;
            in >> colon;

            std::string type;
            std::getline(in, type);
            if (!type.empty() && type[0] == ' ')
                type.erase(0, 1);

            out.index = index;
            out.name = __wide(name);
            out.type = __wide(type);
            return true;
        }

        __apdb_t __parse_apdb(const std::string & text)
        {
            __apdb_t result;
            __apdb_method_t * current = nullptr;

            std::istringstream in(text);
            std::string line;
            while (std::getline(in, line))
            {
                if (!line.empty() && line.back() == '\r')
                    line.pop_back();

                if (line.compare(0, 7, "method ") == 0)
                    current = nullptr;
                else if (line.compare(0, 5, "name ") == 0)
                    current = &result[__wide(line.substr(5))];
                else if (current != nullptr && line.compare(0, 7, "source ") == 0)
                    current->source = __wide(line.substr(7));
                else if (current != nullptr && line.compare(0, 6, "point ") == 0)
                {
                    __apdb_point_t p;
                    if (std::sscanf(line.c_str() + 6, "%u %d:%d-%d:%d", &p.xil, &p.line, &p.column, &p.end_line, &p.end_column) == 5)
                        current->points.push_back(p);
                }
                else if (current != nullptr && line.compare(0, 6, "local ") == 0)
                {
                    method_info_t::named_t item;
                    if (__parse_named(line.substr(6), true, item))
                        current->locals.push_back(item);
                }
                else if (current != nullptr && line.compare(0, 6, "param ") == 0)
                {
                    method_info_t::named_t item;
                    if (__parse_named(line.substr(6), false, item))
                        current->params.push_back(item);
                }
            }

            return result;
        }

        ////////// ////////// ////////// ////////// //////////
        // The engine.

        enum class __step_t { none, in, over, out };

        // What a reference of the protocol is: a scope of a frame, or the children of a value of the target.
        struct __ref_t
        {
            enum kind_t { locals, arguments, children } kind;
            int frame, reference;
        };

        class __engine_t : public engine_t
        {
        public:
            __engine_t(target_t * target, int port) : __target(target), __port(port) { }

            virtual std::vector<point_t *> instrument(const string_t & assembly, const byte_t * apdb, size_t length,
                                                      const string_t & key, void * handle, uint32_t count) override
            {
                std::lock_guard<std::mutex> lock(__mutex);

                auto & slot = __apdbs[assembly];
                if (slot == nullptr)
                {
                    slot = std::make_shared<__apdb_t>(apdb == nullptr? __apdb_t() : __parse_apdb(std::string((const char *)apdb, length)));

                    // Now the code of this assembly is known: the breakpoints that were waiting for it have their places.
                    __rebind(true);
                    for (method_info_t * existing : __methods)
                        for (point_t * q : existing->points)
                            q->breakpoint = __has_breakpoint(q);
                }

                std::vector<point_t *> result;
                auto it = slot->find(key);
                if (it == slot->end() || it->second.points.empty())
                    return result;

                method_info_t * m = new method_info_t();
                m->name = key;
                m->source = it->second.source;
                m->handle = handle;
                m->locals = it->second.locals;
                m->params = it->second.params;

                int previous_line = -1, previous_column = -1;
                for (const __apdb_point_t & row : it->second.points)
                {
                    if (row.xil >= count)
                        continue;

                    point_t * p = new point_t();
                    p->xil = row.xil;
                    p->line = row.line;
                    p->column = row.column;
                    p->end_line = row.end_line;
                    p->end_column = row.end_column;
                    p->line_start = row.line != previous_line;
                    p->stmt_start = row.line != previous_line || row.column != previous_column;
                    p->method = m;
                    previous_line = row.line;
                    previous_column = row.column;

                    p->breakpoint = __has_breakpoint(p);
                    m->points.push_back(p);
                    result.push_back(p);
                }

                __methods.push_back(m);
                __method_of[handle] = m;
                return result;
            }

            virtual void hit(void * thread, point_t * p) override
            {
                if (!p->breakpoint.load(std::memory_order_relaxed) && !__stepping.load(std::memory_order_relaxed))
                    return;

                const char * reason = nullptr;
                {
                    std::lock_guard<std::mutex> lock(__mutex);

                    if (__detached)
                        return;

                    if (p->breakpoint && p->line_start)
                        reason = "breakpoint";
                    else if (__stepping && p->stmt_start)
                    {
                        if (__step_thread == nullptr)
                            reason = "entry";           // stopOnEntry: the first statement of any method
                        else if (__step_thread == thread)
                        {
                            int depth = __target->depth(thread);
                            bool moved = p->line != __step_line || p->column != __step_column || p->method != __step_method || depth != __step_depth || p->xil <= __step_xil;

                            switch (__step)
                            {
                                case __step_t::in:      if (moved) reason = "step"; break;
                                case __step_t::over:    if (depth <= __step_depth && moved) reason = "step"; break;
                                case __step_t::out:     if (depth < __step_depth) reason = "step"; break;
                                default: break;
                            }
                        }
                    }
                }

                if (reason != nullptr)
                    __stop(thread, p, reason);
            }

            virtual bool locate(void * method, uint32_t xil, string_t & source, int & line) override
            {
                std::lock_guard<std::mutex> lock(__mutex);

                auto it = __method_of.find(method);
                if (it == __method_of.end())
                    return false;

                const point_t * found = nullptr;
                for (const point_t * p : it->second->points)
                {
                    if (p->xil <= xil)
                        found = p;
                    else
                        break;
                }

                if (found == nullptr)
                    return false;

                source = it->second->source;
                line = found->line;
                return true;
            }

            virtual void exception(void * thread, const string_t & type, const string_t & message) override
            {
                if (!__break_on_thrown.load())
                    return;

                {
                    std::lock_guard<std::mutex> lock(__mutex);
                    if (__detached)
                        return;
                }

                __stop(thread, nullptr, "exception", __narrow(type + (message.empty()? string_t() : _T(": ") + message)));
            }

            virtual void start() override
            {
                __server = std::thread([this] { __serve(); });

                // The program waits for the client to set what it wants and to say run.
                std::unique_lock<std::mutex> lock(__mutex);
                __changed.wait(lock, [&] { return __started; });
            }

            virtual void finish(int exit_code, bool unhandled) override
            {
                __send("{\"event\":\"terminated\",\"exitCode\":" + std::to_string(exit_code) + ",\"unhandled\":" + (unhandled? "true" : "false") + "}");

                if (__server.joinable())
                {
                    // The client closes the connection after the event (or sent disconnect): the thread ends then; do not wait for ever.
                    std::unique_lock<std::mutex> lock(__mutex);
                    __changed.wait_for(lock, std::chrono::seconds(2), [&] { return __detached; });
                    lock.unlock();

                    {
                        std::lock_guard<std::mutex> write_lock(__write_mutex);
                        if (__client != os::net::invalid_socket)
                            os::net::close_socket(__client);

                        __client = os::net::invalid_socket;
                    }

                    __server.detach();
                }
            }

        private:
            target_t *              __target;
            int                     __port;

            std::mutex              __mutex;
            std::condition_variable __changed;

            os::net::socket_t       __client = os::net::invalid_socket;
            std::mutex              __write_mutex;
            std::thread             __server;
            bool                    __started = false;        // The client said run.
            bool                    __detached = false;

            std::map<string_t, std::shared_ptr<__apdb_t>>   __apdbs;         // By the name of the assembly.
            std::vector<method_info_t *>                    __methods;
            std::unordered_map<void *, method_info_t *>     __method_of;
            std::set<std::pair<std::string, int>>           __breakpoints;   // (the source, the line that was asked).
            std::set<std::pair<std::string, int>>           __bound;         // (the source, the line that has code): where they really are.
            std::map<std::string, std::string>              __told;          // What the client was told of the breakpoints of a source.

            // Where a breakpoint that is asked at a line is: that line when it has a statement, else the next line that has one in the same method (like the
            // other debuggers); found = false when the program has no code there (or its debug information is not read yet).
            struct __resolved_t { bool found = false; int line = 0, column = 0, end_line = 0, end_column = 0; };

            __resolved_t __resolve(const std::string & source, int line)
            {
                __resolved_t exact, snap;
                for (const auto & assembly : __apdbs)
                {
                    for (const auto & entry : *assembly.second)
                    {
                        const __apdb_method_t & m = entry.second;
                        if (m.points.empty() || __normalize(__narrow(m.source)) != source)
                            continue;

                        int first = m.points[0].line, last = first;
                        for (const __apdb_point_t & p : m.points)
                        {
                            first = std::min(first, p.line);
                            last = std::max(last, p.line);
                        }

                        for (const __apdb_point_t & p : m.points)
                        {
                            if (p.line == line)
                            {
                                if (!exact.found)
                                    exact = { true, p.line, p.column, p.end_line, p.end_column };
                            }
                            else if (p.line > line && line > first && line < last && (!snap.found || p.line < snap.line))
                                snap = { true, p.line, p.column, p.end_line, p.end_column };
                        }
                    }
                }

                return exact.found? exact : snap;
            }

            // Works out again where the breakpoints are (the debug information of an assembly came, or the client changed them); false when nothing changed
            // for the client, else the sources whose answer changed are told.
            void __rebind(bool tell)
            {
                __bound.clear();
                std::set<std::string> sources;
                for (const auto & bp : __breakpoints)
                {
                    sources.insert(bp.first);
                    __resolved_t r = __resolve(bp.first, bp.second);
                    if (r.found)
                        __bound.insert({ bp.first, r.line });
                }

                if (!tell)
                    return;

                for (const std::string & source : sources)
                {
                    std::string json = __breakpoints_json(source);
                    if (__told[source] != json)
                    {
                        __told[source] = json;
                        __send("{\"event\":\"breakpoints\",\"source\":" + __quote(source) + ",\"breakpoints\":" + json + "}");
                    }
                }
            }

            // The breakpoints of a source with where they are: [{ requested, line, column, endLine, endColumn }] (line 0: no code).
            std::string __breakpoints_json(const std::string & source)
            {
                std::string items;
                for (const auto & bp : __breakpoints)
                {
                    if (bp.first != source)
                        continue;

                    __resolved_t r = __resolve(source, bp.second);
                    if (!items.empty())
                        items += ",";

                    items += "{\"requested\":" + std::to_string(bp.second) + ",\"line\":" + std::to_string(r.found? r.line : 0) + ",\"column\":" + std::to_string(r.column)
                           + ",\"endLine\":" + std::to_string(r.end_line) + ",\"endColumn\":" + std::to_string(r.end_column) + "}";
                }

                return "[" + items + "]";
            }

            // Stepping: what the next stop is.
            std::atomic<bool>       __stepping { false };
            std::atomic<bool>       __break_on_thrown { false };
            __step_t                __step = __step_t::none;
            void *                  __step_thread = nullptr;
            method_info_t *         __step_method = nullptr;
            int                     __step_line = 0, __step_column = 0;
            uint32_t                __step_xil = 0;
            int                     __step_depth = 0;

            // Stopped.
            bool                    __stopped = false;
            bool                    __resume = false;
            void *                  __stopped_thread = nullptr;
            point_t *               __stopped_point = nullptr;
            std::vector<__ref_t>    __refs;                  // The references that were given since the stop (the index + 1 is the reference).

            // Whether a breakpoint is at the line of a point.
            bool __has_breakpoint(point_t * p)
            {
                return p->line_start && __bound.count({ __normalize(__narrow(p->method->source)), p->line }) != 0;
            }

            // Makes the points of the methods that are made have the breakpoints that are set.
            void __apply_breakpoints()
            {
                __rebind(false);
                for (method_info_t * m : __methods)
                {
                    for (point_t * p : m->points)
                        p->breakpoint = __has_breakpoint(p);
                }
            }

            void __send(const std::string & line)
            {
                std::lock_guard<std::mutex> lock(__write_mutex);

                if (__client == os::net::invalid_socket)
                    return;

                std::string text = line + "\n";
                const char * p = text.data();
                size_t left = text.size();
                while (left > 0)
                {
                    int n = ::send(__client, p, (int)left, 0);
                    if (n <= 0)
                        return;

                    p += n;
                    left -= (size_t)n;
                }
            }

            // The place of a frame in the code: the point of the statement that it is in.
            const point_t * __point_of(const raw_frame_t & frame, bool top)
            {
                auto it = __method_of.find(frame.method);
                if (it == __method_of.end())
                    return nullptr;

                if (top && __stopped_point != nullptr && __stopped_point->method == it->second)
                    return __stopped_point;

                // (A method without statements before the xil: the first one.)

                // The last statement that begins at the xil or before it.
                const point_t * found = nullptr;
                for (const point_t * p : it->second->points)
                {
                    if (p->xil <= frame.xil)
                        found = p;
                    else
                        break;
                }

                return found;
            }

            // The stack of the stopped thread.
            std::string __stack_json()
            {
                std::string frames;
                std::vector<raw_frame_t> list = __target->frames(__stopped_thread);

                for (size_t index = 0; index < list.size(); index++)
                {
                    const raw_frame_t & frame = list[index];
                    const point_t * p = __point_of(frame, index == 0);

                    std::string source = p == nullptr? std::string() : __narrow(p->method->source);

                    if (!frames.empty())
                        frames += ",";

                    frames += "{\"id\":" + std::to_string(index) + ",\"name\":" + __quote(__narrow(frame.name)) + ",\"source\":" + __quote(source)
                            + ",\"line\":" + std::to_string(p == nullptr? 0 : p->line) + ",\"column\":" + std::to_string(p == nullptr? 0 : p->column)
                            + ",\"endLine\":" + std::to_string(p == nullptr? 0 : p->end_line)
                            + ",\"endColumn\":" + std::to_string(p == nullptr? 0 : p->end_column) + "}";
                }

                return "[" + frames + "]";
            }

            int __new_ref(__ref_t::kind_t kind, int frame, int reference)
            {
                __refs.push_back({ kind, frame, reference });
                return (int)__refs.size();
            }

            std::string __variable_json(const variable_t & v)
            {
                int reference = v.reference == 0? 0 : __new_ref(__ref_t::children, 0, v.reference);
                return "{\"name\":" + __quote(__narrow(v.name)) + ",\"type\":" + __quote(__narrow(v.type)) + ",\"value\":" + __quote(__narrow(v.value))
                     + ",\"reference\":" + std::to_string(reference) + "}";
            }

            // The variables that a reference of the protocol tells.
            std::string __variables_json(int ref)
            {
                std::string items;
                auto add = [&](const std::string & item) {
                    if (!items.empty())
                        items += ",";

                    items += item;
                };

                if (ref < 1 || ref > (int)__refs.size())
                    return "[]";

                __ref_t r = __refs[ref - 1];
                std::vector<raw_frame_t> frames;
                if (r.kind != __ref_t::children)
                    frames = __target->frames(__stopped_thread);

                if (r.kind == __ref_t::children)
                {
                    for (const variable_t & v : __target->children(__stopped_thread, r.reference))
                        add(__variable_json(v));
                }
                else if (r.frame >= 0 && r.frame < (int)frames.size())
                {
                    auto it = __method_of.find(frames[r.frame].method);
                    if (it != __method_of.end())
                    {
                        const method_info_t & m = *it->second;
                        variable_t v;

                        if (r.kind == __ref_t::locals)
                        {
                            for (const auto & local : m.locals)
                            {
                                // The variables that the compiler made (cells of closures, temporaries of loops) are not the program's.
                                if (local.name.size() >= 2 && local.name[0] == '_' && local.name[1] == '_')
                                    continue;

                                if (__target->local(__stopped_thread, r.frame, local.index, v))
                                {
                                    v.name = local.name;
                                    if (v.type.empty())
                                        v.type = local.type;

                                    add(__variable_json(v));
                                }
                            }
                        }
                        else
                        {
                            for (const auto & param : m.params)
                            {
                                if (__target->argument(__stopped_thread, r.frame, param.index, v))
                                {
                                    v.name = param.name;
                                    if (v.type.empty())
                                        v.type = param.type;

                                    add(__variable_json(v));
                                }
                            }
                        }
                    }
                }

                return "[" + items + "]";
            }

            // The value of an expression in a frame: a name of a variable (a local, an argument, a field of this), then `.name` and `[index]` any times.
            bool __evaluate(int frame, const std::string & text, variable_t & result, std::string & error)
            {
                std::vector<raw_frame_t> frames = __target->frames(__stopped_thread);
                if (frame < 0 || frame >= (int)frames.size())
                {
                    error = "no such frame";
                    return false;
                }

                auto is_ident = [](char c) { return std::isalnum((unsigned char)c) || c == '_' || (unsigned char)c >= 0x80; };

                size_t i = 0, n = text.size();
                auto skip = [&] { while (i < n && std::isspace((unsigned char)text[i])) i++; };

                skip();
                size_t start = i;
                while (i < n && is_ident(text[i]))
                    i++;

                std::string first = text.substr(start, i - start);
                if (first.empty())
                {
                    error = "an expression is expected";
                    return false;
                }

                // The variables of the frame: the later one wins.
                bool found = false;
                variable_t current;
                auto it = __method_of.find(frames[frame].method);
                if (it != __method_of.end())
                {
                    variable_t v;
                    for (const auto & local : it->second->locals)
                        if (__narrow(local.name) == first && __target->local(__stopped_thread, frame, local.index, v))
                        {
                            current = v;
                            found = true;
                        }

                    if (!found)
                        for (const auto & param : it->second->params)
                            if (__narrow(param.name) == first && __target->argument(__stopped_thread, frame, param.index, v))
                            {
                                current = v;
                                found = true;
                            }

                    // A field of this.
                    if (!found)
                        for (const auto & param : it->second->params)
                            if (param.index == 0 && __narrow(param.name) == "this" && __target->argument(__stopped_thread, frame, 0, v) && v.reference != 0)
                                for (const variable_t & field : __target->children(__stopped_thread, v.reference))
                                    if (__narrow(field.name) == first)
                                    {
                                        current = field;
                                        found = true;
                                    }
                }

                if (!found)
                {
                    error = "'" + first + "' is not defined";
                    return false;
                }

                for (;;)
                {
                    skip();
                    if (i >= n)
                        break;

                    std::string name;
                    if (text[i] == '.')
                    {
                        i++;
                        skip();
                        size_t s = i;
                        while (i < n && is_ident(text[i]))
                            i++;

                        name = text.substr(s, i - s);
                    }
                    else if (text[i] == '[')
                    {
                        size_t close = text.find(']', i);
                        if (close == std::string::npos)
                        {
                            error = "']' is expected";
                            return false;
                        }

                        std::string index = text.substr(i + 1, close - i - 1);
                        while (!index.empty() && std::isspace((unsigned char)index.back()))
                            index.pop_back();
                        while (!index.empty() && std::isspace((unsigned char)index.front()))
                            index.erase(index.begin());

                        name = "[" + index + "]";
                        i = close + 1;
                    }
                    else
                    {
                        error = "this expression is not supported";
                        return false;
                    }

                    if (current.reference == 0)
                    {
                        error = "'" + name + "' cannot be read from " + __narrow(current.value);
                        return false;
                    }

                    bool member = false;
                    for (const variable_t & child : __target->children(__stopped_thread, current.reference))
                        if (__narrow(child.name) == name)
                        {
                            current = child;
                            member = true;
                            break;
                        }

                    if (!member)
                    {
                        error = "'" + name + "' is not a member";
                        return false;
                    }
                }

                result = current;
                return true;
            }

            // Stops the thread at a point, until the client says go on.
            void __stop(void * thread, point_t * p, const char * reason, const std::string & text = std::string())
            {
                std::unique_lock<std::mutex> lock(__mutex);
                __stopped = true;
                __resume = false;
                __stopped_thread = thread;
                __stopped_point = p;
                __stepping = false;
                __step = __step_t::none;
                __refs.clear();
                lock.unlock();

                __send(std::string("{\"event\":\"stopped\",\"reason\":\"") + reason + "\"" + (text.empty()? "" : ",\"text\":" + __quote(text)) + "}");

                lock.lock();
                __changed.wait(lock, [&] { return __resume || __detached; });
                __stopped = false;
                __stopped_thread = nullptr;
                __stopped_point = nullptr;
            }

            // Sets what the step is, at the point where the program is stopped.
            void __begin_step(__step_t step)
            {
                __step = step;
                __step_thread = __stopped_point == nullptr? nullptr : __stopped_thread;       // (stopped by an exception: the next statement of any method)
                __step_method = __stopped_point == nullptr? nullptr : __stopped_point->method;
                __step_line = __stopped_point == nullptr? 0 : __stopped_point->line;
                __step_column = __stopped_point == nullptr? 0 : __stopped_point->column;
                __step_xil = __stopped_point == nullptr? 0 : __stopped_point->xil;
                __step_depth = __target->depth(__stopped_thread);
                __stepping = step != __step_t::none;
            }

            static std::string __ok(const __json_t & request, const std::string & extra = std::string())
            {
                std::string id = request.get("id");
                return "{" + (id.empty()? std::string() : "\"id\":" + id + ",") + "\"ok\":true" + (extra.empty()? "" : "," + extra) + "}";
            }

            static std::string __fail(const __json_t & request, const std::string & message)
            {
                std::string id = request.get("id");
                return "{" + (id.empty()? std::string() : "\"id\":" + id + ",") + "\"ok\":false,\"error\":" + __quote(message) + "}";
            }

            void __handle(const __json_t & request)
            {
                std::string cmd = request.get("cmd");

                std::unique_lock<std::mutex> lock(__mutex);

                if (cmd == "setBreakpoints")
                {
                    std::string source = __normalize(request.get("source"));
                    for (auto it = __breakpoints.begin(); it != __breakpoints.end();)
                        it = it->first == source? __breakpoints.erase(it) : std::next(it);

                    auto lines = request.arrays.find("lines");
                    if (lines != request.arrays.end())
                    {
                        for (const std::string & line : lines->second)
                            __breakpoints.insert({ source, std::atoi(line.c_str()) });
                    }

                    __apply_breakpoints();
                    std::string json = __breakpoints_json(source);
                    __told[source] = json;
                    lock.unlock();
                    __send(__ok(request, "\"breakpoints\":" + json));
                }
                else if (cmd == "run")
                {
                    if (request.get_bool("stopOnEntry"))
                    {
                        __step = __step_t::in;
                        __step_thread = nullptr;
                        __step_method = nullptr;
                        __step_line = 0;
                        __step_column = 0;
                        __stepping = true;
                    }

                    __started = true;
                    __changed.notify_all();
                    lock.unlock();
                    __send(__ok(request));
                }
                else if (cmd == "continue" || cmd == "next" || cmd == "stepIn" || cmd == "stepOut")
                {
                    if (!__stopped)
                    {
                        lock.unlock();
                        __send(__fail(request, "the program is not stopped"));
                        return;
                    }

                    __begin_step(cmd == "next"? __step_t::over : cmd == "stepIn"? __step_t::in : cmd == "stepOut"? __step_t::out : __step_t::none);
                    __resume = true;
                    __changed.notify_all();
                    lock.unlock();
                    __send(__ok(request));
                }
                else if (cmd == "stackTrace" || cmd == "scopes" || cmd == "variables")
                {
                    if (!__stopped)
                    {
                        lock.unlock();
                        __send(__fail(request, "the program is not stopped"));
                        return;
                    }

                    std::string answer;
                    if (cmd == "stackTrace")
                        answer = "\"frames\":" + __stack_json();
                    else if (cmd == "scopes")
                    {
                        int frame = request.get_int("frame", 0);
                        int locals = __new_ref(__ref_t::locals, frame, 0), arguments = __new_ref(__ref_t::arguments, frame, 0);
                        answer = "\"scopes\":[{\"name\":\"Locals\",\"reference\":" + std::to_string(locals)
                               + "},{\"name\":\"Arguments\",\"reference\":" + std::to_string(arguments) + "}]";
                    }
                    else
                        answer = "\"variables\":" + __variables_json(request.get_int("reference", 0));

                    lock.unlock();
                    __send(__ok(request, answer));
                }
                else if (cmd == "evaluate")
                {
                    if (!__stopped)
                    {
                        lock.unlock();
                        __send(__fail(request, "the program is not stopped"));
                        return;
                    }

                    variable_t v;
                    std::string error;
                    if (__evaluate(request.get_int("frame", 0), request.get("expression"), v, error))
                    {
                        std::string answer = "\"result\":" + __variable_json(v);
                        lock.unlock();
                        __send(__ok(request, answer));
                    }
                    else
                    {
                        lock.unlock();
                        __send(__fail(request, error));
                    }
                }
                else if (cmd == "setExceptionBreakpoints")
                {
                    __break_on_thrown = request.get_bool("thrown");
                    lock.unlock();
                    __send(__ok(request));
                }
                else if (cmd == "disconnect")
                {
                    __breakpoints.clear();
                    __apply_breakpoints();
                    __stepping = false;
                    __detached = true;
                    __started = true;
                    __changed.notify_all();
                    lock.unlock();
                    __send(__ok(request));
                }
                else
                {
                    lock.unlock();
                    __send(__fail(request, "unknown command " + cmd));
                }
            }

            void __detach()
            {
                std::unique_lock<std::mutex> lock(__mutex);
                __breakpoints.clear();
                __apply_breakpoints();
                __stepping = false;
                __detached = true;
                __started = true;
                __changed.notify_all();
            }

            void __serve()
            {
                os::net::start();
                os::net::socket_t listener = ::socket(AF_INET, SOCK_STREAM, 0);

                int on = 1;
                ::setsockopt(listener, SOL_SOCKET, SO_REUSEADDR, (const char *)&on, sizeof(on));

                sockaddr_in address;
                std::memset(&address, 0, sizeof(address));
                address.sin_family = AF_INET;
                address.sin_port = htons((unsigned short)__port);
                address.sin_addr.s_addr = htonl(INADDR_LOOPBACK);

                if (::bind(listener, (sockaddr *)&address, sizeof(address)) != 0 || ::listen(listener, 1) != 0)
                {
                    std::cerr << "april: the debugger cannot listen on the port " << __port << std::endl;
                    __detach();
                    return;
                }

                os::net::socket_t client = ::accept(listener, nullptr, nullptr);
                os::net::close_socket(listener);

                {
                    std::lock_guard<std::mutex> lock(__write_mutex);
                    __client = client;
                }

                std::string buffer;
                char chunk[4096];
                for (;;)
                {
                    int n = client == os::net::invalid_socket? -1 : ::recv(client, chunk, sizeof(chunk), 0);
                    if (n <= 0)
                        break;

                    buffer.append(chunk, (size_t)n);

                    __pos_t eol;
                    while ((eol = buffer.find('\n')) != std::string::npos)
                    {
                        std::string line = buffer.substr(0, eol);
                        buffer.erase(0, eol + 1);

                        __json_t request;
                        if (!line.empty() && __parse_json(line, request))
                            __handle(request);
                    }
                }

                // The client is gone: the program goes on without the debugger.
                __detach();
            }
        };

    }   // namespace

    engine_t * create_engine(target_t * target, int port)
    {
        return new __engine_t(target, port);
    }

}   // namespace X_ROOT_NS::modules::debug
