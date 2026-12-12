// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Core.Launch;

public class DebugCommand : LaunchOptionBase {
    public override string[] Names => ["debug", "-debug", "--debug"];
    public override string Desc => LM.Get("LaunchOptions.Debug.Desc");

    public override void Execute(string[]? args) {
        Info(LM.Get("LaunchOptions.Debug.DebugActivated"));
        Engine.DebugMode = true;
    }
}