// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Core.Launch;

public class EnadleTelemetry : LaunchOptionBase {
    public override string[] Names => ["telemetry", "-telemetry", "--telemetry"];
    public override string Desc => LM.Get("LaunchOptions.Telemetry.Desc");
    public override void Execute(string[]? args) {
        Info(LM.Get("LaunchOptions.Telemetry.IsEnabled"));
        Engine.Telemetry = true;
    }
}