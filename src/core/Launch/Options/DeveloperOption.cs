// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
using Unminal.Graphics;
using Unminal.Core.Scripting.Script;
using Unminal.Core.ObjLoader;
using Unminal.Graphics.MeshProgram;
using Unminal.Graphics.ShaderProgram;
using Unminal.Graphics.Objects;

namespace Unminal.Core.Launch;

public class Developer : LaunchOptionBase {
    public override string[] Names => ["dev"];
    public override string Desc => LM.Get("LaunchOptions.Developer.Desc");
    public override int ArgsNeed => 1;
    public override bool RunEngine => true;
    public override void Execute(string[]? args) {
        if (args == null) return;
        if (args.Length > 0) {
            if (args[0].StartsWith("--graphics=", StringComparison.OrdinalIgnoreCase)) {
                int sep = args[0].IndexOf("=");
                string graphicsInputed = args[0][(sep + 1)..];
                if (!Enum.TryParse(graphicsInputed, ignoreCase: true, out GraphicsType graphicsInputedType)) {
                    throw new Exception(LM.Get("LaunchOptions.Developer.UnknownArg"));
                }
                new Main.Main(new Game1(graphicsInputedType)).Run();
            } else {
                throw new Exception(LM.Get("LaunchOptions.Developer.UnknownArg"));
            }
        } else {
            return;
        }
    }
}

public class Game1 : Script {
    private GameObject? _cube;
    public Game1(GraphicsType graphics) : base(new WindowSettings(graphics: graphics, vsync: VSyncType.on)) {}
    public override void Load(Matrix4 initialProjection) {
        base.Load(initialProjection);
        CreateCubeTestObject();
    }
    public override void Update(float dt) {
        base.Update(dt);
        // _cube?.Rotate(45f, "y");
        // _cube?.Rotate(45f, "x");
    }
    public override void Draw(float dt) {
        base.Draw(dt);
        // Graphics.Graphics.Clear(new Vector3(1, 0, 1));
        // _cube?.Draw();
    }
    public override void Unload() {
        base.Unload();
        _cube?.Dispose();
        _cube = null;
    }
    private void CreateCubeTestObject() {
        string cubePath = Path.Combine(Path.GetDirectoryName(Environment.ProcessPath)!, "cube.obj");

        using FileStream cubeStream = File.OpenRead(cubePath);
        ObjModel model = ObjLoader.ObjLoader.Load(cubeStream);
        Mesh mesh = new(model.Vertices, model.Indices, [3, 3]);

        string shaderPrefix = graphics == GraphicsType.Vulkan ? "vk-main" : "gl-main";
        string shaderDirectory = Path.GetDirectoryName(Environment.ProcessPath)!;
        using FileStream vertexStream = File.OpenRead(Path.Combine(shaderDirectory, $"{shaderPrefix}.vert"));
        using FileStream fragmentStream = File.OpenRead(Path.Combine(shaderDirectory, $"{shaderPrefix}.frag"));
        Shader shader = new(vertexStream, fragmentStream);
        _cube = new GameObject(mesh, shader);
        _cube.ApplyTransformToMesh = false;
    }
}