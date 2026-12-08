#ifndef __OS_SOCKET_SYS_H__
#define __OS_SOCKET_SYS_H__

// The system headers of the sockets (Windows: Winsock) and the types of the platform that the
// interface of os_socket.h uses. Included by os_socket.h only.

// The headers of the system come after those of april (windows.h defines macros that the others
// use: near, far, interface).
#ifndef _WIN32_WINNT
    #define _WIN32_WINNT 0x0A00
#endif

#ifndef NOMINMAX
    #define NOMINMAX
#endif

#include <winsock2.h>
#include <ws2tcpip.h>

namespace X_ROOT_NS::os::net {

    // The socket, the value of a socket that is not one, and the entry of the poll.
    typedef SOCKET      socket_t;
    typedef WSAPOLLFD   poll_fd_t;

    const socket_t      invalid_socket = INVALID_SOCKET;

}   // namespace X_ROOT_NS::os::net

#endif // __OS_SOCKET_SYS_H__
