#ifndef __APRIL_PARSER_H__
#define __APRIL_PARSER_H__

#include <boost/property_tree/ptree.hpp>
#include <boost/property_tree/xml_parser.hpp>
#include <boost/typeof/typeof.hpp> 

namespace X_ROOT_NS::modules::april {

    namespace
    {
        using namespace boost::property_tree;
    }

    typedef wptree __ptree_t;
    typedef std::basic_istream<typename __ptree_t::key_type::value_type> __ptree_stream_t;

    ////////// ////////// ////////// ////////// /////////

    class parser_t : public object_t
    {
    public:
        void parse(__ptree_stream_t & stream);
        void parse(const lib::path_t & path);

        __ptree_t & root();

        X_TO_STRING_IMPL(_T("parser_t"))

    protected:
        virtual void on_parse(__ptree_stream_t & stream, __ptree_t & ptree) = 0;

    private:
        __ptree_t   __ptree;
    };

    ////////// ////////// ////////// ////////// /////////

    class xml_parser_t : public parser_t
    {
        typedef parser_t __super_t;

    public:
        using __super_t::__super_t;

        virtual void on_parse(__ptree_stream_t & stream, __ptree_t & root) override;

        X_TO_STRING_IMPL(_T("xml_parser_t"))
    };

    ////////// ////////// ////////// ////////// /////////

    class config_t : public object_t
    {
    public:
        void read(memory_t * memory, __ptree_t & root, const lib::path_t & relative_path);

        string_t name;

        X_TO_STRING_IMPL(_T("config_t"))

    protected:
        virtual void on_read(memory_t * memory, __ptree_t & root,
                                                const lib::path_t & relative_path) = 0;
    };

    ////////// ////////// ////////// ////////// /////////
    // solution_config_t

    class project_config_t;

    // <configuration>: a set of the settings of a build (see docs/debugging.md). A solution has all of them; a project only says `doc` and `defines` (for the
    // configurations of the solution that has the name).
    struct configuration_config_t
    {
        string_t                name;
        string_t                base;               // The configuration that this one changes (empty: the built-in one of the same name, else none).
        int                     optimize = -1;      // -1: not said.
        string_t                debug;              // none, embed, file; empty: not said.
        string_t                doc;                // none, embed, xml; empty: not said.
        std::vector<string_t>   defines;
    };

    class solution_config_t : public config_t
    {
        typedef config_t __super_t;

    public:
        using __super_t::__super_t;

        std::vector<project_config_t *> projects;

        // <configurations><configuration name="Debug"><optimize>0</optimize><debug>embed</debug><defines>DEBUG;TRACE</defines></configuration></configurations>
        // <default-configuration>Debug</default-configuration>
        std::vector<configuration_config_t> configurations;
        string_t default_configuration;

        X_TO_STRING_IMPL(_T("solution_config_t"))

    protected:
        virtual void on_read(memory_t * memory, __ptree_t & root,
                                                const lib::path_t & relative_path) override;
    };

    ////////// ////////// ////////// ////////// /////////
    // project_config_t

    class file_config_t;

    // <resource>: files that are embedded in the assembly of the project.
    struct resource_config_t
    {
        lib::path_t path;       // The path of the file, or of the files (a wildcard).
        string_t    name;       // The name that Resource.GetBytes takes (only for a path of one file).
        lib::path_t base;       // The directory of the project: the names are made from the paths that are under it.
    };

    // The kind of the program that a project makes: a console application (default), a program that has windows (no console is opened when it runs native), a
    // library (it has no entry point).
    enum class project_type_t { console, forms, library };

    class project_config_t : public config_t
    {
        typedef config_t __super_t;

    public:
        using __super_t::__super_t;

        std::vector<file_config_t *> files;

        // The file of the project (empty for a project that the solution has inside).
        lib::path_t path;

        // <resources><resource><path>data/*.bin</path><name>MyApp.data</name></resource></resources>
        std::vector<resource_config_t> resources;

        // <doc>embed</doc>: what is written of the documents (none, embed, xml; the option --doc of the command line replaces it). <docs><doc><lang>zh</lang>
        // <path>docs/zh.xml</path></doc></docs>: the files of the translations of the documents of the project.
        string_t doc_mode;
        std::vector<std::pair<string_t, lib::path_t>> doc_files;

        // <configurations><configuration name="Release"><doc>xml</doc><defines>X</defines></configuration></configurations>: only doc and defines.
        std::vector<configuration_config_t> configurations;

        // <languages><language>c</language></languages>: the languages that all the files of the project have, besides cs (`using language`
        // of the project); a file adds its own with `using language x;` at its head.
        std::vector<string_t> languages;

        // <packages><package><name>modern</name><language>System.Compiler.Languages.Patterns</language>...</package></packages>: packages of languages
        // that the project defines: `using language modern;` (and <language>modern</language>) are the languages of the members. A member is the full name
        // of a language, or the name of another package.
        std::vector<std::pair<string_t, std::vector<string_t>>> packages;

        // <usings><using>System.Collections</using></usings>: the namespaces that all the files of the project use (without `using` in them).
        std::vector<string_t> usings;

        // <imports><import>System.Drawing</import></imports>: the assemblies that all the files of the project import (without `import` in them).
        std::vector<string_t> imports;

        // <type>console|forms|library</type>
        project_type_t type = project_type_t::console;

        // <nullable>enable</nullable>: the null states of the references are analyzed.
        bool nullable = false;

        // <defines><define>DEBUG</define></defines>: the symbols that are defined for the files of the project.
        std::vector<string_t> defines;

        X_TO_STRING_IMPL(_T("project_config_t"))

    protected:
        virtual void on_read(memory_t * memory, __ptree_t & root,
                                                const lib::path_t & relative_path) override;
    };

    ////////// ////////// ////////// ////////// /////////
    // file_config_t

    class file_config_t : public config_t
    {
        typedef config_t __super_t;

    public:
        using __super_t::__super_t;

        file_config_t(const lib::path_t & path) : path(path) { }

        lib::path_t path;

        X_TO_STRING_IMPL(_T("file_config_t"))

    protected:
        virtual void on_read(memory_t * memory, __ptree_t & root,
                                                const lib::path_t & relative_path) override;
    };

    ////////// ////////// ////////// ////////// /////////

    config_t * parse_config(memory_t * memory, const lib::path_t & path);
    solution_config_t * parse_solution(memory_t * memory, const lib::path_t & path);
    project_config_t * parse_project(memory_t * memory, const lib::path_t & path);

    ////////// ////////// ////////// ////////// /////////

}   // X_ROOT_NS::modules::april

#endif  // __APRIL_PARSER_H__
