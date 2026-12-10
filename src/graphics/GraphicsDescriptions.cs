// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Graphics;

public enum GraphicsBufferUsage {
    Vertex,
    Index,
    Uniform,
    Storage
}

public enum GraphicsBufferAccess {
    Static,
    Dynamic,
    Stream
}

public enum GraphicsTextureFormat {
    Rgba8,
    Rgb8,
    Depth24Stencil8
}

public sealed record GraphicsDeviceCreateInfo(
    int Width,
    int Height,
    bool EnableDebug = false,
    nint NativeWindow = 0
    );

public readonly record struct GraphicsBufferDescription(
    int Size,
    GraphicsBufferUsage Usage,
    GraphicsBufferAccess Access = GraphicsBufferAccess.Static
    );

public readonly record struct GraphicsTextureDescription(
    int Width,
    int Height,
    GraphicsTextureFormat Format = GraphicsTextureFormat.Rgba8,
    bool GenerateMipmaps = false
    );

public sealed record GraphicsCapabilities(
    GraphicsType Type,
    string Vendor,
    string Renderer,
    string Version,
    bool DebugOutput
    );

public readonly record struct GraphicsVertexElement(
    int Location,
    int ComponentCount,
    int Offset);

public sealed record GraphicsVertexLayout(
    int Stride,
    IReadOnlyList<GraphicsVertexElement> Elements);
