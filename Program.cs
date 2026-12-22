using System.Diagnostics;

HashSet<string> _processedTargets = [];

if (args.Length == 0)
{
    const string exampleMakefile =
    """
        build:
             dotnet build Example/Example.csproj
        test: build
             dotnet test Example/Example.csproj
    """;

    await using var file = File.Create("makefile");
    await using var sw = new StreamWriter(file);
    await sw.WriteAsync(exampleMakefile);
}
else
{
    Console.WriteLine("Ran with cmd line args");
}

const string targetFromCommandLineArgs = "test";

var chunks = await MakefileParser.ReadChunks("makefile");

var target = MakefileParser.BuildRootTarget(targetFromCommandLineArgs, chunks);
var exitCode = await ProcessTarget(target) ? 0 : 1;
Console.WriteLine($"Exit code: {exitCode}");
return exitCode;

async Task<bool> ProcessTarget(Target target)
{
    if (_processedTargets.Contains(target.Name))
    {
        return true;
    }

    foreach (var dependency in target.Dependencies)
    {
        if (!await ProcessTarget(dependency))
        {
            return false;
        }

        _processedTargets.Add(dependency.Name);
    }

    foreach (var action in target.Actions)
    {
        var psi = PrepareProcess(action);
        if (psi is null)
        {
            return false;
        }

        using var process = Process.Start(psi);

        if (process is not null)
        {
            await process.WaitForExitAsync();
            if (process.ExitCode != 0)
            {
                return false;
            }
        }
    }

    _processedTargets.Add(target.Name);
    return true;
}

ProcessStartInfo? PrepareProcess(string action)
{
    var psi = new ProcessStartInfo
    {
        UseShellExecute = false,
    };

    var firstSpaceIdx = action.IndexOf(' ');
    if (firstSpaceIdx == -1)
    {
        return null;
    }

    // Первое слово до пробела - название процесса.
    var processName = action[..firstSpaceIdx];

    // Последующие символы - аргументы запуска.
    var args = action[firstSpaceIdx..].Trim();

    psi.FileName = processName;
    psi.Arguments = args;

    return psi;
}
