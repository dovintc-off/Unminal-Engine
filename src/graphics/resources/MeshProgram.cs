// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
namespace Unminal.Graphics.MeshProgram;

using System.Runtime.InteropServices;
using Unminal.Graphics;
using Unminal.Graphics.Abstractions;

public sealed class Mesh : IDisposable {
    private readonly IGraphicsBuffer _vertexBuffer;
    private readonly IGraphicsBuffer _indexBuffer;
    private readonly float[] _sourceVertices;
    private readonly GraphicsVertexLayout _layout;
    private readonly int _indexCount;
    private bool _disposed;

    public int IndexCount => _indexCount;
    public GraphicsVertexLayout Layout => _layout;

    public Mesh(float[] vertices, uint[] indices, int[] attributes) {
        if (vertices == null || indices == null || attributes == null)
            throw new ArgumentNullException();
        if (vertices.Length == 0 || indices.Length == 0)
            throw new ArgumentException("Mesh data cannot be empty.");

        int components = attributes.Sum();
        if (components <= 0 || vertices.Length % components != 0)
            throw new ArgumentException("Vertex data does not match the attribute layout.");

        _indexCount = indices.Length;
        _sourceVertices = (float[])vertices.Clone();
        _layout = new GraphicsVertexLayout(
            components * sizeof(float),
            attributes.Select((count, i) => new GraphicsVertexElement(
                i,
                count,
                attributes.Take(i).Sum() * sizeof(float))).ToArray());

        _vertexBuffer = Graphics.Device.CreateBuffer(new GraphicsBufferDescription(
            vertices.Length * sizeof(float), GraphicsBufferUsage.Vertex));
        _indexBuffer = Graphics.Device.CreateBuffer(new GraphicsBufferDescription(
            indices.Length * sizeof(uint), GraphicsBufferUsage.Index));
        _vertexBuffer.SetData(MemoryMarshal.AsBytes(vertices.AsSpan()));
        _indexBuffer.SetData(MemoryMarshal.AsBytes(indices.AsSpan()));
    }

    public Mesh(float[] vertices, uint[] indices) : this(vertices, indices, [3, 3]) { }

    public void Draw(IGraphicsPipeline pipeline) {
        ObjectDisposedException.ThrowIf(_disposed, this);
        using IGraphicsCommandList commands = Graphics.Device.CreateCommandList();
        commands.Begin();
        commands.SetPipeline(pipeline);
        commands.SetVertexBuffer(_vertexBuffer);
        commands.SetIndexBuffer(_indexBuffer);
        commands.DrawIndexed(_indexCount);
        commands.End();
    }

    internal void ApplyTransform(Matrix4 transform) {
        float[] transformed = (float[])_sourceVertices.Clone();
        for (int i = 0; i < transformed.Length; i += 6) {
            Vector3 position = new(transformed[i], transformed[i + 1], transformed[i + 2]);
            Vector3 result = Vector3.TransformPosition(position, transform);
            transformed[i] = result.X;
            transformed[i + 1] = result.Y;
            transformed[i + 2] = result.Z;
        }

        _vertexBuffer.SetData(MemoryMarshal.AsBytes(transformed.AsSpan()));
    }

    public void Draw() {
        throw new InvalidOperationException("Mesh.Draw requires a graphics pipeline.");
    }

    public void Dispose() {
        if (_disposed) return;
        _disposed = true;
        _vertexBuffer.Dispose();
        _indexBuffer.Dispose();
    }
}
