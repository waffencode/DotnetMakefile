using System.Diagnostics;

HashSet<string> _processedTargets = [];

if (args.Length != 1)
{
    Console.Error.WriteLine("Использование: make.exe [Название задачи]");
    return 1;
}

if (!File.Exists("makefile"))
{
    Console.Error.WriteLine("Файл makefile не найден в текущей директории.");
    return 1;
}

var targetFromCommandLineArgs = args[0];
Console.WriteLine($"Будет выполнена задача '{targetFromCommandLineArgs}' из makefile.");

// Считываем содержимое файла и разбиваем на фрагменты, по одному заданию на фрагмент.
var chunks = await MakefileParser.ReadChunks("makefile");

// Собираем объект, содержащий цепочку зависимостей исходной задачи.
Target target;
try
{
    target = MakefileParser.BuildRootTarget(targetFromCommandLineArgs, chunks);
}
// не удалось построить объект задачи - например, найдена циклическая зависимость.
catch (InvalidOperationException ex)
{
    Console.Error.WriteLine($"Ошибка: {ex.Message}");
    return 1;
}

var exitCode = await ProcessTarget(target) ? 0 : 1;
Console.WriteLine(exitCode == 0 ? "Работа программы завершена успешно" : $"Ошибка. Код завершения: {exitCode}");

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

        Console.WriteLine($"{target.Name}:");

        try
        {
            using var process = Process.Start(psi);
            if (process is null)
            {
                Console.Error.WriteLine($"Не удалось запустить команду: {action}");
                return false;
            }

            await process.WaitForExitAsync();
            if (process.ExitCode != 0)
            {
                return false;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Не удалось запустить команду '{action}': {ex.Message}");
            return false;
        }
    }

    _processedTargets.Add(target.Name);
    return true;
}

ProcessStartInfo PrepareProcess(string action)
{
    var psi = new ProcessStartInfo
    {
        UseShellExecute = false,
    };

    // Первое слово до пробела это название процесса, если пробела нет - команда без аргументов.
    var firstSpaceIdx = action.IndexOf(' ');
    if (firstSpaceIdx == -1)
    {
        psi.FileName = action;
        return psi;
    }

    // Последующие символы - аргументы запуска.
    psi.FileName = action[..firstSpaceIdx];
    psi.Arguments = action[firstSpaceIdx..].Trim();

    return psi;
}
