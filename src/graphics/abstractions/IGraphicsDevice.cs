// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Graphics.Abstractions;

public interface IGraphicsDevice : IDisposable {
    GraphicsCapabilities Capabilities {get;}
    VSyncType vSync {get;}
    void Initialize(GraphicsDeviceCreateInfo info);

    // Frame lifecycle
    void BeginFrame();
    void EndFrame();
    void SetClearColor(float r, float g, float b, float a = 1f);
    void Resize(int width, int height);
    void WaitIdle();
    void SetVSync(VSyncType type );

    IGraphicsCommandList CreateCommandList();
    IGraphicsShader CreateShader(Stream vertexShader, Stream fragmentShader);
    IGraphicsPipeline CreatePipeline(IGraphicsShader shader, GraphicsVertexLayout layout);

    // Drawing
    void Draw(int vertexCount);
    void DrawIndexed(int indexCount);

    // Resources
    IGraphicsBuffer CreateBuffer(in GraphicsBufferDescription description);
    IGraphicsTexture CreateTexture(in GraphicsTextureDescription description);

}
