namespace Glossover.Core.Input;

/// <summary>Recognizes one press of both sticks on the same controller.</summary>
public sealed class GamepadChord
{
    private bool _isReady;

    public bool Pressed(bool left, bool right)
    {
        // See both sticks released first, including after connecting or enabling the shortcut.
        if (!left && !right) _isReady = true;
        if (!_isReady || !left || !right) return false;
        _isReady = false;
        return true;
    }

    public void Reset() => _isReady = false;
}
