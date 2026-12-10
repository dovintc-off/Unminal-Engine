// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
namespace Unminal.Main;

using System.Diagnostics;
using Unminal.Core.ObjLoader;
using Unminal.Core.Scripting.Script;
using Unminal.Graphics;
using Unminal.Graphics.MeshProgram;
using Unminal.Graphics.Objects;
using Unminal.Graphics.ShaderProgram;

public unsafe sealed class Main : IDisposable {
    private readonly GraphicsType _graphicsType;
    private readonly Script? _pendingScript;
    private Window* _window;
    private bool _running;
    private bool _disposed;
    private double _startTime;
    private int _targetFPS;
    private int _framebufferWidth;
    private int _framebufferHeight;
    private string _title = "Unminal Engine";
    private bool _visible;
    private GameObject? _cube;
    private VSyncType _vSync = VSyncType.off;
    private double FixedStep = 1.0 / 60.0;
    private double lastTime = GLFW.GetTime();
    private double accumulator = 0.0;

    public nint NativeWindow => (nint)_window;
    public string Title {
        get => _title;
        set { 
            _title = value; 
            if (_window != null) 
                GLFW.SetWindowTitle(_window, value); 
        }
    }

    public Vector2i ClientSize {
        get => new(_framebufferWidth, _framebufferHeight);
        set {
            if (value.X <= 0 || value.Y <= 0) 
                throw new ArgumentOutOfRangeException(nameof(value));
            _framebufferWidth = value.X; _framebufferHeight = value.Y;

            if (_window != null) 
                GLFW.SetWindowSize(_window, value.X, value.Y);
        }
    }

    public Vector2i Location {
        get {
            int x = 0, y = 0;
            if (_window != null) 
                GLFW.GetWindowPos(_window, out x, out y); 
            return new(x, y);
        
        }
        set { if (_window != null) GLFW.SetWindowPos(_window, value.X, value.Y); }
    }

    public bool IsVisible {
        get => _visible;
        set {
            if (_window != null) {
                if (value) 
                    GLFW.ShowWindow(_window);
                else 
                    GLFW.HideWindow(_window);
            }
            _visible = value; }
    }

    public VSyncType VSync {
        get => _vSync;
        set {
            _vSync = value;
            if (_window != null)
                Graphics.Device.SetVSync(value);
        }
    }

    public int UpdateFrequency { get; set; } = 60;

    public Main(GraphicsType graphicsType) {
        _graphicsType = graphicsType;
    }

    // Compatibility constructor
    public Main(Script script) : this(GraphicsType.OpenGL) {
        _pendingScript = script;   
    }

    public void OnLoad() {
        ConfigureWindowHints();
        _window = GLFW.CreateWindow(1280, 720, Title, null, null);

        if (_window == null) throw new InvalidOperationException("GLFW window creation failed.");

        if (_graphicsType == GraphicsType.OpenGL) {
            // Cretae window
            GLFW.MakeContextCurrent(_window);
            GL.LoadBindings(new GLFWBindingsContext());
        }

        GLFW.GetFramebufferSize(_window, out _framebufferWidth, out _framebufferHeight);
        Graphics.Initialize(_graphicsType, new GraphicsDeviceCreateInfo(
            _framebufferWidth, _framebufferHeight, Engine.DebugMode, (nint)_window));

        CreateCubeTestObject();
        ApplyAspectCorrectViewport(_framebufferWidth, _framebufferHeight);

        VSync = VSyncType.on;
        IsVisible = true;
        _running = true;
        _startTime = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

        RunLoop();   
    }

    public void OnUnload() {
        _running = false;
        if (_cube != null && _graphicsType == GraphicsType.Vulkan)
            Graphics.Device.WaitIdle();
        _cube?.Dispose();
        _cube = null;
        Graphics.Shutdown();
        
        if (_window != null) {
            GLFW.DestroyWindow(_window);
            _window = null;
        }

        GLFW.Terminate();   
    }

    public void Update(double dt) {
        _cube?.Rotate(45f, "y");
        _cube?.Rotate(45f, "x");
    }

    public void Draw(double dt, double alpha) {
        double now = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
        float t = (float)(now - _startTime);
        Engine.DeltaTime = (float)dt;
        Graphics.Device.SetClearColor(MathF.Sin(t) * 0.25f + 0.25f, 0.15f, 0.35f, 1f);

        Graphics.Device.BeginFrame();
        _cube?.Draw();
        Graphics.Device.EndFrame();
        if (_graphicsType == GraphicsType.OpenGL) GLFW.SwapBuffers(_window);
    }

    public void Run() {
        ThrowIfDisposed();
        if (!GLFW.Init()) 
            throw new InvalidOperationException("GLFW initialization failed.");
        
        try {
            OnLoad();
        } finally {
            OnUnload();
        }
    }

    private void ConfigureWindowHints() {
        if (_graphicsType == GraphicsType.Vulkan) {
            GLFW.WindowHint(WindowHintClientApi.ClientApi, ClientApi.NoApi);
            return;
        }

        GLFW.WindowHint(WindowHintClientApi.ClientApi, ClientApi.OpenGlApi);
        GLFW.WindowHint(WindowHintInt.ContextVersionMajor, 3);
        GLFW.WindowHint(WindowHintInt.ContextVersionMinor, 3);
        GLFW.WindowHint(WindowHintOpenGlProfile.OpenGlProfile, OpenGlProfile.Core);
        GLFW.WindowHint(WindowHintBool.OpenGLForwardCompat, true);
    }

    private void RunLoop() {
        while (_running && !GLFW.WindowShouldClose(_window)) {
            double curTime = GLFW.GetTime();
            double deltat = curTime - lastTime;

            if (deltat > 0.25) deltat = 0.25f;

            accumulator += deltat;

            while (accumulator >= FixedStep) {
                Update(FixedStep);
                accumulator -= FixedStep;
            }

            double alpha = accumulator / FixedStep;
            Draw(FixedStep, alpha);

            GLFW.PollEvents();
            GLFW.GetFramebufferSize(_window, out int width, out int height);

            if (width <= 0 || height <= 0) continue;
            if (width != _framebufferWidth || height != _framebufferHeight) {
                _framebufferWidth = width;
                _framebufferHeight = height;
                Graphics.Device.Resize(width, height);
                ApplyAspectCorrectViewport(width, height);
            }
        }
    }

    private void CreateCubeTestObject() {
        const string cubePath = @"C:\src\cs\Unminal-Engine\dev\cube.obj";

        using FileStream cubeStream = File.OpenRead(cubePath);
        ObjModel model = ObjLoader.Load(cubeStream);
        Mesh mesh = new(model.Vertices, model.Indices, [3, 3]);

        string shaderPrefix = _graphicsType == GraphicsType.Vulkan ? "vk-main" : "gl-main";
        string shaderDirectory = @"C:\src\cs\Unminal-Engine\Assets\shaders";
        using FileStream vertexStream = File.OpenRead(Path.Combine(shaderDirectory, $"{shaderPrefix}.vert"));
        using FileStream fragmentStream = File.OpenRead(Path.Combine(shaderDirectory, $"{shaderPrefix}.frag"));
        Shader shader = new(vertexStream, fragmentStream);
        _cube = new GameObject(mesh, shader);
        _cube.ApplyTransformToMesh = true;
    }

    private void ApplyAspectCorrectViewport(int width, int height) {
        if (_graphicsType != GraphicsType.OpenGL || width <= 0 || height <= 0) return;
        int size = Math.Min(width, height);
        GL.Viewport((width - size) / 2, (height - size) / 2, size, size);
    }

    // In feature
    public float GetMouseWhellDelta() => 0f;
    public void RegisterDraw(int indexCount) { }
    public void RegisterMeshLoaded(int indexCount) { }
    public void RegisterMeshUnloaded(int indexCount) { }
    public void Dispose() { if (!_disposed) { _disposed = true; _running = false; } }
    private void ThrowIfDisposed() { 
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
