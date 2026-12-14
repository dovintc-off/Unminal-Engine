// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
namespace Unminal.Main;

using System.Diagnostics;

using Unminal.Core.Scripting.Script;
using Unminal.Graphics;

public unsafe sealed class Main : IDisposable {
    private readonly GraphicsType _graphicsType;
    private readonly Script? _pendingScript;
    private Window* _window;
    private bool _running;
    private bool _disposed;
    private double _startTime;
    private int _framebufferWidth;
    private int _framebufferHeight;
    private int _updateFrequency = 60;
    private bool _graphicsInitialized;
    private string _title = " ";
    private bool _visible;
    private VSyncType _vSync = VSyncType.off;
    private double FixedStep = 1.0 / 60.0;
    private double lastTime = GLFW.GetTime();
    private double accumulator = 0.0;
    private double _fpsTimer;
    private int _fpsFrames;
    private bool _framebufferUnavailable;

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

    public int UpdateFrequency {
        get => _updateFrequency; 
        set {
            if (value <= 0) throw new ArgumentOutOfRangeException(nameof(value));
            _updateFrequency = value;
            FixedStep = 1.0 / value;
        }
    }

    public Main(Script script) {
        _pendingScript = script;
        _graphicsType = script.graphics;
        Engine.CurrentWindow = this;
    }

    public void OnLoad() {
        ConfigureWindowHints();


        Vector2i size = _pendingScript?.Size ?? new Vector2i(1280, 720);
        string title = _pendingScript?.Name ?? Title;

        _window = GLFW.CreateWindow(size.X, size.Y, title, null, null);
        if (_window == null) throw new InvalidOperationException("GLFW window creation failed.");

        if (_graphicsType == GraphicsType.OpenGL) {
            // Cretae window
            GLFW.MakeContextCurrent(_window);
            GL.LoadBindings(new GLFWBindingsContext());
        }

        GLFW.GetFramebufferSize(_window, out _framebufferWidth, out _framebufferHeight);
        Graphics.Initialize(_graphicsType, new GraphicsDeviceCreateInfo(
            _framebufferWidth, _framebufferHeight, Engine.DebugMode, (nint)_window));
        _graphicsInitialized = true;

        _pendingScript?.ApplyWindowSettings();

        ApplyAspectCorrectViewport(_framebufferWidth, _framebufferHeight);

        _running = true;
        _startTime = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
        _pendingScript?.Load(new Matrix4());
        
        RunLoop();   
    }

    public void OnUnload() {
        _running = false;

        if (_graphicsInitialized && _graphicsType == GraphicsType.Vulkan) Graphics.Device.WaitIdle();
        _pendingScript?.Unload();

        if (_graphicsInitialized) {
            Graphics.Shutdown();
            _graphicsInitialized = false;
        }
        
        if (_window != null) {
            GLFW.DestroyWindow(_window);
            _window = null;
        }

        if (ReferenceEquals(Engine.CurrentWindow, this))
            Engine.CurrentWindow = null;

        GLFW.Terminate();   
    }

    public void Update(double dt) {
        Engine.DeltaTime = (float)dt;
        _pendingScript?.Update((float)dt);
    }

    public void Draw(double dt, double alpha) {
        Graphics.Device.BeginFrame();
        // Update Script
        // _pendingScript?.Draw((float)dt);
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
        lastTime = GLFW.GetTime();
        _fpsTimer = lastTime;
        _fpsFrames = 0;

        while (_running && !GLFW.WindowShouldClose(_window)) {
            double curTime = GLFW.GetTime();
            double deltat = curTime - lastTime;
            lastTime = curTime;

            if (deltat > 0.25) deltat = 0.25f;

            accumulator += deltat;

            while (accumulator >= FixedStep) {
                Update(FixedStep);
                accumulator -= FixedStep;
            }

            double alpha = accumulator / FixedStep;
            Draw(deltat, alpha);

            _fpsFrames++;
            double fpsNow = GLFW.GetTime();
            double fpsElapsed = fpsNow - _fpsTimer;
            if (fpsElapsed >= 1.0) {
                double fps = _fpsFrames / fpsElapsed;
                double frameTimeMs = 1000.0 / fps;
                System.Console.WriteLine(
                    $"Graphics: {_graphicsType}; VSync: {Graphics.Device.vSync}; " +
                    $"FPS: {fps:F1}; Frame time: {frameTimeMs:F2} ms");
                _fpsTimer = fpsNow;
                _fpsFrames = 0;
            }

            GLFW.PollEvents();
            GLFW.GetFramebufferSize(_window, out int width, out int height);

            if (width <= 0 || height <= 0) {
                if (!_framebufferUnavailable) {
                    System.Console.WriteLine(
                        $"Framebuffer unavailable: {width}x{height}; rendering is paused.");
                    _framebufferUnavailable = true;
                }
                continue;
            }

            if (_framebufferUnavailable) {
                System.Console.WriteLine(
                    $"Framebuffer restored: {width}x{height}; rendering resumed.");
                _framebufferUnavailable = false;
            }

            if (width != _framebufferWidth || height != _framebufferHeight) {
                System.Console.WriteLine($"Framebuffer resize: {width}x{height}");
                _framebufferWidth = width;
                _framebufferHeight = height;
                Graphics.Device.Resize(width, height);
                ApplyAspectCorrectViewport(width, height);
            }
        }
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
