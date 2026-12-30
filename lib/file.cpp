
#include <lib.h>
#include <boost/filesystem/fstream.hpp>
#include <algorithm.h>

#include <codecvt>
#include <locale>
#include <os_system.h>

namespace X_ROOT_NS::lib {

    namespace
    {
        // The narrow strings of the paths are UTF-8 (as the rest of april), not the code page of
        // the system (when it is not UTF-8). Every module that has its own copy of boost sets it for itself.
        const bool __path_utf8 = [] {
            if (os::narrow_text_is_ansi())
                ::boost::filesystem::path::imbue(utf8_locale());

            return true;
        }();
    }

    ////////// ////////// ////////// ////////// //////////

    // File error codes
    X_ENUM_INFO(file_error_code_t)

        // File / directory not exists
        X_C(not_exists,   _T("file/directory not exists"))

        // Open file error
        X_C(open_error,   _T("file open error"))

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////

    typedef boost::filesystem::basic_ifstream<char_t> __cifstream_t;
    typedef boost::filesystem::basic_ofstream<char_t> __cofstream_t;

    typedef boost::filesystem::basic_ifstream<char> __bifstream_t;
    typedef boost::filesystem::basic_ofstream<char> __bofstream_t;

    typedef std::ios_base::openmode __openmode_t;

    //-------- ---------- ---------- ---------- ----------

    // Converts path to string type.
    string_t to_str(const path_t & path)
    {
        return string_convert<char, char_t>(path.string());
    }

    //-------- ---------- ---------- ---------- ----------

    // Returns length of the string.
    template<typename c_t>
    size_t __len(const c_t * s)
    {
        for (const c_t * p = s; ; p++)
        {
            if (!*p)
                return p - s;
        }
    }

    //-------- ---------- ---------- ---------- ----------

    // Read text from a file.
    template<typename istream_t, typename c_t=typename istream_t::char_type>
    size_t __read_stream(istream_t & f, c_t * buffer, size_t size)
    {
        f.read(buffer, size);
        return f.gcount();
    }

    // Write text to a file.
    template<typename ostream_t, typename c_t=typename ostream_t::char_type>
    void __write_all(ostream_t & stream, const c_t * s, size_t length)
    {
        typedef typename ostream_t::char_type _c_t;
        stream.write((_c_t *)s, length == __empty_length? __len(s) : length);
    }

    // Write text to a file.
    template<typename ostream_t, typename c_t=typename ostream_t::char_type>
    void __write_all(const path_t & file, const c_t * s, size_t length, __openmode_t mode)
    {
        ostream_t f;
        f.open(file, mode | std::ios_base::out);
        if (!f.is_open())
            throw _E(file_error_code_t::open_error);

        __write_all(f, s, length);

        f.close();
    }
 
    //-------- ---------- ---------- ---------- ----------

    // Character traits of a string for reading.
    template<typename c_t> struct __traits_s { typedef std::char_traits<c_t> type; };
    template<> struct __traits_s<byte_t> { typedef byte_traits_t type; };
    template<typename c_t> using __traits_t = typename __traits_s<c_t>::type;

    // Read all text from a text file.
    template<
        typename istream_t, typename c_t = typename istream_t::char_type,
        typename s_t = std::basic_string<c_t, __traits_t<c_t>>
    >
    s_t __read_all(istream_t & stream)
    {
        c_t buffer[16384];
        size_t size;
        s_t ret_s;

        typedef typename istream_t::char_type _c_t;
        while ((size = __read_stream(stream, (_c_t *)buffer, array_size(buffer))) > 0)
        {
            ret_s.append(buffer, size);
        }

        return std::move(ret_s);
    }

    // Read all text from a text file.
    template<
        typename istream_t, typename c_t = typename istream_t::char_type,
        typename s_t = std::basic_string<c_t, __traits_t<c_t>>
    >
    s_t __read_all(const path_t & file, std::ios_base::openmode mode = std::ios_base::in)
    {
        istream_t f;
        f.open(file, mode);
        if (!f.is_open())
            throw _E(file_error_code_t::open_error);

        s_t ret = __read_all<istream_t, c_t, s_t>(f);
        f.close();

        return std::move(ret);
    }

    //-------- ---------- ---------- ---------- ----------
    // text file

    // Whether the bytes are valid UTF-8 (no overlong form, no surrogate, nothing above U+10FFFF).
    static bool __is_valid_utf8(const unsigned char * p, size_t n)
    {
        size_t k = 0;
        while (k < n)
        {
            unsigned c = p[k];
            size_t extra;
            unsigned min;
            if (c < 0x80)           { k++; continue; }
            else if (c >= 0xF0 && c < 0xF5) { extra = 3; c &= 0x07; min = 0x10000; }
            else if (c >= 0xE0 && c < 0xF0) { extra = 2; c &= 0x0F; min = 0x800; }
            else if (c >= 0xC2 && c < 0xE0) { extra = 1; c &= 0x1F; min = 0x80; }
            else return false;

            if (k + extra >= n)
                return false;

            for (size_t e = 1; e <= extra; e++)
            {
                if ((p[k + e] & 0xC0) != 0x80)
                    return false;

                c = (c << 6) | (p[k + e] & 0x3F);
            }

            if (c < min || c > 0x10FFFF || (c >= 0xD800 && c <= 0xDFFF))
                return false;

            k += extra + 1;
        }

        return true;
    }

    // Reads all text from a text file. The encoding is told by the byte order mark: UTF-8 (EF BB BF), UTF-16 (FF FE little endian, FE FF big endian) or UTF-32 (FF FE 00 00,
    // 00 00 FE FF); a file without one is UTF-8. A character that is not in the basic plane is a character of the host (a pair of surrogates when it is 16 bits).
    // info (when it is given) tells the encoding that was used, and whether the bytes of a UTF-8 text were not valid UTF-8 (they are the replacement character U+FFFD then).
    string_t read_all_text(const path_t & file, text_info_t * info)
    {
        // The file is read as a text (on Windows CRLF is LF): the source codes are read so.
        bytes_t bytes = __read_all<__bifstream_t, byte_t>(file);

        const unsigned char * p = (const unsigned char *)bytes.c_str();
        size_t length = bytes.length();

        text_info_t local;
        text_info_t & result = info != nullptr ? *info : local;
        result = text_info_t();

        auto word = [&](size_t at, bool big) -> uint32_t {
            return big ? (uint32_t)((p[at] << 8) | p[at + 1]) : (uint32_t)((p[at + 1] << 8) | p[at]);
        };

        if (length >= 4 && p[0] == 0xFF && p[1] == 0xFE && p[2] == 0 && p[3] == 0)
        {
            result.encoding = "utf-32le";
            result.bom = true;
            ustring_t text;
            for (size_t k = 4; k + 3 < length; k += 4)
            {
                uint32_t c = (uint32_t)p[k] | ((uint32_t)p[k + 1] << 8) | ((uint32_t)p[k + 2] << 16) | ((uint32_t)p[k + 3] << 24);
                if (c >= 0x10000 && c <= 0x10FFFF) { c -= 0x10000; text.push_back((rt_char_t)(0xD800 + (c >> 10))); text.push_back((rt_char_t)(0xDC00 + (c & 0x3FF))); }
                else text.push_back((rt_char_t)(c > 0x10FFFF ? 0xFFFD : c));
            }

            return to_host_string(text);
        }

        if (length >= 4 && p[0] == 0 && p[1] == 0 && p[2] == 0xFE && p[3] == 0xFF)
        {
            result.encoding = "utf-32be";
            result.bom = true;
            ustring_t text;
            for (size_t k = 4; k + 3 < length; k += 4)
            {
                uint32_t c = ((uint32_t)p[k] << 24) | ((uint32_t)p[k + 1] << 16) | ((uint32_t)p[k + 2] << 8) | (uint32_t)p[k + 3];
                if (c >= 0x10000 && c <= 0x10FFFF) { c -= 0x10000; text.push_back((rt_char_t)(0xD800 + (c >> 10))); text.push_back((rt_char_t)(0xDC00 + (c & 0x3FF))); }
                else text.push_back((rt_char_t)(c > 0x10FFFF ? 0xFFFD : c));
            }

            return to_host_string(text);
        }

        if (length >= 2 && ((p[0] == 0xFF && p[1] == 0xFE) || (p[0] == 0xFE && p[1] == 0xFF)))
        {
            bool big = p[0] == 0xFE;
            result.encoding = big ? "utf-16be" : "utf-16le";
            result.bom = true;
            ustring_t text;
            for (size_t k = 2; k + 1 < length; k += 2)
                text.push_back((rt_char_t)word(k, big));

            return to_host_string(text);
        }

        result.encoding = "utf-8";
        if (length >= 3 && p[0] == 0xEF && p[1] == 0xBB && p[2] == 0xBF)
        {
            result.bom = true;
            p += 3;
            length -= 3;
        }

        result.invalid = !__is_valid_utf8(p, length);
        return to_host_string(utf8_to_ustring((const char *)p, length));
    }

    // Writes text to a file: UTF-8.
    void write_all_text(const path_t & file, const char_t * s, size_t length)
    {
        _A(s != nullptr);

        std::string bytes = ustring_to_utf8(to_ustring(s, length == __empty_length? __len(s) : length));
        __write_all<__bofstream_t>(file, (const byte_t *)bytes.c_str(), bytes.length(), std::ios_base::trunc);
    }

    // Writes text to a file.
    void write_all_text(const path_t & file, const string_t & s)
    {
        write_all_text(file, s.c_str(), s.length());
    }

    // Appends text to the end of the file.
    void append_all_text(const path_t & file, const char_t * s, size_t length)
    {
        _A(s != nullptr);

        std::string bytes = ustring_to_utf8(to_ustring(s, length == __empty_length? __len(s) : length));
        __write_all<__bofstream_t>(file, (const byte_t *)bytes.c_str(), bytes.length(), std::ios_base::app);
    }

    // Appends text to the end of the file.
    void append_all_text(const path_t & file, const string_t & s)
    {
        append_all_text(file, s.c_str(), s.length());
    }

    //-------- ---------- ---------- ---------- ----------
    // binary file

    // Reads all bytes from a file.
    bytes_t read_all_bytes(const path_t & file)
    {
        // Binary: no byte is changed (on Windows the byte 0x1A ends a text, and CRLF is LF).
        return __read_all<__bifstream_t, byte_t>(file, std::ios_base::in | std::ios_base::binary);
    }

    // Writes bytes to a file.
    void write_all_bytes(const path_t & file, const byte_t * bytes, size_t length)
    {
        _A(bytes != nullptr);
        __write_all<__bofstream_t>(file, bytes, length, std::ios_base::trunc);
    }

    // Writes bytes to a file.
    void write_all_bytes(const path_t & file, const bytes_t & bytes)
    {
        write_all_bytes(file, bytes.c_str(), bytes.length());
    }

    // Appends bytes to the end of the file.
    void append_all_bytes(const path_t & file, const byte_t * bytes, size_t length)
    {
        _A(bytes != nullptr);
        __write_all<__cofstream_t>(file, bytes, length, std::ios_base::app);
    }

    // Append bytes to the end of the file.
    void append_all_bytes(const path_t & file, const bytes_t & bytes)
    {
        append_all_bytes(file, bytes.c_str(), bytes.length());
    }

    ////////// ////////// ////////// ////////// //////////

    // Converts char string to wchar_t string.
    X_INLINE string_t __to_string_t(const std::basic_string<char> & s)
    {
        return string_convert<char, char_t>(s);
    }

    // Returns file name of the path.
    string_t filename(const path_t & path)
    {
        return path.filename().wstring();
    }

    // Returns file extension of the path.
    string_t fileext(const path_t & path)
    {
        auto s = path.extension().wstring();
        if (s.length() == 0)
            return _T("");
        
        const char_t * start = s.c_str(), * end = start + s.length();
        if (s[0] == '.')
            start++;

        return string_t(start, end);
    }

    // Returns parent path of the path.
    string_t parent(const path_t & path)
    {
        return path.parent_path().wstring();
    }

    // Returns path that deleted file name.
    string_t truncate_fileext(const path_t & path)
    {
        auto s = path.wstring();
        auto ext = path.extension().wstring();

        size_t len = s.length();
        if (s.length() > 0)
            len -= ext.length();

        const char_t * start = s.c_str(), * end = start + len;
        return string_t(start, end);
    }

    // Returns true if the p_start has the specified prefix.
    template<size_t _size>
    bool __pre_with(const char_t * p_start, const char_t * p, const char_t (&prefix)[_size])
    {
        const size_t size = _size - 1;
        if (p - p_start + 1 < size)
            return false;

        const char_t * s = p - size + 1;
        if (s <= p_start || *(s - 1) == _T('/'))
            return al::starts_with(s, prefix);

        return false;
    }

    bool __jmp_relative(const char_t * p_start, const char_t * & p)
    {
        if (__pre_with(p_start, p - 1, _T(".")))             // ./
        {
            p -= 2;
            if (p >= p_start && *p == _T('/'))
                __jmp_relative(p_start, p);

            return true;
        }

        if (__pre_with(p_start, p - 1, _T("..")))
        {
            p -= 3;
            if (p >= p_start)
            {
                if (*p == _T('/'))
                    __jmp_relative(p_start, p);
            }
            else
                throw _EC(format_error);

            for (p--; p >= p_start; p--)
            {
                if (*p == _T('/'))
                    break;
            }

            return true;
        }

        return false;
    }

    // Make absolute for the path, Deleted . / .. sections.
    void __make_absolute(const char_t * p_start, const char_t * & p, char_t * & out)
    {
        *out-- = _T('\0');
        __jmp_relative(p_start, p);

        if (*p == _T('\0') || *p == _T('/'))
            p--;

        while (p >= p_start)
        {
            if (*p == _T('/'))
            {
                while (__jmp_relative(p_start, p))
                {
                    if (p < p_start || *p != _T('/'))
                        break;
                }

                if (p >= p_start)
                    *out-- = *p--;
            }
            else
            {
                *out-- = *p--;
            }
        }
    }

    // Make absolute for the path, Deleted . / .. sections.
    path_t make_absolute(const path_t & path)
    {
        string_t s = path.wstring();
        size_t length = s.length();

        char_t ss[length + 1];
        char_t * out = ss + length;

        const char_t * p_start = s.c_str(), * p = p_start + length;
        __make_absolute(p_start, p, out);

        return path_t(string_t(out + 1));
    }

    // Returns absolution for the relatived by relative
    path_t absolute(const path_t & path, const path_t & relative)
    {
        return make_absolute(__bf::absolute(path, relative));
    }

    ////////// ////////// ////////// ////////// //////////

    // Options for walk files / directories.
    X_ENUM_INFO(each_path_option_t)

        // Walk all files
        X_C(files,          _T("files"))

        // Walk all directories
        X_C(directories,    _T("directories"))

        // Walk directories first.
        X_C(recurve,        _T("recurve"))

    X_ENUM_INFO_END

    //-------- ---------- ---------- ---------- ----------

    // Returns all file / directories in the path.
    std::vector<path_t> __all_paths(const path_t & path, const char_t * filter,
                                                    each_path_option_t options)
    {
        typedef each_path_option_t option_t;

        std::vector<path_t> paths;
        each(path, 
            [&paths](auto & it) { return paths.push_back(it.path()), true; },
            filter, options
        );

        return std::move(paths);
    }

    // Returns all directories.
    std::vector<path_t> all_directories(const path_t & path, const char_t * filter)
    {
        return __all_paths(path, filter, each_path_option_t::directories);
    }

    // Returns all files.
    std::vector<path_t> all_files(const path_t & path, const char_t * filter)
    {
        return __all_paths(path, filter, each_path_option_t::files);
    }

    // Split path to directory and filter.
    // Returns true if the path contains filters.
    bool split_path_filter(const path_t & path, path_t & out_dir, string_t & out_filter)
    {
        string_t spath = to_str(path);
        auto index = string_t::npos;
        for (auto k = spath.size(); k > 0 && index == string_t::npos; k--)
        {
            if (os::is_path_separator(spath[k - 1]))
                index = k - 1;
        }

        auto npos = string_t::npos;
        if (index == npos || spath.find_first_of(_T("?*"), index + 1) == npos)
            return false;

        out_dir = path_t(spath.substr(0, index));
        out_filter = spath.substr(index + 1);        

        return true;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::lib

