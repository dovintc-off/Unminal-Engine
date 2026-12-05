namespace Unminal.Core;

using Unminal.Core.ResourcesManager;
using Unminal.Core.State;

public static class UnminalLibLoader {
    public static void Load(string LibraryName) => Load(new string[]{LibraryName});
    public static void Load(string[] LibraryNames) {
        foreach (string lib in LibraryNames) {
            string File = $"dlls." + (Environment.Is64BitProcess ? "win-x86_64" : "win-x32");
            string LibType = "";
            if (lib == "Audio") {
                File += ".unm_audio.dll"; 
                LibType = "Audio";
            }

            if (!File.EndsWith(".dll")) {
                Log.Create(Log.LogType.ERROR, LM.Get("LibLoader.InvalidLibraryName", $"[#darkgreen][[#green]{lib}[#darkgreen]]"));
                continue;
            }

            using (Stream? Lib = ResourceManager.Get($"{File}")) {
                if (Lib == null) {
                    Log.Create(Log.LogType.ERROR, LM.Get("LibLoader.CantLoadLibrary", $"[#darkgreen][[#green]{lib}[#darkgreen]]"));
                    continue;
                }

                string tempFilePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.dll");
                Engine.Paths.LibraryPaths.Add(LibType, tempFilePath);

                using (FileStream fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write)) {
                    if (Lib.CanSeek) {
                        Lib.Position = 0;
                    }

                    Lib.CopyTo(fileStream);
                }
            }
        }
    }

    public static void Unload() {
        foreach ( var path in Engine.Paths.LibraryPaths.Values) {
            try {
                if (File.Exists(path)) {
                    File.Delete(path);
                }
            } catch {
                Log.Create(Log.LogType.ERROR, LM.Get("LibLoader.CantLoadLibrary", $"[#darkgreen][[#green]{path}[#darkgreen]]"));
            }
        }
    }
}