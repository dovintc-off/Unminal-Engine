namespace Unminal.Graphics.Abstractions;

public interface IGraphicsDevice : IDisposable {
    GraphicsCapabilities Capabilities {get;}
    void Initialize(GraphicsDeviceCreateInfo info);

    // Frame lifecycle
    void BeginFrame();
    void EndFrame();

    IGraphicsCommandList CreateCommandList();

    // Drawing
    void Draw(int vertexCount);
    void DrawIndexed(int indexCount);

    // Resources
    IGraphicsBuffer CreateBuffer(in GraphicsBufferDescription description);
    IGraphicsTexture CreateTexture(in GraphicsTextureDescription description);
}