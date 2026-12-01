// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Core.Launch;
using System.Runtime.CompilerServices;
using System.Reflection;
#pragma warning disable CA1416
public abstract class LaunchOptionBase {
    public abstract string[] Names {get;}
    public abstract string Desc {get;}
    public virtual bool RunEngine => false;
    public virtual int ArgsNeed => 0;
    // Чем больше тем команда будут выполняться первее в очереди
    public virtual int Priority => 0;
    public virtual void Info(string msg, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0) => Log.Create(Log.LogType.INFO, msg, file:file, line:line);
    public virtual void Error<TException>(string msg, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0) where TException : Exception {
        Log.Create(Log.LogType.ERROR, msg, file:file, line:line);
        // Вызываем именно ту ошибку которую передал пользователь
        throw Activator.CreateInstance(typeof(TException), msg) as Exception ?? new Exception(msg);
    }
    public virtual void Error(string msg, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0) {
        Log.Create(Log.LogType.ERROR, msg, file:file, line:line);
    }
    public virtual void Exit(string? msg, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0) {
        Log.Create(Log.LogType.WARNING, msg ?? "Exited without message", file:file, line:line);
        Environment.Exit(0);
    }
    public abstract void Execute(string[]? args);
}

public static class LaunchManager {
    private static readonly Dictionary<string, LaunchOptionBase> _commandMap = new(StringComparer.OrdinalIgnoreCase);
    // Вспомогательный объект
    public static IReadOnlyList<LaunchOptionBase> Commands => _commands;
    private static List<LaunchOptionBase> _commands = new List<LaunchOptionBase>();
    // Пропускаем перовый т.к. это сам unminal.exe
    private static string[]? _args;
    private static List<(LaunchOptionBase Command, string[] Args)> _toRun = new List<(LaunchOptionBase, string[])>();
    private static bool _isLoaded = false;
    private static bool _runEngine = false;
    public static void Load(string[] args) {
        if (_isLoaded) {
            Log.Create(Log.LogType.WARNING, "Загрузка уже выполнена"); 
            return; 
        }
        _args = args.Skip(1).ToArray();
        var baseType = typeof(LaunchOptionBase);
        var assembly = Assembly.GetAssembly(baseType)!;
        // Ищем все классы унаследовавшие CliCommandBase
        _commands = assembly.GetTypes()
                    // Проверка на класс и на наследие от CliCommandBase
                    .Where(t => t.IsClass && !t.IsAbstract && baseType.IsAssignableFrom(t))
                    // Сразу конвертируем в нужный нам список
                    .Select(type => (LaunchOptionBase)Activator.CreateInstance(type)!).ToList();

        // Если комманды не найдены выходим, делать нечего
        if (_commands.Count == 0) {
            Environment.Exit(0);
        }

        // Проверяем алиасы на совпадение
        foreach (var cmd in _commands) {
            foreach (var name in cmd.Names) {
                if (!_commandMap.TryAdd(name, cmd)) {
                    Log.Create(Log.LogType.WARNING, $"CLI conflict: alias '{name}' in {cmd.GetType().Name} is already used by {_commandMap[name].GetType().Name}");
                }
            }
        }

        // Получаем итоговый комманды
        for (int iArg = 0; iArg<_args.Length; iArg++) {
            // Просто ищем совпадение в списке
            if (_commandMap.TryGetValue(_args[iArg], out var command)) {
                // Если не достаточно аргументов вызываем ошибку
                if (_args.Length <= iArg+command.ArgsNeed) {
                    Log.Create(Log.LogType.ERROR, $"Command '{_args[iArg]}' requires {command.ArgsNeed} argument(s).");
                    throw new Exception("Слишком мало аргументов");
                }
                _runEngine = _runEngine || command.RunEngine;
                // Получаем правильные аргументы
                string[] argsToCommand = _args[(iArg+1)..(iArg+command.ArgsNeed+1)];
                _toRun.Add((command, argsToCommand));
                iArg+=command.ArgsNeed;
            } else {
                Log.Create(Log.LogType.WARNING, $"Unknown CLI command '{_args[iArg]}'");
            }
        }
        try {
        // Запуск каждой комманды (по приоритету)
            foreach (var (command, _args) in _toRun.OrderByDescending(x => x.Command.Priority)){
                command.Execute(_args);
            }
        } finally {
            _isLoaded = true;
            Clear();
        }
        
        if (!_runEngine) {
            Environment.Exit(0);
        }
    }

    private static void Clear() {
        _commandMap.Clear();
        _toRun.Clear();
    }
}

public class LaunchData {
    public string? projectFile {get; set {
        if (string.IsNullOrWhiteSpace(value) || !File.Exists(Path.Combine(Environment.CurrentDirectory, value))) {
            return;
        }
        field = Path.Combine(Environment.CurrentDirectory, value);
    }}
}