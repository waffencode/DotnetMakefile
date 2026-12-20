using System.Diagnostics;
using System.Text;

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

var chunks = await ReadChunks("makefile");

var target = await BuildRootTarget(targetFromCommandLineArgs, chunks);
await ProcessTarget(target);

async Task<Dictionary<string, string>> ReadChunks(string path)
{
    var chunks = new Dictionary<string, string>();

    await using var file = File.OpenRead(path);
    using var sr = new StreamReader(file);

    var currentChunkSb = new StringBuilder();
    var currentTargetName = string.Empty;

    while (await sr.ReadLineAsync() is { } line)
    {
        var semicolonIdx = line.IndexOf(':');

        // это задача и её зависимости - начинаем новый чанк
        if (semicolonIdx > -1 && !line.Contains('\t'))
        {
            // добавляем в индекс текущий чанк
            if (currentChunkSb.Length > 0)
            {
                chunks[currentTargetName] = currentChunkSb.ToString();
            }

            currentChunkSb = new StringBuilder();
            currentTargetName = line[..semicolonIdx];
            currentChunkSb.AppendLine(line);
        }

        // это действия в рамках данной задачи
        else
        {
            currentChunkSb.AppendLine(line);
        }
    }

    if (currentChunkSb.Length > 0)
    {
        chunks[currentTargetName] = currentChunkSb.ToString();
    }

    return chunks;
}

async Task<Target> BuildRootTarget(string targetName, Dictionary<string, string> chunks)
{
    var rootTargetChunk = chunks[targetName];

    // обойти дерево в ширину?
    // т.к. в норме цепочка зависимостей должна составлять дерево
    var root = new Target
    {
        Name = targetName,
        Actions = GetActionsFromChunk(rootTargetChunk),
    };

    return root;
}

List<string> GetActionsFromChunk(string chunk)
{
    var firstNewlineIdx = chunk.IndexOf('\n');
    if (firstNewlineIdx > -1)
    {
        return [.. chunk[firstNewlineIdx..].Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim())];
    }
    else
    {
        return [];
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

public readonly record struct Target
{
    public string Name { get; init; }

    public ICollection<Target> Dependencies { get; init; }

    public ICollection<string> Actions { get; init; }
}