namespace LocalWhiteboard.Domain.Document;

/// <summary>Several objects or groups joined so they are picked and acted on as one.</summary>
/// <param name="Id">The group's id, which it keeps until it is ungrouped.</param>
/// <param name="MemberIds">The ids of its members, objects or groups, in stacking order.</param>
public sealed record Group(Guid Id, IReadOnlyList<Guid> MemberIds);
