// Which language the game speaks (Core/Lang/Loc.cs holds the texts): --lang=nl on the command line, else the choice
// saved in user://settings.cfg, else English. A headless game (a dedicated host, an AI agent's body) speaks English
// unless told otherwise, so what agents and tools read stays the same.
using Godot;

namespace Hearthwick.Core
{
    public static class Language
    {
        const string File = "user://settings.cfg";

        /// <summary>Picks the language at start.</summary>
        public static void Init()
        {
            string code = Args.Get("lang");
            if (string.IsNullOrEmpty(code) && DisplayServer.GetName() != "headless" && !Args.Has("agent") && !Args.Has("dedicated"))
            {
                var cfg = new ConfigFile();
                if (cfg.Load(File) == Error.Ok) code = (string)cfg.GetValue("game", "lang", "en");
            }
            Loc.Set(code ?? "en");
            TranslationServer.SetLocale(Loc.Lang);
            if (!Loc.English) GD.Print($"[lang] {Loc.Name}");
        }

        /// <summary>Speaks another language and remembers it.</summary>
        public static void Choose(string code)
        {
            Loc.Set(code);
            TranslationServer.SetLocale(Loc.Lang);
            var cfg = new ConfigFile();
            cfg.Load(File);
            cfg.SetValue("game", "lang", Loc.Lang);
            cfg.Save(File);
        }

        /// <summary>The next language round (for the menus' language button).</summary>
        public static void Cycle() => Choose(Loc.Next());

        /// <summary>The menus' language button's text.</summary>
        public static string ButtonText => Loc.English ? $"Language: {Loc.Name}" : $"{Loc.T("Language")}: {Loc.Name}";
    }
}
