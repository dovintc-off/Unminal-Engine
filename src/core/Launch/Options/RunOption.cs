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

public class ProjectFileConfig {
    public ProjectInfo Project { get; set; } = new();
    public string Entry { get; set; } = string.Empty;
}

public class ProjectInfo {
    public string Version { get; set; } = string.Empty;
    public string RootNamespace { get; set; } = string.Empty;
}