using System.Net.Sockets;
using System.Text;

namespace Glossover.Linux;

/// <summary>
/// Lets a second copy of the app pass its command to the one that already runs. This is how
/// shortcuts of the desktop work, because they can only start a program.
/// </summary>
public sealed class CommandSocket : IDisposable
{
    private const int LongestCommand = 100;
    private static readonly TimeSpan ReadTime = TimeSpan.FromSeconds(1);

    private readonly Socket _socket;
    private readonly string _path;

    private CommandSocket(Socket socket, string path) => (_socket, _path) = (socket, path);

    /// <summary>Raised on any thread.</summary>
    public event Action<string>? Received;

    /// <summary>Sends a command to the copy that already runs. Returns false when there is none.</summary>
    public static bool TrySend(string command, string? path = null)
    {
        using var socket = NewSocket();
        try
        {
            socket.Connect(new UnixDomainSocketEndPoint(path ?? DefaultPath));
            socket.Send(Encoding.UTF8.GetBytes(command));
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    /// <summary>Starts to wait for commands of other copies.</summary>
    /// <exception cref="SocketException">Another copy has started at the same moment.</exception>
    public static CommandSocket Open(string? path = null)
    {
        path ??= DefaultPath;

        // Nobody answers, so it was left by a copy that did not close properly
        File.Delete(path);
        var socket = NewSocket();
        try
        {
            socket.Bind(new UnixDomainSocketEndPoint(path));
            socket.Listen();
        }
        catch (SocketException)
        {
            socket.Dispose();
            throw;
        }

        return new CommandSocket(socket, path);
    }

    /// <summary>Has to be called once, after <see cref="Received"/> is connected.</summary>
    public async void Start()
    {
        var buffer = new byte[LongestCommand];
        while (true)
        {
            try
            {
                using var other = await _socket.AcceptAsync();
                using var tooLong = new CancellationTokenSource(ReadTime);
                var length = await other.ReceiveAsync(buffer, tooLong.Token);
                Received?.Invoke(Encoding.UTF8.GetString(buffer, 0, length));
            }
            catch (OperationCanceledException)
            {
            }
            catch (SocketException e) when (e.SocketErrorCode != SocketError.OperationAborted)
            {
            }
            catch (Exception e) when (e is SocketException or ObjectDisposedException)
            {
                return;
            }
        }
    }

    public void Dispose()
    {
        _socket.Dispose();
        File.Delete(_path);
    }

    // Only the user can write to this folder
    private static string DefaultPath => Path.Combine(
        Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR") ?? Path.GetTempPath(), "glossover.sock");

    private static Socket NewSocket() => new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
}
