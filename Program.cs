// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal;

using Unminal.Core.ResourcesManager;
using Unminal.Core.Launch;

[SupportedOSPlatform("windows")]
class Program {
    static void Main(string[] args) {
        Unminal.Utils.Localization.LocalizationManager.SetLanguage("eeees");
        Console.WriteLine(Utils.Localization.LocalizationManager.Get("Engine.many"));
        Engine.Paths.BaseFolder = AppContext.BaseDirectory;
        ResourceManager.Load();
        Engine.LoadEngineStates();
        LaunchManager.Load(Environment.GetCommandLineArgs());
    }
}