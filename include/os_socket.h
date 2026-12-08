#ifndef __OS_SOCKET_H__
#define __OS_SOCKET_H__

// The sockets (Winsock, BSD sockets). The calls that are the same on the platforms (socket, connect,
// recv, send, ...) are made by the code that includes this header, with the names of the system that
// <os_socket_sys.h> (of os/<APRIL_OS>) brings in. What is different is here, with the same names.
// Implemented by os/<APRIL_OS>/socket.cpp. See docs/os-layer.md.
//
// The header of the system comes after the headers of april (windows.h defines macros that they use).

#ifndef X_ROOT_NS
#define X_ROOT_NS april
#endif

#include <os_socket_sys.h>

namespace X_ROOT_NS::os::net {

    // Starts the library of sockets (once; the platforms that need nothing do nothing).
    void start();

    // The code of the last error of a call of the sockets, of the calling thread.
    int last_error();

    // Closes a socket.
    void close_socket(socket_t socket);

    // Makes a socket not wait: a call that cannot go on fails with an error of "would block".
    void set_non_blocking(socket_t socket);

    // Waits for the sockets of the entries (poll); the time is in milliseconds, the result the count
    // of entries that have events, or -1.
    int poll(poll_fd_t * entries, int count, int timeout);

    // The argument of shutdown for 0: receive, 1: send, else both.
    int shutdown_mode(int how);

    // What an error of the system means.
    enum class error_kind_t
    {
        would_block,        // not now (also: the connection is being made)
        refused,            // the connection was refused
        in_use,             // the address is in use
        timed_out,
        reset,              // the connection was reset or closed, or it is not one
        other,
    };

    error_kind_t error_kind(int error);

}   // namespace X_ROOT_NS::os::net

#endif // __OS_SOCKET_H__
