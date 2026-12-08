
#include <os_socket.h>

#include <cerrno>

namespace X_ROOT_NS::os::net {

    // Starts the library of sockets: nothing to start.
    void start()
    {
    }

    // The code of the last error.
    int last_error()
    {
        return errno;
    }

    // Closes a socket.
    void close_socket(socket_t socket)
    {
        close(socket);
    }

    // Makes a socket not wait.
    void set_non_blocking(socket_t socket)
    {
        fcntl(socket, F_SETFL, fcntl(socket, F_GETFL, 0) | O_NONBLOCK);
    }

    // Waits for the sockets.
    int poll(poll_fd_t * entries, int count, int timeout)
    {
        return ::poll(entries, (nfds_t)count, timeout);
    }

    // The argument of shutdown.
    int shutdown_mode(int how)
    {
        return how == 0? SHUT_RD : how == 1? SHUT_WR : SHUT_RDWR;
    }

    // What an error of the system means.
    error_kind_t error_kind(int e)
    {
        if (e == EWOULDBLOCK || e == EAGAIN || e == EINPROGRESS || e == EALREADY)
            return error_kind_t::would_block;

        if (e == ECONNREFUSED)
            return error_kind_t::refused;

        if (e == EADDRINUSE)
            return error_kind_t::in_use;

        if (e == ETIMEDOUT)
            return error_kind_t::timed_out;

        if (e == ECONNRESET || e == ECONNABORTED || e == ENOTCONN || e == EPIPE || e == ENETRESET || e == EBADF)
            return error_kind_t::reset;

        return error_kind_t::other;
    }

}   // namespace X_ROOT_NS::os::net
