namespace Unminal.Graphics.Backends.OpenGL;

using Unminal.Graphics.Abstractions;

public class GLGraphicsDevice : IGraphicsDevice {
    public void Initialize() {
        // TODO: OpenGL initialization
    }

    public void BeginFrame() {
        // TODO
    }

    public void EndFrame() {
        // TODO
    }

    public void Draw(int vertexCount) {
        // TODO
    }

    public void DrawIndexed(int indexCount) {
        // TODO
    }

    public IGraphicsBuffer CreateBuffer(int size) {
        throw new NotImplementedException();
    }

    public IGraphicsTexture CreateTexture(int width, int height) {
        throw new NotImplementedException();
    }

    public void Dispose() {
        // TODO: Release backend resources
    }
}