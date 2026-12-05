namespace Unminal.Core;

using System.Runtime.InteropServices;
using System.Reflection;

public partial class Audio {
    private const string AudioDllAlias = "AudioLib";
    static Audio() {
        NativeLibrary.SetDllImportResolver(typeof(Audio).Assembly, ResolveAudioLibrary);
    }
    private static nint ResolveAudioLibrary(string libraryName, Assembly assembly, DllImportSearchPath? searchPath) {
        if (libraryName == AudioDllAlias) { 
            string actualPath = Engine.Paths.LibraryPaths["Audio"];
            return NativeLibrary.Load(actualPath, assembly, searchPath);
        }
        return nint.Zero;
    }
    [LibraryImport(AudioDllAlias, EntryPoint = "new_sound")]
    [UnmanagedCallConv(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static partial void _new_sound(nint name, nint data, nuint len);

    // Обертка над нативным кодом
    public static void NewSound(string name, Stream? file) {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException(
                LM.Get("Unminal.Native.Audio.FileSoundIsNull", nameof(name))
            );

        ArgumentNullException.ThrowIfNull(file);

        nint namePtr = Marshal.StringToCoTaskMemUTF8(name);

        try {
            byte[] sound;

            if (file is MemoryStream ms) {
                sound = ms.ToArray();
            } else {
                if (file.CanSeek)
                    file.Position = 0;

                using var memoryStream = new MemoryStream();
                file.CopyTo(memoryStream);
                sound = memoryStream.ToArray();
            }

            unsafe {
                fixed (byte* soundPtr = sound) {
                    _new_sound(namePtr, (nint)soundPtr, (nuint)sound.Length);
                }
            }
        }
        finally {
            Marshal.FreeCoTaskMem(namePtr);
        }
    }

    [DllImport(
        "./unm_audio.dll",
        EntryPoint = "get_devices",
        CallingConvention = CallingConvention.Cdecl
        )]
    private static extern void _get_devices();
    public static void get_devices() {
        _get_devices();
    }
}