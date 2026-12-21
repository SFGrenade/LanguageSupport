using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GlobalEnums;
using JetBrains.Annotations;
using Modding;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using UnityEngine;
using Object = UnityEngine.Object;
using SFCore.Generics;

#if HK_UNITY6
using TeamCherry.Localization;
using LanguageApi = TeamCherry.Localization.Language;
using LanguageHooks = On.TeamCherry.Localization.Language;
using TMProOld;
#else
using Language;
using LanguageApi = Language.Language;
using LanguageHooks = On.Language.Language;
using TMPro;
#endif

namespace LanguageSupport;

[UsedImplicitly]
public class LsGlobalSettings
{
    public LanguageCode lastSelectedLanguage = LanguageCode.N;
}

[UsedImplicitly]
public class LanguageSupport : GlobalSettingsMod<LsGlobalSettings>
{
    internal static LanguageSupport Instance;
    private bool _initialized;
    private readonly string _dir;

    private readonly string _folder = "LanguageSupport";

    public LanguageSupport() : base("Language Support")
    {
        Log("!LanguageSupport");
        Instance = this;

        _dir = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? throw new DirectoryNotFoundException("I have no idea how you did this, but good luck figuring it out."), _folder);

        if (!Directory.Exists(_dir))
        {
            Directory.CreateDirectory(_dir);
        }

        InitCallbacks();
        InitLanguage();

        // late because otherwise we'd override shit
        LanguageHooks.SwitchLanguage_LanguageCode += OnLanguageSwitchLanguage;

        Log("~LanguageSupport");
    }

    public override string GetVersion() => SFCore.Utils.Util.GetVersion(Assembly.GetExecutingAssembly());

    public override void Initialize()
    {
        Log("!Initialize");
        Instance = this;

        if (GlobalSettings.lastSelectedLanguage != LanguageCode.N)
        {
            GameManager.instance.gameSettings.gameLanguage = (SupportedLanguages)GlobalSettings.lastSelectedLanguage;
            LanguageApi.SwitchLanguage(GlobalSettings.lastSelectedLanguage);
            GameManager.instance.RefreshLocalization();
            RefreshAchievementEntries();
        }

        foreach (var menu in Resources.FindObjectsOfTypeAll<UnityEngine.UI.MenuLanguageSetting>())
            if (menu.gameObject.scene.IsValid()) menu.RefreshControls();

        _initialized = true;

        Log("Initialized");
    }

    private static void RefreshAchievementEntries()
    {
#if HK_UNITY6
        foreach (var entry in Resources.FindObjectsOfTypeAll<MenuAchievement>())
            if (entry.gameObject.scene.IsValid()) entry.Refresh();
#else
        UIManager.instance.RefreshAchievementsList();
#endif
    }

    private void InitCallbacks()
    {
        Log("!InitCallbacks");
        // Hooks
        ModHooks.ApplicationQuitHook += ResetLanguageBeforeGameCloses;

        LanguageHooks.HasLanguageFile += OnLanguageHasLanguageFile;
        LanguageHooks.GetLanguageFileContents += OnLanguageGetLanguageFileContents;
        On.UnityEngine.UI.MenuLanguageSetting.RefreshAvailableLanguages += OnMenuLanguageSettingRefreshAvailableLanguages;
        On.UnityEngine.UI.MenuLanguageSetting.PushUpdateOptionList += OnMenuLanguageSettingPushUpdateOptionList;
        IL.UnityEngine.UI.MenuLanguageSetting.RefreshCurrentIndex += IlMenuLanguageSettingRefreshCurrentIndex;

        On.ChangeFontByLanguage.SetFont += OnChangeFontByLanguageSetFont;
        Log("~InitCallbacks");
    }

    private void DeinitCallbacks()
    {
        Log("!DeinitCallbacks");
        // Hooks
        ModHooks.ApplicationQuitHook -= ResetLanguageBeforeGameCloses;

        LanguageHooks.SwitchLanguage_LanguageCode -= OnLanguageSwitchLanguage;
        LanguageHooks.HasLanguageFile -= OnLanguageHasLanguageFile;
        LanguageHooks.GetLanguageFileContents -= OnLanguageGetLanguageFileContents;
        On.UnityEngine.UI.MenuLanguageSetting.RefreshAvailableLanguages -= OnMenuLanguageSettingRefreshAvailableLanguages;
        On.UnityEngine.UI.MenuLanguageSetting.PushUpdateOptionList -= OnMenuLanguageSettingPushUpdateOptionList;
        IL.UnityEngine.UI.MenuLanguageSetting.RefreshCurrentIndex -= IlMenuLanguageSettingRefreshCurrentIndex;

        On.ChangeFontByLanguage.SetFont -= OnChangeFontByLanguageSetFont;
        Log("~DeinitCallbacks");
    }

    private static AssetBundle _abFa = null;
    private static TMP_FontAsset _fa = null;
    private static Sprite _atlas = null;

    private void InitLanguage()
    {
        Log("!InitLanguage");
        #region Dump All Files

        var langs = Enum.GetNames(typeof(SupportedLanguages));
        foreach (var lang in langs)
        {
            if (!Directory.Exists($"{_dir}/{lang}")) Directory.CreateDirectory($"{_dir}/{lang}");
            string[] sheets =
            {
                "Achievements",
                "Backer Messages",
                "Banker",
                "Charm Slug",
                "Cornifer",
                "CP2",
                "CP3",
                "Credits List",
                "Dream Witch",
                "Dreamers",
                "Elderbug",
                "Enemy Dreams",
                "General",
                "Ghosts",
                "Hornet",
                "Hunter",
                "Iselda",
                "Jiji",
                "Journal",
                "Lore Tablets",
                "MainMenu",
                "Map Zones",
                "Minor NPC",
                "Nailmasters",
                "Nailsmith",
                "Prices",
                "Prompts",
                "Quirrel",
                "Relic Dealer",
                "Shaman",
                "Sly",
                "Stag",
                "StagMenu",
                "Titles",
                "UI",
                "Zote"
            };
            foreach (var sheet in sheets)
                if (!File.Exists($"{_dir}/{lang}/{sheet}.txt"))
                {
                    var t = ((TextAsset)Resources.Load($"Languages/{lang}_{sheet}", typeof(TextAsset))).text;
                    using var outputFile = new StreamWriter($"{_dir}/{lang}/{sheet}.txt");
                    outputFile.Write(t);
                }
        }

        #endregion


        if (_abFa == null)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using Stream s = asm.GetManifestResourceStream("LanguageSupport.Resources.58k_characters_fixed_compressed");
            if (s == null) return;

            // LZ4 bundles can read assets lazily, after this stream has been disposed.
            using var buffer = new MemoryStream();
            s.CopyTo(buffer);
            _abFa = AssetBundle.LoadFromMemory(buffer.ToArray());
            Object.DontDestroyOnLoad(_abFa);
        }

        if (_fa == null && _abFa != null)
        {
            _fa = _abFa.LoadAsset<TMP_FontAsset>("NotoSerif-Regular");
            var tmpMat = _fa.material;
            tmpMat.shader = Shader.Find("TextMeshPro/Bitmap");

            // lets try some shit
            tmpMat.SetTexture("_MainTex", _fa.atlas);
            tmpMat.SetTexture("_FaceTex", null);
            tmpMat.SetColor("_FaceColor", new Color(1.0f, 1.0f, 1.0f, 1.0f));
            tmpMat.SetFloat("_VertexOffsetX", 0.0f);
            tmpMat.SetFloat("_VertexOffsetY", 0.0f);
            tmpMat.SetFloat("_MaskSoftnessX", 0.0f);
            tmpMat.SetFloat("_MaskSoftnessY", 0.0f);
            tmpMat.SetColor("_ClipRect", new Color(-32767.0f, -32767.0f, 32767.0f, 32767.0f));
            tmpMat.SetFloat("_StencilComp", 8.0f);
            tmpMat.SetFloat("_Stencil", 0.0f);
            tmpMat.SetFloat("_StencilOp", 0.0f);
            tmpMat.SetFloat("_StencilWriteMask", 255.0f);
            tmpMat.SetFloat("_StencilReadMask", 255.0f);
            tmpMat.SetFloat("_ColorMask", 15.0f);

            _fa.material = tmpMat;
            Object.DontDestroyOnLoad(_fa);
        }

        LanguageApi.LoadAvailableLanguages();
        LanguageApi.LoadLanguage();
        Log("~InitLanguage");
    }

    private void ResetLanguageBeforeGameCloses()
    {
        Log("!ResetLanguageBeforeGameCloses");

        DeinitCallbacks();

        GameManager.instance.gameSettings.gameLanguage = SupportedLanguages.EN;
        LanguageApi.SwitchLanguage(LanguageCode.EN);
        GameManager.instance.RefreshLocalization();
        RefreshAchievementEntries();

        Log("~ResetLanguageBeforeGameCloses");
    }

    private bool OnLanguageSwitchLanguage(LanguageHooks.orig_SwitchLanguage_LanguageCode orig, LanguageCode code)
    {
        Log($"!OnLanguageSwitchLanguage(code={code})");

        bool switched = orig(code);
        // API preloading switches to EN before Initialize restores the saved language.
        if (_initialized && switched) GlobalSettings.lastSelectedLanguage = code;

        Log("~OnLanguageSwitchLanguage");
        return switched;
    }

    private bool OnLanguageHasLanguageFile(LanguageHooks.orig_HasLanguageFile orig, string lang, string sheetTitle)
    {
        var ret = orig(lang, sheetTitle);
        if (!ret)
        {
            if (File.Exists($"{_dir}/{lang}/{sheetTitle}.txt"))
            {
                ret = true;
            }
        }
        return ret;
    }

    private string OnLanguageGetLanguageFileContents(LanguageHooks.orig_GetLanguageFileContents orig, string sheetTitle)
    {
        string ret = orig(sheetTitle);
        if (ret == string.Empty)
        {
            if (File.Exists($"{_dir}/{LanguageApi.CurrentLanguage()}/{sheetTitle}.txt"))
            {
                string contents = File.ReadAllText($"{_dir}/{LanguageApi.CurrentLanguage()}/{sheetTitle}.txt");
#if HK_UNITY6
                if (sheetTitle == "MainMenu")
                    return LanguageNameCompatibility.WithCurrentName(contents, LanguageApi.CurrentLanguage().ToString());
#endif
                return contents;
            }
        }
        return ret;
    }

    private void OnMenuLanguageSettingRefreshAvailableLanguages(On.UnityEngine.UI.MenuLanguageSetting.orig_RefreshAvailableLanguages orig, UnityEngine.UI.MenuLanguageSetting self)
    {
        orig(self);
        LanguageCode[] customLangs;
        if (GameManager.instance.gameConfig.hideLanguageOption)
        {
            customLangs = (Enum.GetValues(typeof(LanguageCode)) as LanguageCode[]);
        }
        else
        {
            customLangs = (Enum.GetValues(typeof(LanguageCode)) as LanguageCode[]);
        }

        SupportedLanguages[] langs = ReflectionHelper.GetField<UnityEngine.UI.MenuLanguageSetting, SupportedLanguages[]>(self, "langs");
        List<SupportedLanguages> finalLangs = new List<SupportedLanguages>();

        foreach (var l in customLangs)
        {
            if (File.Exists($"{_dir}/{l}/General.txt") || (langs.Contains((SupportedLanguages) l)))
            {
                finalLangs.Add((SupportedLanguages) l);
            }
        }

        ReflectionHelper.SetField<UnityEngine.UI.MenuLanguageSetting, SupportedLanguages[]>(self, "langs", finalLangs.ToArray());
    }

    private void OnMenuLanguageSettingPushUpdateOptionList(On.UnityEngine.UI.MenuLanguageSetting.orig_PushUpdateOptionList orig, UnityEngine.UI.MenuLanguageSetting self)
    {
        orig(self);
        SupportedLanguages[] langs = ReflectionHelper.GetField<UnityEngine.UI.MenuLanguageSetting, SupportedLanguages[]>(self, "langs");
        string[] array = new string[langs.Length];
        for (int i = 0; i < langs.Length; i++)
        {
            array[i] = ((LanguageCode) langs[i]).ToString();
        }

        self.SetOptionList(array);
    }

    private void IlMenuLanguageSettingRefreshCurrentIndex(ILContext il)
    {
        ILCursor cursor = new ILCursor(il);
        cursor.Goto(0);
        cursor.GotoNext(MoveType.Before, x => x.MatchConstrained<SupportedLanguages>());
        cursor.Remove();
        cursor.Emit(OpCodes.Constrained, typeof(LanguageCode));
    }

    private void OnChangeFontByLanguageSetFont(On.ChangeFontByLanguage.orig_SetFont orig, ChangeFontByLanguage self)
    {
        Log("!OnChangeFontByLanguageSetFont");
        orig(self);

        if (_fa == null) return;
        var tmp = ReflectionHelper.GetField<ChangeFontByLanguage, TextMeshPro>(self, "tmpro");
        tmp.font = _fa;
#if HK_UNITY6
        // Keep the material paired with the font even when the font setter is a no-op.
        tmp.fontSharedMaterial = _fa.material;
#endif

        ReflectionHelper.SetField<ChangeFontByLanguage, TextMeshPro>(self, "tmpro", tmp);
        Log("~OnChangeFontByLanguageSetFont");
    }
}
