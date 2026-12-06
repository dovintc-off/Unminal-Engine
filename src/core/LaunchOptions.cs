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

public class DebugCommand : LaunchOptionBase {
    public override string[] Names => ["debug", "-debug", "--debug"];
    public override string Desc => LM.Get("LaunchOptions.Debug.Desc");
    public override void Execute(string[]? args) {
        Info(LM.Get("LaunchOptions.Debug.DebugActivated"));
        Engine.DebugMode = true;
    }
}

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

public class EnadleTelemetry : LaunchOptionBase {
    public override string[] Names => ["telemetry", "-telemetry", "--telemetry"];
    public override string Desc => LM.Get("LaunchOptions.Telemetry.Desc");
    public override void Execute(string[]? args) {
        Info(LM.Get("LaunchOptions.Telemetry.IsEnabled"));
        Engine.Telemetry = true;
    }
}

public class Run : LaunchOptionBase {
    public override string[] Names => ["run"];
    Script? script;
    public override string Desc => LM.Get("LaunchOptions.Run.Desc");
    public override bool RunEngine => true;
    public override void Execute(string[]? args) {
        string folderPath = Environment.CurrentDirectory;
        string[] Files = Directory.GetFiles(folderPath, "*.unmproj");
        if (Files.Count() > 1 ) {
            Exit(LM.Get("LaunchOptions.Run.MoreThanSingleFileProject", string.Join(", ", Files)));
        }
        if (Files.Count() == 0) {
            Exit(LM.Get("LaunchOptions.Run.FileProjectNotFound"));
        }

        string unmPtojContent = File.ReadAllText(Files[0]);
        var deserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();

        ProjectFileConfig config = deserializer.Deserialize<ProjectFileConfig>(unmPtojContent);

        string EntryFilePath = Path.Combine(folderPath, config.Entry);

        if (!File.Exists(EntryFilePath)) {
            Exit(LM.Get("LaunchOptions.Run.WrongPathToEntryPoint"));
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
            throw new Exception(LM.Get("LaunchOptions.Run.ScriptClassNotFound"));
        } else {
            new Main.Main(script).Run();
        }
    }

    private static Assembly Compile(string path) {
        string projectDirectory = Path.GetDirectoryName(
            Path.GetFullPath(path)
        )!;

        // 1. Collect all source files
        string[] sourceFiles = Directory.GetFiles(
            projectDirectory,
            "*.cs",
            SearchOption.AllDirectories
        );

        var syntaxTrees = sourceFiles
            .Select(file => CSharpSyntaxTree.ParseText(
                File.ReadAllText(file),
                new CSharpParseOptions(LanguageVersion.Latest),
                file
            ))
            .ToList();

        // 2. Collect platform assemblies
        string? trustedAssemblies = AppContext.GetData(
            "TRUSTED_PLATFORM_ASSEMBLIES"
        ) as string;

        if (string.IsNullOrWhiteSpace(trustedAssemblies))
            throw new Exception(
                "Cannot find platform assemblies."
            );

        var referencePaths = new HashSet<string>(
            trustedAssemblies.Split(
                Path.PathSeparator,
                StringSplitOptions.RemoveEmptyEntries
            ),
            StringComparer.OrdinalIgnoreCase
        );

        // 3. Add loaded assemblies (Unminal, OpenTK, MonoGame, etc.)
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies()) {
            if (assembly.IsDynamic)
                continue;

            string? location;

            try { location = assembly.Location; }
            catch { continue; }

            if (!string.IsNullOrWhiteSpace(location) &&
                File.Exists(location)) {
                referencePaths.Add(location);
            }
        }

        // 4. Add project-local libraries
        string libsDirectory = Path.Combine(
            projectDirectory,
            "libs"
        );

        if (Directory.Exists(libsDirectory)) {
            foreach (string dll in Directory.GetFiles(
                libsDirectory,
                "*.dll",
                SearchOption.AllDirectories
            )) {
                referencePaths.Add(dll);
            }
        }

        // 5. Create MetadataReferences
        var references = referencePaths
            .Where(File.Exists)
            .Select(path => MetadataReference.CreateFromFile(path))
            .ToList();

        // 6. Compile
        var compilation = CSharpCompilation.Create(
            $"UserGame_{Guid.NewGuid():N}",
            syntaxTrees,
            references,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable
            )
        );

        using var stream = new MemoryStream();

        var result = compilation.Emit(stream);

        // 7. Diagnostics
        if (!result.Success) {
            foreach (var diagnostic in result.Diagnostics
                .Where(d => d.Severity >= DiagnosticSeverity.Warning)) {

                Console.WriteLine(diagnostic.ToString());
            }

            throw new Exception(
                LM.Get("LaunchOptions.Run.CompilationFailed")
            );
        }

        stream.Position = 0;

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
    public override string Desc => LM.Get("LaunchOptions.CreateProject.Desc");
    public override int ArgsNeed => 1;

    public override void Execute(string[]? args) {
        string name = args![0];
        string ProjPath = Path.Combine(Environment.CurrentDirectory, $"{name}.unmproj");
        string ContentUnmproj = $"""
        project:
          version: 1.0.0
          rootNamespace: "{name}"

        entry:
          ./Main.cs

        resources:
          - "./Assets/*.*"
          - "./scripts/*.cs"
        """;
        File.WriteAllText(ProjPath, ContentUnmproj);

        string MainPath = Path.Combine(Environment.CurrentDirectory, $"Main.cs");
        string Namespace = $"namespace {name};\n";
        string ContentMain = Namespace + """
        #pragma warning disable CA1416
        using Unminal.Core.Scripting.Utils;
        using Unminal.Core.Scripting.Script;
        using Unminal.Render.Light;
        using Unminal.Render.Objects;
        using Unminal.Utils.Colors;
        using Unminal.Core.PlayerCamera;
        using Unminal.Core.State;
        // for "Matrix4"
        using OpenTK.Mathematics;

        [Script]
        public class Game : Script {
            private LightData? _cameraLight;
            // Game object
            public static GameObject? cube;
            public override void Load(Matrix4 initialProjection) {
                // Create game object
                cube = new GameObject("./cube.obj"); 

                // set data about game object
                cube.Position = new Vector3(15, 0, -40);
                cube.Scale = new Vector3(1f);
                cube.Color = Colors.CornflowerBlue;

                ActiveCamera = new Camera(new Vector3(0, 0, 0), -90.0f, 0.0f);

                Engine.LightManager?.ClearLights();

                // Create light on camera position
                var cameraLight = new LightData(
                    ActiveCamera!.Position,
                    Colors.White,
                    30f
                );

                _cameraLight = cameraLight;
                Engine.LightManager?.AddLight(cameraLight);
            }

            public override void Update() {
                base.Update();
                
                if (Engine.Player.CameraObj == null) return;

                if (Engine.Player.CameraObj != null && _cameraLight != null) {
                    // Update light position (update to camera pos)
                    _cameraLight.Position = Engine.Player.CameraObj.Position;
                }
            }

            public override void Draw() {
                // Draw cube
                cube!.Draw();
            }

            public override void Unload() {
                // Unload resources
                base.Unload();
                cube!.Dispose();
            }
        }
        """;
        File.WriteAllText(MainPath, ContentMain);  

        string cubeData = """
        o Cube
        v 1.000000 1.000000 -1.000000
        v 1.000000 -1.000000 -1.000000
        v 1.000000 1.000000 1.000000
        v 1.000000 -1.000000 1.000000
        v -1.000000 1.000000 -1.000000
        v -1.000000 -1.000000 -1.000000
        v -1.000000 1.000000 1.000000
        v -1.000000 -1.000000 1.000000
        vn -0.0000 1.0000 -0.0000
        vn -0.0000 -0.0000 1.0000
        vn -1.0000 -0.0000 -0.0000
        vn -0.0000 -1.0000 -0.0000
        vn 1.0000 -0.0000 -0.0000
        vn -0.0000 -0.0000 -1.0000
        s 0
        f 1//1 5//1 7//1 3//1
        f 4//2 3//2 7//2 8//2
        f 8//3 7//3 5//3 6//3
        f 6//4 2//4 4//4 8//4
        f 2//5 1//5 3//5 4//5
        f 6//6 5//6 1//6 2//6
        """;
        string CubeDataPath = Path.Combine(Environment.CurrentDirectory, "cube.obj");
        File.WriteAllText(CubeDataPath, cubeData);  
        Console.WriteLine(LM.Get("LaunchOptions.CreateProject.Created", name));
    }
}