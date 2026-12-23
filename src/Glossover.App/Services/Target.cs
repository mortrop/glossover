using Glossover.Core.Imaging;
using Glossover.Windows;

namespace Glossover.App.Services;

/// <summary>What the user chose to translate.</summary>
/// <param name="Area">Its place in physical pixels.</param>
/// <param name="Window">The window to follow, or null for a fixed place on the screen.</param>
public sealed record Target(PixelRect Area, DesktopWindow? Window = null);
