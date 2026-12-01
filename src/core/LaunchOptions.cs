// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Core.Launch;
using Unminal.Core.Scripting.Script;
using System.IO;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Reflection;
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
    Script script;
    public override string Desc => "Запускает движок";
    public override bool RunEngine => true;
    public override void Execute(string[]? args) {
        string folderPath = Environment.CurrentDirectory;
        string[] Files = Directory.GetFiles(folderPath, "*.unmproj");
        if (Files.Count() > 1 ) {
            Exit($"[#red]Найдено больше чем один файл проекта: {string.Join(", ", Files)}");
        }
        if (Files.Count() == 0) {
            Exit($"[#red]Файл проекта не найден, используйте new <имя> для создания проекта");
        }

        string unmPtojContent = File.ReadAllText(Files[0]);
        var deserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();

        ProjectFileConfig config = deserializer.Deserialize<ProjectFileConfig>(unmPtojContent);

        string EntryFilePath = Path.Combine(folderPath, config.Entry);

        if (!File.Exists(EntryFilePath)) {
            Exit($"Указан не верный путь к точке входа");
        }

        Assembly assembly = Compile(EntryFilePath);

        foreach (Type type in assembly.GetTypes())
        {
            if (!type.IsClass || type.IsAbstract)
                continue;

            if (!typeof(Script).IsAssignableFrom(type))
                continue;

            if (type.GetCustomAttribute<Scripting.Utils.ScriptAttribute>() == null)
                continue;

            script = (Script)Activator.CreateInstance(type)!;
        }

        if (script == null) {
            throw new Exception("[#red]Script class not found!");
        } else {
            new Main.Main(script).Run();
        }
    }

    private static Assembly Compile(string path) {

        Log.Create(Log.LogType.DEBUG, $"[RUNER CODE] BaseDirectory: {AppContext.BaseDirectory}");
        Log.Create(Log.LogType.DEBUG, $"[RUNER CODE] TPA: {AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? "NULL"}");
        Log.Create(Log.LogType.DEBUG, $"[RUNER CODE] Engine assembly: '{typeof(Script).Assembly.Location}'");
        Log.Create(Log.LogType.DEBUG, $"[RUNER CODE] Dynamic code supported: {System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported}");

        string source = File.ReadAllText(path);
        SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source);

        string? trustedAssemblies = AppContext.GetData(
            "TRUSTED_PLATFORM_ASSEMBLIES"
        ) as string;

        if (string.IsNullOrWhiteSpace(trustedAssemblies))
            throw new Exception("Cannot find trusted platform assemblies.");

        var references = trustedAssemblies
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(File.Exists)
            .Select(p => MetadataReference.CreateFromFile(p))
            .ToList();

        references.Add(
            MetadataReference.CreateFromFile(
                typeof(Script).Assembly.Location
            )
        );

        var compilation = CSharpCompilation.Create(
            "UserGame",
            new[] { syntaxTree },
            references,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary
            )
        );

        using var stream = new MemoryStream();

        var result = compilation.Emit(stream);

        if (!result.Success) {
            foreach (var diagnostic in result.Diagnostics)
                Console.WriteLine(diagnostic);

            throw new Exception("Compilation failed!");
        }

        return Assembly.Load(stream.ToArray());
    }
}

public class ProjectFileConfig
{
    public ProjectInfo Project { get; set; } = new();
    public string Entry { get; set; } = string.Empty;
}

public class ProjectInfo
{
    public string Version { get; set; } = string.Empty;
    public string RootNamespace { get; set; } = string.Empty;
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