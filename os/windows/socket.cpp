
#include <os_socket.h>

#include <mutex>

namespace X_ROOT_NS::os::net {

    // Starts the library of sockets (once).
    void start()
    {
        static std::once_flag once;
        std::call_once(once, [] { WSADATA data; WSAStartup(MAKEWORD(2, 2), &data); });
    }

    // The code of the last error.
    int last_error()
    {
        return WSAGetLastError();
    }

    // Closes a socket.
    void close_socket(socket_t socket)
    {
        closesocket(socket);
    }

    // Makes a socket not wait.
    void set_non_blocking(socket_t socket)
    {
        u_long on = 1;
        ioctlsocket(socket, FIONBIO, &on);
    }

    // Waits for the sockets.
    int poll(poll_fd_t * entries, int count, int timeout)
    {
        return WSAPoll(entries, (ULONG)count, timeout);
    }

    // The argument of shutdown.
    int shutdown_mode(int how)
    {
        return how == 0? SD_RECEIVE : how == 1? SD_SEND : SD_BOTH;
    }

    // What an error of the system means.
    error_kind_t error_kind(int e)
    {
        if (e == WSAEWOULDBLOCK || e == WSAEINPROGRESS || e == WSAEALREADY)
            return error_kind_t::would_block;

        if (e == WSAECONNREFUSED)
            return error_kind_t::refused;

        if (e == WSAEADDRINUSE)
            return error_kind_t::in_use;

        if (e == WSAETIMEDOUT)
            return error_kind_t::timed_out;

        if (e == WSAECONNRESET || e == WSAECONNABORTED || e == WSAENOTCONN || e == WSAESHUTDOWN || e == WSAENETRESET
                || e == WSAENOTSOCK)
        {
            return error_kind_t::reset;
        }

        return error_kind_t::other;
    }

}   // namespace X_ROOT_NS::os::net
