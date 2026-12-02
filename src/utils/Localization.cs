namespace Unminal.Utils.Localization;

#pragma warning disable CA1416
using System.Reflection;

public static class LocalizationManager {
    public static string? lang {get; private set;}
    private static Dictionary<string, string> Lines = new Dictionary<string, string>();
    private static void ReadFile() {
        Assembly engineAssembly = typeof(Main.Main).Assembly;

        string fullName = $"{engineAssembly.GetName().Name}.Assets.data.Localization.{lang}.prop";
        string baseName = $"{engineAssembly.GetName().Name}.Assets.data.Localization.base.prop";

        Stream? propFile = engineAssembly.GetManifestResourceStream(fullName);

        if (propFile == null) {
            propFile = engineAssembly.GetManifestResourceStream(baseName);
            if (propFile == null) {
                Console.WriteLine($"Cant found base.prop and {lang}.prop file");
                return;
            }
        }

        using var reader = new StreamReader(propFile!);
        string[] lines = reader.ReadToEnd().Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);;

        foreach (string line in lines) {
            if (line.StartsWith("#") || line.StartsWith("//")) continue;

            int eqIdx = line.IndexOf('=');
            if (eqIdx == -1) {
                Console.WriteLine($"{line} does not contain the symbol '='");
                continue;
            }

            Lines[line[..eqIdx].Trim()] = line[(eqIdx + 1)..].TrimStart();
        }
    } 

    public static string Get(string key) {
        return Lines.TryGetValue(key, out string? value) ? value : key;
    }

    public static string Get(string key, params object[] args) {
        if (!Lines.TryGetValue(key, out string? template)) return key;

        try {
            return string.Format(template, args);
        } catch (FormatException) {
            return template;
        }
    }

    public static void SetLanguage(string _lang) {
        lang = _lang;
        Lines.Clear();
        ReadFile();
    }
}