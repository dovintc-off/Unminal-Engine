// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal;

using Unminal.Core.Scripting.Utils;
using Unminal.Core.Launch;

[SupportedOSPlatform("windows")]
class Program {
    static void Main(string[] args) {
        LaunchManager.Load(Environment.GetCommandLineArgs());
        Engine.LoadEngineStates();
        ScriptingUtils.LoadScriptingSystem(args);
        Engine.Paths.BaseFolder = AppContext.BaseDirectory;
    }
}