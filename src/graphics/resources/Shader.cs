namespace Unminal.Graphics.ShaderProgram;

using Unminal.Graphics;
using Unminal.Graphics.Abstractions;

/// <summary>
/// Legacy-compatible shader facade. Backend-specific compilation is implemented
/// by IGraphicsDevice and is never performed directly in this class.
/// </summary>
public sealed class Shader : IDisposable {
    private readonly IGraphicsShader _shader;
    private bool _disposed;

    public int Handle => checked((int)_shader.Handle);
    public byte[]? VertexSpirV => _shader.VertexSpirV;
    public byte[]? FragmentSpirV => _shader.FragmentSpirV;

    public IGraphicsPipeline CreatePipeline(GraphicsVertexLayout layout) {
        ThrowIfDisposed();
        return Graphics.Device.CreatePipeline(_shader, layout);
    }

    public Shader(Stream vertFile, Stream fragFile) {
        if (vertFile == null || fragFile == null)
            throw new ArgumentNullException(vertFile == null ? nameof(vertFile) : nameof(fragFile));
        _shader = Graphics.Device.CreateShader(vertFile, fragFile);
    }

    public void Use() {
        ThrowIfDisposed();
        _shader.Use();
    }

    // Kept for source compatibility. Backend creation performs these checks.
    public void CheckShaderCompilation(int shaderId) { ThrowIfDisposed(); }
    public void CheckShaderLink() { ThrowIfDisposed(); }

    public void SetVector3(string name, Vector3 vector) {
        ThrowIfDisposed();
        _shader.SetVector3(name, vector);
    }

    public void SetMatrix4(string name, Matrix4 matrix) {
        ThrowIfDisposed();
        _shader.SetMatrix4(name, matrix);
    }

    public void Dispose() {
        if (_disposed) return;
        _disposed = true;
        _shader.Dispose();
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);
}
