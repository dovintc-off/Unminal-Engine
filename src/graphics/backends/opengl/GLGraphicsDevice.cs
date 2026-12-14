// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Graphics.Backends.OpenGL;

using Unminal.Graphics.Abstractions;

public sealed class GLGraphicsDevice : IGraphicsDevice {
    public VSyncType vSync {get; private set;} = VSyncType.off;
    private bool _initialized;
    private bool _disposed;
    private int _width;
    private int _height;

    public GraphicsCapabilities Capabilities {get; private set;} = null!;

    public void Initialize(GraphicsDeviceCreateInfo info) {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_initialized)
            throw new InvalidOperationException("OpenGL device is already initialized.");

        if (info.Width <= 0 || info.Height <= 0)
            throw new ArgumentOutOfRangeException(nameof(info));

        _width = info.Width;
        _height = info.Height;

        GL.Viewport(0, 0, _width, _height);
        GL.Enable(EnableCap.DepthTest);
        GL.Enable(EnableCap.Blend);
        GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

        string Get(StringName name) => GL.GetString(name) ?? "Unknown";

        Capabilities = new GraphicsCapabilities(
            GraphicsType.OpenGL, Get(StringName.Vendor), Get(StringName.Renderer),
            Get(StringName.Version), info.EnableDebug);

        if (info.EnableDebug && Capabilities.Version.StartsWith("3.")) {
            GL.Enable(EnableCap.DebugOutput);
            GL.Enable(EnableCap.DebugOutputSynchronous);
        }

        _initialized = true;
    }

    public void BeginFrame() {
        EnsureReady();
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
    }

    public void EndFrame() {EnsureReady();}

    public void SetClearColor(float r, float g, float b, float a = 1f) {
        EnsureReady();
        GL.ClearColor(r, g, b, a);
    }

    public void Resize(int width, int height) {
        EnsureReady();
        if (width <= 0 || height <= 0) return;
        _width = width;
        _height = height;
        GL.Viewport(0, 0, width, height);
    }

    public void WaitIdle() { EnsureReady(); }

    public void SetVSync(VSyncType type){
        bool _isAdaptiveVSyncSupported = GLFW.ExtensionSupported("WGL_EXT_swap_control_tear") || GLFW.ExtensionSupported("GLX_EXT_swap_control_tear");
        int interval = type switch {
            VSyncType.on => 1,
            VSyncType.off => 0,
            VSyncType.adaptive => _isAdaptiveVSyncSupported ? -1 : 1,
            _ => 1
        };
        GLFW.SwapInterval(interval);
        vSync = type;
    }

    public IGraphicsCommandList CreateCommandList() {
        EnsureReady();
        return new GLGraphicsCommandList();
    }

    public IGraphicsShader CreateShader(Stream vertexShader, Stream fragmentShader) {
        EnsureReady();
        return new GLGraphicsShader(vertexShader, fragmentShader);
    }

    public IGraphicsPipeline CreatePipeline(IGraphicsShader shader, GraphicsVertexLayout layout) {
        EnsureReady();
        return new GLGraphicsPipeline(shader, layout);
    }

    public void Draw(int vertexCount) {
        GL.DrawArrays(PrimitiveType.Triangles, 0, vertexCount);
    }

    public void DrawIndexed(int indexCount)  {
        GL.DrawElements(
            PrimitiveType.Triangles, indexCount,
            DrawElementsType.UnsignedInt, IntPtr.Zero
        );}

    public IGraphicsBuffer CreateBuffer(in GraphicsBufferDescription description) {
        EnsureReady();
        return new GLGraphicsBuffer(description);
    }

    public IGraphicsTexture CreateTexture(in GraphicsTextureDescription description) {
        EnsureReady();
        return new GLGraphicsTexture(description);
    }

    public void Dispose() {
        if (_disposed) return;
        _disposed = true;
        _initialized = false;
    }

    private void EnsureReady() {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_initialized)
            throw new InvalidOperationException("OpenGL device has not been initialized.");
    }
}

internal sealed class GLGraphicsCommandList : IGraphicsCommandList {
    private bool _recording;
    private bool _disposed;
    private GLGraphicsPipeline? _pipeline;

    public void Begin() {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_recording) 
            throw new InvalidOperationException("Command list is already recording.");
        _recording = true;
    }

    public void End() {
        if (!_recording) 
            throw new InvalidOperationException("Command list is not recording.");
        _recording = false;
    }

    public void SetPipeline(IGraphicsPipeline pipeline) {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (pipeline is not GLGraphicsPipeline glPipeline)
            throw new ArgumentException("Pipeline belongs to another graphics backend.", nameof(pipeline));
        _pipeline = glPipeline;
        _pipeline.Bind();
    }

    public void SetVertexBuffer(IGraphicsBuffer buffer) {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (buffer is not GLGraphicsBuffer glBuffer)
            throw new ArgumentException("Buffer belongs to another graphics backend.", nameof(buffer));
        if (_pipeline == null)
            throw new InvalidOperationException("SetPipeline must be called before SetVertexBuffer.");
        _pipeline.BindVertexBuffer(glBuffer.Handle);
    }

    public void SetIndexBuffer(IGraphicsBuffer buffer) {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (buffer is not GLGraphicsBuffer glBuffer)
            throw new ArgumentException("Buffer belongs to another graphics backend.", nameof(buffer));
        if (_pipeline == null)
            throw new InvalidOperationException("SetPipeline must be called before SetIndexBuffer.");
        _pipeline.BindIndexBuffer(glBuffer.Handle);
    }

    public void Draw(int vertexCount) {
        GL.DrawArrays(PrimitiveType.Triangles, 0, vertexCount);
    }

    public void DrawIndexed(int indexCount) {
        GL.DrawElements(
            PrimitiveType.Triangles, indexCount,
            DrawElementsType.UnsignedInt, IntPtr.Zero
        );}

    public void Dispose() { 
        _disposed = true;
    }
}

internal sealed class GLGraphicsShader : IGraphicsShader {
    private int _handle;
    private int _vertexShader;
    private int _fragmentShader;
    private readonly Dictionary<string, int> _uniformLocations = new();
    private bool _disposed;

    public nint Handle => _handle;
    public byte[]? VertexSpirV => null;
    public byte[]? FragmentSpirV => null;

    public GLGraphicsShader(Stream vertexStream, Stream fragmentStream) {
        if (vertexStream == null || fragmentStream == null)
            throw new ArgumentNullException(vertexStream == null ? nameof(vertexStream) : nameof(fragmentStream));

        string vertexCode = ReadStream(vertexStream);
        string fragmentCode = ReadStream(fragmentStream);

        _vertexShader = GL.CreateShader(ShaderType.VertexShader);
        GL.ShaderSource(_vertexShader, vertexCode);
        GL.CompileShader(_vertexShader);
        CheckShaderCompilation(_vertexShader);

        _fragmentShader = GL.CreateShader(ShaderType.FragmentShader);
        GL.ShaderSource(_fragmentShader, fragmentCode);
        GL.CompileShader(_fragmentShader);
        CheckShaderCompilation(_fragmentShader);

        _handle = GL.CreateProgram();
        GL.AttachShader(_handle, _vertexShader);
        GL.AttachShader(_handle, _fragmentShader);
        GL.LinkProgram(_handle);
        CheckShaderLink();

        _uniformLocations["model"] = GL.GetUniformLocation(_handle, "model");
        _uniformLocations["view"] = GL.GetUniformLocation(_handle, "view");
        _uniformLocations["projection"] = GL.GetUniformLocation(_handle, "projection");
        _uniformLocations["objectColor"] = GL.GetUniformLocation(_handle, "objectColor");
        _uniformLocations["viewPos"] = GL.GetUniformLocation(_handle, "viewPos");

        GL.DetachShader(_handle, _vertexShader);
        GL.DetachShader(_handle, _fragmentShader);
        GL.DeleteShader(_vertexShader);
        GL.DeleteShader(_fragmentShader);
        _vertexShader = 0;
        _fragmentShader = 0;
    }

    public void Use() {
        ObjectDisposedException.ThrowIf(_disposed, this);
        GL.UseProgram(_handle);
    }

    public void SetVector3(string name, Vector3 vector) {
        if (_uniformLocations.TryGetValue(name, out int location) && location != -1)
            GL.Uniform3(location, vector);
    }

    public void SetMatrix4(string name, Matrix4 matrix) {
        if (_uniformLocations.TryGetValue(name, out int location) && location != -1)
            GL.UniformMatrix4(location, false, ref matrix);
    }

    public void Dispose() {
        if (_disposed) return;
        _disposed = true;
        if (_vertexShader != 0) GL.DeleteShader(_vertexShader);
        if (_fragmentShader != 0) GL.DeleteShader(_fragmentShader);
        if (_handle != 0) GL.DeleteProgram(_handle);
        _vertexShader = 0;
        _fragmentShader = 0;
        _handle = 0;
    }

    private void CheckShaderCompilation(int shader) {
        GL.GetShader(shader, ShaderParameter.CompileStatus, out int success);
        if (success == 0)
            throw new InvalidOperationException($"Shader compilation failed: {GL.GetShaderInfoLog(shader)}");
    }

    private void CheckShaderLink() {
        GL.GetProgram(_handle, GetProgramParameterName.LinkStatus, out int success);
        if (success == 0)
            throw new InvalidOperationException($"Shader link failed: {GL.GetProgramInfoLog(_handle)}");
    }

    private static string ReadStream(Stream stream) {
        if (stream.CanSeek) stream.Position = 0;
        using StreamReader reader = new(stream, leaveOpen: true);
        return reader.ReadToEnd();
    }
}

internal unsafe sealed class GLGraphicsBuffer : IGraphicsBuffer {
    public int Handle { get; }
    public int Size { get; }
    public GraphicsBufferUsage Usage { get; }
    private readonly BufferTarget _target;
    private bool _mapped;

    public GLGraphicsBuffer(GraphicsBufferDescription description) {
        if (description.Size <= 0) 
            throw new ArgumentOutOfRangeException(nameof(description));
        
        Size = description.Size;
        Usage = description.Usage;
        _target = ToTarget(Usage);
        Handle = GL.GenBuffer();

        GL.BindBuffer(_target, Handle);
        GL.BufferData(_target, Size, IntPtr.Zero, ToHint(description.Access));
        GL.BindBuffer(_target, 0);
    }

    public void SetData(ReadOnlySpan<byte> data, int offset = 0) {
        Update(data, offset);
    }

    internal void BindVertexBuffer() {
        GL.BindBuffer(BufferTarget.ArrayBuffer, Handle);
    }

    internal void BindIndexBuffer() {
        GL.BindBuffer(BufferTarget.ElementArrayBuffer, Handle);
    }

    public void Update(ReadOnlySpan<byte> data, int offset = 0) {
        ValidateRange(data.Length, offset);
        GL.BindBuffer(_target, Handle);
        GL.BufferSubData(_target, (IntPtr)offset, data.Length, data.ToArray());
        GL.BindBuffer(_target, 0);
    }

    public Span<byte> Map() {
        if (_mapped)
            throw new InvalidOperationException("OpenGL buffer is already mapped.");
        GL.BindBuffer(_target, Handle);
        IntPtr pointer = GL.MapBuffer(_target, BufferAccess.WriteOnly);
        if (pointer == IntPtr.Zero) {
            GL.BindBuffer(_target, 0);
            throw new InvalidOperationException("OpenGL buffer mapping failed.");
        }
        _mapped = true;
        return new Span<byte>((void*)pointer, Size);
    }

    public void Unmap() {
        if (!_mapped) return;
        GL.UnmapBuffer(_target);
        GL.BindBuffer(_target, 0);
        _mapped = false;
    }

    public void Dispose() {
        if (_mapped) Unmap();
        if (Handle != 0) 
            GL.DeleteBuffer(Handle);
    }

    private void ValidateRange(int length, int offset) {
        if (offset < 0 || length < 0 || offset > Size - length)
            throw new ArgumentOutOfRangeException(nameof(offset));
    }

    private static BufferTarget ToTarget(GraphicsBufferUsage usage) => usage switch {
        GraphicsBufferUsage.Index => BufferTarget.ElementArrayBuffer,
        GraphicsBufferUsage.Uniform => BufferTarget.UniformBuffer,
        GraphicsBufferUsage.Storage => BufferTarget.ShaderStorageBuffer,
        _ => BufferTarget.ArrayBuffer
    };

    private static BufferUsageHint ToHint(GraphicsBufferAccess access) => access switch {
        GraphicsBufferAccess.Dynamic => BufferUsageHint.DynamicDraw,
        GraphicsBufferAccess.Stream => BufferUsageHint.StreamDraw,
        _ => BufferUsageHint.StaticDraw
    };
}

internal sealed class GLGraphicsTexture : IGraphicsTexture {
    public int Handle { get; }
    public int Width { get; }
    public int Height { get; }
    public GraphicsTextureFormat Format { get; }

    public GLGraphicsTexture(GraphicsTextureDescription description) {
        if (description.Width <= 0 || description.Height <= 0)
            throw new ArgumentOutOfRangeException(nameof(description));

        Width = description.Width;
        Height = description.Height;
        Format = description.Format;
        Handle = GL.GenTexture();

        GL.BindTexture(TextureTarget.Texture2D, Handle);

        GL.TexParameter(
            TextureTarget.Texture2D, 
            TextureParameterName.TextureMinFilter,
            (int)(description.GenerateMipmaps ? TextureMinFilter.LinearMipmapLinear : TextureMinFilter.Linear)
        );

        GL.TexParameter(
            TextureTarget.Texture2D,
            TextureParameterName.TextureMagFilter,
            (int)TextureMagFilter.Linear
        );

        GL.TexImage2D(
            TextureTarget.Texture2D, 
            0, ToInternalFormat(Format),
            Width, Height, 0,
            ToPixelFormat(Format),
            PixelType.UnsignedByte, IntPtr.Zero
        );

        if (description.GenerateMipmaps) 
            GL.GenerateMipmap(GenerateMipmapTarget.Texture2D);

        GL.BindTexture(TextureTarget.Texture2D, 0);
    }

    public void Dispose() {
        if (Handle != 0) GL.DeleteTexture(Handle);
    }

    private static PixelInternalFormat ToInternalFormat(GraphicsTextureFormat format) => format switch {
        GraphicsTextureFormat.Rgb8 => PixelInternalFormat.Rgb8,
        GraphicsTextureFormat.Depth24Stencil8 => PixelInternalFormat.Depth24Stencil8,
        _ => PixelInternalFormat.Rgba8
    };

    private static PixelFormat ToPixelFormat(GraphicsTextureFormat format) {
        return format switch {
            GraphicsTextureFormat.Rgb8 => PixelFormat.Rgb,
            GraphicsTextureFormat.Depth24Stencil8 => PixelFormat.DepthStencil,
            _ => PixelFormat.Rgba
        };
    }
}

internal sealed class GLGraphicsPipeline : IGraphicsPipeline {
    private readonly IGraphicsShader _shader;
    private readonly GraphicsVertexLayout _layout;
    private readonly int _vao;
    private bool _disposed;

    public GLGraphicsPipeline(IGraphicsShader shader, GraphicsVertexLayout layout) {
        _shader = shader ?? throw new ArgumentNullException(nameof(shader));
        _layout = layout ?? throw new ArgumentNullException(nameof(layout));
        if (layout.Stride <= 0)
            throw new ArgumentOutOfRangeException(nameof(layout));
        _vao = GL.GenVertexArray();
    }

    public void Bind() {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _shader.Use();
        GL.BindVertexArray(_vao);
    }

    internal void BindVertexBuffer(int handle) {
        ObjectDisposedException.ThrowIf(_disposed, this);
        GL.BindVertexArray(_vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, handle);
        foreach (GraphicsVertexElement element in _layout.Elements) {
            GL.EnableVertexAttribArray(element.Location);
            GL.VertexAttribPointer(
                element.Location, element.ComponentCount,
                VertexAttribPointerType.Float, false,
                _layout.Stride, element.Offset);
        }
    }

    internal void BindIndexBuffer(int handle) {
        ObjectDisposedException.ThrowIf(_disposed, this);
        GL.BindVertexArray(_vao);
        GL.BindBuffer(BufferTarget.ElementArrayBuffer, handle);
    }

    public void Dispose() {
        if (_disposed) return;
        _disposed = true;
        if (_vao != 0) GL.DeleteVertexArray(_vao);
    }
}
