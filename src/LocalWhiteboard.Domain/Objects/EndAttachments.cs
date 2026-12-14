namespace LocalWhiteboard.Domain.Objects;

/// <summary>The attachments of the two ends of a line or arrow; a free end has none.</summary>
/// <param name="From">The first end's attachment, or null.</param>
/// <param name="To">The second end's attachment, or null.</param>
public readonly record struct EndAttachments(Attachment? From, Attachment? To)
{
    /// <summary>The attachment of one end.</summary>
    /// <param name="which">The end.</param>
    /// <returns>Its attachment, or null when it is free.</returns>
    public Attachment? At(LineEnd which) => which == LineEnd.Start ? From : To;

    /// <summary>These attachments with one end's changed.</summary>
    /// <param name="which">The end.</param>
    /// <param name="attachment">What it is attached to now, or null to free it.</param>
    /// <returns>The attachments.</returns>
    public EndAttachments With(LineEnd which, Attachment? attachment) =>
        which == LineEnd.Start ? this with { From = attachment } : this with { To = attachment };

    /// <summary>The attachments a copy of the line has, among the copies made with it.</summary>
    /// <param name="copyIds">The id of each copy, by the id of its original.</param>
    /// <returns>Each end attached to the copy of its object, or free when its object was not copied.</returns>
    public EndAttachments AmongCopies(IReadOnlyDictionary<Guid, Guid> copyIds)
    {
        ArgumentNullException.ThrowIfNull(copyIds);
        return new(Among(From, copyIds), Among(To, copyIds));
    }

    private static Attachment? Among(Attachment? attachment, IReadOnlyDictionary<Guid, Guid> copyIds) =>
        attachment is { } end && copyIds.TryGetValue(end.ObjectId, out var copyId) ? end with { ObjectId = copyId } : null;
}
