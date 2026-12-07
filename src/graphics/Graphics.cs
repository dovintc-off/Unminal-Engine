namespace Unminal.Graphics;

using Unminal.Graphics.Abstractions;
using Unminal.Graphics.Backends.OpenGL;

public static class Graphics {
    public static IGraphicsDevice Device {get; private set;} = null!;

    public static GraphicsType Type {get; private set;}

    private static bool _initialized;

    public static void Initialize(GraphicsType type) {
        if (_initialized)
            throw new InvalidOperationException("Graphics is already initialized.");

        Device = type switch {
            GraphicsType.OpenGL => new GLGraphicsDevice(),

            GraphicsType.Vulkan => throw new NotSupportedException("Vulkan backend is not implemented yet."),

            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };

        Type = type;

        Device.Initialize();
        _initialized = true;
    }

    public static void Shutdown() {
        if (!_initialized)
            return;

        Device.Dispose();

        Device = null!;
        _initialized = false;
    }
}