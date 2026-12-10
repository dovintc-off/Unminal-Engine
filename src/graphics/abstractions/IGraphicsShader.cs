// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Graphics.Abstractions;

public interface IGraphicsShader : IDisposable {
    nint Handle { get; }
    byte[]? VertexSpirV { get; }
    byte[]? FragmentSpirV { get; }
    void Use();
    void SetVector3(string name, Vector3 vector);
    void SetMatrix4(string name, Matrix4 matrix);
}
