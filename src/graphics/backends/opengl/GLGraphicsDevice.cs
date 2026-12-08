namespace Unminal.Graphics.Backends.OpenGL;

using Unminal.Graphics.Abstractions;

public sealed class GLGraphicsDevice : IGraphicsDevice {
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

    public IGraphicsCommandList CreateCommandList() {
        EnsureReady();
        return new GLGraphicsCommandList();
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

internal sealed class GLGraphicsBuffer : IGraphicsBuffer {
    public int Handle { get; }
    public int Size { get; }
    public GraphicsBufferUsage Usage { get; }

    public GLGraphicsBuffer(GraphicsBufferDescription description) {
        if (description.Size <= 0) 
            throw new ArgumentOutOfRangeException(nameof(description));
        
        Size = description.Size;
        Usage = description.Usage;
        Handle = GL.GenBuffer();

        GL.BindBuffer(ToTarget(Usage), Handle);
        GL.BufferData(ToTarget(Usage), Size, IntPtr.Zero, ToHint(description.Access));
        GL.BindBuffer(ToTarget(Usage), 0);
    }

    public void Dispose() {
        if (Handle != 0) 
            GL.DeleteBuffer(Handle);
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
