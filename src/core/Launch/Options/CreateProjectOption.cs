// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Core.Launch;

using System.IO;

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