[![License: GNU AGPL](https://img.shields.io/badge/License-GNU--AGPL-yellow.svg)](https://fsf.org/)
[![.NET Version](https://img.shields.io/badge/.NET-10.0-blue)](https://dotnet.microsoft.com/)
[![OpenTK](https://img.shields.io/badge/OpenTK-4.9.4-green)](https://opentk.net/)
[![Vortice.Vulkan](https://img.shields.io/badge/Vortice.Vulkan-3.4.0-red)](https://github.com/amerkoleci/Vortice.Windows)
[![Rust](https://img.shields.io/badge/Rust-Language-DEA584?logo=rust&logoColor=white)](https://www.rust-lang.org/)
[![Windows](https://img.shields.io/badge/Windows-10%2B-0078D6)](https://www.microsoft.com/windows)

# **Unminal Engine (Archived until better times.)**

### **> !The project is still in development! <**

The project may contain unoptimized or experimental code due to its early stage of development. If you find an opportunity to improve the code, feel free to open an [Issue](https://github.com/dovintc-off/Unminal-Engine/issues)

The engine **doesn't dictate rules**; it hands you the tools to **bring your vision** to life.
An open-source 3D game engine built from scratch, primarily in C#, with support for OpenGL and Vulkan.

# Tech Stack
**Language:** C# (.NET 10.0) & Rust (1.99.1)
**Graphics API:** OpenGL 3.3 (via OpenTK 4.9.4) and Vulkan (via Vortice.Vulkan 3.4.0, Experimental)
**IDE:** Visual Studio Code

# Prerequisites
* [**.NET 10 SDK**](https://dotnet.microsoft.com/download/dotnet/10.0) (link) or later.
* [**Rust Lang**](https://rust-lang.org) (link) (toolchain & Cargo)
* [**Vulkan SDK**](https://vulkan.lunarg.com/) (link)
Graphics drivers supporting OpenGL 3.3+ / Vulkan  

# NuGet Packages
* **KeraLua -** 1.4.9
* **NLua -** 1.7.9
* **OpenTK -** 4.9.4
* **OpenTK.Mathematics -** 4.9.4
* **StbImageSharp -** 2.30.15
* **System.Diagnostics.PerformanceCounter -** 10.0.10
* **System.Drawing.Common -** 11.0.0
* **YamlDotNet 18.1.0 -**

# How to run / build
```bash
# Clone the repository
git clone https://github.com/dovintc-off/Unminal-Engine
cd Unminal-Engine
# build
dotnet publish -c Release --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true
```

# How you can help

**Suggest Features:** Have an idea for a new rendering feature or UI improvement? Let’s discuss it in Discussions or Issues.
**Pull Requests:** Feel free to fork the repo, fix bugs, or add features, and submit a PR. Please follow the coding style of the project.

# License
This project is licensed under the **GNU Affero General Public License v3.0** - see the [LICENSE](LICENSE) file for details.

*The previous OpenGL graphics code was written with AI assistance. The entire graphics code has since been rewritten and improved. (in branch [graphics-rework](https://github.com/dovintc-off/Unminal-Engine/tree/graphics-rework))*
