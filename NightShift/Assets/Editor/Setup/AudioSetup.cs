using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// CONTRATO: el conversor (NightShiftFPSConverter.Polish) llama Apply en Nivel_Start (isMenu = true)
// y en cada nivel jugable (isMenu = false) con la escena ya abierta. Debe poder correrse varias veces
// sin duplicar nada. No guarda la escena (lo hace el conversor).
//
// Qué hace Apply:
//  1. Ajusta los importadores de audio (música en streaming, efectos cortos descomprimidos).
//  2. Crea/actualiza el objeto raíz "Musica" con MusicManager y sus pistas.
//  3. Crea/actualiza el objeto raíz "Audio" con GameSfx (efectos por eventos) y AmbientSoundscape.
//  4. Agrega PlayerFootsteps al Player.
//  5. Agrega UIButtonSound a todos los Button de la escena (también los inactivos).
// Nivel_Title no pasa por el conversor: usa el menú NightShift → Apply Audio To Title.
public static class AudioSetup
{
    const string Root = "Assets/Audio/";
    const string CC0 = "Assets/Audio/CC0/";
    const string TitleScenePath = "Assets/Scenes/Nivel_Title.unity";

    public static void Apply(Scene scene, bool isMenu)
    {
        ConfigureImporters();
        SetupMusic(scene);
        if (scene.name != "Nivel_Title") SetupSfx(scene, isMenu);
        SetupFootsteps(scene);
        SetupButtons(scene);
        MuteWeaponBackupSounds(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"[AudioSetup] Audio listo en {scene.name}");
    }

    // GameSfx ya reproduce el disparo con GameEvents.ShotFired; el sonido de respaldo del arma se vacía
    // para que no suene dos veces.
    static void MuteWeaponBackupSounds(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var vm in root.GetComponentsInChildren<WeaponViewmodel>(true))
            {
                if (!vm.shotAudio) continue;
                vm.shotAudio = null;
                EditorUtility.SetDirty(vm);
            }
    }

    [MenuItem("NightShift/Apply Audio To Title")]
    public static void ApplyToTitle()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);
        Apply(scene, true);
        EditorSceneManager.SaveScene(scene);
    }

    // ---------------------------------------------------------------- objetos de la escena

    static void SetupMusic(Scene scene)
    {
        // Objeto raíz propio: MusicManager hace DontDestroyOnLoad y, si ya hay otro vivo, destruye
        // su GameObject completo. Por eso no comparte objeto con GameSfx.
        GameObject go = FindOrCreateRoot(scene, "Musica");
        var music = GetOrAdd<MusicManager>(go);
        music.menuClip = Clip("Musica/MUS_Menu.wav");
        music.explorationClip = Clip("Musica/MUS_Exploracion.wav");
        music.combatClip = Clip("Musica/MUS_Combate.wav");
        music.bossLayers = new[] { Clip("Musica/MUS_Jefe_Capa1.wav"), Clip("Musica/MUS_Jefe_Capa2.wav"), Clip("Musica/MUS_Jefe_Capa3.wav") };
        music.victoryClip = Clip("Musica/MUS_Victoria.wav");
        music.defeatClip = Clip("Musica/MUS_Derrota.wav");
        EditorUtility.SetDirty(music);
    }

    static void SetupSfx(Scene scene, bool isMenu)
    {
        GameObject go = FindOrCreateRoot(scene, "Audio");
        var sfx = GetOrAdd<GameSfx>(go);

        // Armas: el índice coincide con WeaponType (Pistola, Escopeta, Rifle).
        sfx.shotClips = new[] { Clip("Armas/SFX_Pistola_Disparo.wav"), Clip("Armas/SFX_Escopeta_Disparo.wav"), Clip("Armas/SFX_Rifle_Disparo.wav") };
        sfx.reloadClips = new[] { Clip("Armas/SFX_Pistola_Recarga.wav"), Clip("Armas/SFX_Escopeta_Recarga.wav"), Clip("Armas/SFX_Rifle_Recarga.wav") };
        sfx.dryFireClip = Clip("Armas/SFX_Cargador_Vacio.ogg");
        sfx.meleeSwingClip = Clip("Armas/SFX_Melee_Aire.wav");
        sfx.meleeHitClip = Clip("Armas/SFX_Melee_Golpe.ogg");

        sfx.fleshHitClips = Clips("Impactos/SFX_Impacto_Carne_", 3, ".ogg");
        sfx.wallHitClips = Clips("Impactos/SFX_Impacto_Pared_", 3, ".ogg");
        sfx.headshotClip = Clip("Impactos/SFX_Headshot.ogg");
        sfx.playerHurtClips = Clips("Impactos/SFX_Danio_Recibido_", 2, ".ogg");

        sfx.pickupAmmoClip = Clip("Objetos/SFX_Recoger_Municion.ogg");
        sfx.pickupMedkitClip = Clip("Objetos/SFX_Recoger_Botiquin.ogg");
        sfx.pickupArmorClip = Clip("Objetos/SFX_Recoger_Chaleco.ogg");
        sfx.pickupKeyClip = Clip("Objetos/SFX_Recoger_Llave.ogg");
        sfx.pickupWeaponClip = Clip("Objetos/SFX_Recoger_Arma.ogg");
        sfx.doorClip = Clip("Objetos/SFX_Puerta_Abrir.ogg");
        sfx.metalDoorClip = Clip("Objetos/SFX_Puerta_Metal_Abrir.ogg");
        sfx.generatorClip = Clip("Objetos/SFX_Generador_Arranque.ogg");
        sfx.explosionClip = Clip("Objetos/SFX_Barril_Explosion.ogg");
        sfx.checkpointClip = Clip("Objetos/SFX_Checkpoint.ogg");
        sfx.waveClip = Clip("Ambiente/AMB_Alarma_Lejana.wav");

        sfx.zombieAlertClips = Clips("Zombies/SFX_Zombie_Grito_", 4, ".wav");
        sfx.zombieAttackClips = Clips("Zombies/SFX_Zombie_Ataque_", 4, ".wav");
        sfx.bossRoarClips = Clips("Zombies/SFX_Jefe_Rugido_", 3, ".wav");

        sfx.radioStaticClip = RootClip("SFX_Radio_Static_1.wav");
        // Nivel 1: al empezar la extracción, el jugador pide el helicóptero y la radio responde.
        sfx.extractionRadioClips = scene.name == "Nivel_Game"
            ? new[] { RootClip("Audio_Player_ Extraccion.wav"), RootClip("Audio_Heli_2Min.wav") }
            : new AudioClip[0];
        sfx.pauseClip = Clip("UI/SFX_UI_Pausa.ogg");
        sfx.resumeClip = Clip("UI/SFX_UI_Reanudar.ogg");
        EditorUtility.SetDirty(sfx);

        // Ambiente por nivel (Nivel_Game y Nivel_Start ya traen su cama de fondo en la escena).
        var amb = GetOrAdd<AmbientSoundscape>(go);
        AudioClip[] moans = Clips("Zombies/SFX_Zombie_Gemido_", 4, ".wav");
        AudioClip[] drips = Clips("Ambiente/AMB_Goteo_", 2, ".wav");
        AudioClip alarm = Clip("Ambiente/AMB_Alarma_Lejana.wav");
        switch (scene.name)
        {
            case "Nivel_2":  // edificio interior: lámparas que zumban, goteras, gemidos
                amb.loopClip = Clip("Ambiente/AMB_Zumbido_Luces.wav");
                amb.loopVolume = 0.12f;
                amb.randomClips = moans.Concat(drips).ToArray();
                break;
            case "Nivel_3":  // búnker / laboratorio: ambiente grave, alarmas lejanas, goteo
                amb.loopClip = RootClip("SFX_Environment_1.mp3");
                amb.loopVolume = 0.25f;
                amb.randomClips = moans.Concat(drips).Append(alarm).ToArray();
                break;
            default:
                amb.loopClip = null;
                // En el tutorial (menú 3D) no hay zombies: sólo goteo.
                amb.randomClips = isMenu ? drips : moans.Append(alarm).ToArray();
                break;
        }
        EditorUtility.SetDirty(amb);
    }

    static void SetupFootsteps(Scene scene)
    {
        var player = AllInScene<FPS_PlayerController>(scene).FirstOrDefault();
        if (player == null) return;  // Nivel_Title no tiene jugador

        var steps = GetOrAdd<PlayerFootsteps>(player.gameObject);
        steps.concreteSteps = Clips("Pasos/SFX_Paso_Concreto_", 5, ".ogg");
        steps.metalSteps = Clips("Pasos/SFX_Paso_Metal_", 5, ".ogg");
        steps.defaultSurface = scene.name == "Nivel_3" ? PlayerFootsteps.Surface.Metal : PlayerFootsteps.Surface.Concreto;
        steps.walkSpeed = player.walkSpeed;
        steps.sprintSpeed = player.sprintSpeed;
        EditorUtility.SetDirty(steps);
    }

    // Palabras en el nombre del botón (o su texto) que lo vuelven "cancelar".
    static readonly string[] CancelWords = { "back", "volver", "regresar", "cerrar", "close", "cancel", "salir", "quit", "exit" };

    static void SetupButtons(Scene scene)
    {
        AudioClip hover = Clip("UI/SFX_UI_Hover.ogg");
        AudioClip confirm = Clip("UI/SFX_UI_Confirmar.ogg");
        AudioClip cancel = Clip("UI/SFX_UI_Cancelar.ogg");

        foreach (Button button in AllInScene<Button>(scene))
        {
            var snd = GetOrAdd<UIButtonSound>(button.gameObject);
            snd.hoverClip = hover;
            snd.confirmClip = confirm;
            snd.cancelClip = cancel;
            string label = (button.name + " " + LabelOf(button)).ToLowerInvariant();
            snd.isCancel = CancelWords.Any(word => label.Contains(word));
            EditorUtility.SetDirty(snd);
        }
    }

    // Texto visible del botón (TMP o Text), para reconocer "VOLVER", "SALIR"...
    static string LabelOf(Button b)
    {
        var tmp = b.GetComponentInChildren<TMPro.TMP_Text>(true);
        if (tmp) return tmp.text;
        var txt = b.GetComponentInChildren<Text>(true);
        return txt ? txt.text : "";
    }

    // ---------------------------------------------------------------- importadores

    // Música y ambientes largos (> 30 s): Streaming + Vorbis (no ocupan RAM entera).
    // Efectos cortos (< 2 s): Decompress On Load + ADPCM (sin costo de CPU al dispararse muchas veces).
    // Voces y efectos medianos: Compressed In Memory + Vorbis.
    // Sólo reimporta si algo cambió, así correrlo dos veces no reimporta nada.
    static void ConfigureImporters()
    {
        string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!(AssetImporter.GetAtPath(path) is AudioImporter importer)) continue;
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            float length = clip ? clip.length : 0f;

            bool isMusic = path.StartsWith(CC0 + "Musica/") || length > 30f;  // SFX_Environment_* (2-3 min)
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            bool changed = false;

            AudioClipLoadType load;
            AudioCompressionFormat format;
            float quality;
            if (isMusic) { load = AudioClipLoadType.Streaming; format = AudioCompressionFormat.Vorbis; quality = 0.6f; }
            else if (length < 2f) { load = AudioClipLoadType.DecompressOnLoad; format = AudioCompressionFormat.ADPCM; quality = 1f; }
            else { load = AudioClipLoadType.CompressedInMemory; format = AudioCompressionFormat.Vorbis; quality = 0.7f; }

            if (s.loadType != load) { s.loadType = load; changed = true; }
            if (s.compressionFormat != format) { s.compressionFormat = format; changed = true; }
            if (format == AudioCompressionFormat.Vorbis && !Mathf.Approximately(s.quality, quality)) { s.quality = quality; changed = true; }
            // Efectos en mono: los 3D se espacializan igual y pesan la mitad.
            bool mono = !isMusic;
            if (importer.forceToMono != mono) { importer.forceToMono = mono; changed = true; }
            if (importer.loadInBackground != isMusic) { importer.loadInBackground = isMusic; changed = true; }

            if (!changed) continue;
            importer.defaultSampleSettings = s;
            importer.SaveAndReimport();
        }
    }

    // ---------------------------------------------------------------- utilidades

    static AudioClip Clip(string relativeToCC0) => Load(CC0 + relativeToCC0);
    static AudioClip RootClip(string fileName) => Load(Root + fileName);

    static AudioClip Load(string path)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) Debug.LogWarning("[AudioSetup] No se encontró el audio " + path);
        return clip;
    }

    // Clips numerados: prefix + 1..count + ext
    static AudioClip[] Clips(string prefix, int count, string ext)
    {
        var list = new List<AudioClip>();
        for (int i = 1; i <= count; i++)
        {
            AudioClip c = Clip(prefix + i + ext);
            if (c) list.Add(c);
        }
        return list.ToArray();
    }

    static GameObject FindOrCreateRoot(Scene scene, string name)
    {
        GameObject go = scene.GetRootGameObjects().FirstOrDefault(r => r.name == name);
        if (go != null) return go;
        go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        Undo.RegisterCreatedObjectUndo(go, "Crear " + name);
        return go;
    }

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    static IEnumerable<T> AllInScene<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true));
}
