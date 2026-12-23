public sealed record Target
{
    public required string Name { get; init; }

    public required ICollection<Target> Dependencies { get; init; }

    public required ICollection<string> Actions { get; init; }
}