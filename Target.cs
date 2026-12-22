public readonly record struct Target
{
    public string Name { get; init; }

    public ICollection<Target> Dependencies { get; init; }

    public ICollection<string> Actions { get; init; }
}