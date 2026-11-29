namespace Unminal.Core.CLI;

[SupportedOSPlatform("windows")]
public static class CLI {
    private static string[]? args;
    private static bool IsLoaded = false;
    public static void Load(string[] _args) {
        if (!IsLoaded) {IsLoaded = true;}
        else {
            Log.Create(Log.LogType.ERROR, "Cant load args more than 1 time");
            return;
        }
        args = _args;
    
        ParseArgs();
    }

    private static void ParseArgs() {
        bool HaveCommand = false;
        if (args != null && args.Length > 0)
        for (int cArgs = 0;cArgs<args.Length;cArgs++) {
            switch (args[cArgs]) {
                case "--debug":
                case "-debug":
                case "debug":
                    Log.Create(Log.LogType.INFO, "You enable debug mode (dev mode)");
                    Engine.DebugMode = true;
                    HaveCommand = true;
                    break;
                case "--telemetry":
                case "-telemetry":
                case "telemetry":
                    Log.Create(Log.LogType.INFO, "You enable telemetry");
                    Log.Create(Log.LogType.WARNING, "This function may not work well. Don't rely solely on this data.");
                    Engine.Telemetry = true;
                    HaveCommand = true;
                    break;
                case "new":
                    if (args.Length >= cArgs + 1) {
                        
                        CreateProject(args[cArgs+1]);
                        cArgs++;
                        StopExecution("");
                        continue;
                    } else {
                        Log.Create(Log.LogType.WARNING, "Need name");
                    }
                    break;
                case "help":
                case "info":
                    DrawInfoText();
                    Log.Create(Log.LogType.ERROR, "You wanna exit? [Y/n]\n");
                    string? input_help = System.Console.ReadLine();
                    if (string.IsNullOrWhiteSpace(input_help)) {StopExecution("incorrect value entered");}
                    if (input_help!.ToLower() == "y") {
                        StopExecution("");
                    } else if (input_help.ToLower() != "n") {StopExecution($"incorrect value entered {input_help}");}
                    HaveCommand = true;
                    break;
                default:
                    if (HaveCommand) break;
                    Console.Write("Command not found, you wanna exit? [Y/n]: ");
                    string? input_def = System.Console.ReadLine();
                    if (string.IsNullOrWhiteSpace(input_def)) {StopExecution("incorrect value entered");}
                    if (input_def!.ToLower() == "y") {
                        DrawInfoText();
                        StopExecution("");
                    } else if (input_def.ToLower() != "n") {StopExecution($"incorrect value entered {input_def}");}
                    break;
            }
        }
    }

    private static void CreateProject(string name) {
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

        [SupportedOSPlatform("windows")]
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

    // This metod was stop runing of engine
    private static void StopExecution(string Exception) {
        if (!string.IsNullOrWhiteSpace(Exception)) {
            Log.Create(Log.LogType.ERROR, Exception);
        }
        Environment.Exit(0);
    }

    private static void DrawInfoText() {
        Console.WriteLine("\n[#white]This is [#cyan]Unminal Engine");
        Console.WriteLine("[#white]Author: [#pink]Dov1ntc [#white]& Xwared Studio");
        Console.WriteLine("[#white]See more about Unminal: https://github.com/dovintc-off/Unminal-Engine");
        Console.WriteLine("[#white]Version: [#yellow]0.2.4-prerelease-2");
        Console.WriteLine("[#white]Usage commands:");
        Console.WriteLine("   [#cyan]telemetry (run engine with telemetry)");
        Console.WriteLine("   [#cyan]debug (run engine with developer mode)");
        Console.WriteLine("   [#cyan]new <Name> (Create new project)");
        Console.WriteLine("   [#cyan]help/info (show this text again)\n\n");
    }
}