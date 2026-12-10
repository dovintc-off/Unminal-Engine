// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Graphics.Backends.Vulkan;

using Unminal.Graphics;
using Unminal.Graphics.Abstractions;

internal sealed class VulkanGraphicsTexture : IGraphicsTexture {
    public int Width { get; }
    public int Height { get; }
    public GraphicsTextureFormat Format { get; }

    public VulkanGraphicsTexture(GraphicsTextureDescription description) {
        if (description.Width <= 0 || description.Height <= 0)
            throw new ArgumentOutOfRangeException(nameof(description));

        throw new NotSupportedException(
            "Vulkan textures require image memory, image views and sampler allocation, which is not implemented yet.");
    }

    public void Dispose() { }
}
