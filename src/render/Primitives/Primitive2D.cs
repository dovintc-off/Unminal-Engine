
// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Render.Primitive._2D;

using Unminal.Core.ResourcesManager;

[SupportedOSPlatform("windows")]
public abstract class Primitive2D : IDisposable {
    protected int VBO;
    protected int VAO;
    protected int ShaderProgram = -1;
    protected int VertexCount;
    
    public Vector2 Position {get; set;} = Vector2.Zero;
    public Vector4 Color {get; set;} = Vector4.One;
    public Vector2 Scale {get; set;} = Vector2.One;
    public float Rotation {get; set;} = 0.0f;
    public Vector2 Pivot {get; set;} = Vector2.Zero;

    public Primitive2D() {
        InitializeGeometry();
        InitializeShader();
    }

    protected void InitializeShader() {
        if (ShaderProgram != -1) return;

        string vertCode = "";
        string fragCode = "";

        using Stream? vert = ResourceManager.GetShader("base.vert");
        using Stream? frag = ResourceManager.GetShader("base.frag");

        if (vert != null) {
            using var readerVert = new StreamReader(vert);
            vertCode = readerVert.ReadToEnd();
            if (string.IsNullOrWhiteSpace(vertCode)) {
                Log.Create(Log.LogType.ERROR, LM.Get("Primitive2D.VertexShaderEmpty"), true, LM.Get("Primitive2D.VertexShaderEmpty"));
            }
        } else {
            Log.Create(Log.LogType.ERROR, LM.Get("Primitive2D.VertexShaderNotFound"), true, LM.Get("Primitive2D.VertexShaderNotFound"));
        }

        if (frag != null) {
            using var readerFrag = new StreamReader(frag);
            fragCode = readerFrag.ReadToEnd();
            if (string.IsNullOrWhiteSpace(fragCode)) {
                Log.Create(Log.LogType.ERROR, LM.Get("Primitive2D.FragmentShaderEmpty"), true, LM.Get("Primitive2D.FragmentShaderEmpty"));
            }
        } else {
            Log.Create(Log.LogType.ERROR, LM.Get("Primitive2D.FragmentShaderNotFound"), true, LM.Get("Primitive2D.FragmentShaderNotFound"));
        }

        int vertShader = GL.CreateShader(ShaderType.VertexShader);
        int fragShader = GL.CreateShader(ShaderType.FragmentShader);
        GL.ShaderSource(vertShader, vertCode);
        GL.ShaderSource(fragShader, fragCode);
        GL.CompileShader(vertShader);
        GL.CompileShader(fragShader);
        CheckShaderCompilation(vertShader);
        CheckShaderCompilation(fragShader);
        ShaderProgram = GL.CreateProgram();
        GL.AttachShader(ShaderProgram, vertShader);
        GL.AttachShader(ShaderProgram, fragShader);
        GL.LinkProgram(ShaderProgram);
        CheckShaderLink();
        GL.DeleteShader(vertShader);
        GL.DeleteShader(fragShader);
    }

    protected void InitializeGeometry()
    {   
        float[] vertices = GetVertices();
        VertexCount = vertices.Length / 2;
        VAO = GL.GenVertexArray();
        VBO = GL.GenBuffer();
        GL.BindVertexArray(VAO);
        GL.BindBuffer(BufferTarget.ArrayBuffer, VBO);
        GL.BufferData(BufferTarget.ArrayBuffer, vertices.Length * sizeof(float), vertices, BufferUsageHint.StaticDraw);
        GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 2 * sizeof(float), 0);
        GL.EnableVertexAttribArray(0);
        GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
        GL.BindVertexArray(0);
    }

    public void CheckShaderCompilation(int shaderId)
    {   
        GL.GetShader(shaderId, ShaderParameter.CompileStatus, out int success);
        if (success == 0)
            throw new Exception(LM.Get("Primitive2D.ShaderCompilationError", GL.GetShaderInfoLog(shaderId)));
    }

    public void CheckShaderLink()
    {
        GL.GetProgram(ShaderProgram, GetProgramParameterName.LinkStatus, out int success);
        if (success == 0)
            throw new Exception(LM.Get("Primitive2D.ShaderLinkError", GL.GetProgramInfoLog(ShaderProgram)));
    }

    protected abstract float[] GetVertices();

    public void Draw() {
        Matrix4 projection = Engine.Ortho;
        GL.UseProgram(ShaderProgram);
        
        int locProj = GL.GetUniformLocation(ShaderProgram, "uProjection");
        int locPos = GL.GetUniformLocation(ShaderProgram, "uPosition");
        int locRot = GL.GetUniformLocation(ShaderProgram, "uRotation");
        int locScale = GL.GetUniformLocation(ShaderProgram, "uScale");
        int locPivot = GL.GetUniformLocation(ShaderProgram, "uPivot");
        int locColor = GL.GetUniformLocation(ShaderProgram, "uColor");
        
        GL.UniformMatrix4(locProj, false, ref projection);
        GL.Uniform2(locPos, Position);
        GL.Uniform1(locRot, Rotation);
        GL.Uniform2(locScale, Scale);
        GL.Uniform2(locPivot, Pivot);
        GL.Uniform4(locColor, Color);
        
        GL.BindVertexArray(VAO);
        GL.DrawArrays(PrimitiveType.TriangleFan, 0, VertexCount);
        GL.BindVertexArray(0);
    }

    public virtual void Dispose()
    {
        GL.DeleteVertexArray(VAO);
        GL.DeleteBuffer(VBO);
        if (ShaderProgram != -1){
            GL.DeleteProgram(ShaderProgram);
            ShaderProgram = -1;
        }
    }
}
