using Glossover.Core.Input;

namespace Glossover.Linux.Shortcuts;

/// <summary>A combination of keys that gives a command to the app.</summary>
/// <param name="Modifiers">Keys to hold.</param>
/// <param name="Key">The main key.</param>
/// <param name="Name">Shown in the settings of the desktop.</param>
/// <param name="Command">One of <see cref="AppCommand"/>.</param>
public sealed record DesktopShortcut(HotkeyModifiers Modifiers, HotkeyKey Key, string Name, string Command);

/// <summary>
/// Shortcuts that work in every window. Usually they are in the settings of the desktop, where the
/// user can also see them. Every desktop has its own way.
/// </summary>
public interface IDesktopShortcuts
{
    /// <summary>
    /// Whether the user decides about them. False when they change nothing in the desktop, so there
    /// is nothing to agree to.
    /// </summary>
    bool IsOptional { get; }

    /// <summary>Whether the user has let the app add its shortcuts.</summary>
    bool AreAdded { get; }

    /// <summary>Whether the keys already do something else.</summary>
    bool IsTaken(HotkeyModifiers modifiers, HotkeyKey key);

    /// <summary>
    /// Replaces the shortcuts of this app and leaves all others as they are. Returns false when it
    /// is not possible.
    /// </summary>
    bool Set(IReadOnlyCollection<DesktopShortcut> shortcuts);
}
