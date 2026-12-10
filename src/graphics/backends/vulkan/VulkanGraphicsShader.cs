// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Graphics.Backends.Vulkan;

using System.Diagnostics;
using Unminal.Graphics.Abstractions;
using Vortice.Vulkan;

internal unsafe sealed class VulkanGraphicsShader : IGraphicsShader {
    private readonly VkDeviceApi _deviceApi;
    private VkShaderModule _vertexModule;
    private VkShaderModule _fragmentModule;
    private bool _disposed;

    public nint Handle => (nint)_vertexModule.Handle;
    public byte[]? VertexSpirV { get; }
    public byte[]? FragmentSpirV { get; }
    internal VkShaderModule VertexModule => _vertexModule;
    internal VkShaderModule FragmentModule => _fragmentModule;

    public VulkanGraphicsShader(
        VkDeviceApi deviceApi,
        Stream vertexStream,
        Stream fragmentStream) {
        if (vertexStream == null || fragmentStream == null)
            throw new ArgumentNullException(vertexStream == null ? nameof(vertexStream) : nameof(fragmentStream));

        _deviceApi = deviceApi;
        VertexSpirV = CompileToSpirV(vertexStream, "vert");
        FragmentSpirV = CompileToSpirV(fragmentStream, "frag");

        try {
            _vertexModule = CreateModule(VertexSpirV);
            _fragmentModule = CreateModule(FragmentSpirV);
        }
        catch {
            Dispose();
            throw;
        }
    }

    public void Use() {
        ObjectDisposedException.ThrowIf(_disposed, this);
        // Vulkan binds shader modules through a graphics pipeline.
    }

    public void SetVector3(string name, Vector3 vector) { }
    public void SetMatrix4(string name, Matrix4 matrix) { }

    public void Dispose() {
        if (_disposed) return;
        _disposed = true;
        if (_vertexModule.Handle != 0) _deviceApi.vkDestroyShaderModule(_vertexModule);
        if (_fragmentModule.Handle != 0) _deviceApi.vkDestroyShaderModule(_fragmentModule);
        _vertexModule = default;
        _fragmentModule = default;
    }

    private VkShaderModule CreateModule(byte[] code) {
        fixed (byte* bytes = code) {
            VkShaderModuleCreateInfo info = new() {
                sType = VkStructureType.ShaderModuleCreateInfo,
                codeSize = (nuint)code.Length,
                pCode = (uint*)bytes
            };
            Check(_deviceApi.vkCreateShaderModule(in info, out VkShaderModule module), "vkCreateShaderModule");
            return module;
        }
    }

    private static byte[] CompileToSpirV(Stream source, string stage) {
        string root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "AppData", "LocalLow", "Unminal", "shader-SrirV");
        Directory.CreateDirectory(root);
        string id = Guid.NewGuid().ToString("N");
        string sourcePath = Path.Combine(root, $"{id}.{stage}");
        string outputPath = Path.Combine(root, $"{id}.{stage}.spv");

        try {
            using (FileStream file = File.Create(sourcePath)) {
                if (source.CanSeek) source.Position = 0;
                source.CopyTo(file);
            }

            ProcessStartInfo startInfo = new() {
                FileName = FindGlslangValidator(),
                Arguments = $"-V -S {stage} -o \"{outputPath}\" \"{sourcePath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using Process process = Process.Start(startInfo)
                ?? throw new InvalidOperationException("Could not start glslangValidator.");
            string output = process.StandardOutput.ReadToEnd();
            string errors = process.StandardError.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"GLSL to SPIR-V compilation failed: {errors}{output}");
            return File.ReadAllBytes(outputPath);
        }
        finally {
            TryDelete(sourcePath);
            TryDelete(outputPath);
            TryDeleteDirectory(root);
        }
    }

    private static string FindGlslangValidator() {
        string? configured = Environment.GetEnvironmentVariable("UNMINAL_GLSLANG_VALIDATOR");
        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured)) return configured;
        string? sdk = Environment.GetEnvironmentVariable("VULKAN_SDK");
        if (!string.IsNullOrWhiteSpace(sdk)) {
            string candidate = Path.Combine(sdk, "Bin", "glslangValidator.exe");
            if (File.Exists(candidate)) return candidate;
        }
        return "glslangValidator";
    }

    private static void TryDelete(string path) {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }

    private static void TryDeleteDirectory(string path) {
        try {
            if (Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any())
                Directory.Delete(path);
        } catch { }
    }

    private static void Check(VkResult result, string operation) {
        if (result != VkResult.Success)
            throw new InvalidOperationException($"{operation} failed with Vulkan result {result}.");
    }
}
