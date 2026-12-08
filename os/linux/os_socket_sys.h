#ifndef __OS_SOCKET_SYS_H__
#define __OS_SOCKET_SYS_H__

// The system headers of the sockets (POSIX: BSD sockets) and the types of the platform that the
// interface of os_socket.h uses. Included by os_socket.h only.

#include <arpa/inet.h>
#include <fcntl.h>
#include <netdb.h>
#include <netinet/in.h>
#include <netinet/tcp.h>
#include <poll.h>
#include <sys/socket.h>
#include <unistd.h>

namespace X_ROOT_NS::os::net {

    // The socket, the value of a socket that is not one, and the entry of the poll.
    typedef int             socket_t;
    typedef struct pollfd   poll_fd_t;

    const socket_t          invalid_socket = -1;

}   // namespace X_ROOT_NS::os::net

#endif // __OS_SOCKET_SYS_H__
