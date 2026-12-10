// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Core.Scripting.Script;

using Unminal.Core.PlayerCamera;
using Unminal.Graphics;

public abstract class Script {
    private Main.Main? Window => Engine.CurrentWindow;
    public string Name {get; protected set {
        field = value; 
        if (Window == null) return;
        Window.Title = value;
    }}
    public int Width {get => Size.X; protected set {
            if (value <= 0)
                throw new ArgumentOutOfRangeException(nameof(Width));
            Size = new Vector2i(value, Size.Y);
    }}
    public int Height {get => Size.Y; protected set {
            if (value <= 0)
                throw new ArgumentOutOfRangeException(nameof(Height));
            Size = new Vector2i(Size.X, value);
    }}
    public Vector2i Size {get; protected set {
        if (value.X <= 0 || value.Y <= 0)
            throw new ArgumentOutOfRangeException(nameof(value));
        field = value; 
        if (Window == null) return;
        Window.ClientSize = value;
    }}
    public bool IsVisible {get; protected set {
        field = value; 
        if (Window == null) return;
        Window.IsVisible = value;
    }}
    public Vector2i Location {get; protected set {
        field = value; 
        if (Window == null) return;
        Window.Location = value;
    }}
    public VSyncType IsVsync {get; protected set {
        field = value;
        if (Window == null) return;
        if (value == VSyncType.on) {
            Window.VSync = VSyncType.on;   
        } else if (value == VSyncType.adaptive) {
            Window.VSync = VSyncType.adaptive;
        } else {
            Window.VSync = VSyncType.off;
        }
    }}
    public int UpdateFrequency {get; protected set {
        field = value;
        if (value < 0) {
            throw new ArgumentOutOfRangeException(nameof(value));
        }
        if (Window == null) return;
        Window.UpdateFrequency = field;
    }}
    public Camera? camera { get; set; }
    internal void ApplyWindowSettings() {
        if (Window == null) return;
        Window.Title = Name;
        Window.ClientSize = new Vector2i(Width, Height);
        Window.IsVisible = IsVisible;
        Window.Location = Location;
    }
    public Script(WindowSettings? settings = null) {
        settings ??= WindowSettings.Default;

        this.Name = settings.Name;
        this.Width = settings.Width;
        this.Height = settings.Height;
        this.IsVisible = settings.IsVisible;
        this.Location = settings.Location;
        this.IsVsync = settings.IsVsync;
        this.UpdateFrequency = settings.UpdateFrequency;
    }

    public virtual void Load(Matrix4 initialProjection)  {
        if (camera == null) camera = new Camera(new Vector3(0, 0, 0), -90.0f, 0.0f);
    }

    public virtual void Update() { 
        if (Engine.Player.CameraObj == null) return;        
    }
    public virtual void Draw(){}
    public virtual void Unload(){}
}

public class WindowSettings {
    public string Name {get; set;} = "game on Unminal Engine(c)";
    public int Width {get; set;} = 1200;
    public int Height {get; set;} = 700;
    public bool IsVisible {get; set;} = true;
    public VSyncType IsVsync {get; set;} = VSyncType.off;
    public Vector2i Location {get; set;} = new Vector2i(0, 0);
    public int UpdateFrequency {get; set;} = 60;
    public GraphicsType Graphics {get; set;} = GraphicsType.OpenGL;
    public static WindowSettings Default => new WindowSettings();
}