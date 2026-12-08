// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal;

using Unminal.Graphics;
using EngineMain = Main.Main;


class Program {
    static void Main(string[] args) {
        GraphicsType type = ParseBackend(args);
        using var main = new EngineMain(type);
        main.Run();
    }

    private static GraphicsType ParseBackend(string[] args) {
        string? value = args.FirstOrDefault(
            x => x.StartsWith("--graphics=", StringComparison.OrdinalIgnoreCase)
            )?.Split('=', 2)[1];

        value ??= Environment.GetEnvironmentVariable("UNMINAL_GRAPHICS");

        return Enum.TryParse<GraphicsType>(value, true, out var type) ? type : GraphicsType.OpenGL;
    }
}
