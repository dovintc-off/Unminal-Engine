// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Core.Launch;

public class InfoCommand : LaunchOptionBase {
    public override string[] Names => ["info", "-info", "--info", "help", "-help", "--help"];
    public override string Desc => LM.Get("LaunchOptions.Info.ShowAditionalInformation");
    public override void Execute(string[]? args) {
        Console.WriteLine(LM.Get("LaunchOptions.Info.Line1"));
        Console.WriteLine(LM.Get("LaunchOptions.Info.Line2"));
        Console.WriteLine(LM.Get("LaunchOptions.Info.Line3"));
        Console.WriteLine(LM.Get("LaunchOptions.Info.Line4"));
        Console.WriteLine(LM.Get("LaunchOptions.Info.Line5"));
        Console.WriteLine(LM.Get("LaunchOptions.Info.Line6"));
        foreach (LaunchOptionBase command in LaunchManager.Commands) {
            Console.WriteLine(LM.Get(
                "LaunchOptions.Info.LineCycle",
                new object[] { command.Names[0], command.Desc, string.Join(", ", command.Names) }
            ));
        }
        Console.Write("\n\n");
    }
}