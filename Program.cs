using System.Diagnostics;

if (args.Length == 0)
{
    const string exampleMakefile = """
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

const string targetFromCommandLineArgs = "build";

var chunks = await MakefileParser.ReadChunks("makefile");

var target = MakefileParser.BuildRootTarget(targetFromCommandLineArgs, chunks);
await ProcessTarget(target);

async Task<bool> ProcessTarget(Target target)
{
    foreach (var dependency in target.Dependencies)
    {
        if (!await ProcessTarget(dependency))
        {
            return false;
        }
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

    return true;
}

ProcessStartInfo? PrepareProcess(string action)
{
    var psi = new ProcessStartInfo
    {
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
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
