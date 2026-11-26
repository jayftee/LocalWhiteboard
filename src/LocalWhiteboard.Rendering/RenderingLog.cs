using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.Rendering;

/// <summary>What Rendering writes to the log (ADR 0010): the failures it drops so that drawing carries on, at Warning.</summary>
internal static partial class RenderingLog
{
    /// <summary>A picture's bytes could not be decoded, so it stays a placeholder and is not tried again.</summary>
    /// <param name="log">The log.</param>
    /// <param name="assetId">The picture's asset.</param>
    /// <param name="failure">What the decoder threw.</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "A picture could not be decoded and is drawn as a placeholder: asset {AssetId}")]
    public static partial void PictureNotDecoded(this ILogger log, string assetId, Exception failure);
}
