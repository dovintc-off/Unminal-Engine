// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Graphics.Backends.Vulkan;

using System.Runtime.InteropServices;
using Unminal.Graphics.Abstractions;
using OpenTK.Windowing.GraphicsLibraryFramework;
using Vortice.Vulkan;

public unsafe sealed class VulkanGraphicsDevice : IGraphicsDevice {
    public VSyncType vSync {get; private set;} = VSyncType.off;
    private VkInstanceApi _instanceApi = null!;
    private VkDeviceApi _deviceApi = null!;
    private VkPhysicalDevice _physicalDevice;
    private VkSurfaceKHR _surface;
    private VkQueue _queue;
    private VkRenderPass _renderPass;
    private VkCommandPool _commandPool;
    private VkCommandBuffer _commandBuffer;
    private VkSemaphore _imageAvailable;
    private VkSemaphore _renderFinished;
    private VkFence _inFlightFence;
    private VkSwapchainKHR _swapchain;
    private VkImageView[] _imageViews = [];
    private VkFramebuffer[] _framebuffers = [];
    private VkExtent2D _extent;
    private bool _swapchainDirty;
    private uint _currentImageIndex;
    private uint _queueFamily;
    private bool _frameStarted;
    private bool _initialized;
    private bool _disposed;
    private bool _instanceCreated;
    private bool _deviceCreated;
    private VkClearColorValue _clearColor = new(0.08f, 0.12f, 0.2f, 1f);
    public GraphicsCapabilities Capabilities {get; private set;} = null!;

    public void Initialize(GraphicsDeviceCreateInfo info) {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_initialized) throw new InvalidOperationException("Vulkan device is already initialized.");
        if (info.NativeWindow == 0) throw new ArgumentException("Vulkan requires a native GLFW window.", nameof(info));

        try {
            Vulkan.vkInitialize();
            CreateInstance();
            CreateSurface((Window*)info.NativeWindow);
            SelectPhysicalDevice();
            CreateLogicalDevice();
            CreateRenderPass();
            RebuildSwapchain();
            CreateFrameSynchronization();

            Capabilities = new GraphicsCapabilities(
                GraphicsType.Vulkan,
                "Vulkan",
                "Vulkan physical device",
                "Vulkan 1.0+",
                info.EnableDebug);
            _initialized = true;
        } catch {
            Dispose();
            throw;
        }
    }

    public void BeginFrame() {
        EnsureReady();
        Check(_deviceApi.vkWaitForFences(_inFlightFence, true, ulong.MaxValue), "vkWaitForFences");

        if (_swapchainDirty) {
            RebuildSwapchain();
            _swapchainDirty = false;
        }

        VkResult acquire = _deviceApi.vkAcquireNextImageKHR(
            _swapchain, ulong.MaxValue, _imageAvailable, default, out _currentImageIndex);

        if (acquire == VkResult.ErrorOutOfDateKHR) {
            RebuildSwapchain();
            _swapchainDirty = false;
            acquire = _deviceApi.vkAcquireNextImageKHR(_swapchain, ulong.MaxValue, _imageAvailable, default, out _currentImageIndex);
        }
        
        if (acquire != VkResult.SuboptimalKHR)
            Check(acquire, "vkAcquireNextImageKHR");

        Check(_deviceApi.vkResetFences(_inFlightFence), "vkResetFences");
        Check(_deviceApi.vkResetCommandBuffer(_commandBuffer, 0), "vkResetCommandBuffer");
        Check(_deviceApi.vkBeginCommandBuffer(
            _commandBuffer, VkCommandBufferUsageFlags.OneTimeSubmit), "vkBeginCommandBuffer");

        VkClearValue clear = new() { color = _clearColor };
        VkRenderPassBeginInfo renderPassBegin = new() {
            sType = VkStructureType.RenderPassBeginInfo,
            renderPass = _renderPass,
            framebuffer = _framebuffers[_currentImageIndex],
            renderArea = new VkRect2D(0, 0, _extent.width, _extent.height),
            clearValueCount = 1,
            pClearValues = &clear
        };

        _deviceApi.vkCmdBeginRenderPass(
            _commandBuffer, &renderPassBegin, VkSubpassContents.Inline);

        int size = (int)Math.Min(_extent.width, _extent.height);
        VkViewport viewport = new(
            (_extent.width - (uint)size) * 0.5f,
            (_extent.height - (uint)size) * 0.5f,
            size,
            size,
            0f,
            1f);
        VkRect2D scissor = new(
            (int)viewport.x,
            (int)viewport.y,
            (uint)size,
            (uint)size);
        _deviceApi.vkCmdSetViewport(_commandBuffer, 0, 1, &viewport);
        _deviceApi.vkCmdSetScissor(_commandBuffer, 0, 1, &scissor);
        _frameStarted = true;
    }

    public void EndFrame() {
        EnsureReady();
        if (!_frameStarted) return;
        _frameStarted = false;

        _deviceApi.vkCmdEndRenderPass(_commandBuffer);
        Check(_deviceApi.vkEndCommandBuffer(_commandBuffer), "vkEndCommandBuffer");

        VkPipelineStageFlags waitStage = VkPipelineStageFlags.ColorAttachmentOutput;
        VkSemaphore imageAvailable = _imageAvailable;
        VkSemaphore renderFinished = _renderFinished;
        VkCommandBuffer commandBuffer = _commandBuffer;
        VkSubmitInfo submit = new() {
            sType = VkStructureType.SubmitInfo,
            waitSemaphoreCount = 1,
            pWaitSemaphores = &imageAvailable,
            pWaitDstStageMask = &waitStage,
            commandBufferCount = 1,
            pCommandBuffers = &commandBuffer,
            signalSemaphoreCount = 1,
            pSignalSemaphores = &renderFinished
        };
        Check(_deviceApi.vkQueueSubmit(_queue, 1, &submit, _inFlightFence), "vkQueueSubmit");

        VkSwapchainKHR swapchain = _swapchain;
        uint imageIndex = _currentImageIndex;
        VkPresentInfoKHR present = new() {
            sType = VkStructureType.PresentInfoKHR,
            waitSemaphoreCount = 1,
            pWaitSemaphores = &renderFinished,
            swapchainCount = 1,
            pSwapchains = &swapchain,
            pImageIndices = &imageIndex
        };
        VkResult presentResult = _deviceApi.vkQueuePresentKHR(_queue, &present);
        if (presentResult is VkResult.ErrorOutOfDateKHR or VkResult.SuboptimalKHR) {
            _swapchainDirty = true;
        } else {
            Check(presentResult, "vkQueuePresentKHR");
        }
    }

    public void SetClearColor(float r, float g, float b, float a = 1f) {
        EnsureReady();
        _clearColor = new VkClearColorValue(r, g, b, a);
    }

    public void Resize(int width, int height) {
        EnsureReady();
        if (width <= 0 || height <= 0) return;

        if (_frameStarted) {
            _swapchainDirty = true;
            return;
        }

        RebuildSwapchain();
    }

    public void WaitIdle() {
        EnsureReady();
        Check(_deviceApi.vkDeviceWaitIdle(), "vkDeviceWaitIdle");
    }

    public void SetVSync(VSyncType type) {
        EnsureReady();
        if (vSync == type) return;

        vSync = type;
        if (_frameStarted) {
            _swapchainDirty = true;
            return;
        }

        if (_extent.width > 0 && _extent.height > 0) {
            RebuildSwapchain();
        }
    }

    public IGraphicsCommandList CreateCommandList() {
        EnsureReady();
        return new VulkanGraphicsCommandList(this);
    }

    public IGraphicsShader CreateShader(Stream vertexShader, Stream fragmentShader) {
        EnsureReady();
        return new VulkanGraphicsShader(_deviceApi, vertexShader, fragmentShader);
    }

    public IGraphicsPipeline CreatePipeline(IGraphicsShader shader, GraphicsVertexLayout layout) {
        EnsureReady();
        return new VulkanGraphicsPipeline(_deviceApi, _renderPass, _extent, shader, layout);
    }

    public void Draw(int vertexCount) {
        EnsureReady();
        if (!_frameStarted) throw new InvalidOperationException("Vulkan frame has not started.");
        _deviceApi.vkCmdDraw(_commandBuffer, (uint)vertexCount, 1, 0, 0);
    }

    public void DrawIndexed(int indexCount) {
        EnsureReady();
        if (!_frameStarted) throw new InvalidOperationException("Vulkan frame has not started.");
        _deviceApi.vkCmdDrawIndexed(_commandBuffer, (uint)indexCount, 1, 0, 0, 0);
    }

    internal VkCommandBuffer CommandBuffer => _commandBuffer;

    public IGraphicsBuffer CreateBuffer(in GraphicsBufferDescription description) {
        EnsureReady();
        return new VulkanGraphicsBuffer(_instanceApi, _deviceApi, _physicalDevice, description);
    }

    public IGraphicsTexture CreateTexture(in GraphicsTextureDescription description) {
        EnsureReady();
        return new VulkanGraphicsTexture(description);
    }

    public void Dispose() {
        if (_disposed) return;
        _disposed = true;

        if (_deviceCreated)
            _deviceApi.vkDeviceWaitIdle();

        foreach (VkFramebuffer framebuffer in _framebuffers)
            if (framebuffer.Handle != 0) _deviceApi.vkDestroyFramebuffer(framebuffer);
        foreach (VkImageView imageView in _imageViews)
            if (imageView.Handle != 0) _deviceApi.vkDestroyImageView(imageView);
        if (_swapchain.Handle != 0) _deviceApi.vkDestroySwapchainKHR(_swapchain);
        if (_imageAvailable.Handle != 0) _deviceApi.vkDestroySemaphore(_imageAvailable);
        if (_renderFinished.Handle != 0) _deviceApi.vkDestroySemaphore(_renderFinished);
        if (_inFlightFence.Handle != 0) _deviceApi.vkDestroyFence(_inFlightFence);
        if (_commandPool.Handle != 0) _deviceApi.vkDestroyCommandPool(_commandPool);
        if (_renderPass.Handle != 0) _deviceApi.vkDestroyRenderPass(_renderPass);
        if (_deviceCreated) _deviceApi.vkDestroyDevice();
        if (_surface.Handle != 0 && _instanceCreated) _instanceApi.vkDestroySurfaceKHR(_surface);
        if (_instanceCreated) _instanceApi.vkDestroyInstance();

        _initialized = false;
    }

    private void CreateInstance() {
        string[] extensionNames = GLFW.GetRequiredInstanceExtensions();
        int extensionCount = extensionNames.Length;
        byte** extensionPointers = stackalloc byte*[extensionCount];
        for (int i = 0; i < extensionNames.Length; i++)
            extensionPointers[i] = (byte*)Marshal.StringToCoTaskMemUTF8(extensionNames[i]);

        try {
            fixed (byte* applicationName = "Unminal Engine\0"u8)
            fixed (byte* engineName = "Unminal\0"u8) {
                VkApplicationInfo applicationInfo = new() {
                    sType = VkStructureType.ApplicationInfo,
                    pApplicationName = applicationName,
                    pEngineName = engineName,
                    apiVersion = VkVersion.Version_1_0
                };

                VkInstanceCreateInfo instanceInfo = new() {
                    sType = VkStructureType.InstanceCreateInfo,
                    pApplicationInfo = &applicationInfo,
                    enabledExtensionCount = (uint)extensionCount,
                    ppEnabledExtensionNames = extensionPointers
                };
                VkInstance instance;
                Check(Vulkan.vkCreateInstance(in instanceInfo, out instance), "vkCreateInstance");
                _instanceApi = Vulkan.GetApi(instance);
                _instanceCreated = true;
            }
        } finally {
            for (int i = 0; i < extensionCount; i++)
                Marshal.FreeCoTaskMem((nint)extensionPointers[i]);
        }
    }

    private void CreateSurface(Window* window) {
        int result = GLFW.CreateWindowSurface(
            new VkHandle(_instanceApi.Instance.Handle), window, null, out VkHandle surface);
        if (result != 0)
            throw new InvalidOperationException($"glfwCreateWindowSurface failed with code {result}.");
        _surface = new VkSurfaceKHR(unchecked((ulong)surface.Handle));
    }

    private void SelectPhysicalDevice() {
        uint count = 0;
        Check(_instanceApi.vkEnumeratePhysicalDevices(&count, null), "vkEnumeratePhysicalDevices(count)");
        if (count == 0) throw new InvalidOperationException("No Vulkan physical devices were found.");

        VkPhysicalDevice* devices = stackalloc VkPhysicalDevice[(int)count];
        Check(_instanceApi.vkEnumeratePhysicalDevices(&count, devices), "vkEnumeratePhysicalDevices(list)");
        _physicalDevice = devices[0];

        uint queueCount = 0;
        _instanceApi.vkGetPhysicalDeviceQueueFamilyProperties(_physicalDevice, &queueCount, null);
        VkQueueFamilyProperties* properties = stackalloc VkQueueFamilyProperties[(int)queueCount];
        _instanceApi.vkGetPhysicalDeviceQueueFamilyProperties(_physicalDevice, &queueCount, properties);

        for (uint i = 0; i < queueCount; i++) {
            if ((properties[i].queueFlags & VkQueueFlags.Graphics) == 0) continue;
            _queueFamily = i;
            return;
        }
        throw new InvalidOperationException("No Vulkan graphics queue family was found.");
    }

    private void CreateLogicalDevice() {
        float priority = 1f;
        byte* swapchainExtension = stackalloc byte[20];
        "VK_KHR_swapchain\0"u8.CopyTo(new Span<byte>(swapchainExtension, 20));

        VkDeviceQueueCreateInfo queueInfo = new() {
            sType = VkStructureType.DeviceQueueCreateInfo,
            queueFamilyIndex = _queueFamily,
            queueCount = 1,
            pQueuePriorities = &priority
        };
        byte* extensionName = swapchainExtension;
        VkDeviceCreateInfo deviceInfo = new() {
            sType = VkStructureType.DeviceCreateInfo,
            queueCreateInfoCount = 1,
            pQueueCreateInfos = &queueInfo,
            enabledExtensionCount = 1,
            ppEnabledExtensionNames = &extensionName
        };

        VkDevice device;
        Check(_instanceApi.vkCreateDevice(_physicalDevice, in deviceInfo, out device), "vkCreateDevice");
        _deviceApi = new VkDeviceApi(_instanceApi, in device);
        _deviceCreated = true;
        _deviceApi.vkGetDeviceQueue(_queueFamily, 0, out _queue);
    }

    private void CreateRenderPass() {
        VkAttachmentDescription attachment = new() {
            format = VkFormat.B8G8R8A8Unorm,
            samples = VkSampleCountFlags.Count1,
            loadOp = VkAttachmentLoadOp.Clear,
            storeOp = VkAttachmentStoreOp.Store,
            initialLayout = VkImageLayout.Undefined,
            finalLayout = VkImageLayout.PresentSrcKHR
        };

        VkAttachmentReference colorReference = new() {
            attachment = 0,
            layout = VkImageLayout.ColorAttachmentOptimal
        };

        VkSubpassDescription subpass = new() {
            pipelineBindPoint = VkPipelineBindPoint.Graphics,
            colorAttachmentCount = 1,
            pColorAttachments = &colorReference
        };

        VkRenderPassCreateInfo renderPassInfo = new() {
            sType = VkStructureType.RenderPassCreateInfo,
            attachmentCount = 1,
            pAttachments = &attachment,
            subpassCount = 1,
            pSubpasses = &subpass
        };
        Check(_deviceApi.vkCreateRenderPass(in renderPassInfo, out _renderPass), "vkCreateRenderPass");
    }

    private VkPresentModeKHR SelectPresentMode() {
        uint c = 0;
        Check(_instanceApi.vkGetPhysicalDeviceSurfacePresentModesKHR(_physicalDevice, _surface, &c, null), "vkGetPhysicalDeviceSurfacePresentModesKHR(c)");

        VkPresentModeKHR* modes = stackalloc VkPresentModeKHR[(int)c];
        Check(_instanceApi.vkGetPhysicalDeviceSurfacePresentModesKHR(_physicalDevice, _surface, &c, modes), "vkGetPhysicalDeviceSurfacePresentModesKHR(c)");

        Span<VkPresentModeKHR> available = new(modes, (int)c);

        VkPresentModeKHR preferred = vSync switch {
            VSyncType.off => VkPresentModeKHR.Immediate,
            VSyncType.adaptive => VkPresentModeKHR.FifoRelaxed,
            _ => VkPresentModeKHR.Fifo
        };

        if (available.Contains(preferred)) {
            return preferred;
        }

        if (vSync == VSyncType.off && available.Contains(VkPresentModeKHR.Mailbox)) {
            return VkPresentModeKHR.Mailbox;
        }

        return VkPresentModeKHR.Fifo;
    }

    private void RebuildSwapchain() {
        Check(_instanceApi.vkGetPhysicalDeviceSurfaceCapabilitiesKHR(
            _physicalDevice, _surface, out VkSurfaceCapabilitiesKHR capabilities),
            "vkGetPhysicalDeviceSurfaceCapabilitiesKHR");
        
        if (capabilities.currentExtent.width == 0 || capabilities.currentExtent.height == 0) return;
        
        _deviceApi.vkDeviceWaitIdle();
        foreach (VkFramebuffer framebuffer in _framebuffers)
            if (framebuffer.Handle != 0) _deviceApi.vkDestroyFramebuffer(framebuffer);
        foreach (VkImageView imageView in _imageViews)
            if (imageView.Handle != 0) _deviceApi.vkDestroyImageView(imageView);

        _extent = capabilities.currentExtent;
        VkSwapchainKHR oldSwapchain = _swapchain;

        VkSwapchainCreateInfoKHR swapchainInfo = new() {
            sType = VkStructureType.SwapchainCreateInfoKHR,
            surface = _surface,
            minImageCount = Math.Max(2u, capabilities.minImageCount),
            imageFormat = VkFormat.B8G8R8A8Unorm,
            imageColorSpace = VkColorSpaceKHR.SrgbNonLinear,
            imageExtent = _extent,
            imageArrayLayers = 1,
            imageUsage = VkImageUsageFlags.ColorAttachment,
            preTransform = capabilities.currentTransform,
            compositeAlpha = VkCompositeAlphaFlagsKHR.Opaque,
            presentMode = SelectPresentMode(),
            clipped = true,
            oldSwapchain = oldSwapchain
        };

        Check(_deviceApi.vkCreateSwapchainKHR(in swapchainInfo, out _swapchain), "vkCreateSwapchainKHR");

        if (oldSwapchain.Handle != 0) _deviceApi.vkDestroySwapchainKHR(oldSwapchain);

        Check(_deviceApi.vkGetSwapchainImagesKHR(_swapchain, out uint imageCount), "vkGetSwapchainImagesKHR(count)");
        VkImage[] images = new VkImage[imageCount];
        Check(_deviceApi.vkGetSwapchainImagesKHR(_swapchain, images), "vkGetSwapchainImagesKHR(list)");
        _imageViews = new VkImageView[imageCount];
        _framebuffers = new VkFramebuffer[imageCount];

        for (int i = 0; i < images.Length; i++) {
            VkImageViewCreateInfo imageViewInfo = new() {
                sType = VkStructureType.ImageViewCreateInfo,
                image = images[i],
                viewType = VkImageViewType.Image2D,
                format = VkFormat.B8G8R8A8Unorm,
                subresourceRange = new VkImageSubresourceRange(VkImageAspectFlags.Color, 0, 1, 0, 1)
            };
            Check(_deviceApi.vkCreateImageView(in imageViewInfo, out _imageViews[i]), "vkCreateImageView");

            VkImageView attachment = _imageViews[i];
            VkFramebufferCreateInfo framebufferInfo = new() {
                sType = VkStructureType.FramebufferCreateInfo,
                renderPass = _renderPass,
                attachmentCount = 1,
                pAttachments = &attachment,
                width = _extent.width,
                height = _extent.height,
                layers = 1
            };
            Check(_deviceApi.vkCreateFramebuffer(in framebufferInfo, out _framebuffers[i]), "vkCreateFramebuffer");
        }
    }

    private void CreateFrameSynchronization() {
        VkCommandPoolCreateInfo poolInfo = new() {
            sType = VkStructureType.CommandPoolCreateInfo,
            flags = VkCommandPoolCreateFlags.ResetCommandBuffer,
            queueFamilyIndex = _queueFamily
        };
        Check(_deviceApi.vkCreateCommandPool(in poolInfo, out _commandPool), "vkCreateCommandPool");
        Check(_deviceApi.vkAllocateCommandBuffer(_commandPool, out _commandBuffer), "vkAllocateCommandBuffer");

        VkSemaphoreCreateInfo semaphoreInfo = new() { sType = VkStructureType.SemaphoreCreateInfo };
        VkFenceCreateInfo fenceInfo = new() {
            sType = VkStructureType.FenceCreateInfo,
            flags = VkFenceCreateFlags.Signaled
        };
        Check(_deviceApi.vkCreateSemaphore(in semaphoreInfo, out _imageAvailable), "vkCreateSemaphore(image)");
        Check(_deviceApi.vkCreateSemaphore(in semaphoreInfo, out _renderFinished), "vkCreateSemaphore(render)");
        Check(_deviceApi.vkCreateFence(in fenceInfo, out _inFlightFence), "vkCreateFence");
    }

    internal void EnsureReady() {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_initialized) throw new InvalidOperationException("Vulkan device is not initialized.");
    }

    private static void Check(VkResult result, string operation) {
        if (result != VkResult.Success)
            throw new InvalidOperationException($"{operation} failed with Vulkan result {result}.");
    }

}
