// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Graphics.Objects;

using Unminal.Core.ObjLoader;
using Unminal.Graphics.MeshProgram;
using Unminal.Graphics.ShaderProgram;
using Unminal.Core.ResourcesManager;
using Unminal.Graphics.Abstractions;


public class GameObject : IDisposable {
    public Mesh? Mesh { get; set; }
    public Shader? Shader { get; set; }
    public Vector3 Position { get; set; } = Vector3.Zero;
    public Quaternion Orientation { get; set; } = Quaternion.Identity;
    public Vector3 Scale { get; set; } = Vector3.One;
    public Vector3 Color { get; set; } = Vector3.One;
    public bool ApplyTransformToMesh { get; set; }
    private bool _disposed = false;
    private static Shader? _defaultShader;
    private IGraphicsPipeline? _pipeline;

    public GameObject(Mesh mesh, Shader shader) {
        Mesh = mesh;
        Shader = shader;
        _pipeline = shader.CreatePipeline(mesh.Layout);
    }

    public GameObject(string objFilePath) : this(LoadMeshFromObj(objFilePath), GetOrCreateDefaultShader()) {}

    public static GameObject CreateCube(Stream vertexShader, Stream fragmentShader) {
        return new GameObject(
            new Mesh(CubeVertices, CubeIndices, [3, 3]),
            new Shader(vertexShader, fragmentShader));
    }

    private static readonly float[] CubeVertices = {
        -1,-1,-1, 0,0,-1,  1,-1,-1, 0,0,-1,  1,1,-1, 0,0,-1,  -1,1,-1, 0,0,-1,
        -1,-1, 1, 0,0, 1,  1,-1, 1, 0,0, 1,  1,1, 1, 0,0, 1,  -1,1, 1, 0,0, 1,
        -1,-1,-1,-1,0,0, -1,1,-1,-1,0,0, -1,1,1,-1,0,0, -1,-1,1,-1,0,0,
         1,-1,-1, 1,0,0,  1,1,-1, 1,0,0,  1,1,1, 1,0,0,  1,-1,1, 1,0,0,
        -1,-1,-1, 0,-1,0, -1,-1,1, 0,-1,0, 1,-1,1, 0,-1,0, 1,-1,-1, 0,-1,0,
        -1,1,-1, 0,1,0, -1,1,1, 0,1,0, 1,1,1, 0,1,0, 1,1,-1, 0,1,0
    };
    private static readonly uint[] CubeIndices = {
        0,1,2, 2,3,0, 4,5,6, 6,7,4, 8,9,10, 10,11,8,
        12,13,14, 14,15,12, 16,17,18, 18,19,16, 20,21,22, 22,23,20
    };

    private static Mesh LoadMeshFromObj(string path) {
        var modelData = ObjLoader.Load(path);
        return new Mesh(modelData.Vertices, modelData.Indices);
    }

    private static Shader GetOrCreateDefaultShader() {
        if (_defaultShader == null) {
            _defaultShader = new Shader(
                ResourceManager.GetShader("main.vert")!,
                ResourceManager.GetShader("main.frag")!
            );
        }
        return _defaultShader;
    }

    public void Draw() {
        if (Mesh == null || Shader == null || _pipeline == null) return;
        Shader.Use();

        Engine.LightingPipeline?.ApplyLighting(Shader);

        Shader.SetVector3("objectColor", Color);
        if (Engine.Player.CameraObj != null)
            Shader.SetVector3("viewPos", Engine.Player.CameraObj.Position);
        
        Matrix4 model = Matrix4.CreateScale(Scale) 
                    * Matrix4.CreateFromQuaternion(Orientation) 
                    * Matrix4.CreateTranslation(Position);

        if (ApplyTransformToMesh)
            Mesh.ApplyTransform(model);
        
        Shader.SetMatrix4("model", model);
        Shader.SetMatrix4("view", Engine.View);
        Shader.SetMatrix4("projection", Engine.Projection);
        Mesh.Draw(_pipeline);
    }

    public void Rotate(float angle, string axis) 
    {
        float radians = MathHelper.DegreesToRadians(angle * Engine.DeltaTime);
        
        Vector3 rotationAxis = axis.ToLower() switch 
        {
            "x" => Vector3.UnitX,
            "z" => Vector3.UnitZ,
            "y" => Vector3.UnitY,
            _   => Vector3.Zero 
        };

        if (rotationAxis == Vector3.Zero) return;

        Orientation = Quaternion.FromAxisAngle(rotationAxis, radians) * Orientation;
    }

    public void Dispose() {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing) {
        if (!_disposed) {
            if (disposing) {
                Mesh?.Dispose();
                _pipeline?.Dispose();
                Shader?.Dispose();
            }
            Mesh = null;
            Shader = null;
            
            _disposed = true;
        }
    }

    ~GameObject() {
        Dispose(false);
    }
}
