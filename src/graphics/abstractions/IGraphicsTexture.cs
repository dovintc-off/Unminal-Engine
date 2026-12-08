namespace Unminal.Graphics.Abstractions;

public interface IGraphicsTexture : IDisposable {
    int Width { get; }
    int Height { get; }
    
    GraphicsTextureFormat Format { get; }
}