// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Graphics.Abstractions;

public interface IGraphicsBuffer : IDisposable {
    int Size { get; }
    GraphicsBufferUsage Usage { get; }
    void SetData(ReadOnlySpan<byte> data, int offset = 0);
    void Update(ReadOnlySpan<byte> data, int offset = 0);
    Span<byte> Map();
    void Unmap();
}
