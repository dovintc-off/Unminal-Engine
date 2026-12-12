// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal;

using Unminal.Core.Launch;
using Unminal.Utils.Localization;

class Program {
    static void Main(string[] args) {
        LocalizationManager.SetLanguage("en-EN");
        LaunchManager.Load(args);
    }
}