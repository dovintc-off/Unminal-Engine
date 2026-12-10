// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Graphics.Abstractions;

public interface IGraphicsTexture : IDisposable {
    int Width { get; }
    int Height { get; }
    
    GraphicsTextureFormat Format { get; }
}