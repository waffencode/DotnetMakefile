using System.Text;

public static class MakefileParser
{
    public static async Task<Dictionary<string, string>> ReadChunks(string path)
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
            if (semicolonIdx > -1 && line.Length > 0 && !char.IsWhiteSpace(line[0]))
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

    public static Target BuildRootTarget(string targetName, Dictionary<string, string> chunks)
    {
        var rootTargetChunk = chunks[targetName];

        var dependenciesNames = GetDependenciesNamesFromChunk(rootTargetChunk);

        var root = new Target
        {
            Name = targetName,
            Dependencies = [.. dependenciesNames.Select(name => BuildTargetFromChunk(chunks[name], chunks))],
            Actions = GetActionsFromChunk(rootTargetChunk),
        };

        return root;
    }

    private static Target BuildTargetFromChunk(string chunk, Dictionary<string, string> chunks)
    {
        var dependenciesNames = GetDependenciesNamesFromChunk(chunk);

        var root = new Target
        {
            Name = GetTargetNameFromChunk(chunk),
            Dependencies = [.. dependenciesNames.Select(name => BuildTargetFromChunk(chunks[name], chunks))],
            Actions = GetActionsFromChunk(chunk),
        };

        return root;
    }

    private static string GetTargetNameFromChunk(string chunk)
    {
        var semicolonIdx = chunk.IndexOf(':');
        if (semicolonIdx > -1)
        {
            return chunk[..semicolonIdx];
        }
        else
        {
            return string.Empty;
        }
    }

    private static List<string> GetDependenciesNamesFromChunk(string chunk)
    {
        var semicolonIdx = chunk.IndexOf(':');
        var newlineIdx = chunk.IndexOf('\n');
        if (semicolonIdx > -1)
        {
            semicolonIdx++;
            if (newlineIdx - semicolonIdx == 1)
            {
                return [];
            }
            return [.. chunk[semicolonIdx..newlineIdx].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim())];
        }
        else
        {
            return [];
        }
    }

    private static List<string> GetActionsFromChunk(string chunk)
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
}
