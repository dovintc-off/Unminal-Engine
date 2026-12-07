namespace Unminal.Graphics.Abstractions;

public interface IGraphicsDevice : IDisposable {
    void Initialize();

    // Frame lifecycle
    void BeginFrame();
    void EndFrame();

    // Drawing
    void Draw(int vertexCount);
    void DrawIndexed(int indexCount);

    // Resources
    IGraphicsBuffer CreateBuffer(int size);
    IGraphicsTexture CreateTexture(int width, int height);
}