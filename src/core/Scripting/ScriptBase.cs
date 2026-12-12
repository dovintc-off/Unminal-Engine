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
    public GraphicsType graphics {get;}
    public Camera? camera { get; set; }
    internal void ApplyWindowSettings() {
        if (Window == null) return;

        Window.Title = Name;
        Window.ClientSize = Size;
        Window.Location = Location;
        Window.IsVisible = IsVisible;
        Window.UpdateFrequency = UpdateFrequency;
        Window.VSync = IsVsync;
    }
    public Script(WindowSettings? settings = null) {
        settings ??= WindowSettings.Default;

        this.Name = settings.Name;
        this.Size = settings.Size;
        this.IsVisible = settings.IsVisible;
        this.Location = settings.Location;
        this.IsVsync = settings.IsVsync;
        this.UpdateFrequency = settings.UpdateFrequency;
        this.graphics = settings.Graphics;
    }

    public virtual void Load(Matrix4 initialProjection)  {
        if (camera == null) camera = new Camera(new Vector3(0, 0, 0), -90.0f, 0.0f);
    }

    public virtual void Update(float dt) { 
        if (Engine.Player.CameraObj == null) return;        
    }
    public virtual void Draw(float dt){}
    public virtual void Unload(){}
}

public class WindowSettings {
    public WindowSettings(
        string name = "game on Unminal Engine(c)",
        Vector2i? size = null,
        bool isVisible = true,
        VSyncType isVsync = VSyncType.off,
        Vector2i? location = null,
        int updateFrequency = 60,
        GraphicsType graphics = GraphicsType.OpenGL
    ) {
        Name = name;
        Size = size ?? new Vector2i(1200, 700);
        IsVisible = isVisible;
        IsVsync = isVsync;
        UpdateFrequency = updateFrequency;
        Location = location ?? new Vector2i(0, 70);
        Graphics = graphics;
    }
    
    public string Name {get; set;} = "game on Unminal Engine(c)";
    public Vector2i Size = new Vector2i(1200, 700);
    public bool IsVisible {get; set;} = true;
    public VSyncType IsVsync {get; set;} = VSyncType.off;
    public Vector2i Location {get; set;} = new Vector2i(0, 70);
    public int UpdateFrequency {get; set;} = 60;
    public GraphicsType Graphics {get; set;} = GraphicsType.OpenGL;
    public static WindowSettings Default => new WindowSettings();
}