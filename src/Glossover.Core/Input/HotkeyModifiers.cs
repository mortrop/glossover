namespace Glossover.Core.Input;

/// <summary>Keys to hold. The values are the ones that Windows uses.</summary>
[Flags]
public enum HotkeyModifiers : uint
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Windows = 8,
}
