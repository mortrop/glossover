using Glossover.Core.Imaging;

namespace Glossover.Core.Text;

/// <summary>Finds text in a picture. Calls block, so run them on a background thread.</summary>
public interface ITextReader : IDisposable
{
    /// <param name="frame">The picture.</param>
    /// <param name="isQuick">Take several times less processor time, at the cost of the smallest letters.</param>
    /// <param name="choose">Gets the places of all lines and returns those that should be read.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    IReadOnlyList<TextLine> Read(
        ImageFrame frame,
        bool isQuick = false,
        Func<IReadOnlyList<PixelRect>, List<PixelRect>>? choose = null,
        CancellationToken cancellationToken = default);
}
