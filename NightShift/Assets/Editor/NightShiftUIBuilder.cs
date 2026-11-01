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

// Construye la UI de NightShift (pantalla de título y HUD de primera persona)
// con la identidad de NightShift Studio: logo, tipografías Creepster / Irish Grover
// y la paleta morado-naranja-rosa.
public static class NightShiftUIBuilder
{
    // ---------------------------------------------------------------- Rutas
    const string ScenesFolder = "Assets/Scenes";
    const string TitleScenePath = "Assets/Scenes/Nivel_Title.unity";
    const string StartScenePath = "Assets/Scenes/Nivel_Start.unity";
    const string GameScenePath = "Assets/Scenes/Nivel_Game.unity";

    const string LogoHaloPath = "Assets/Img/Logo/NightShiftStudio_Logo.png";
    const string LogoNoHaloPath = "Assets/Img/Logo/NightShiftStudio_Logo_SinHalo.png";

    const string FontsFolder = "Assets/Fonts/NightShiftStudio";
    const string TitleFontTtf = FontsFolder + "/Creepster-Regular.ttf";
    const string BodyFontTtf = FontsFolder + "/IrishGrover-Regular.ttf";

    const string HudRootName = "FPS_HUD";

    // ---------------------------------------------------------------- Paleta
    public static readonly Color ColBackground = Hex("#15101F");
    public static readonly Color ColDisc = Hex("#1E1530");
    public static readonly Color ColOrange = Hex("#F0A33C");
    public static readonly Color ColPink = Hex("#D9437B");
    public static readonly Color ColCream = Hex("#F1E8D7");
    public static readonly Color ColRed = Hex("#C22E40");
    public static readonly Color ColShadow = Hex("#5A0814");
    public static readonly Color ColPurple = Hex("#7B4FD0");
    public static readonly Color ColGreen = Hex("#4E9E86");

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        return c;
    }

    static Color WithAlpha(Color c, float a)
    {
        c.a = a;
        return c;
    }

    // =====================================================================
    //  Recursos compartidos (fuentes, logo)
    // =====================================================================

    /// Fuente de títulos (Creepster, estilo "escurrido" de terror).
    public static TMP_FontAsset GetTitleFont() => GetOrCreateFontAsset(TitleFontTtf);

    /// Fuente de texto (Irish Grover).
    public static TMP_FontAsset GetBodyFont() => GetOrCreateFontAsset(BodyFontTtf);

    /// Sprite del logo de NightShift Studio, con o sin halo naranja.
    public static Sprite GetLogoSprite(bool withHalo)
    {
        string path = withHalo ? LogoHaloPath : LogoNoHaloPath;
        if (!File.Exists(path))
        {
            Debug.LogWarning($"[NightShiftUIBuilder] No se encontró el logo en {path}");
            return null;
        }

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            bool changed = importer.textureType != TextureImporterType.Sprite
                           || importer.spriteImportMode != SpriteImportMode.Single
                           || !importer.alphaIsTransparency
                           || importer.maxTextureSize != 2048
                           || importer.mipmapEnabled;
            if (changed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 2048;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            Debug.LogWarning($"[NightShiftUIBuilder] No se pudo cargar el sprite de {path}");
        return sprite;
    }

    // Crea (o reutiliza) un TMP_FontAsset dinámico junto al .ttf.
    // Dinámico = los glifos (á, é, í, ó, ú, ñ, ¿, ¡...) se agregan solos al atlas.
    static TMP_FontAsset GetOrCreateFontAsset(string ttfPath)
    {
        string assetPath = Path.ChangeExtension(ttfPath, null) + " SDF.asset";

        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;

        if (!File.Exists(ttfPath))
        {
            Debug.LogWarning($"[NightShiftUIBuilder] No se encontró la fuente {ttfPath}; se usa la fuente por defecto de TMP.");
            return TMP_Settings.defaultFontAsset;
        }

        AssetDatabase.ImportAsset(ttfPath, ImportAssetOptions.ForceSynchronousImport);
        var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (font == null)
        {
            Debug.LogWarning($"[NightShiftUIBuilder] No se pudo cargar {ttfPath} como Font.");
            return TMP_Settings.defaultFontAsset;
        }

        // Atlas único de 1024 (sin multi-atlas para que todo quede en un solo asset).
        var fontAsset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, false);
        if (fontAsset == null)
        {
            Debug.LogWarning($"[NightShiftUIBuilder] TMP no pudo crear el font asset de {ttfPath}.");
            return TMP_Settings.defaultFontAsset;
        }

        string baseName = Path.GetFileNameWithoutExtension(assetPath);
        fontAsset.name = baseName;
        AssetDatabase.CreateAsset(fontAsset, assetPath);

        // Atlas y material como sub-assets (igual que hace el menú de TMP).
        if (fontAsset.atlasTextures != null)
        {
            for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
            {
                var tex = fontAsset.atlasTextures[i];
                if (tex == null) continue;
                tex.name = baseName + " Atlas" + (i == 0 ? "" : " " + i);
                AssetDatabase.AddObjectToAsset(tex, fontAsset);
            }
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

    // Material con "underlay" (sombra rojo oscuro) para los títulos en Creepster.
    // Se guarda como .mat junto al font asset y se reutiliza.
    static Material GetShadowMaterial(TMP_FontAsset fontAsset)
    {
        if (fontAsset == null || fontAsset.material == null) return null;

        string fontPath = AssetDatabase.GetAssetPath(fontAsset);
        if (string.IsNullOrEmpty(fontPath)) return null;
        string matPath = Path.ChangeExtension(fontPath, null) + " Shadow.mat";

        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat != null) return mat;

        mat = new Material(fontAsset.material) { name = Path.GetFileNameWithoutExtension(matPath) };
        mat.EnableKeyword("UNDERLAY_ON");
        if (mat.HasProperty("_UnderlayColor")) mat.SetColor("_UnderlayColor", WithAlpha(ColShadow, 1f));
        if (mat.HasProperty("_UnderlayOffsetX")) mat.SetFloat("_UnderlayOffsetX", 0.6f);
        if (mat.HasProperty("_UnderlayOffsetY")) mat.SetFloat("_UnderlayOffsetY", -0.6f);
        if (mat.HasProperty("_UnderlaySoftness")) mat.SetFloat("_UnderlaySoftness", 0.15f);
        if (mat.HasProperty("_UnderlayDilate")) mat.SetFloat("_UnderlayDilate", 0.2f);

        AssetDatabase.CreateAsset(mat, matPath);
        AssetDatabase.SaveAssets();
        return mat;
    }

    static Sprite UISprite => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
    static Sprite KnobSprite => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

    // =====================================================================
    //  1) Escena de título
    // =====================================================================

    [MenuItem("NightShift/Build Title Scene")]
    public static void BuildTitleScene()
    {
        // En batch mode (línea de comandos) no hay diálogos: se omite la pregunta.
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        // Preparar recursos ANTES de abrir la escena nueva.
        var titleFont = GetTitleFont();
        var bodyFont = GetBodyFont();
        var shadowMat = GetShadowMaterial(titleFont);
        var logo = GetLogoSprite(true);

        if (!AssetDatabase.IsValidFolder(ScenesFolder))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // --- Cámara ---
        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = ColBackground;
        camGO.AddComponent<AudioListener>();
        camGO.transform.position = new Vector3(0f, 1f, -10f);

        // --- EventSystem (Input System nuevo) ---
        EnsureEventSystem();

        // --- Canvas ---
        var canvas = CreateCanvas("Canvas_Title", 0);
        var root = (RectTransform)canvas.transform;

        // Fondo sólido (por si la cámara cambia)
        var bg = CreateImage("Fondo", root, ColBackground, null);
        Stretch(bg.rectTransform);

        // Papel picado en la parte superior
        BuildPapelPicado(root);

        // Disco detrás del logo
        var disc = CreateImage("Disco", root, ColDisc, KnobSprite);
        SetRect(disc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-430f, -10f), new Vector2(860f, 860f));

        // Logo con halo
        var logoImg = CreateImage("Logo", root, Color.white, logo);
        logoImg.preserveAspect = true;
        SetRect(logoImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-430f, -10f), new Vector2(760f, 760f));

        // Columna derecha: título, lema, botones
        const float colX = 450f;

        var title = CreateText("Titulo", root, "NightShift", titleFont, 170f, ColOrange, TextAlignmentOptions.Center);
        if (shadowMat != null) title.fontSharedMaterial = shadowMat;
        SetRect(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(colX, 300f), new Vector2(900f, 200f));

        var tagline = CreateText("Lema", root,
            "Defiende la barricada durante 2 minutos\nhasta que llegue el helicóptero.",
            bodyFont, 38f, ColCream, TextAlignmentOptions.Center);
        SetRect(tagline.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(colX, 150f), new Vector2(900f, 120f));

        var menuGO = new GameObject("Menu_Title");
        var menu = menuGO.AddComponent<Menu_Title>();

        var playBtn = CreateButton(root, "Btn_Jugar", "JUGAR", titleFont, new Vector2(460f, 110f));
        SetRect((RectTransform)playBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(colX, -20f), new Vector2(460f, 110f));
        UnityEventTools.AddPersistentListener(playBtn.onClick, new UnityAction(menu.Play));

        var quitBtn = CreateButton(root, "Btn_Salir", "SALIR", titleFont, new Vector2(460f, 110f));
        SetRect((RectTransform)quitBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(colX, -160f), new Vector2(460f, 110f));
        UnityEventTools.AddPersistentListener(quitBtn.onClick, new UnityAction(menu.Quit));

        var controls = CreateText("Controles", root,
            "WASD moverse  ·  Ratón mirar  ·  Shift correr  ·  Espacio saltar  ·  Esc pausa",
            bodyFont, 24f, WithAlpha(ColCream, 0.7f), TextAlignmentOptions.Center);
        SetRect(controls.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(colX, -290f), new Vector2(900f, 60f));

        // Pie de página
        var footer = CreateText("Footer", root, "NightShift Studio · 2026", bodyFont, 26f,
            WithAlpha(ColCream, 0.6f), TextAlignmentOptions.Center);
        SetRect(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(800f, 50f));

        // Barra roja decorativa sobre el pie
        var bar = CreateImage("Linea_Footer", root, WithAlpha(ColRed, 0.8f), null);
        SetRect(bar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(220f, 4f));

        // Selección inicial para navegación con teclado
        var es = Object.FindFirstObjectByType<EventSystem>();
        if (es != null) es.firstSelectedGameObject = playBtn.gameObject;

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, TitleScenePath))
        {
            Debug.LogError("[NightShiftUIBuilder] No se pudo guardar " + TitleScenePath);
            return;
        }

        UpdateBuildSettings();
        Debug.Log("[NightShiftUIBuilder] Escena de título creada en " + TitleScenePath);
    }

    // Tira de papel picado colgando de un hilo en la parte superior.
    static void BuildPapelPicado(RectTransform parent)
    {
        var strip = CreateUIObject("PapelPicado", parent);
        strip.anchorMin = new Vector2(0f, 1f);
        strip.anchorMax = new Vector2(1f, 1f);
        strip.pivot = new Vector2(0.5f, 1f);
        strip.anchoredPosition = Vector2.zero;
        strip.sizeDelta = new Vector2(0f, 150f);

        var line = CreateImage("Hilo", strip, WithAlpha(ColCream, 0.5f), null);
        line.rectTransform.anchorMin = new Vector2(0f, 1f);
        line.rectTransform.anchorMax = new Vector2(1f, 1f);
        line.rectTransform.pivot = new Vector2(0.5f, 1f);
        line.rectTransform.anchoredPosition = new Vector2(0f, -24f);
        line.rectTransform.sizeDelta = new Vector2(0f, 3f);

        Color[] colors = { ColOrange, ColPink, ColPurple, ColGreen };
        const int count = 16;
        const float step = 1920f / count;
        const float width = step - 22f;

        for (int i = 0; i < count; i++)
        {
            var flag = CreateImage("Banderita_" + i, strip, WithAlpha(colors[i % colors.Length], 0.85f), null);
            var rt = flag.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(step * (i + 0.5f), -25f);
            rt.sizeDelta = new Vector2(width, 96f);
            rt.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0) ? 2.5f : -2.5f);

            // "Recortes" del papel: tres ventanitas del color del fondo
            for (int h = 0; h < 3; h++)
            {
                var hole = CreateImage("Recorte_" + h, rt, WithAlpha(ColBackground, 0.55f), null);
                hole.rectTransform.anchorMin = hole.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                hole.rectTransform.anchoredPosition = new Vector2((h - 1) * (width * 0.27f), -48f);
                hole.rectTransform.sizeDelta = new Vector2(10f, 22f);
                hole.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
        }
    }

    // Nivel_Title en el índice 0, seguido de Nivel_Start y Nivel_Game, sin duplicados.
    static void UpdateBuildSettings()
    {
        var result = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(TitleScenePath, true) };
        var seen = new HashSet<string> { TitleScenePath };

        foreach (var required in new[] { StartScenePath, GameScenePath })
        {
            if (seen.Contains(required) || !File.Exists(required)) continue;
            bool enabled = true;
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path == required) enabled = s.enabled;
            result.Add(new EditorBuildSettingsScene(required, enabled));
            seen.Add(required);
        }

        // Cualquier otra escena que ya estuviera en la lista se conserva al final.
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (string.IsNullOrEmpty(s.path) || seen.Contains(s.path)) continue;
            result.Add(s);
            seen.Add(s.path);
        }

        EditorBuildSettings.scenes = result.ToArray();
    }

    // =====================================================================
    //  2) HUD de juego (mira + menú de pausa) en la escena abierta
    // =====================================================================

    public static GameObject CreateGameplayHUD()
    {
        var titleFont = GetTitleFont();
        var bodyFont = GetBodyFont();
        var shadowMat = GetShadowMaterial(titleFont);

        // Si ya existe un HUD previo, se reemplaza para no duplicar.
        foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
            if (go.name == HudRootName)
                Object.DestroyImmediate(go);

        EnsureEventSystem();

        var canvas = CreateCanvas(HudRootName, 100);
        var rootGO = canvas.gameObject;
        var root = (RectTransform)canvas.transform;

        // --- Mira ---
        BuildCrosshair(root);

        // --- Panel de pausa ---
        var panelImg = CreateImage("PausePanel", root, WithAlpha(ColBackground, 0.85f), null);
        panelImg.raycastTarget = true; // bloquea clics al juego mientras está en pausa
        Stretch(panelImg.rectTransform);
        var panel = panelImg.rectTransform;

        var title = CreateText("Titulo", panel, "PAUSA", titleFont, 180f, ColOrange, TextAlignmentOptions.Center);
        if (shadowMat != null) title.fontSharedMaterial = shadowMat;
        SetRect(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(900f, 220f));

        var pause = rootGO.AddComponent<Pause_Menu>();
        pause.panel = panel.gameObject;

        var size = new Vector2(560f, 104f);
        var resumeBtn = CreateButton(panel, "Btn_Reanudar", "REANUDAR", titleFont, size);
        SetRect((RectTransform)resumeBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), size);
        UnityEventTools.AddPersistentListener(resumeBtn.onClick, new UnityAction(pause.Resume));

        var titleBtn = CreateButton(panel, "Btn_MenuPrincipal", "MENÚ PRINCIPAL", titleFont, size);
        SetRect((RectTransform)titleBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), size);
        UnityEventTools.AddPersistentListener(titleBtn.onClick, new UnityAction(pause.GoToTitle));

        var quitBtn = CreateButton(panel, "Btn_Salir", "SALIR", titleFont, size);
        SetRect((RectTransform)quitBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), size);
        UnityEventTools.AddPersistentListener(quitBtn.onClick, new UnityAction(pause.Quit));

        var hint = CreateText("Hint", panel, "Esc para reanudar", bodyFont, 30f,
            WithAlpha(ColCream, 0.75f), TextAlignmentOptions.Center);
        SetRect(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -280f), new Vector2(800f, 60f));

        panel.gameObject.SetActive(false);

        Undo.RegisterCreatedObjectUndo(rootGO, "Create NightShift FPS HUD");
        EditorSceneManager.MarkSceneDirty(rootGO.scene);
        return rootGO;
    }

    // Mira: punto crema + 4 rayitas, con contorno oscuro para leerse sobre cualquier fondo.
    static void BuildCrosshair(RectTransform parent)
    {
        var ch = CreateUIObject("Crosshair", parent);
        SetRect(ch, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f));

        AddCrosshairPart("Punto", ch, Vector2.zero, new Vector2(4f, 4f));
        AddCrosshairPart("Arriba", ch, new Vector2(0f, 9f), new Vector2(2f, 6f));
        AddCrosshairPart("Abajo", ch, new Vector2(0f, -9f), new Vector2(2f, 6f));
        AddCrosshairPart("Izquierda", ch, new Vector2(-9f, 0f), new Vector2(6f, 2f));
        AddCrosshairPart("Derecha", ch, new Vector2(9f, 0f), new Vector2(6f, 2f));
    }

    static void AddCrosshairPart(string name, RectTransform parent, Vector2 pos, Vector2 size)
    {
        var img = CreateImage(name, parent, ColCream, null);
        SetRect(img.rectTransform, new Vector2(0.5f, 0.5f), pos, size);
        var outline = img.gameObject.AddComponent<Outline>();
        outline.effectColor = WithAlpha(ColBackground, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);
    }

    // =====================================================================
    //  Helpers compartidos
    // =====================================================================

    /// Botón con estilo NightShift: fondo naranja, texto Creepster morado oscuro,
    /// rosa al pasar el ratón / presionar. Ambos menús usan este mismo helper.
    public static Button CreateButton(Transform parent, string name, string label, TMP_FontAsset font, Vector2 size)
    {
        var rt = CreateUIObject(name, parent);
        rt.sizeDelta = size;

        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = UISprite;
        img.type = Image.Type.Sliced;
        img.color = Color.white; // el tinte lo pone el ColorBlock

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.ColorTint;
        var colors = btn.colors;
        colors.normalColor = ColOrange;
        colors.highlightedColor = ColPink;
        colors.pressedColor = Color.Lerp(ColPink, ColShadow, 0.35f);
        colors.selectedColor = ColPink;
        colors.disabledColor = WithAlpha(ColOrange, 0.4f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        btn.colors = colors;

        // Sombra del botón (rojo oscuro, desplazada)
        var shadow = rt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = WithAlpha(ColShadow, 0.9f);
        shadow.effectDistance = new Vector2(5f, -6f);

        var text = CreateText("Label", rt, label, font, size.y * 0.55f, ColBackground, TextAlignmentOptions.Center);
        Stretch(text.rectTransform);
        text.characterSpacing = 4f;
        text.margin = new Vector4(10f, 4f, 10f, 4f);

        return btn;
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

    // Garantiza un EventSystem con InputSystemUIInputModule (sin StandaloneInputModule ni XR UI module).
    static void EnsureEventSystem()
    {
        var systems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (systems.Length == 0)
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
            Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");
            return;
        }

        foreach (var es in systems)
        {
            // Quitar cualquier módulo que no sea el del Input System nuevo
            // (StandaloneInputModule, XRUIInputModule, etc.).
            foreach (var module in es.GetComponents<BaseInputModule>())
                if (!(module is InputSystemUIInputModule))
                    Object.DestroyImmediate(module);

            if (es.GetComponent<InputSystemUIInputModule>() == null)
                es.gameObject.AddComponent<InputSystemUIInputModule>();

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
        return tmp;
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
