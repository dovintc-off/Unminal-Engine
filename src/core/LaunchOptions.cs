// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Core.Launch;
#pragma warning disable CA1416

public class DebugCommand : LaunchOptionBase {
    public override string[] Names => ["debug", "-debug", "--debug"];
    public override string Desc => "Включает режим отладки движка";
    public override void Execute(string[]? args) {
        Info("Режим отладки активирован!");
        Engine.DebugMode = true;
    }
}

public class InfoCommand : LaunchOptionBase {
    public override string[] Names => ["info", "-info", "--info", "help", "-help", "--help"];
    public override string Desc => "Отображает дополнительную информацию";
    public override void Execute(string[]? args) {
        Console.WriteLine("\n[#white]This is [#cyan]Unminal Engine");
        Console.WriteLine("[#white]Author: [#pink]Dov1ntc [#white]& Xwared Studio");
        Console.WriteLine("[#white]See more about Unminal: https://github.com/dovintc-off/Unminal-Engine");
        Console.WriteLine("[#white]Version: [#yellow]0.2.4-prerelease-2");
        Console.WriteLine("[#white]Usage commands:");
        foreach (LaunchOptionBase command in LaunchManager.Commands) {
            Console.WriteLine($"   [#cyan][{command.Names[0]}] [#white]{command.Desc}. [#green]Другие имена: {string.Join(", ", command.Names)}");
        }
        Console.Write("\n\n");
    }
}

public class EnadleTelemetry : LaunchOptionBase {
    public override string[] Names => ["telemetry", "-telemetry", "--telemetry"];
    public override string Desc => "Включает телеметрию";
    public override void Execute(string[]? args) {
        Info("Telemetry is enabled");
        Engine.Telemetry = true;
    }
}

public class Run : LaunchOptionBase {
    public override string[] Names => ["run"];
    public override string Desc => "Запускает движок";
    public override bool RunEngine => true;
    public override void Execute(string[]? args) {}
}

public class CreateProject : LaunchOptionBase {
    public override string[] Names => ["new"];
    public override string Desc => "<name>. Создает новый проект";
    public override int ArgsNeed => 1;

    public override void Execute(string[]? args) {
        string name = args![0];
        string ProjPath = Path.Combine(Environment.CurrentDirectory, $"{name}.unmproj");
        string ContentUnmproj = $"""
        project:
          version: 1.0.0
          rootNamespace: "{name}"
        """;
        File.WriteAllText(ProjPath, ContentUnmproj);

        string MainPath = Path.Combine(Environment.CurrentDirectory, $"Main.cs");
        string Namespace = $"namespace {name};\n";
        string ContentMain = Namespace + """
        using Unminal.Core.Scripting.Script;
        using Unminal.Core.Scripting.Utils;
        #pragma warning disable CA1416

        [Script]
        public class Game : Script {
            public override void Load(Matrix4 initialProjection) {
                base.Load(initialProjection);
            }

            public override void Update() {
                base.Update();
            }

            public override void Draw() {
                base.Draw();
            }

            public override void Unload() {
                base.Unload();
            }
        }
        """;
        File.WriteAllText(MainPath, ContentMain);  
    }
}