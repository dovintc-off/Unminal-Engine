// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Core.Scripting.Script;

using Unminal.Core.PlayerCamera;

[SupportedOSPlatform("windows")]
public abstract class Script {
    public Camera? camera { get; set; }
    
    public virtual void Load(Matrix4 initialProjection)  {
        if (camera == null) camera = new Camera(new Vector3(0, 0, 0), -90.0f, 0.0f);
    }
    public virtual void Update() { 
        if (Engine.Player.CameraObj == null) return;
    }
    public virtual void Draw(){}
    public virtual void Unload(){}
}