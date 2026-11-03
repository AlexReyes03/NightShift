using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD dinámico de la partida (GDD §16). Se construye por código al iniciar, dentro del Canvas donde está
// este componente (FlowSetup lo crea con sortingOrder 90, debajo de la pausa). Todo se actualiza por
// GameEvents; lo único que se consulta cada cuadro es el temporizador, los zombies vivos y las bajas.
//
//  Arriba izq.: nivel, objetivo, oleada / vivos / bajas            Arriba centro: barra del jefe o temporizador
//  Arriba der.: radio de la Dra. Sosa                              Centro: hitmarker, avisos (oleada, checkpoint)
//  Abajo izq.: armadura (si > 0) y vida                            Abajo der.: arma, munición, RECARGANDO
//  Abajo centro: mensaje de interacción                            Bordes: indicador de daño
//  Sobre el mundo: marcador del objetivo pendiente (ObjectiveMarker)
public class GameHUD : MonoBehaviour
{
    [Header("Fuentes (las asigna FlowSetup)")]
    public TMP_FontAsset titleFont;   // Bebas Neue
    public TMP_FontAsset bodyFont;    // Barlow Condensed

    [Header("Colores (GDD §21)")]
    public Color accent = new Color(0.753f, 0.224f, 0.169f);      // #C0392B
    public Color toxic = new Color(0.180f, 0.800f, 0.443f);       // #2ECC71
    public Color white = new Color(0.925f, 0.937f, 0.945f);       // #ECEFF1
    public Color grey = new Color(0.604f, 0.639f, 0.671f);        // #9AA3AB
    public Color panel = new Color(10f / 255f, 13f / 255f, 16f / 255f, 0.88f);
    public Color armorColor = new Color(0.55f, 0.70f, 0.85f);

    [Header("Ajustes")]
    public float lowHealth = 25f;     // por debajo, la vida parpadea en rojo
    public string timerCaption = "EL HELICÓPTERO LLEGA EN";   // texto sobre el temporizador (Nivel 1)

    // Referencias creadas en Build().
    TextMeshProUGUI healthText, armorText, ammoText, weaponText, reloadText;
    TextMeshProUGUI levelText, objectiveText, waveText, killsText;
    TextMeshProUGUI timerText, timerLabel, bossText, interactText, bannerTitle, bannerSub, noticeText;
    Image healthFill, armorFill, bossFill;
    GameObject armorRow, timerGroup, bossGroup, interactGroup;
    CanvasGroup bannerGroup, noticeGroup;
    HudHitmarker hitmarker;
    HudDamageIndicator damage;
    HudRadio radio;

    float health = 100f, maxHealth = 100f;
    int shownKills = -1, shownAlive = -1, shownSeconds = -1;
    int waveNumber, waveTotal;
    WeaponType currentWeapon = WeaponType.Pistola;
    Coroutine bannerRoutine, noticeRoutine;
    float bannerUntil;
    float noticeUntil;
    const float FadeMargin = 0.2f;     // Fade avanza por cuadros y puede terminar un poco después                 // hasta cuándo se ve el aviso grande (tiempo sin escala)
    CanvasGroup hudGroup;
    bool hiddenByEnd, shownPaused;
    RectTransform bossRect, bossBarRect;
    float shownCanvasWidth = -1f;

    const float BossMaxWidth = 640f;
    const float BossMinWidth = 240f;
    const float BossSideMargin = 620f; // 40 de margen + 560 del panel de objetivo o radio + 20 de aire

    void Awake() => Build();

    void OnEnable()
    {
        GameEvents.HealthChanged += OnHealth;
        GameEvents.ArmorChanged += OnArmor;
        GameEvents.PlayerDamaged += OnDamaged;
        GameEvents.AmmoChanged += OnAmmo;
        GameEvents.WeaponChanged += OnWeapon;
        GameEvents.ReloadStateChanged += OnReload;
        GameEvents.ShotHit += OnShotHit;
        GameEvents.WaveStarted += OnWave;
        GameEvents.ObjectiveChanged += OnObjective;
        GameEvents.InteractPrompt += OnInteract;
        GameEvents.RadioMessage += OnRadio;
        GameEvents.BossHealthChanged += OnBoss;
        GameEvents.CheckpointReached += OnCheckpoint;
        GameEvents.GameEnded += OnGameEndedHud;
        GameEvents.PlayerRespawned += OnRespawnedHud;
    }

    void OnDisable()
    {
        GameEvents.HealthChanged -= OnHealth;
        GameEvents.ArmorChanged -= OnArmor;
        GameEvents.PlayerDamaged -= OnDamaged;
        GameEvents.AmmoChanged -= OnAmmo;
        GameEvents.WeaponChanged -= OnWeapon;
        GameEvents.ReloadStateChanged -= OnReload;
        GameEvents.ShotHit -= OnShotHit;
        GameEvents.WaveStarted -= OnWave;
        GameEvents.ObjectiveChanged -= OnObjective;
        GameEvents.InteractPrompt -= OnInteract;
        GameEvents.RadioMessage -= OnRadio;
        GameEvents.BossHealthChanged -= OnBoss;
        GameEvents.CheckpointReached -= OnCheckpoint;
        GameEvents.GameEnded -= OnGameEndedHud;
        GameEvents.PlayerRespawned -= OnRespawnedHud;
    }

    // En las pantallas de fin el HUD se oculta para que no se encime con el título.
    void OnGameEndedHud(bool victory) => SetHudVisible(false);
    void OnRespawnedHud() => SetHudVisible(true);

    void SetHudVisible(bool on)
    {
        hiddenByEnd = !on;
        ApplyHudAlpha();
        if (!on && radio) radio.ClearQueue();
    }

    // Se esconde en las pantallas de fin y detrás del menú de pausa (avisos incluidos).
    void ApplyHudAlpha()
    {
        if (!hudGroup)
        {
            hudGroup = GetComponent<CanvasGroup>();
            if (!hudGroup) hudGroup = gameObject.AddComponent<CanvasGroup>();
        }
        hudGroup.alpha = hiddenByEnd || shownPaused ? 0f : 1f;
    }

    void Start()
    {
        // Valores iniciales (los eventos solo llegan cuando algo cambia).
        var ph = PlayerHealth.Instance;
        if (ph) { OnHealth(ph.Health, ph.maxHealth); OnArmor(ph.Armor, ph.maxArmor); }
        else { OnHealth(100f, 100f); OnArmor(0f, 50f); }

        var director = LevelDirector.Instance;
        if (director)
        {
            levelText.text = $"{director.levelTitle} · {director.levelSubtitle}";
            if (!string.IsNullOrEmpty(director.ObjectiveText)) OnObjective(director.ObjectiveText);
            ShowBanner(director.levelTitle, director.levelSubtitle, 3.5f);
        }
        LabelBarricadeBar();
    }

    // La barra de la barricada es un Slider en el mundo creado por Object_Hitbox en su Awake.
    // La etiqueta va dentro: aparece y desaparece junto con la barra.
    void LabelBarricadeBar()
    {
        var barricade = Object_Hitbox.Main;
        var slider = barricade ? barricade.GetComponentInChildren<Slider>(true) : null;
        if (!slider) return;

        int layer = slider.gameObject.layer;
        var box = UIFactory.CreateImage("Etiqueta_Barricada", slider.transform, panel);
        UIFactory.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(84f, 18f));
        box.gameObject.layer = layer;
        var label = UIFactory.CreateText("Texto", box.transform, "BARRICADA", titleFont, 15f, white, TextAlignmentOptions.Center);
        UIFactory.Stretch(label.rectTransform);
        label.gameObject.layer = layer;
        label.characterSpacing = 2f;

        // Texto en el mundo: si el Canvas da la espalda al jugador se leería al revés.
        Camera cam = Camera.main;
        Transform bar = slider.transform;
        if (cam && Vector3.Dot(bar.forward, bar.position - cam.transform.position) < 0f)
            box.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
    }

    void Update()
    {
        if (Pause_Menu.IsPaused != shownPaused)
        {
            shownPaused = Pause_Menu.IsPaused;
            ApplyHudAlpha();
        }

        float canvasWidth = ((RectTransform)transform).rect.width;
        if (canvasWidth != shownCanvasWidth)
        {
            shownCanvasWidth = canvasWidth;
            FitBossBar(canvasWidth);
        }

        // Vida baja: parpadeo rojo.
        bool low = health > 0f && health < lowHealth;
        Color hc = low ? Color.Lerp(white, accent, Mathf.PingPong(Time.unscaledTime * 4f, 1f)) : white;
        healthText.color = hc;
        healthFill.color = low ? hc : white;

        // Temporizador de la resistencia (Nivel 1).
        float remaining = LevelDirector.Instance ? LevelDirector.Instance.TimeRemaining : -1f;
        timerGroup.SetActive(remaining >= 0f && !bossGroup.activeSelf);
        int secs = Mathf.CeilToInt(remaining);
        if (remaining >= 0f && secs != shownSeconds)
        {
            shownSeconds = secs;
            timerText.text = GameStats.FormatTime(secs);
            timerText.color = secs <= 10 ? accent : white;
        }

        // Bajas y zombies vivos.
        int kills = GameStats.Instance ? GameStats.Instance.Kills : 0;
        int alive = Zombies_Manager.Instance ? Zombies_Manager.Instance.AliveCount : 0;
        if (kills != shownKills || alive != shownAlive)
        {
            shownKills = kills;
            shownAlive = alive;
            killsText.text = $"BAJAS  <color=#{ColorUtility.ToHtmlStringRGB(white)}>{kills}</color>";
            UpdateWaveText();
        }
    }

    // ------------------------------------------------------------------ Eventos

    void OnHealth(float cur, float max)
    {
        health = cur;
        maxHealth = Mathf.Max(1f, max);
        healthText.text = Mathf.CeilToInt(Mathf.Max(0f, cur)).ToString();
        UIFactory.SetBar(healthFill, cur / maxHealth);
    }

    void OnArmor(float cur, float max)
    {
        armorRow.SetActive(cur > 0f);   // solo visible si hay armadura
        armorText.text = Mathf.CeilToInt(cur).ToString();
        UIFactory.SetBar(armorFill, cur / Mathf.Max(1f, max));
    }

    void OnDamaged(Vector3 from, float amount) => damage.Flash(from);

    void OnAmmo(WeaponType w, int mag, int reserve)
    {
        // Recoger munición de otra arma no debe cambiar lo que muestra el HUD.
        if (WeaponManager.Instance && w != WeaponManager.Instance.Current) return;
        if (w != currentWeapon) OnWeapon(w);
        string magColor = ColorUtility.ToHtmlStringRGB(mag <= 0 ? accent : white);
        ammoText.text = $"<color=#{magColor}>{mag}</color><size=60%><color=#{ColorUtility.ToHtmlStringRGB(grey)}> / {reserve}</color></size>";
    }

    void OnWeapon(WeaponType w)
    {
        currentWeapon = w;
        weaponText.text = WeaponName(w);
        reloadText.gameObject.SetActive(false);
    }

    void OnReload(WeaponType w, bool reloading) => reloadText.gameObject.SetActive(reloading);

    void OnShotHit(bool headshot) => hitmarker.Show(headshot);

    void OnWave(int wave, int total)
    {
        waveNumber = wave;
        waveTotal = total;
        UpdateWaveText();
        ShowBanner($"OLEADA {wave}", total > 0 ? $"de {total}" : "", 2.5f);
    }

    void OnObjective(string text) => objectiveText.text = text;

    void OnInteract(string text)
    {
        bool show = !string.IsNullOrEmpty(text);
        interactGroup.SetActive(show);
        if (show) interactText.text = text;
    }

    void OnRadio(string who, string text) => radio.Enqueue(who, text);

    void OnBoss(float t, int phase)
    {
        bool show = t >= 0f;
        bossGroup.SetActive(show);
        if (!show) return;
        UIFactory.SetBar(bossFill, t);
        bossText.text = $"PACIENTE CERO  <color=#{ColorUtility.ToHtmlStringRGB(grey)}>· FASE {Mathf.Max(1, phase)}</color>";
    }

    // Espera a que termine el aviso grande para no encimarse con "NIVEL 1".
    void OnCheckpoint(string id)
    {
        if (noticeRoutine != null) StopCoroutine(noticeRoutine);
        float startAt = Mathf.Max(Time.unscaledTime, bannerUntil);
        noticeRoutine = StartCoroutine(Fade(noticeGroup, 2.5f, startAt));
        noticeUntil = startAt + 0.25f + 2.5f + 0.5f + FadeMargin;
    }

    // A 16:10 y 4:3 el Canvas es más angosto: la barra usa solo el hueco entre los paneles de arriba.
    void FitBossBar(float canvasWidth)
    {
        float width = Mathf.Clamp(canvasWidth - 2f * BossSideMargin, BossMinWidth, BossMaxWidth);
        bossRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        bossBarRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        bossText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
    }

    void UpdateWaveText()
    {
        string w = waveTotal > 0 ? $"OLEADA  <color=#{ColorUtility.ToHtmlStringRGB(white)}>{waveNumber}/{waveTotal}</color>     " : "";
        waveText.text = $"{w}VIVOS  <color=#{ColorUtility.ToHtmlStringRGB(white)}>{shownAlive}</color>";
    }

    static string WeaponName(WeaponType w) => w switch
    {
        WeaponType.Escopeta => "ESCOPETA",
        WeaponType.Rifle => "RIFLE DE ASALTO",
        _ => "PISTOLA",
    };

    // ------------------------------------------------------------------ Avisos que aparecen y se van

    // Para las pruebas: el aviso grande y el de checkpoint no deben verse al mismo tiempo.
    public bool AvisosEncimados => bannerGroup && noticeGroup && bannerGroup.alpha > 0.01f && noticeGroup.alpha > 0.01f;

    void ShowBanner(string title, string sub, float seconds)
    {
        bannerTitle.text = title;
        bannerSub.text = sub;
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        // Si el aviso de checkpoint está en pantalla, espera a que termine: nunca se ven los dos a la vez.
        float startAt = Mathf.Max(Time.unscaledTime, noticeUntil);
        if (startAt > Time.unscaledTime) bannerGroup.alpha = 0f;
        bannerRoutine = StartCoroutine(Fade(bannerGroup, seconds, startAt));
        bannerUntil = startAt + 0.25f + seconds + 0.5f + FadeMargin; // entrada + visible + salida de Fade
    }

    static IEnumerator Fade(CanvasGroup g, float seconds, float startAt = 0f)
    {
        while (Time.unscaledTime < startAt) yield return null;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime * 4f) { g.alpha = t; yield return null; }
        g.alpha = 1f;
        yield return new WaitForSecondsRealtime(seconds);
        for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime * 2f) { g.alpha = t; yield return null; }
        g.alpha = 0f;
    }

    // ------------------------------------------------------------------ Construcción

    void Build()
    {
        var root = UIFactory.Stretch((RectTransform)transform);

        // Primero lo que va detrás (bordes de daño), al final lo que va encima.
        damage = HudDamageIndicator.Create(root, accent);
        BuildPlayerStatus(root);
        BuildAmmo(root);
        BuildObjective(root);
        BuildTop(root);
        BuildCenter(root);
        ObjectiveMarker.Create(root, titleFont);
        BuildInteract(root);
        radio = HudRadio.Create(root, titleFont, bodyFont, toxic);
    }

    // Abajo a la izquierda: armadura (arriba) y vida.
    void BuildPlayerStatus(RectTransform root)
    {
        var box = UIFactory.CreateImage("Estado", root, panel);
        UIFactory.Place(box.rectTransform, new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(380f, 96f));
        var bar = UIFactory.CreateImage("Acento", box.transform, accent);
        UIFactory.Place(bar.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5f, 96f));

        var label = UIFactory.CreateText("Etiqueta", box.transform, "VIDA", titleFont, 26f, grey, TextAlignmentOptions.Left);
        UIFactory.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(22f, -10f), new Vector2(120f, 30f));
        label.characterSpacing = 4f;
        healthText = UIFactory.CreateText("Valor", box.transform, "100", titleFont, 58f, white, TextAlignmentOptions.Right);
        UIFactory.Place(healthText.rectTransform, new Vector2(1f, 1f), new Vector2(-18f, -2f), new Vector2(160f, 60f));
        var hb = UIFactory.CreateBar("Barra", box.transform, UIFactory.WithAlpha(Color.white, 0.12f), white, out healthFill);
        UIFactory.Place(hb, new Vector2(0f, 0f), new Vector2(22f, 16f), new Vector2(340f, 14f));

        // Armadura: renglón aparte encima del panel de vida, oculto con 0.
        var armor = UIFactory.CreateImage("Armadura", root, panel);
        UIFactory.Place(armor.rectTransform, new Vector2(0f, 0f), new Vector2(40f, 144f), new Vector2(380f, 44f));
        armorRow = armor.gameObject;
        var alabel = UIFactory.CreateText("Etiqueta", armor.transform, "ARMADURA", titleFont, 22f, armorColor, TextAlignmentOptions.Left);
        UIFactory.Place(alabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(110f, 30f));
        alabel.characterSpacing = 3f;
        var ab = UIFactory.CreateBar("Barra", armor.transform, UIFactory.WithAlpha(Color.white, 0.12f), armorColor, out armorFill);
        UIFactory.Place(ab, new Vector2(0f, 0.5f), new Vector2(135f, 0f), new Vector2(170f, 10f));
        armorText = UIFactory.CreateText("Valor", armor.transform, "0", titleFont, 30f, white, TextAlignmentOptions.Right);
        UIFactory.Place(armorText.rectTransform, new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(60f, 36f));
    }

    // Abajo a la derecha, pegado a la esquina para no tapar el arma.
    void BuildAmmo(RectTransform root)
    {
        var box = UIFactory.CreateImage("Municion", root, panel);
        UIFactory.Place(box.rectTransform, new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(300f, 120f));
        var bar = UIFactory.CreateImage("Acento", box.transform, accent);
        UIFactory.Place(bar.rectTransform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(5f, 120f));

        weaponText = UIFactory.CreateText("Arma", box.transform, "PISTOLA", titleFont, 28f, grey, TextAlignmentOptions.Right);
        UIFactory.Place(weaponText.rectTransform, new Vector2(1f, 1f), new Vector2(-22f, -8f), new Vector2(260f, 32f));
        weaponText.characterSpacing = 4f;
        ammoText = UIFactory.CreateText("Cargador", box.transform, "-- / --", titleFont, 64f, white, TextAlignmentOptions.Right);
        UIFactory.Place(ammoText.rectTransform, new Vector2(1f, 0f), new Vector2(-22f, 6f), new Vector2(260f, 72f));

        reloadText = UIFactory.CreateText("Recargando", root, "RECARGANDO", titleFont, 30f, accent, TextAlignmentOptions.Right);
        UIFactory.Place(reloadText.rectTransform, new Vector2(1f, 0f), new Vector2(-44f, 168f), new Vector2(300f, 36f));
        reloadText.characterSpacing = 6f;
        reloadText.gameObject.SetActive(false);
    }

    // Arriba a la izquierda: nivel, objetivo, oleada y bajas.
    void BuildObjective(RectTransform root)
    {
        var box = UIFactory.CreateImage("Objetivo", root, panel);
        UIFactory.Place(box.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(560f, 150f));
        var bar = UIFactory.CreateImage("Acento", box.transform, accent);
        UIFactory.Place(bar.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5f, 150f));

        levelText = UIFactory.CreateText("Nivel", box.transform, "", titleFont, 22f, grey, TextAlignmentOptions.Left);
        UIFactory.Place(levelText.rectTransform, new Vector2(0f, 1f), new Vector2(22f, -10f), new Vector2(520f, 26f));
        levelText.characterSpacing = 4f;
        var label = UIFactory.CreateText("Etiqueta", box.transform, "OBJETIVO", titleFont, 24f, accent, TextAlignmentOptions.Left);
        UIFactory.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(22f, -36f), new Vector2(200f, 28f));
        label.characterSpacing = 4f;
        objectiveText = UIFactory.CreateText("Texto", box.transform, "", bodyFont, 30f, white, TextAlignmentOptions.TopLeft);
        UIFactory.Place(objectiveText.rectTransform, new Vector2(0f, 1f), new Vector2(22f, -64f), new Vector2(520f, 44f));
        objectiveText.enableAutoSizing = true;
        objectiveText.fontSizeMin = 20f;
        objectiveText.fontSizeMax = 30f;

        waveText = UIFactory.CreateText("Oleada", box.transform, "", titleFont, 24f, grey, TextAlignmentOptions.Left);
        UIFactory.Place(waveText.rectTransform, new Vector2(0f, 0f), new Vector2(22f, 8f), new Vector2(360f, 30f));
        waveText.characterSpacing = 2f;
        killsText = UIFactory.CreateText("Bajas", box.transform, "", titleFont, 24f, grey, TextAlignmentOptions.Right);
        UIFactory.Place(killsText.rectTransform, new Vector2(1f, 0f), new Vector2(-18f, 8f), new Vector2(160f, 30f));
        killsText.characterSpacing = 2f;
    }

    // Arriba al centro: barra del jefe (solo en la pelea) o temporizador de la resistencia.
    void BuildTop(RectTransform root)
    {
        var boss = UIFactory.CreateRect("Jefe", root);
        UIFactory.Place(boss, new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(BossMaxWidth, 70f));
        bossGroup = boss.gameObject;
        bossRect = boss;
        bossText = UIFactory.CreateText("Nombre", boss, "PACIENTE CERO", titleFont, 34f, white, TextAlignmentOptions.Center);
        UIFactory.Place(bossText.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(BossMaxWidth, 38f));
        bossText.characterSpacing = 6f;
        bossText.textWrappingMode = TextWrappingModes.NoWrap;
        bossText.enableAutoSizing = true;   // en la barra angosta el nombre y la fase deben caber en un renglón
        bossText.fontSizeMin = 20f;
        bossText.fontSizeMax = 34f;
        var bb = UIFactory.CreateBar("Barra", boss, UIFactory.WithAlpha(Color.black, 0.6f), accent, out bossFill);
        UIFactory.Place(bb, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(BossMaxWidth, 18f));
        bossBarRect = bb;
        bossGroup.SetActive(false);

        var timer = UIFactory.CreateRect("Temporizador", root);
        UIFactory.Place(timer, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(400f, 110f));
        timerGroup = timer.gameObject;
        timerLabel = UIFactory.CreateText("Etiqueta", timer, timerCaption, titleFont, 24f, grey, TextAlignmentOptions.Center);
        UIFactory.Place(timerLabel.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(400f, 28f));
        timerLabel.characterSpacing = 4f;
        timerText = UIFactory.CreateText("Tiempo", timer, "0:00", titleFont, 76f, white, TextAlignmentOptions.Center);
        UIFactory.Place(timerText.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(400f, 82f));
        timerGroup.SetActive(false);
    }

    // Centro: hitmarker y avisos grandes (por encima de la mira, sin taparla).
    void BuildCenter(RectTransform root)
    {
        hitmarker = HudHitmarker.Create(root);

        var banner = UIFactory.CreateRect("Aviso", root);
        UIFactory.Place(banner, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1000f, 140f)); // arriba de la mira, sin tapar el centro
        bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
        bannerGroup.alpha = 0f;
        bannerGroup.blocksRaycasts = false;
        bannerTitle = UIFactory.CreateText("Titulo", banner, "", titleFont, 64f, white, TextAlignmentOptions.Center);
        UIFactory.Place(bannerTitle.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1000f, 92f));
        bannerTitle.characterSpacing = 10f;
        var line = UIFactory.CreateImage("Linea", banner, accent);
        UIFactory.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -28f), new Vector2(120f, 5f));
        bannerSub = UIFactory.CreateText("Subtitulo", banner, "", bodyFont, 30f, grey, TextAlignmentOptions.Center);
        UIFactory.Place(bannerSub.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1000f, 40f));

        var notice = UIFactory.CreateRect("Checkpoint", root);
        UIFactory.Place(notice, new Vector2(0.5f, 0.5f), new Vector2(0f, 100f), new Vector2(600f, 44f));
        noticeGroup = notice.gameObject.AddComponent<CanvasGroup>();
        noticeGroup.alpha = 0f;
        noticeGroup.blocksRaycasts = false;
        noticeText = UIFactory.CreateText("Texto", notice, "CHECKPOINT ALCANZADO", titleFont, 38f, toxic, TextAlignmentOptions.Center);
        UIFactory.Stretch(noticeText.rectTransform);
        noticeText.characterSpacing = 8f;
    }

    // Abajo al centro, encima del texto de ayuda (HUD_Hint): "[E] Activar generador".
    void BuildInteract(RectTransform root)
    {
        var box = UIFactory.CreateImage("Interaccion", root, panel);
        UIFactory.Place(box.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(560f, 56f));
        interactGroup = box.gameObject;
        interactText = UIFactory.CreateText("Texto", box.transform, "", bodyFont, 32f, white, TextAlignmentOptions.Center);
        UIFactory.Stretch(interactText.rectTransform);
        interactGroup.SetActive(false);
    }
}
