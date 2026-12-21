
#include <os_crash.h>

// Linux: not made yet (untested here): no dump is written; the system's core files stay as they are.

namespace X_ROOT_NS::os {

    void install_crash_handler(const std::string &, const std::string &) { }

    std::string crash_directory() { return std::string(); }

    std::vector<crash_entry_t> list_crashes() { return std::vector<crash_entry_t>(); }

}
