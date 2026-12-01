// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.Core.ResourcesManager;

using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

[SupportedOSPlatform("Windows")]
public static class ResourceManager {
    private static BuildConfig? _config;
    private static Assembly? _assembly;
    private static string? _projectName;
    private static bool _isLoaded = false;
    public static void Load() {
        if (_isLoaded) {Log.Create(Log.LogType.ERROR, "Cant run more than 1 time"); return;}
        _assembly = Assembly.GetExecutingAssembly();
        _projectName = _assembly.GetName().Name!;
        ReadBuild();
        _isLoaded = true;
        if (_config == null || _config.fonts == null || _config.shaders == null || _config.textures == null) return;
        if (!Engine.DebugMode) return;
        foreach (var name in _assembly.GetManifestResourceNames()) {
            Log.Create(Log.LogType.INFO, $"Доступен Embedded Resource: [#darkgreen][[#green]{name}[#darkgreen]]");
        }
    }

    private static void ReadBuild() {
        string resourceName = $"{_projectName}.Assets.build.json";
        IsInitedAssembly();
        using Stream? stream =  _assembly!.GetManifestResourceStream(resourceName);
        // Проверяет что файл сборки не пуст
        if (stream == null) throw new Exception($"Build file is not found");
        using StreamReader reader = new StreamReader(stream);
        string buildInfo = reader.ReadToEnd();
        _config = JsonSerializer.Deserialize<BuildConfig>(buildInfo);
    } 

    // Чтение из раздела шрифтов 
    public static Stream? GetFont(string _path) {
        Stream? streamer = null;
        IsInitedConfig();
        foreach (string path in _config!.fonts!) {
            streamer = Get(path, _path, "fonts");
            if (streamer != null) {
                break;
            }
        }
        return streamer;
    }

    // Чтение из раздела шейдеров
    public static Stream? GetShader(string _path) {
        Stream? streamer = null;
        IsInitedConfig();
        foreach (string path in _config!.shaders!) {
            streamer = Get(path, _path, "shaders");
            if (streamer != null) {
                break;
            }
        }
        return streamer;
    }

    // Чтение из раздела текстур
    public static Stream? GetTexture(string _path) {
        Stream? streamer = null;
        IsInitedConfig();
        foreach (string path in _config!.textures!) {
            streamer = Get(path, _path, "textures");
            if (streamer != null) {
                break;
            }
        }
        return streamer;
    }
    private static void IsInitedConfig() {
        // Проверка на существование конфига
        if (_config == null) {
            Log.Create(Log.LogType.ERROR, "Build file is not readed");
            throw new Exception("Build file is not readed");
        }
    }
    private static void IsInitedAssembly() {
        // Проверка на существование сборки
        if (_assembly == null) {
            Log.Create(Log.LogType.ERROR, "Assembly is not created");
            throw new Exception("Assembly is not created");
        }
    }
    // Для загрузки других файлов или по полному пути
    public static Stream? Get(string path) {
        path = Regex.Replace(path, @"[\\/]+", ".");
        string fullName = $"{_projectName}.Assets.{path.TrimStart(".")}";
        IsInitedAssembly();
        if (Engine.DebugMode)
            Log.Create(Log.LogType.INFO, $"The resource [#darkgreen][[#green]{fullName}[#darkgreen]][#white] was requested");
        // Создает объект класса Stream в случае не нахождения файла вернет null
        // Обязательно используете using чтобы Stream закрылся сам
        return _assembly!.GetManifestResourceStream(fullName);
    }

    private static Stream? Get(string path, string _path, string category) {
        _path = Regex.Replace(_path, @"[\\/]+", ".");
        path  = Regex.Replace(path, @"[\\/]+", ".");
        bool condition = path == _path;
        // путь может придти в формате "path.file.txt" проверяем как filed.txt так и полностью
        int last = path.LastIndexOf('.');
        if (!condition && last > 0) {
            int second = path[..last].LastIndexOf('.');
            // Проверка на нахождние второй точки (совмещено с приравниванием)
            condition = second != -1 ? (path[second..] == _path) : false; 
        }
        
        if (condition) {
            // создает путь к ассету из данных
            string fullName = $"{_projectName}.Assets.{category}.{_path}";
            IsInitedAssembly();
            if (Engine.DebugMode)
                Log.Create(Log.LogType.INFO, $"The resource [#darkgreen][[#green]{fullName}[#darkgreen]][#white] was requested");
            // Создает объект класса Stream в случае не нахождения файла вернет null
            // Обязательно используете using чтобы Stream закрылся сам
            return _assembly!.GetManifestResourceStream(fullName);
        }
        return null;
    }
    // Для десереализации json файла с данными сборки ассетов
    public class BuildConfig {
        public string[]? fonts { get; set; }
        public string[]? shaders { get; set; }
        public string[]? textures { get; set; }
    }
}