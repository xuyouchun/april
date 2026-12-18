#ifndef __APRIL_HELP_CLI_H__
#define __APRIL_HELP_CLI_H__

#include <ostream>
#include <string>
#include <vector>

// The help of the command line: one table that tells the commands, their actions (`lang list`, `dump xil`, `cache clean`) and the options of each action, and the pages that
// are made from it: `april <command> -h` (what the command has: its actions, which options each of them takes, then the options once), `april <command> <action> -h`
// (the details of one action: the usage, the text, its options, the examples). The parser of the options is made from the same table, and the options that an action does
// not take are told as mistakes. The text is ASCII (std::string).

namespace X_ROOT_NS::modules::april {

    // An option. `kind` is 'f' (a flag), 's' (a string) or 'i' (an integer); `value` is how the value is written in the help; `owner` (null: any command) makes the entry
    // the text of the option for that command only.
    struct help_option_t
    {
        const char *    name;
        char            short_name;
        char            kind;
        const char *    value;
        const char *    def;
        const char *    owner;
        const char *    text;
    };

    // The option `name` as the command `command` has it (null: there is none).
    const help_option_t * april_help_option(const std::string & name, const std::string & command);

    // The options that the command has in any of its actions (the names, in the order of the table); the action "" is the command without actions.
    std::vector<std::string> april_help_command_options(const std::string & command);

    // Whether the command has the action (an action that the table does not know, as the `dump` of the tests, is not one).
    bool april_help_has_action(const std::string & command, const std::string & action);

    // The names of the actions of the command (empty: the command has none).
    std::vector<std::string> april_help_actions(const std::string & command);

    // Whether the option is taken by the action (a command without actions: the action is empty).
    bool april_help_takes(const std::string & command, const std::string & action, const std::string & option);

    // The mistake of an option that the action does not take: "--section is for document" (empty: the option is taken).
    std::string april_help_option_error(const std::string & command, const std::string & action, const std::string & option);

    // Whether the table has the command.
    bool april_help_has_command(const std::string & command);

    // Writes the page of the command (action empty), or of one of its actions.
    void april_help_show(std::ostream & out, const std::string & command, const std::string & action);

}   // namespace X_ROOT_NS::modules::april

#endif  // __APRIL_HELP_CLI_H__
