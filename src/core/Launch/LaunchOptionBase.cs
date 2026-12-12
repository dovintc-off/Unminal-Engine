// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Core.Launch;

using System.Runtime.CompilerServices;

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