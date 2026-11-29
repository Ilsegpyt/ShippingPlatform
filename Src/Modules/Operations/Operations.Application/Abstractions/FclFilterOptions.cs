namespace Operations.Application.Abstractions;

// Rule / archive dropdown values that exist on FCL operations of one tab (not the master lookups).
public sealed record FclFilterOption(Guid Id, string Name);

public sealed record FclFilterOptionsResult(
    IReadOnlyList<Guid> ClientIds,
    IReadOnlyList<FclFilterOption> Lines,
    IReadOnlyList<FclFilterOption> Ports,
    IReadOnlyList<FclFilterOption> Terminals,
    IReadOnlyList<FclFilterOption> Transporters,
    IReadOnlyList<string> Destinations,
    IReadOnlyList<string> ContainerTypes,
    IReadOnlyList<string> ClearanceTypes,
    IReadOnlyList<string> Customs,
    IReadOnlyList<string> Users);
