using Tmds.DBus.Protocol;

namespace Glossover.Linux;

/// <summary>Other programs of the desktop, which answer through D-Bus.</summary>
internal static class SessionBus
{
    public static readonly TimeSpan AnswerTime = TimeSpan.FromSeconds(3);

    /// <summary>Returns null when D-Bus does not work.</summary>
    public static DBusConnection? TryOpen()
    {
        if (DBusAddress.Session is not { } address) return null;
        var bus = new DBusConnection(address);
        try
        {
            bus.ConnectAsync().AsTask().Wait(AnswerTime);
            return bus;
        }
        catch (AggregateException)
        {
            bus.Dispose();
            return null;
        }
    }

    public static bool IsProblem(Exception e) =>
        e is DBusErrorReplyException or DBusConnectionException or TimeoutException or IOException;
}
