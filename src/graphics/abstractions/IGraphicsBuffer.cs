namespace Unminal.Graphics.Abstractions;

public interface IGraphicsBuffer : IDisposable {
    int Size { get; }
    GraphicsBufferUsage Usage { get; }
}