// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Graphics.Abstractions;

public interface IGraphicsCommandList : IDisposable {
    void Begin();
    void End();
    void SetPipeline(IGraphicsPipeline pipeline);
    void SetVertexBuffer(IGraphicsBuffer buffer);
    void SetIndexBuffer(IGraphicsBuffer buffer);
    void Draw(int vertexCount);
    void DrawIndexed(int indexCount);
}
