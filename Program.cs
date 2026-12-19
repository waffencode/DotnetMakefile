using System.Diagnostics;

if (args.Length == 0)
{
    //Console.WriteLine("Использование: make.exe target");

    const string exampleMakefile = """
        build:
             dotnet build 'C:\Users\waffencode\Documents\Projects\ARMN\RIVS.ASAK.ARMN.sln'
        test: build
             dotnet test 'C:\Users\waffencode\Documents\Projects\ARMN\RIVS.ASAK.ARMN.sln'
    """;

    const string targetFromCommandLineArgs = "build";


    // Идея - читать чанками и добавлять в dictionary с индексацией по названию таргета.

    var target = await BuildRootTarget(targetFromCommandLineArgs);
    await ProcessTarget(target);
}

// no makefile found

// no target with provided name found

async Task<Target> BuildRootTarget(string targetName)
{
    var root = new Target
    {
        Name = targetName,
    }
}

async Task<bool> ProcessTarget(Target target)
{
    foreach (var dependency in target.Dependencies)
    {
        if (!await ProcessTarget(dependency))
        {
            return false;
        }
    }

    // await cmd exec
    foreach (var action in target.Actions)
    {
        var psi = PrepareProcess(action);
        using var process = Process.Start(psi);

        if (process is not null)
        {
            await process.WaitForExitAsync();
        }
    }

}

ProcessStartInfo PrepareProcess(string action)
{
    var psi = new ProcessStartInfo
    {
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
    };

    var args = action.Skip(...);
    psi.Arguments = args;

    return psi;
}

public readonly record struct Target
{
    public string Name { get; init; }

    public ICollection<Target> Dependencies { get; init; }

    public ICollection<string> Actions { get; init; }
}