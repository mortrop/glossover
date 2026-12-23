using Glossover.Core.Imaging;

namespace Glossover.Core.Text;

/// <summary>Finds text in a picture. Calls block, so run them on a background thread.</summary>
public interface ITextReader : IDisposable
{
    IReadOnlyList<TextLine> Read(ImageFrame frame, CancellationToken cancellationToken = default);
}
