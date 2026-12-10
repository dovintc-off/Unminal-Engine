// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Graphics.Backends.Vulkan;

using Unminal.Graphics;
using Unminal.Graphics.Abstractions;
using Vortice.Vulkan;

internal unsafe sealed class VulkanGraphicsBuffer : IGraphicsBuffer {
    private readonly VkDeviceApi _deviceApi;
    private readonly VkBuffer _buffer;
    private readonly VkDeviceMemory _memory;
    private readonly IntPtr _mappedPointer;
    private bool _mapped;
    private bool _disposed;

    public int Size { get; }
    public GraphicsBufferUsage Usage { get; }

    public VulkanGraphicsBuffer(
        VkInstanceApi instanceApi,
        VkDeviceApi deviceApi,
        VkPhysicalDevice physicalDevice,
        GraphicsBufferDescription description) {
        if (description.Size <= 0)
            throw new ArgumentOutOfRangeException(nameof(description));

        Size = description.Size;
        Usage = description.Usage;
        _deviceApi = deviceApi;

        VkBufferCreateInfo bufferInfo = new() {
            sType = VkStructureType.BufferCreateInfo,
            size = (ulong)description.Size,
            usage = ToUsage(description.Usage),
            sharingMode = VkSharingMode.Exclusive
        };
        Check(_deviceApi.vkCreateBuffer(in bufferInfo, out _buffer), "vkCreateBuffer");

        try {
            _deviceApi.vkGetBufferMemoryRequirements(_buffer, out VkMemoryRequirements requirements);
            instanceApi.vkGetPhysicalDeviceMemoryProperties(physicalDevice, out VkPhysicalDeviceMemoryProperties memoryProperties);
            uint memoryType = FindMemoryType(
                requirements.memoryTypeBits,
                memoryProperties,
                VkMemoryPropertyFlags.HostVisible | VkMemoryPropertyFlags.HostCoherent);

            VkMemoryAllocateInfo allocateInfo = new() {
                sType = VkStructureType.MemoryAllocateInfo,
                allocationSize = requirements.size,
                memoryTypeIndex = memoryType
            };
            VkDeviceMemory memory;
            Check(_deviceApi.vkAllocateMemory(&allocateInfo, &memory), "vkAllocateMemory");
            _memory = memory;
            Check(_deviceApi.vkBindBufferMemory(_buffer, _memory, 0), "vkBindBufferMemory");
            void* mapped;
            Check(_deviceApi.vkMapMemory(_memory, 0, (ulong)Size, VkMemoryMapFlags.None, &mapped), "vkMapMemory");
            _mappedPointer = (IntPtr)mapped;
        }
        catch {
            if (_buffer.Handle != 0) _deviceApi.vkDestroyBuffer(_buffer);
            throw;
        }
    }

    public void SetData(ReadOnlySpan<byte> data, int offset = 0) {
        Update(data, offset);
    }

    internal void BindVertexBuffer(VkCommandBuffer commandBuffer) {
        VkBuffer buffer = _buffer;
        ulong offset = 0;
        _deviceApi.vkCmdBindVertexBuffers(commandBuffer, 0, 1, &buffer, &offset);
    }

    internal void BindIndexBuffer(VkCommandBuffer commandBuffer) {
        _deviceApi.vkCmdBindIndexBuffer(commandBuffer, _buffer, 0, VkIndexType.Uint32);
    }

    public void Update(ReadOnlySpan<byte> data, int offset = 0) {
        ValidateRange(data.Length, offset);
        data.CopyTo(new Span<byte>((void*)IntPtr.Add(_mappedPointer, offset), data.Length));
    }

    public Span<byte> Map() {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _mapped = true;
        return new Span<byte>((void*)_mappedPointer, Size);
    }

    public void Unmap() {
        _mapped = false;
    }

    public void Dispose() {
        if (_disposed) return;
        _disposed = true;
        if (_mapped) Unmap();
        if (_mappedPointer != IntPtr.Zero) _deviceApi.vkUnmapMemory(_memory);
        if (_buffer.Handle != 0) _deviceApi.vkDestroyBuffer(_buffer);
        if (_memory.Handle != 0) _deviceApi.vkFreeMemory(_memory);
    }

    private void ValidateRange(int length, int offset) {
        if (offset < 0 || length < 0 || offset > Size - length)
            throw new ArgumentOutOfRangeException(nameof(offset));
    }

    private static VkBufferUsageFlags ToUsage(GraphicsBufferUsage usage) => usage switch {
        GraphicsBufferUsage.Index => VkBufferUsageFlags.IndexBuffer,
        GraphicsBufferUsage.Uniform => VkBufferUsageFlags.UniformBuffer,
        GraphicsBufferUsage.Storage => VkBufferUsageFlags.StorageBuffer,
        _ => VkBufferUsageFlags.VertexBuffer
    };

    private static uint FindMemoryType(
        uint typeBits,
        VkPhysicalDeviceMemoryProperties properties,
        VkMemoryPropertyFlags required) {
        for (uint i = 0; i < properties.memoryTypeCount; i++) {
            if ((typeBits & (1u << (int)i)) == 0) continue;
            if ((properties.memoryTypes[(int)i].propertyFlags & required) == required)
                return i;
        }
        throw new InvalidOperationException("No compatible Vulkan memory type was found.");
    }

    private static void Check(VkResult result, string operation) {
        if (result != VkResult.Success)
            throw new InvalidOperationException($"{operation} failed with Vulkan result {result}.");
    }
}
