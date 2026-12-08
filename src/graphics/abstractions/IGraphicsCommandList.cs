namespace Unminal.Graphics.Abstractions;

public interface IGraphicsCommandList : IDisposable {
    void Begin();
    void End();
    void Draw(int vertexCount);
    void DrawIndexed(int indexCount);
}
