// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Graphics;

using Unminal.Graphics.Abstractions;
using Unminal.Graphics.Backends.OpenGL;
using Unminal.Graphics.Backends.Vulkan;

public static class Graphics {
    private static IGraphicsDevice? _device;
    public static IGraphicsDevice Device => _device
        ?? throw new InvalidOperationException("Graphics has not been initialized.");

    public static GraphicsType Type {get; private set;}

    private static bool _initialized;

    public static void Initialize(GraphicsType type, GraphicsDeviceCreateInfo? info = null) {
        if (_initialized)
            throw new InvalidOperationException("Graphics is already initialized.");

        _device = type switch {
            GraphicsType.OpenGL => new GLGraphicsDevice(),

            GraphicsType.Vulkan => new VulkanGraphicsDevice(),

            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };

        Type = type;

        _device.Initialize(info ?? new GraphicsDeviceCreateInfo(1, 1));
        _initialized = true;
    }

    public static void Clear(Vector4 color) {
        if (_device == null) return;
        _device.SetClearColor(color.X, color.Y, color.Z, color.W);
    }

    public static void Clear(Vector3 color) => Clear(new Vector4(color, 1));

    public static void Shutdown() {
        if (!_initialized) return;
        _device?.Dispose();
        _device = null;
        _initialized = false;
    }
}

public enum VSyncType {
    on, off, adaptive
}