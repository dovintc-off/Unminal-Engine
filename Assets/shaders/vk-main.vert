#version 450

layout(location = 0) in vec3 aPosition;
layout(location = 1) in vec3 aNormal;

void main() {
    // Vulkan uses a 0..1 depth range, unlike OpenGL's -1..1 range.
    gl_Position = vec4(aPosition.xy * 0.42, aPosition.z * 0.21 + 0.5, 1.0);
}
