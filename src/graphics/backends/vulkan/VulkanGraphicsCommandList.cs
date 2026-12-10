// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Graphics.Backends.Vulkan;

using Unminal.Graphics.Abstractions;

internal sealed class VulkanGraphicsCommandList : IGraphicsCommandList {
    private readonly VulkanGraphicsDevice _device;
    private bool _recording;
    private bool _disposed;

    public VulkanGraphicsCommandList(VulkanGraphicsDevice device) {
        _device = device;
    }

    public void Begin() {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _device.EnsureReady();
        if (_recording)
            throw new InvalidOperationException("Command list is already recording.");
        _recording = true;
    }

    public void End() {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_recording)
            throw new InvalidOperationException("Command list is not recording.");
        _recording = false;
    }

    public void SetPipeline(IGraphicsPipeline pipeline) {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (pipeline is not VulkanGraphicsPipeline vulkanPipeline)
            throw new ArgumentException("Pipeline belongs to another graphics backend.", nameof(pipeline));
        vulkanPipeline.Bind(_device.CommandBuffer);
    }

    public void SetVertexBuffer(IGraphicsBuffer buffer) {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (buffer is not VulkanGraphicsBuffer vulkanBuffer)
            throw new ArgumentException("Buffer belongs to another graphics backend.", nameof(buffer));
        vulkanBuffer.BindVertexBuffer(_device.CommandBuffer);
    }

    public void SetIndexBuffer(IGraphicsBuffer buffer) {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (buffer is not VulkanGraphicsBuffer vulkanBuffer)
            throw new ArgumentException("Buffer belongs to another graphics backend.", nameof(buffer));
        vulkanBuffer.BindIndexBuffer(_device.CommandBuffer);
    }

    public void Draw(int vertexCount) {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _device.Draw(vertexCount);
    }

    public void DrawIndexed(int indexCount) {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _device.DrawIndexed(indexCount);
    }

    public void Dispose() {
        _disposed = true;
        _recording = false;
    }
}
