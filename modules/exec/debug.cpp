#include "debug.h"
#include <rtlib.h>

// The headers of the system come after those of april (windows.h defines macros that the others use: near, far, interface).
#include <os_socket.h>

#include <condition_variable>
#include <cstring>
#include <map>
#include <memory>
#include <mutex>
#include <set>
#include <sstream>
#include <thread>
#include <unordered_map>

// The debugger of the interpreter: see debug.h. The protocol is a line of JSON for each message, over a TCP connection to the local machine:
//
//   requests  {"id":1,"cmd":"setBreakpoints","source":"C:\\a.cs","lines":[12,15]}   {"cmd":"run","stopOnEntry":true}   {"cmd":"continue"}
//             {"cmd":"next"} {"cmd":"stepIn"} {"cmd":"stepOut"} {"cmd":"stackTrace"} {"cmd":"disconnect"}
//   responses {"id":1,"ok":true, ...} or {"id":1,"ok":false,"error":"..."}
//   events    {"event":"stopped","reason":"breakpoint|step|entry"}  {"event":"terminated","exitCode":0}
namespace X_ROOT_NS::modules::exec {

    using namespace core;
    using namespace rt;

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

            bool get_bool(const std::string & key) const
            {
                return get(key) == "true";
            }
        };

        void __skip(const std::string & s, size_t & i)
        {
            while (i < s.size() && (s[i] == ' ' || s[i] == '\t' || s[i] == '\r' || s[i] == '\n'))
                i++;
        }

        bool __read_string(const std::string & s, size_t & i, std::string & out)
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
        bool __read_scalar(const std::string & s, size_t & i, std::string & out)
        {
            if (i < s.size() && s[i] == '"')
                return __read_string(s, i, out);

            size_t start = i;
            while (i < s.size() && s[i] != ',' && s[i] != '}' && s[i] != ']' && s[i] != ' ')
                i++;

            out = s.substr(start, i - start);
            return !out.empty();
        }

        bool __parse_json(const std::string & s, __json_t & json)
        {
            size_t i = 0;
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

        ////////// ////////// ////////// ////////// //////////
        // The debug information (the text of the compiler: compile_debug.h).

        struct __apdb_point_t { uint32_t xil; int line, column, end_line, end_column; };

        struct __apdb_method_t
        {
            string_t                        source;
            std::vector<__apdb_point_t>     points;
        };

        typedef std::map<string_t, __apdb_method_t> __apdb_t;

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
            }

            return result;
        }

        ////////// ////////// ////////// ////////// //////////
        // The state of the debugger.

        enum class __step_t { none, in, over, out };

        struct __state_t
        {
            int                     port = 0;

            std::mutex              mutex;
            std::condition_variable changed;

            os::net::socket_t       client = os::net::invalid_socket;
            std::mutex              write_mutex;
            std::thread             server;
            bool                    started = false;        // The client said run.
            bool                    detached = false;

            std::map<string_t, std::shared_ptr<__apdb_t>>       apdbs;         // By the name of the assembly.
            std::vector<dbg_method_t *>                         methods;
            std::unordered_map<exec_method_t *, dbg_method_t *> method_of;
            std::set<std::pair<std::string, int>>               breakpoints;   // (the source, the line).

            // Stepping: what the next stop is.
            std::atomic<bool>       stepping { false };
            __step_t                step = __step_t::none;
            command_execute_context_t * step_ctx = nullptr;
            dbg_method_t *          step_method = nullptr;
            int                     step_line = 0;
            uint32_t                step_xil = 0;
            int                     step_depth = 0;

            // Stopped.
            bool                    stopped = false;
            bool                    resume = false;
            command_execute_context_t * stopped_ctx = nullptr;
            dbg_point_t *           stopped_point = nullptr;
        };

        __state_t & __state()
        {
            static __state_t * state = new __state_t();     // (never destroyed: the thread of the client may be running when the process ends)
            return *state;
        }

        // Whether a breakpoint is at the line of a point.
        bool __has_breakpoint(__state_t & s, dbg_point_t * p)
        {
            return p->line_start && s.breakpoints.count({ __normalize(__narrow(p->method->source)), p->line }) != 0;
        }

        void __send(const std::string & line)
        {
            __state_t & s = __state();
            std::lock_guard<std::mutex> lock(s.write_mutex);

            if (s.client == os::net::invalid_socket)
                return;

            std::string text = line + "\n";
            const char * p = text.data();
            size_t left = text.size();
            while (left > 0)
            {
                int n = ::send(s.client, p, (int)left, 0);
                if (n <= 0)
                    return;

                p += n;
                left -= (size_t)n;
            }
        }

        // The depth of the stack of a context: the frames that have a method.
        int __depth_of(command_execute_context_t & ctx)
        {
            int depth = 0;
            rt_stack_unit_t * lp = ctx.stack.lp();

            for (;;)
            {
                __calling_stub_t * stub = (__calling_stub_t *)lp - 1;
                if (stub->method != nullptr)
                    depth++;

                if (stub->current == nullptr)
                    break;

                lp = stub->lp;
            }

            return depth;
        }

        // The stack of a stopped context, as JSON.
        std::string __stack_json(command_execute_context_t & ctx, dbg_point_t * top)
        {
            __state_t & s = __state();
            std::string frames;
            int index = 0;

            rt_stack_unit_t * lp = ctx.stack.lp();
            command_t ** cur = ctx.current;

            for (;;)
            {
                __calling_stub_t * stub = (__calling_stub_t *)lp - 1;
                exec_method_t * method = stub->method;

                if (method != nullptr)
                {
                    std::string name = __narrow(method->get_name()), source;
                    int line = 0, column = 0, end_line = 0, end_column = 0;

                    auto it = s.method_of.find(method);
                    if (it != s.method_of.end())
                    {
                        dbg_method_t * m = it->second;
                        source = __narrow(m->source);

                        const dbg_point_t * found = nullptr;
                        if (index == 0 && top != nullptr)
                            found = top;
                        else if (cur != nullptr && m->commands != nullptr)
                        {
                            // The command of the call: the last statement that begins at it or before it.
                            ptrdiff_t xil = (cur - 1) - m->commands;
                            for (const dbg_point_t * p : m->points)
                            {
                                if ((ptrdiff_t)p->xil <= xil)
                                    found = p;
                                else
                                    break;
                            }
                        }

                        if (found != nullptr)
                        {
                            line = found->line;
                            column = found->column;
                            end_line = found->end_line;
                            end_column = found->end_column;
                        }
                    }

                    if (!frames.empty())
                        frames += ",";

                    frames += "{\"id\":" + std::to_string(index) + ",\"name\":" + __quote(name) + ",\"source\":" + __quote(source)
                            + ",\"line\":" + std::to_string(line) + ",\"column\":" + std::to_string(column)
                            + ",\"endLine\":" + std::to_string(end_line) + ",\"endColumn\":" + std::to_string(end_column) + "}";
                    index++;
                }

                if (stub->current == nullptr)
                    break;

                cur = stub->current;
                lp = stub->lp;
            }

            return "[" + frames + "]";
        }

        // Stops the thread at a point, until the client says go on.
        void __stop(command_execute_context_t & ctx, dbg_point_t * p, const char * reason)
        {
            __state_t & s = __state();

            std::unique_lock<std::mutex> lock(s.mutex);
            s.stopped = true;
            s.resume = false;
            s.stopped_ctx = &ctx;
            s.stopped_point = p;
            s.stepping = false;
            s.step = __step_t::none;
            lock.unlock();

            __send(std::string("{\"event\":\"stopped\",\"reason\":\"") + reason + "\"}");

            lock.lock();
            s.changed.wait(lock, [&] { return s.resume || s.detached; });
            s.stopped = false;
            s.stopped_ctx = nullptr;
            s.stopped_point = nullptr;
        }

        // Sets what the step is, at the point where the program is stopped.
        void __begin_step(__state_t & s, __step_t step)
        {
            s.step = step;
            s.step_ctx = s.stopped_ctx;
            s.step_method = s.stopped_point->method;
            s.step_line = s.stopped_point->line;
            s.step_xil = s.stopped_point->xil;
            s.step_depth = __depth_of(*s.stopped_ctx);
            s.stepping = step != __step_t::none;
        }

        ////////// ////////// ////////// ////////// //////////
        // The client.

        std::string __ok(const __json_t & request, const std::string & extra = std::string())
        {
            std::string id = request.get("id");
            return "{" + (id.empty()? std::string() : "\"id\":" + id + ",") + "\"ok\":true" + (extra.empty()? "" : "," + extra) + "}";
        }

        std::string __fail(const __json_t & request, const std::string & message)
        {
            std::string id = request.get("id");
            return "{" + (id.empty()? std::string() : "\"id\":" + id + ",") + "\"ok\":false,\"error\":" + __quote(message) + "}";
        }

        // Makes the points of the methods that are made have the breakpoints that are set.
        void __apply_breakpoints(__state_t & s)
        {
            for (dbg_method_t * m : s.methods)
            {
                for (dbg_point_t * p : m->points)
                    p->breakpoint = __has_breakpoint(s, p);
            }
        }

        void __handle(const __json_t & request)
        {
            __state_t & s = __state();
            std::string cmd = request.get("cmd");

            std::unique_lock<std::mutex> lock(s.mutex);

            if (cmd == "setBreakpoints")
            {
                std::string source = __normalize(request.get("source"));
                for (auto it = s.breakpoints.begin(); it != s.breakpoints.end();)
                    it = it->first == source? s.breakpoints.erase(it) : std::next(it);

                auto lines = request.arrays.find("lines");
                if (lines != request.arrays.end())
                {
                    for (const std::string & line : lines->second)
                        s.breakpoints.insert({ source, std::atoi(line.c_str()) });
                }

                __apply_breakpoints(s);
                lock.unlock();
                __send(__ok(request));
            }
            else if (cmd == "run")
            {
                if (request.get_bool("stopOnEntry"))
                {
                    s.step = __step_t::in;
                    s.step_ctx = nullptr;
                    s.step_method = nullptr;
                    s.step_line = 0;
                    s.stepping = true;
                }

                s.started = true;
                s.changed.notify_all();
                lock.unlock();
                __send(__ok(request));
            }
            else if (cmd == "continue" || cmd == "next" || cmd == "stepIn" || cmd == "stepOut")
            {
                if (!s.stopped)
                {
                    lock.unlock();
                    __send(__fail(request, "the program is not stopped"));
                    return;
                }

                __begin_step(s, cmd == "next"? __step_t::over : cmd == "stepIn"? __step_t::in : cmd == "stepOut"? __step_t::out : __step_t::none);
                s.resume = true;
                s.changed.notify_all();
                lock.unlock();
                __send(__ok(request));
            }
            else if (cmd == "stackTrace")
            {
                if (!s.stopped)
                {
                    lock.unlock();
                    __send(__fail(request, "the program is not stopped"));
                    return;
                }

                std::string frames = __stack_json(*s.stopped_ctx, s.stopped_point);
                lock.unlock();
                __send(__ok(request, "\"frames\":" + frames));
            }
            else if (cmd == "disconnect")
            {
                s.breakpoints.clear();
                __apply_breakpoints(s);
                s.stepping = false;
                s.detached = true;
                s.started = true;
                s.changed.notify_all();
                lock.unlock();
                __send(__ok(request));
            }
            else
            {
                lock.unlock();
                __send(__fail(request, "unknown command " + cmd));
            }
        }

        void __detach(__state_t & s)
        {
            std::unique_lock<std::mutex> lock(s.mutex);
            s.breakpoints.clear();
            __apply_breakpoints(s);
            s.stepping = false;
            s.detached = true;
            s.started = true;
            s.changed.notify_all();
        }

        void __serve()
        {
            __state_t & s = __state();

            os::net::start();
            os::net::socket_t listener = ::socket(AF_INET, SOCK_STREAM, 0);

            int on = 1;
            ::setsockopt(listener, SOL_SOCKET, SO_REUSEADDR, (const char *)&on, sizeof(on));

            sockaddr_in address;
            std::memset(&address, 0, sizeof(address));
            address.sin_family = AF_INET;
            address.sin_port = htons((unsigned short)s.port);
            address.sin_addr.s_addr = htonl(INADDR_LOOPBACK);

            if (::bind(listener, (sockaddr *)&address, sizeof(address)) != 0 || ::listen(listener, 1) != 0)
            {
                std::cerr << "april: the debugger cannot listen on the port " << s.port << std::endl;
                __detach(s);
                return;
            }

            os::net::socket_t client = ::accept(listener, nullptr, nullptr);
            os::net::close_socket(listener);

            {
                std::lock_guard<std::mutex> lock(s.write_mutex);
                s.client = client;
            }

            std::string buffer;
            char chunk[4096];
            for (;;)
            {
                int n = client == os::net::invalid_socket? -1 : ::recv(client, chunk, sizeof(chunk), 0);
                if (n <= 0)
                    break;

                buffer.append(chunk, (size_t)n);

                std::string::size_type eol;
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
            __detach(s);
        }

    }   // namespace

    ////////// ////////// ////////// ////////// //////////

    bool debug_active()
    {
        static const int port = [] {
            const char * text = std::getenv("APRIL_DEBUG_PORT");
            return text == nullptr? 0 : std::atoi(text);
        }();

        return port > 0;
    }

    void debug_instrument(command_creating_context_t & ctx, exec_method_t * method, command_t ** arr, size_t count)
    {
        __state_t & s = __state();
        std::lock_guard<std::mutex> lock(s.mutex);

        string_t assembly_name = ctx.current->get_name();
        auto & slot = s.apdbs[assembly_name];
        if (slot == nullptr)
        {
            const byte_t * bytes = nullptr;
            size_t length = 0;

            if (ctx.env.assemblies.find_resource(assembly_name + _T(".apdb"), &bytes, &length))
                slot = std::make_shared<__apdb_t>(__parse_apdb(std::string((const char *)bytes, length)));
            else
                slot = std::make_shared<__apdb_t>();
        }

        string_t key = string_t(method->method->get_host_type()->get_name(ctx.env)) + _T(".") + (string_t)method->method->get_name()
                     + _T("#") + std::to_wstring(count);
        auto it = slot->find(key);

        // The tool of the tests and of the ones who make the debugger: APRIL_DEBUG_TRACE=1 tells what was found for each method.
        static const bool trace = std::getenv("APRIL_DEBUG_TRACE") != nullptr;
        if (trace)
            std::wcerr << L"debugger: " << key << (it == slot->end()? L" (no information)" : L"") << std::endl;
        if (it == slot->end() || it->second.points.empty())
            return;

        dbg_method_t * m = new dbg_method_t();
        m->name = method->get_name();

        m->source = it->second.source;
        m->exec = method;
        m->commands = arr;

        int previous_line = -1;
        for (const __apdb_point_t & row : it->second.points)
        {
            if (row.xil >= count)
                continue;

            dbg_point_t * p = new dbg_point_t();
            p->xil = row.xil;
            p->line = row.line;
            p->column = row.column;
            p->end_line = row.end_line;
            p->end_column = row.end_column;
            p->line_start = row.line != previous_line;
            p->method = m;
            previous_line = row.line;

            p->breakpoint = __has_breakpoint(s, p);
            m->points.push_back(p);
            arr[row.xil] = new_debug_command(arr[row.xil], p);
        }

        s.methods.push_back(m);
        s.method_of[method] = m;
    }

    void debug_hit(command_execute_context_t & ctx, dbg_point_t * p)
    {
        __state_t & s = __state();

        if (!p->breakpoint.load(std::memory_order_relaxed) && !s.stepping.load(std::memory_order_relaxed))
            return;

        const char * reason = nullptr;
        {
            std::lock_guard<std::mutex> lock(s.mutex);

            if (s.detached)
                return;

            if (p->breakpoint && p->line_start)
                reason = "breakpoint";
            else if (s.stepping && p->line_start)
            {
                if (s.step_ctx == nullptr)
                    reason = "entry";           // stopOnEntry: the first statement of any method
                else if (s.step_ctx == &ctx)
                {
                    int depth = __depth_of(ctx);
                    bool moved = p->line != s.step_line || p->method != s.step_method || depth != s.step_depth || p->xil <= s.step_xil;

                    switch (s.step)
                    {
                        case __step_t::in:      if (moved) reason = "step"; break;
                        case __step_t::over:    if (depth <= s.step_depth && moved) reason = "step"; break;
                        case __step_t::out:     if (depth < s.step_depth) reason = "step"; break;
                        default: break;
                    }
                }
            }
        }

        if (reason != nullptr)
            __stop(ctx, p, reason);
    }

    void debug_start()
    {
        if (!debug_active())
            return;

        __state_t & s = __state();
        s.port = std::atoi(std::getenv("APRIL_DEBUG_PORT"));
        s.server = std::thread(__serve);

        // The program waits for the client to set what it wants and to say run.
        std::unique_lock<std::mutex> lock(s.mutex);
        s.changed.wait(lock, [&] { return s.started; });
    }

    void debug_finish(int exit_code, bool unhandled)
    {
        if (!debug_active())
            return;

        __state_t & s = __state();
        __send("{\"event\":\"terminated\",\"exitCode\":" + std::to_string(exit_code) + ",\"unhandled\":" + (unhandled? "true" : "false") + "}");

        if (s.server.joinable())
        {
            // The client closes the connection after the event (or sent disconnect): the thread ends then; do not wait for ever.
            std::unique_lock<std::mutex> lock(s.mutex);
            s.changed.wait_for(lock, std::chrono::seconds(2), [&] { return s.detached; });
            lock.unlock();

            {
                std::lock_guard<std::mutex> write_lock(s.write_mutex);
                if (s.client != os::net::invalid_socket)
                    os::net::close_socket(s.client);

                s.client = os::net::invalid_socket;
            }

            s.server.detach();
        }
    }

}   // namespace X_ROOT_NS::modules::exec
