// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Graphics.Backends.Vulkan;

using Unminal.Graphics.Abstractions;
using Vortice.Vulkan;

internal unsafe sealed class VulkanGraphicsPipeline : IGraphicsPipeline {
    private readonly VkDeviceApi _deviceApi;
    private VkPipelineLayout _layoutHandle;
    private VkPipeline _pipeline;
    private bool _disposed;

    internal VkPipeline Handle => _pipeline;

    public VulkanGraphicsPipeline(
        VkDeviceApi deviceApi,
        VkRenderPass renderPass,
        VkExtent2D extent,
        IGraphicsShader shader,
        GraphicsVertexLayout layout) {
        _deviceApi = deviceApi;
        if (shader is not VulkanGraphicsShader vulkanShader)
            throw new ArgumentException("Shader belongs to another graphics backend.", nameof(shader));
        if (layout.Stride <= 0)
            throw new ArgumentOutOfRangeException(nameof(layout));

        CreatePipeline(renderPass, extent, vulkanShader, layout);
    }

    public void Bind() {
        ObjectDisposedException.ThrowIf(_disposed, this);
        // The command list binds the native pipeline to the active command buffer.
    }

    internal void Bind(VkCommandBuffer commandBuffer) {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _deviceApi.vkCmdBindPipeline(commandBuffer, VkPipelineBindPoint.Graphics, _pipeline);
    }

    public void Dispose() {
        if (_disposed) return;
        _disposed = true;
        if (_pipeline.Handle != 0) _deviceApi.vkDestroyPipeline(_pipeline);
        if (_layoutHandle.Handle != 0) _deviceApi.vkDestroyPipelineLayout(_layoutHandle);
        _pipeline = default;
        _layoutHandle = default;
    }

    private void CreatePipeline(
        VkRenderPass renderPass,
        VkExtent2D extent,
        VulkanGraphicsShader shader,
        GraphicsVertexLayout layout) {
        fixed (byte* entryPoint = "main\0"u8) {
            VkPipelineShaderStageCreateInfo* stages = stackalloc VkPipelineShaderStageCreateInfo[2];
            stages[0] = new VkPipelineShaderStageCreateInfo {
                sType = VkStructureType.PipelineShaderStageCreateInfo,
                stage = VkShaderStageFlags.Vertex,
                module = shader.VertexModule,
                pName = entryPoint
            };
            stages[1] = new VkPipelineShaderStageCreateInfo {
                sType = VkStructureType.PipelineShaderStageCreateInfo,
                stage = VkShaderStageFlags.Fragment,
                module = shader.FragmentModule,
                pName = entryPoint
            };

            VkVertexInputBindingDescription binding = new() {
                binding = 0,
                stride = (uint)layout.Stride,
                inputRate = VkVertexInputRate.Vertex
            };
            VkVertexInputAttributeDescription* attributes =
                stackalloc VkVertexInputAttributeDescription[layout.Elements.Count];
            for (int i = 0; i < layout.Elements.Count; i++) {
                GraphicsVertexElement element = layout.Elements[i];
                attributes[i] = new VkVertexInputAttributeDescription {
                    location = (uint)element.Location,
                    binding = 0,
                    format = ToFormat(element.ComponentCount),
                    offset = (uint)element.Offset
                };
            }

            VkPipelineVertexInputStateCreateInfo vertexInput = new() {
                sType = VkStructureType.PipelineVertexInputStateCreateInfo,
                vertexBindingDescriptionCount = 1,
                pVertexBindingDescriptions = &binding,
                vertexAttributeDescriptionCount = (uint)layout.Elements.Count,
                pVertexAttributeDescriptions = attributes
            };
            VkPipelineInputAssemblyStateCreateInfo inputAssembly = new() {
                sType = VkStructureType.PipelineInputAssemblyStateCreateInfo,
                topology = VkPrimitiveTopology.TriangleList,
                primitiveRestartEnable = false
            };
            VkViewport viewport = new(0, 0, extent.width, extent.height, 0, 1);
            VkRect2D scissor = new(0, 0, extent.width, extent.height);
            VkPipelineViewportStateCreateInfo viewportState = new() {
                sType = VkStructureType.PipelineViewportStateCreateInfo,
                viewportCount = 1,
                pViewports = null,
                scissorCount = 1,
                pScissors = null
            };
            VkPipelineRasterizationStateCreateInfo rasterizer = new() {
                sType = VkStructureType.PipelineRasterizationStateCreateInfo,
                depthClampEnable = false,
                rasterizerDiscardEnable = false,
                polygonMode = VkPolygonMode.Fill,
                // Keep both windings visible until the engine has a formal
                // coordinate-system/front-face convention for imported meshes.
                cullMode = VkCullModeFlags.None,
                frontFace = VkFrontFace.CounterClockwise,
                lineWidth = 1f
            };
            VkPipelineMultisampleStateCreateInfo multisampling = new() {
                sType = VkStructureType.PipelineMultisampleStateCreateInfo,
                rasterizationSamples = VkSampleCountFlags.Count1
            };
            VkPipelineColorBlendAttachmentState colorBlendAttachment = new() {
                blendEnable = true,
                srcColorBlendFactor = VkBlendFactor.SrcAlpha,
                dstColorBlendFactor = VkBlendFactor.OneMinusSrcAlpha,
                colorBlendOp = VkBlendOp.Add,
                srcAlphaBlendFactor = VkBlendFactor.One,
                dstAlphaBlendFactor = VkBlendFactor.Zero,
                alphaBlendOp = VkBlendOp.Add,
                colorWriteMask = VkColorComponentFlags.R | VkColorComponentFlags.G |
                    VkColorComponentFlags.B | VkColorComponentFlags.A
            };
            VkPipelineColorBlendStateCreateInfo colorBlending = new() {
                sType = VkStructureType.PipelineColorBlendStateCreateInfo,
                logicOpEnable = false,
                attachmentCount = 1,
                pAttachments = &colorBlendAttachment
            };
            VkPipelineLayoutCreateInfo layoutInfo = new() {
                sType = VkStructureType.PipelineLayoutCreateInfo
            };
            VkDynamicState* dynamicStates = stackalloc VkDynamicState[2] {
                VkDynamicState.Viewport,
                VkDynamicState.Scissor
            };
            VkPipelineDynamicStateCreateInfo dynamicState = new() {
                sType = VkStructureType.PipelineDynamicStateCreateInfo,
                dynamicStateCount = 2,
                pDynamicStates = dynamicStates
            };
            Check(_deviceApi.vkCreatePipelineLayout(in layoutInfo, out _layoutHandle), "vkCreatePipelineLayout");

            VkGraphicsPipelineCreateInfo pipelineInfo = new() {
                sType = VkStructureType.GraphicsPipelineCreateInfo,
                stageCount = 2,
                pStages = stages,
                pVertexInputState = &vertexInput,
                pInputAssemblyState = &inputAssembly,
                pViewportState = &viewportState,
                pRasterizationState = &rasterizer,
                pMultisampleState = &multisampling,
                pColorBlendState = &colorBlending,
                pDynamicState = &dynamicState,
                layout = _layoutHandle,
                renderPass = renderPass,
                subpass = 0
            };
            Check(_deviceApi.vkCreateGraphicsPipeline(pipelineInfo, out _pipeline), "vkCreateGraphicsPipeline");
        }
    }

    private static VkFormat ToFormat(int components) => components switch {
        1 => VkFormat.R32Sfloat,
        2 => VkFormat.R32G32Sfloat,
        3 => VkFormat.R32G32B32Sfloat,
        4 => VkFormat.R32G32B32A32Sfloat,
        _ => throw new ArgumentOutOfRangeException(nameof(components))
    };

    private static void Check(VkResult result, string operation) {
        if (result != VkResult.Success)
            throw new InvalidOperationException($"{operation} failed with Vulkan result {result}.");
    }
}
