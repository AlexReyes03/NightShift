using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// Construye la UI del juego con la dirección de arte del GDD (§21):
// tipografía condensada (Bebas Neue / Barlow Condensed), paneles oscuros semitransparentes,
// acento rojo #C0392B y verde tóxico #2ECC71 sobre una paleta desaturada.
// Lo único de NightShift Studio es su logo (la casa desarrolladora).
//
//  NightShift → Capture Menu Background : toma una foto del escenario de Nivel_Game para el fondo del menú.
//  NightShift → Build Title Scene       : construye Nivel_Title (menú principal, opciones, créditos).
//  CreateGameplayHUD()                  : mira + pausa (Continuar, Reiniciar, Opciones, Menú, Salir) en la escena abierta.
public static class NightShiftUIBuilder
{
    // ---------------------------------------------------------------- Rutas
    const string TitleScenePath = "Assets/Scenes/Nivel_Title.unity";
    const string StartScenePath = "Assets/Scenes/Nivel_Start.unity";
    const string GameScenePath = "Assets/Scenes/Nivel_Game.unity";

    const string LogoHaloPath = "Assets/Img/Logo/NightShiftStudio_Logo.png";
    const string LogoNoHaloPath = "Assets/Img/Logo/NightShiftStudio_Logo_SinHalo.png";

    const string MenuImgFolder = "Assets/Img/Menu";
    const string BackgroundPath = MenuImgFolder + "/Menu_Background.png";
    const string GradientPath = MenuImgFolder + "/Menu_Gradient.png";
    const string VignettePath = MenuImgFolder + "/Menu_Vignette.png";

    const string FontsFolder = "Assets/Fonts/TurnoDeNoche";
    const string TitleFontTtf = FontsFolder + "/BebasNeue-Regular.ttf";
    const string BodyFontTtf = FontsFolder + "/BarlowCondensed-SemiBold.ttf";

    const string HudRootName = "FPS_HUD";

    // ---------------------------------------------------------------- Paleta (GDD §21)
    public static readonly Color ColRed = Hex("#C0392B");       // acento: peligro, sangre
    public static readonly Color ColToxic = Hex("#2ECC71");     // acento: HX-9
    public static readonly Color ColWhite = Hex("#ECEFF1");
    public static readonly Color ColGrey = Hex("#9AA3AB");
    public static readonly Color ColDark = Hex("#0B0D10");
    public static readonly Color ColPanel = new Color(0.04f, 0.05f, 0.06f, 0.88f);

    static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
    static Color A(Color c, float a) { c.a = a; return c; }

    // =====================================================================
    //  Recursos compartidos
    // =====================================================================

    /// Títulos y botones: Bebas Neue.
    public static TMP_FontAsset GetTitleFont() => GetOrCreateFontAsset(TitleFontTtf);

    /// Texto: Barlow Condensed SemiBold.
    public static TMP_FontAsset GetBodyFont() => GetOrCreateFontAsset(BodyFontTtf);

    /// Logo de NightShift Studio (la casa desarrolladora).
    public static Sprite GetLogoSprite(bool withHalo) => ImportSprite(withHalo ? LogoHaloPath : LogoNoHaloPath, 2048);

    static Sprite ImportSprite(string path, int maxSize)
    {
        if (!File.Exists(path)) { Debug.LogWarning($"[NightShiftUIBuilder] No existe {path}"); return null; }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        if (AssetImporter.GetAtPath(path) is TextureImporter imp)
        {
            if (imp.textureType != TextureImporterType.Sprite || imp.maxTextureSize != maxSize || imp.mipmapEnabled
                || imp.spriteImportMode != SpriteImportMode.Single || !imp.alphaIsTransparency)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.maxTextureSize = maxSize;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Crea (o reutiliza) un TMP_FontAsset dinámico junto al .ttf (los acentos se agregan solos al atlas).
    static TMP_FontAsset GetOrCreateFontAsset(string ttfPath)
    {
        string assetPath = Path.ChangeExtension(ttfPath, null) + " SDF.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;

        AssetDatabase.ImportAsset(ttfPath, ImportAssetOptions.ForceSynchronousImport);
        var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (font == null)
        {
            Debug.LogError($"[NightShiftUIBuilder] No se pudo cargar la fuente {ttfPath}");
            return TMP_Settings.defaultFontAsset;
        }
        var fontAsset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, false);
        string baseName = Path.GetFileNameWithoutExtension(assetPath);
        fontAsset.name = baseName;
        AssetDatabase.CreateAsset(fontAsset, assetPath);
        if (fontAsset.atlasTextures != null)
            for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
            {
                var tex = fontAsset.atlasTextures[i];
                if (tex == null) continue;
                tex.name = baseName + " Atlas" + (i == 0 ? "" : " " + i);
                AssetDatabase.AddObjectToAsset(tex, fontAsset);
            }
        if (fontAsset.material != null)
        {
            fontAsset.material.name = baseName + " Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }
        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(assetPath);
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) ?? fontAsset;
    }

    // Recursos que se cargan DESPUÉS de abrir/crear la escena: si se cargan antes,
    // NewScene descarga los assets sin uso y las referencias quedan vacías (texto con la fuente por defecto).
    struct Kit
    {
        public TMP_FontAsset title, body;
        public Sprite logo;
    }

    static Kit LoadKit()
    {
        var kit = new Kit { title = GetTitleFont(), body = GetBodyFont(), logo = GetLogoSprite(true) };
        if (!kit.title || !kit.body) Debug.LogError("[NightShiftUIBuilder] Faltan las fuentes del juego");
        return kit;
    }

    // =====================================================================
    //  0) Fondo del menú: foto del escenario de la partida
    // =====================================================================

    [MenuItem("NightShift/Capture Menu Background")]
    public static void CaptureMenuBackground()
    {
        Directory.CreateDirectory(MenuImgFolder);
        var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        var cam = Camera.main;
        if (!cam) { Debug.LogError("[NightShiftUIBuilder] Nivel_Game no tiene Main Camera"); return; }

        // Sin UI, sin arma en mano y sin la esfera de fundido.
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.enabled = false;
        foreach (var r in cam.GetComponentsInChildren<Renderer>(true)) r.enabled = false;

        // Un poco más alto y mirando ligeramente hacia arriba: la calle, el edificio y las fogatas.
        cam.transform.position += new Vector3(0f, 0.35f, -0.6f);
        cam.transform.localRotation = Quaternion.Euler(-4f, 0f, 0f);
        cam.fieldOfView = 62f;

        const int W = 2560, H = 1440;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.Render();
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        rt.Release();
        File.WriteAllBytes(BackgroundPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        WriteGradient(GradientPath);
        WriteVignette(VignettePath);
        AssetDatabase.Refresh();
        ImportSprite(BackgroundPath, 4096);
        ImportSprite(GradientPath, 1024);
        ImportSprite(VignettePath, 1024);
        // No se guarda Nivel_Game: los cambios fueron solo para la foto.
        EditorSceneManager.OpenScene(scene.path, OpenSceneMode.Single);
        Debug.Log("[NightShiftUIBuilder] Fondo del menú guardado en " + BackgroundPath);
    }

    // Degradado horizontal: negro a la izquierda (donde va el menú) → transparente.
    static void WriteGradient(string path)
    {
        var t = new Texture2D(512, 8, TextureFormat.RGBA32, false);
        for (int x = 0; x < 512; x++)
        {
            float u = x / 511f;
            float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0f, 1f, u / 0.75f)) * 0.92f;
            for (int y = 0; y < 8; y++) t.SetPixel(x, y, new Color(0.02f, 0.025f, 0.03f, a));
        }
        t.Apply();
        File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
    }

    // Viñeta radial blanca (se tiñe con el color de la Image): oscurece bordes o pinta la luz roja de emergencia.
    static void WriteVignette(string path)
    {
        const int S = 512;
        var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x - S / 2f) / (S / 2f), dy = (y - S / 2f) / (S / 2f);
                float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 1.1f);
                // smoothstep clásico (Mathf.SmoothStep interpola entre sus dos primeros valores, no sirve aquí)
                float k = Mathf.InverseLerp(0.55f, 1.25f, d);
                float a = k * k * (3f - 2f * k);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        t.Apply();
        File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
    }

    // =====================================================================
    //  1) Menú principal (Nivel_Title)
    // =====================================================================

    [MenuItem("NightShift/Build Title Scene")]
    public static void BuildTitleScene()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!File.Exists(BackgroundPath)) CaptureMenuBackground();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var kit = LoadKit();   // después de NewScene (ver comentario de Kit)

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = ColDark;
        camGo.AddComponent<AudioListener>();

        EnsureEventSystem();
        var canvas = CreateCanvas("Canvas_Title", 0);
        var root = (RectTransform)canvas.transform;

        // --- Fondo: foto del escenario + tinte frío + degradado + viñeta + luz roja de emergencia
        var bgImg = CreateImage("Fondo", root, Color.white, ImportSprite(BackgroundPath, 4096));
        Stretch(bgImg.rectTransform);
        var tint = CreateImage("Tinte", root, A(Hex("#0E1A24"), 0.45f), null); Stretch(tint.rectTransform);
        var grad = CreateImage("Degradado", root, Color.white, ImportSprite(GradientPath, 1024)); Stretch(grad.rectTransform);
        var vig = CreateImage("Vineta", root, A(Color.black, 0.95f), ImportSprite(VignettePath, 1024)); Stretch(vig.rectTransform);
        var red = CreateImage("LuzEmergencia", root, ColRed, ImportSprite(VignettePath, 1024)); Stretch(red.rectTransform);
        var redGroup = red.gameObject.AddComponent<CanvasGroup>(); redGroup.alpha = 0.12f; redGroup.blocksRaycasts = false;
        var bgAnim = canvas.gameObject.AddComponent<Title_Background>();
        bgAnim.image = bgImg.rectTransform;
        bgAnim.emergencyLight = redGroup;

        // --- Principal: título + menú (se oculta al abrir Opciones o Créditos)
        var main = CreateUIObject("Principal", root);
        Stretch(main);

        // --- Título
        var left = CreateUIObject("Titulo", main);
        left.anchorMin = left.anchorMax = new Vector2(0f, 1f);
        left.pivot = new Vector2(0f, 1f);
        left.anchoredPosition = new Vector2(150f, -110f);
        left.sizeDelta = new Vector2(900f, 380f);

        var kicker = CreateText("Frase", left, "UN BROTE.  UNA NOCHE.  NADIE VENDRÁ A AYUDAR.", kit.body, 26f, ColGrey, TextAlignmentOptions.TopLeft);
        kicker.characterSpacing = 6f;
        TopLeft(kicker.rectTransform, new Vector2(0, 0), new Vector2(900, 40));

        var title = CreateText("Nombre", left, "NIGHT SHIFT", kit.title, 230f, ColWhite, TextAlignmentOptions.TopLeft);
        title.characterSpacing = 2f;
        TopLeft(title.rectTransform, new Vector2(-6, -36), new Vector2(950, 220));

        var bar = CreateImage("Barra", left, ColRed, null);
        TopLeft(bar.rectTransform, new Vector2(0, -258), new Vector2(140, 8));

        var sub = CreateText("Subtitulo", left, "TURNO DE NOCHE", kit.title, 60f, ColRed, TextAlignmentOptions.TopLeft);
        sub.characterSpacing = 10f;
        TopLeft(sub.rectTransform, new Vector2(0, -280), new Vector2(900, 70));

        // --- Botones del menú principal
        var menu = new GameObject("Menu", typeof(RectTransform));
        var mrt = (RectTransform)menu.transform;
        mrt.SetParent(main, false);
        mrt.anchorMin = mrt.anchorMax = new Vector2(0f, 0.5f);
        mrt.pivot = new Vector2(0f, 1f);
        mrt.anchoredPosition = new Vector2(150f, 10f);
        mrt.sizeDelta = new Vector2(560f, 400f);

        var logic = new GameObject("Menu_Title").AddComponent<Menu_Title>();
        logic.mainPanel = main.gameObject;

        // CONTINUAR solo se ve si hay partida guardada (Menu_Title lo oculta); el layout cierra el hueco.
        var layout = menu.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = false; layout.childControlHeight = false;
        layout.childForceExpandWidth = false; layout.childForceExpandHeight = false;

        string[] labels = { "CONTINUAR", "NUEVA PARTIDA", "OPCIONES", "CRÉDITOS", "SALIR" };
        UnityAction[] actions = { logic.Continue, logic.NewGame, logic.ShowOptions, logic.ShowCredits, logic.Quit };
        for (int i = 0; i < labels.Length; i++)
        {
            var b = CreateMenuButton(mrt, "Btn_" + labels[i].Replace(" ", ""), labels[i], kit.title, new Vector2(560, 68), TextAlignmentOptions.Left);
            TopLeft((RectTransform)b.transform, new Vector2(0, -i * 78f), new Vector2(560, 68));
            UnityEventTools.AddPersistentListener(b.onClick, actions[i]);
            if (i == 0) logic.continueButton = b.gameObject;
        }

        // --- Opciones y créditos: ocupan la columna izquierda en lugar del título y el menú
        logic.optionsPanel = BuildOptionsPanel(root, kit, new Vector2(0f, 0.5f), new Vector2(150f, 20f), logic.ShowMain);
        logic.creditsPanel = BuildCreditsPanel(root, kit, new Vector2(0f, 0.5f), new Vector2(150f, 20f), logic.ShowMain);

        // --- Pie: controles y versión
        var controls = CreateText("Controles", root,
            "WASD  MOVERSE  ·  CLIC  DISPARAR  ·  R  RECARGAR  ·  E  USAR  ·  V  GOLPE  ·  1-2-3  ARMAS  ·  SHIFT  CORRER  ·  ESPACIO  SALTAR  ·  ESC  PAUSA",
            kit.body, 22f, A(ColGrey, 0.9f), TextAlignmentOptions.BottomLeft);
        controls.characterSpacing = 2f;
        BottomLeft(controls.rectTransform, new Vector2(150, 70), new Vector2(1300, 34));
        var version = CreateText("Version", root, "v1.3  ·  PROYECTO INTEGRADOR  ·  UTEZ 2026", kit.body, 18f, A(ColGrey, 0.6f), TextAlignmentOptions.BottomLeft);
        version.characterSpacing = 3f;
        BottomLeft(version.rectTransform, new Vector2(150, 38), new Vector2(900, 28));

        // --- Casa desarrolladora (lo único con la identidad de NightShift Studio)
        var studio = CreateUIObject("Estudio", root);
        studio.anchorMin = studio.anchorMax = new Vector2(1f, 0f);
        studio.pivot = new Vector2(1f, 0f);
        studio.anchoredPosition = new Vector2(-70f, 40f);
        studio.sizeDelta = new Vector2(230f, 270f);
        var by = CreateText("UnJuegoDe", studio, "UN JUEGO DE", kit.body, 20f, A(ColGrey, 0.85f), TextAlignmentOptions.Top);
        by.characterSpacing = 6f;
        TopLeft(by.rectTransform, new Vector2(0, 0), new Vector2(230, 30));
        if (kit.logo)
        {
            var logo = CreateImage("Logo_NightShiftStudio", studio, Color.white, kit.logo);
            logo.preserveAspect = true;
            TopLeft(logo.rectTransform, new Vector2(0, -30), new Vector2(230, 230));
        }

        Directory.CreateDirectory(Path.GetDirectoryName(TitleScenePath));
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, TitleScenePath);
        UpdateBuildSettings();
        Debug.Log("[NightShiftUIBuilder] Menú principal creado en " + TitleScenePath);
    }

    // Panel de opciones compartido (menú principal y pausa).
    static GameObject BuildOptionsPanel(RectTransform parent, Kit kit, Vector2 anchor, Vector2 pos, UnityAction onBack)
    {
        var panel = CreatePanel("Panel_Opciones", parent, anchor, pos, new Vector2(760, 860), kit, "OPCIONES");
        var opts = panel.AddComponent<Options_Panel>();
        var prt = (RectTransform)panel.transform;

        float y = -150f;
        var sens = CreateSliderRow(prt, kit, "SENSIBILIDAD DEL RATÓN", y, out var sensValue); y -= 80f;
        var inv = CreateToggleRow(prt, kit, "INVERTIR EJE Y", y); y -= 64f;
        var bob = CreateToggleRow(prt, kit, "BALANCEO DE CÁMARA", y); y -= 70f;
        var vol = CreateSliderRow(prt, kit, "VOLUMEN GENERAL", y, out var volValue); y -= 70f;
        var mus = CreateSliderRow(prt, kit, "MÚSICA", y, out var musValue); y -= 70f;
        var fx = CreateSliderRow(prt, kit, "EFECTOS", y, out var fxValue); y -= 70f;
        var full = CreateToggleRow(prt, kit, "PANTALLA COMPLETA", y); y -= 80f;

        var quality = CreateMenuButton(prt, "Btn_Calidad", "CALIDAD: ALTA", kit.title, new Vector2(660, 62), TextAlignmentOptions.Left);
        TopLeft((RectTransform)quality.transform, new Vector2(50, y), new Vector2(660, 62));
        var qualityText = quality.GetComponentInChildren<TMP_Text>();
        UnityEventTools.AddPersistentListener(quality.onClick, opts.NextQuality);

        var back = CreateMenuButton(prt, "Btn_Volver", "VOLVER", kit.title, new Vector2(660, 62), TextAlignmentOptions.Left);
        TopLeft((RectTransform)back.transform, new Vector2(50, y - 76f), new Vector2(660, 62));
        UnityEventTools.AddPersistentListener(back.onClick, onBack);

        opts.sensitivity = sens; opts.sensitivityValue = sensValue;
        opts.invertY = inv;
        opts.headBob = bob;
        opts.music = mus; opts.musicValue = musValue;
        opts.sfx = fx; opts.sfxValue = fxValue;
        opts.volume = vol; opts.volumeValue = volValue;
        opts.fullscreen = full;
        opts.qualityLabel = qualityText;
        UnityEventTools.AddPersistentListener(sens.onValueChanged, opts.OnSensitivity);
        UnityEventTools.AddPersistentListener(inv.onValueChanged, opts.OnInvertY);
        UnityEventTools.AddPersistentListener(bob.onValueChanged, opts.OnHeadBob);
        UnityEventTools.AddPersistentListener(mus.onValueChanged, opts.OnMusic);
        UnityEventTools.AddPersistentListener(fx.onValueChanged, opts.OnSfx);
        UnityEventTools.AddPersistentListener(vol.onValueChanged, opts.OnVolume);
        UnityEventTools.AddPersistentListener(full.onValueChanged, opts.OnFullscreen);

        panel.SetActive(false);
        return panel;
    }

    static GameObject BuildCreditsPanel(RectTransform parent, Kit kit, Vector2 anchor, Vector2 pos, UnityAction onBack)
    {
        var panel = CreatePanel("Panel_Creditos", parent, anchor, pos, new Vector2(760, 640), kit, "CRÉDITOS");
        var prt = (RectTransform)panel.transform;

        var team = CreateText("Equipo_Titulo", prt, "DESARROLLADO POR  NIGHTSHIFT STUDIO", kit.title, 34f, ColRed, TextAlignmentOptions.TopLeft);
        team.characterSpacing = 3f;
        TopLeft(team.rectTransform, new Vector2(50, -140), new Vector2(660, 44));

        var names = CreateText("Equipo", prt,
            "Reyes Vargas Isael Alejandro\nSánchez Pérez Miguel Ángel\nCarrillo Juárez Loreley\n" +
            "Joaquín Landa Martín Antonio\nBahena González Jafet\nCarrate Bahena Daniela",
            kit.body, 30f, ColWhite, TextAlignmentOptions.TopLeft);
        names.lineSpacing = 6f;
        TopLeft(names.rectTransform, new Vector2(50, -192), new Vector2(660, 250));

        var assets = CreateText("Recursos", prt,
            "Proyecto integrador · Desarrollo de videojuegos en Unity · UTEZ 2026\n" +
            "Modelos y efectos: POLYGON Apocalypse, POLYGON Zombies y POLYGON Particle FX (Synty Studios)\n" +
            "Tipografías: Bebas Neue y Barlow Condensed (SIL Open Font License), Jolly Lodger\n" +
            "Música y parte de los efectos: generados por el equipo · Efectos descargados: Kenney y OpenGameArt (CC0)\n" +
            "Detalle por archivo y clips con origen por confirmar: Audio/CC0/LICENSES.md",
            kit.body, 20f, ColGrey, TextAlignmentOptions.TopLeft);
        assets.enableAutoSizing = true;   // siempre cabe sobre el botón VOLVER
        assets.fontSizeMin = 14f;
        assets.fontSizeMax = 20f;
        TopLeft(assets.rectTransform, new Vector2(50, -452), new Vector2(660, 100));

        var back = CreateMenuButton(prt, "Btn_Volver", "VOLVER", kit.title, new Vector2(660, 62), TextAlignmentOptions.Left);
        TopLeft((RectTransform)back.transform, new Vector2(50, -556), new Vector2(660, 62));
        UnityEventTools.AddPersistentListener(back.onClick, onBack);

        panel.SetActive(false);
        return panel;
    }

    // Nivel_Title en el índice 0, seguido de Nivel_Start y Nivel_Game, sin duplicados.
    static void UpdateBuildSettings()
    {
        var result = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(TitleScenePath, true) };
        var seen = new HashSet<string> { TitleScenePath };
        foreach (var required in new[] { StartScenePath, GameScenePath })
        {
            if (seen.Contains(required) || !File.Exists(required)) continue;
            result.Add(new EditorBuildSettingsScene(required, true));
            seen.Add(required);
        }
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (string.IsNullOrEmpty(s.path) || seen.Contains(s.path)) continue;
            result.Add(s);
            seen.Add(s.path);
        }
        EditorBuildSettings.scenes = result.ToArray();
    }

    // =====================================================================
    //  2) HUD de juego (mira + pausa) en la escena abierta
    // =====================================================================

    public static GameObject CreateGameplayHUD()
    {
        var kit = LoadKit();
        var scene = SceneManager.GetActiveScene();
        foreach (var r in scene.GetRootGameObjects())
            if (r.name == HudRootName) Object.DestroyImmediate(r);

        EnsureEventSystem();
        var canvas = CreateCanvas(HudRootName, 100);
        var root = (RectTransform)canvas.transform;
        var pause = canvas.gameObject.AddComponent<Pause_Menu>();

        BuildCrosshair(root);

        // --- Pausa
        var panelImg = CreateImage("PausePanel", root, A(ColDark, 0.86f), null);
        panelImg.raycastTarget = true;
        Stretch(panelImg.rectTransform);
        var panel = panelImg.rectTransform;
        var vig = CreateImage("Vineta", panel, A(ColRed, 0.25f), ImportSprite(VignettePath, 1024));
        Stretch(vig.rectTransform);

        var title = CreateText("Titulo", panel, "PAUSA", kit.title, 150f, ColWhite, TextAlignmentOptions.Center);
        title.characterSpacing = 8f;
        SetRect(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(900, 170));
        var bar = CreateImage("Barra", panel, ColRed, null);
        SetRect(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 245), new Vector2(140, 8));

        var buttons = new GameObject("Botones", typeof(RectTransform));
        var brt = (RectTransform)buttons.transform;
        brt.SetParent(panel, false);
        SetRect(brt, new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(560, 470));

        string[] labels = { "CONTINUAR", "REINICIAR NIVEL", "OPCIONES", "MENÚ PRINCIPAL", "SALIR DEL JUEGO" };
        UnityAction[] actions = { pause.Resume, pause.Restart, pause.ShowOptions, pause.GoToTitle, pause.Quit };
        for (int i = 0; i < labels.Length; i++)
        {
            var b = CreateMenuButton(brt, "Btn_" + labels[i].Replace(" ", ""), labels[i], kit.title, new Vector2(560, 72), TextAlignmentOptions.Center);
            TopLeft((RectTransform)b.transform, new Vector2(0, -i * 84f), new Vector2(560, 72));
            UnityEventTools.AddPersistentListener(b.onClick, actions[i]);
        }

        var options = BuildOptionsPanel(panel, kit, new Vector2(0.5f, 0.5f), new Vector2(0, -40), pause.ShowButtons);

        var hint = CreateText("Hint", panel, "ESC PARA CONTINUAR", kit.body, 24f, A(ColGrey, 0.9f), TextAlignmentOptions.Center);
        hint.characterSpacing = 6f;
        SetRect(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(800, 40));

        pause.panel = panelImg.gameObject;
        pause.buttonsGroup = buttons;
        pause.optionsPanel = options;
        panelImg.gameObject.SetActive(false);

        Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Create FPS HUD");
        EditorSceneManager.MarkSceneDirty(scene);
        return canvas.gameObject;
    }

    // Mira: punto central + cuatro marcas, blancas con contorno oscuro para leerse sobre cualquier fondo.
    static void BuildCrosshair(RectTransform parent)
    {
        var c = CreateUIObject("Crosshair", parent);
        SetRect(c, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
        void Part(string n, Vector2 p, Vector2 s)
        {
            var shadow = CreateImage(n + "_Sombra", c, A(Color.black, 0.6f), null);
            SetRect(shadow.rectTransform, new Vector2(0.5f, 0.5f), p, s + new Vector2(2, 2));
            var img = CreateImage(n, c, A(ColWhite, 0.95f), null);
            SetRect(img.rectTransform, new Vector2(0.5f, 0.5f), p, s);
        }
        Part("Centro", Vector2.zero, new Vector2(3, 3));
        Part("Arriba", new Vector2(0, 11), new Vector2(2, 8));
        Part("Abajo", new Vector2(0, -11), new Vector2(2, 8));
        Part("Izq", new Vector2(-11, 0), new Vector2(8, 2));
        Part("Der", new Vector2(11, 0), new Vector2(8, 2));
        c.gameObject.AddComponent<CrosshairSpread>(); // se abre al caminar, correr y disparar
    }

    // =====================================================================
    //  Piezas de UI
    // =====================================================================

    // Botón de menú: texto Bebas blanco; al pasar el ratón aparece una franja roja (GDD: acento #C0392B).
    public static Button CreateMenuButton(Transform parent, string name, string label, TMP_FontAsset font, Vector2 size,
        TextAlignmentOptions align)
    {
        var rt = CreateUIObject(name, parent);
        rt.sizeDelta = size;
        var bg = rt.gameObject.AddComponent<Image>();
        bg.color = ColRed;
        bg.raycastTarget = true;
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = bg;
        var colors = btn.colors;
        colors.normalColor = new Color(1, 1, 1, 0f);
        colors.highlightedColor = new Color(1, 1, 1, 0.92f);
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        colors.selectedColor = new Color(1, 1, 1, 0f);
        colors.fadeDuration = 0.08f;
        btn.colors = colors;
        var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;

        // Franja izquierda fija: da estructura a la lista aunque no haya hover.
        var accent = CreateImage("Acento", rt, A(ColRed, 0.9f), null);
        accent.rectTransform.anchorMin = new Vector2(0, 0.18f);
        accent.rectTransform.anchorMax = new Vector2(0, 0.82f);
        accent.rectTransform.pivot = new Vector2(0, 0.5f);
        accent.rectTransform.anchoredPosition = Vector2.zero;
        accent.rectTransform.sizeDelta = new Vector2(5, 0);

        var text = CreateText("Label", rt, label, font, size.y * 0.72f, ColWhite, align);
        text.characterSpacing = 4f;
        Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(align == TextAlignmentOptions.Left ? 26 : 10, 0);
        text.rectTransform.offsetMax = new Vector2(-10, 0);
        return btn;
    }

    // anchor (0, 0.5): panel pegado a la izquierda (menú principal); (0.5, 0.5): centrado (pausa).
    static GameObject CreatePanel(string name, RectTransform parent, Vector2 anchor, Vector2 pos, Vector2 size, Kit kit, string header)
    {
        var img = CreateImage(name, parent, ColPanel, null);
        img.raycastTarget = true;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(anchor.x, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var edge = CreateImage("Borde", rt, ColRed, null);
        edge.rectTransform.anchorMin = new Vector2(0, 0);
        edge.rectTransform.anchorMax = new Vector2(0, 1);
        edge.rectTransform.pivot = new Vector2(0, 0.5f);
        edge.rectTransform.sizeDelta = new Vector2(6, 0);
        edge.rectTransform.anchoredPosition = Vector2.zero;

        var h = CreateText("Encabezado", rt, header, kit.title, 84f, ColWhite, TextAlignmentOptions.TopLeft);
        h.characterSpacing = 6f;
        TopLeft(h.rectTransform, new Vector2(50, -34), new Vector2(660, 90));
        var bar = CreateImage("Barra", rt, ColRed, null);
        TopLeft(bar.rectTransform, new Vector2(52, -118), new Vector2(110, 6));
        return img.gameObject;
    }

    static Slider CreateSliderRow(RectTransform parent, Kit kit, string label, float y, out TMP_Text value)
    {
        var l = CreateText("Lbl_" + label, parent, label, kit.body, 26f, ColWhite, TextAlignmentOptions.Left);
        l.characterSpacing = 2f;
        TopLeft(l.rectTransform, new Vector2(50, y), new Vector2(360, 40));

        var sliderGo = DefaultControls.CreateSlider(new DefaultControls.Resources());
        sliderGo.name = "Slider_" + label;
        sliderGo.transform.SetParent(parent, false);
        var srt = (RectTransform)sliderGo.transform;
        TopLeft(srt, new Vector2(400, y - 12), new Vector2(220, 16));
        var slider = sliderGo.GetComponent<Slider>();
        foreach (var img in sliderGo.GetComponentsInChildren<Image>(true))
        {
            img.sprite = null;
            if (img.name == "Background") img.color = A(ColWhite, 0.18f);
            else if (img.name == "Fill") img.color = ColRed;
            else if (img.name == "Handle") { img.color = ColWhite; img.rectTransform.sizeDelta = new Vector2(14, 0); }
        }
        var nav = slider.navigation; nav.mode = Navigation.Mode.None; slider.navigation = nav;

        value = CreateText("Val_" + label, parent, "", kit.body, 26f, ColGrey, TextAlignmentOptions.Right);
        TopLeft(value.rectTransform, new Vector2(630, y), new Vector2(80, 40));
        return slider;
    }

    static Toggle CreateToggleRow(RectTransform parent, Kit kit, string label, float y)
    {
        var l = CreateText("Lbl_" + label, parent, label, kit.body, 26f, ColWhite, TextAlignmentOptions.Left);
        l.characterSpacing = 2f;
        TopLeft(l.rectTransform, new Vector2(50, y), new Vector2(360, 40));

        var go = DefaultControls.CreateToggle(new DefaultControls.Resources());
        go.name = "Toggle_" + label;
        go.transform.SetParent(parent, false);
        var legacyLabel = go.GetComponentInChildren<Text>(true);
        if (legacyLabel) Object.DestroyImmediate(legacyLabel.gameObject);
        var trt = (RectTransform)go.transform;
        TopLeft(trt, new Vector2(400, y - 4), new Vector2(34, 34));
        var toggle = go.GetComponent<Toggle>();
        foreach (var img in go.GetComponentsInChildren<Image>(true))
        {
            img.sprite = null;
            var r = img.rectTransform;
            if (img.name == "Background") { img.color = A(ColWhite, 0.18f); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
            else if (img.name == "Checkmark") { img.color = ColRed; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(6, 6); r.offsetMax = new Vector2(-6, -6); }
        }
        var nav = toggle.navigation; nav.mode = Navigation.Mode.None; toggle.navigation = nav;
        return toggle;
    }

    static Canvas CreateCanvas(string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    // Garantiza un EventSystem con InputSystemUIInputModule (sin StandaloneInputModule ni el módulo de XR).
    static void EnsureEventSystem()
    {
        var systems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (systems.Length == 0)
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
            return;
        }
        foreach (var es in systems)
        {
            foreach (var module in es.GetComponents<BaseInputModule>())
                if (!(module is InputSystemUIInputModule)) Object.DestroyImmediate(module);
            if (!es.GetComponent<InputSystemUIInputModule>()) es.gameObject.AddComponent<InputSystemUIInputModule>();
            EditorUtility.SetDirty(es.gameObject);
        }
    }

    static RectTransform CreateUIObject(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static Image CreateImage(string name, Transform parent, Color color, Sprite sprite)
    {
        var rt = CreateUIObject(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI CreateText(string name, Transform parent, string text, TMP_FontAsset font,
        float fontSize, Color color, TextAlignmentOptions alignment)
    {
        var rt = CreateUIObject(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    static void TopLeft(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void BottomLeft(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void SetRect(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
