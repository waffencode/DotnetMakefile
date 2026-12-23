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

            // Это задача и её зависимости - начинаем новый чанк
            if (semicolonIdx > -1 && line.Length > 0 && !char.IsWhiteSpace(line[0]))
            {
                // Добавляем в индекс текущий чанк
                if (currentChunkSb.Length > 0)
                {
                    chunks[currentTargetName] = currentChunkSb.ToString();
                }

                currentChunkSb = new StringBuilder();
                currentTargetName = line[..semicolonIdx];
                currentChunkSb.AppendLine(line);
            }

            // Это действия в рамках данной задачи.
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
        return BuildTargetFromChunk(GetChunk(targetName, chunks), chunks, []);
    }

    private static Target BuildTargetFromChunk(string chunk, Dictionary<string, string> chunks, HashSet<string> path)
    {
        var name = GetTargetNameFromChunk(chunk);
        // path хранит цепочку зависимостей для обнаружения повторов.
        if (!path.Add(name))
        {
            throw new InvalidOperationException($"Циклическая зависимость у задачи '{name}'.");
        }

        var target = new Target
        {
            Name = name,
            Dependencies = [.. GetDependenciesNamesFromChunk(chunk)
                .Select(dep => BuildTargetFromChunk(GetChunk(dep, chunks), chunks, path))],
            Actions = GetActionsFromChunk(chunk),
        };

        path.Remove(name);
        return target;
    }

    private static string GetChunk(string targetName, Dictionary<string, string> chunks)
    {
        if (!chunks.TryGetValue(targetName, out var chunk))
        {
            throw new InvalidOperationException($"Задача '{targetName}' не найдена в makefile.");
        }

        return chunk;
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
