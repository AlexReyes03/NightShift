using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// CONTRATO: el conversor (NightShiftFPSConverter.Polish) llama Apply en Nivel_Start (isMenu = true)
// y en cada nivel jugable (isMenu = false) con la escena ya abierta. Debe poder correrse varias veces
// sin duplicar nada. No guarda la escena (lo hace el conversor).
//
// Área FLUJO / HUD. En cada nivel jugable (Nivel_Game, Nivel_2, Nivel_3):
//  1. Zombies_Manager: reutiliza el de Nivel_Game (prefabs, spawns y barricada) o crea uno nuevo con
//     Prefabs/Zombie_*.prefab y los Marker_Spawn_*. Le pone las oleadas del nivel.
//  2. LevelDirector con los pasos del objetivo y los mensajes de radio del nivel.
//  3. GameStats, EndGameController, checkpoints (Marker_Checkpoint_*) y zona de salida (Marker_Exit).
//  4. Canvas "Flow_HUD" (sortingOrder 90, debajo de la pausa) con GameHUD y EndScreen.
// Nivel_Start (tutorial) conserva su flujo: aquí no se toca.
public static class FlowSetup
{
    const string SystemsName = "Flow_Sistemas";
    const string HudCanvasName = "Flow_HUD";
    const int HudSortingOrder = 90;   // la pausa (FPS_HUD) usa 100
    const string ZombiePrefabsFolder = "Assets/Prefabs";

    public static void Apply(Scene scene, bool isMenu)
    {
        if (isMenu) return;
        LevelPreset preset = LevelPreset.For(scene.name);
        if (preset == null)
        {
            Debug.LogWarning($"[FlowSetup] {scene.name} no es un nivel conocido; no se agrega el flujo.");
            return;
        }

        GameObject systems = RootObject(scene, SystemsName);

        Zombies_Manager zombies = SetupZombies(scene, systems, preset);
        ExitZone exit = SetupExit(scene);
        SetupCheckpoints(scene);
        if (preset.needsKeys) SetupKeys(scene);
        if (scene.name == "Nivel_2" && Markers(scene, "Marker_Generator_").Count == 0)
            Debug.LogWarning("[FlowSetup] Nivel_2 no tiene Marker_Generator_*: el objetivo necesita 3 ObjectiveEvent(\"generador\").");

        LevelDirector director = GetOrAdd<LevelDirector>(systems);
        preset.ApplyTo(director, Find(scene, "Marker_Keys") != null);
        director.zombies = zombies;
        director.exitZone = exit;
        EditorUtility.SetDirty(director);

        GetOrAdd<GameStats>(systems);

        EndScreen end = SetupHud(scene, preset);
        var endGame = GetOrAdd<EndGameController>(systems);
        endGame.director = director;
        endGame.screen = end;
        EditorUtility.SetDirty(endGame);

        HideLegacyHud(zombies);
        Debug.Log($"[FlowSetup] {scene.name}: {zombies.waves.Count} oleadas, {director.steps.Count} pasos, " +
                  $"{zombies.spawnPoints.Length} spawners, salida {(exit ? "ok" : "FALTA")}.");
    }

    // ------------------------------------------------------------------ Zombies

    static Zombies_Manager SetupZombies(Scene scene, GameObject systems, LevelPreset preset)
    {
        // Nivel_Game ya tiene uno (en Scene_Manager) con prefabs, spawns, barricada y sonidos: se reutiliza.
        var mgr = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Zombies_Manager>(true)).FirstOrDefault();
        if (!mgr) mgr = systems.AddComponent<Zombies_Manager>();

        if (mgr.zombiePrefabs == null || mgr.zombiePrefabs.Length == 0 || mgr.zombiePrefabs.Any(p => !p))
            mgr.zombiePrefabs = LoadZombiePrefabs();

        // Spawns: los que ya tenía + los Marker_Spawn_* que haya puesto el integrador (sin repetir).
        var spawns = new List<Transform>();
        if (mgr.spawnPoints != null) spawns.AddRange(mgr.spawnPoints.Where(t => t));
        foreach (var m in Markers(scene, "Marker_Spawn_")) if (!spawns.Contains(m)) spawns.Add(m);
        mgr.spawnPoints = spawns.ToArray();
        if (spawns.Count == 0) Debug.LogWarning($"[FlowSetup] {scene.name} no tiene spawners (Marker_Spawn_*).");

        if ((mgr.targets == null || mgr.targets.Length == 0) && Markers(scene, "Marker_Target_").Count > 0)
            mgr.targets = Markers(scene, "Marker_Target_").ToArray();

        if (!mgr.esfera_Invertida && Camera.main)
        {
            var sphere = Camera.main.GetComponentsInChildren<Animator>(true).FirstOrDefault(a => a.name.StartsWith("Esfera_Invertida"));
            if (sphere) mgr.esfera_Invertida = sphere;
        }

        mgr.maxActive = 20;
        mgr.nearestSpawnChoices = preset.nearestSpawnChoices;
        mgr.waves = preset.Waves();
        EditorUtility.SetDirty(mgr);
        return mgr;
    }

    static GameObject[] LoadZombiePrefabs()
    {
        var regex = new Regex(@"^Zombie_(\d+)$");
        return AssetDatabase.FindAssets("t:Prefab", new[] { ZombiePrefabsFolder })
            .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
            .Select(path => (path, match: regex.Match(System.IO.Path.GetFileNameWithoutExtension(path))))
            .Where(x => x.match.Success)
            .OrderBy(x => int.Parse(x.match.Groups[1].Value))
            .Select(x => AssetDatabase.LoadAssetAtPath<GameObject>(x.path))
            .Where(p => p && p.GetComponent<Zombie_Controller>())
            .ToArray();
    }

    // ------------------------------------------------------------------ Salida, checkpoints y llaves

    static ExitZone SetupExit(Scene scene)
    {
        Transform marker = Find(scene, "Marker_Exit");
        if (!marker)
        {
            Debug.LogWarning($"[FlowSetup] {scene.name} no tiene Marker_Exit.");
            return null;
        }
        GameObject go = Child(marker, "Flow_Salida");
        var box = GetOrAdd<BoxCollider>(go);
        box.isTrigger = true;
        box.size = new Vector3(5f, 3f, 5f);
        box.center = new Vector3(0f, 1.5f, 0f);
        // Nivel 2: el marcador queda en el suelo, junto al puente. La zona debe cubrir todo el ancho y alto
        // del puente: quien obedece "Cruza el puente" pasa por encima y también debe contar.
        if (scene.name == "Nivel_2")
        {
            box.size = new Vector3(6f, 16f, 30f);
            box.center = new Vector3(0f, 7f, 9f);
        }

        // Luz verde (color del HX-9 / zona segura) que se enciende cuando la salida es el objetivo.
        GameObject beacon = Child(go.transform, "Flow_Salida_Luz");
        beacon.transform.localPosition = new Vector3(0f, 2.5f, 0f);
        var light = GetOrAdd<Light>(beacon);
        light.type = LightType.Point;
        light.color = NightShiftUIBuilder.ColToxic;
        light.intensity = 4f;
        light.range = 10f;
        light.shadows = LightShadows.None;

        var zone = GetOrAdd<ExitZone>(go);
        zone.beacon = beacon;
        EditorUtility.SetDirty(zone);
        return zone;
    }

    static void SetupCheckpoints(Scene scene)
    {
        foreach (Transform marker in Markers(scene, "Marker_Checkpoint_"))
        {
            GameObject go = Child(marker, "Flow_Checkpoint");
            var box = GetOrAdd<BoxCollider>(go);
            box.isTrigger = true;
            box.size = new Vector3(4f, 3f, 4f);
            box.center = new Vector3(0f, 1.5f, 0f);
            var cp = GetOrAdd<Checkpoint>(go);
            cp.id = marker.name;
            EditorUtility.SetDirty(cp);
        }
    }

    // Llaves del auto (Nivel 1). Si otra área ya puso su propio objeto en Marker_Keys, no se duplica:
    // basta con que ese objeto mande GameEvents.RaiseObjectiveEvent("llaves_auto").
    static void SetupKeys(Scene scene)
    {
        Transform marker = Find(scene, "Marker_Keys");
        if (!marker) { Debug.LogWarning($"[FlowSetup] {scene.name} no tiene Marker_Keys: se omite el paso de las llaves."); return; }

        bool othersThere = marker.Cast<Transform>().Any(c => c.name != "Flow_Llaves")
                           || marker.GetComponents<Component>().Length > 1;
        Transform existing = marker.Find("Flow_Llaves");
        if (othersThere)
        {
            if (existing) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            return;
        }

        GameObject go = Child(marker, "Flow_Llaves");
        var sphere = GetOrAdd<SphereCollider>(go);
        sphere.isTrigger = true;
        sphere.radius = 1.2f;
        sphere.center = new Vector3(0f, 0.8f, 0f);

        // Modelo simple: llavero amarillo con una luz para encontrarlo de noche.
        Transform visual = go.transform.Find("Visual");
        if (!visual)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Visual";
            UnityEngine.Object.DestroyImmediate(cube.GetComponent<Collider>());
            cube.transform.SetParent(go.transform, false);
            visual = cube.transform;
        }
        visual.localPosition = new Vector3(0f, 0.8f, 0f);
        visual.localScale = new Vector3(0.25f, 0.06f, 0.12f);

        GameObject glow = Child(go.transform, "Luz");
        glow.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        var light = GetOrAdd<Light>(glow);
        light.type = LightType.Point;
        light.color = new Color(1f, 0.85f, 0.35f);
        light.intensity = 2f;
        light.range = 4f;
        light.shadows = LightShadows.None;

        var pickup = GetOrAdd<ObjectivePickup>(go);
        pickup.id = "llaves_auto";
        pickup.pickupKind = "llave";
        pickup.visual = visual;
        EditorUtility.SetDirty(pickup);
    }

    // ------------------------------------------------------------------ HUD y pantallas de fin

    static EndScreen SetupHud(Scene scene, LevelPreset preset)
    {
        GameObject canvasGo = RootObject(scene, HudCanvasName, typeof(RectTransform));
        canvasGo.layer = LayerMask.NameToLayer("UI");
        var canvas = GetOrAdd<Canvas>(canvasGo);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = HudSortingOrder;
        var scaler = GetOrAdd<CanvasScaler>(canvasGo);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        GetOrAdd<GraphicRaycaster>(canvasGo);   // para los botones de las pantallas de fin

        var title = NightShiftUIBuilder.GetTitleFont();
        var body = NightShiftUIBuilder.GetBodyFont();

        // El orden de los hijos es el orden de dibujo: el HUD primero, la pantalla de fin encima.
        GameObject hudGo = StretchedChild(canvasGo.transform, "GameHUD");
        hudGo.transform.SetSiblingIndex(0);
        var hud = GetOrAdd<GameHUD>(hudGo);
        hud.titleFont = title;
        hud.bodyFont = body;
        hud.accent = NightShiftUIBuilder.ColRed;
        hud.toxic = NightShiftUIBuilder.ColToxic;
        hud.white = NightShiftUIBuilder.ColWhite;
        hud.grey = NightShiftUIBuilder.ColGrey;
        hud.panel = NightShiftUIBuilder.ColPanel;
        if (!string.IsNullOrEmpty(preset.timerCaption)) hud.timerCaption = preset.timerCaption;
        EditorUtility.SetDirty(hud);

        GameObject endGo = StretchedChild(canvasGo.transform, "EndScreen");
        endGo.transform.SetSiblingIndex(1);
        endGo.SetActive(true);   // se oculta sola en Awake
        var end = GetOrAdd<EndScreen>(endGo);
        end.titleFont = title;
        end.bodyFont = body;
        end.accent = NightShiftUIBuilder.ColRed;
        end.toxic = NightShiftUIBuilder.ColToxic;
        end.white = NightShiftUIBuilder.ColWhite;
        end.grey = NightShiftUIBuilder.ColGrey;
        EditorUtility.SetDirty(end);

        return end;
    }

    // El temporizador y el mensaje "Sobrevive durante 2 minutos" de Nivel_Game los reemplaza el HUD nuevo
    // (el tiempo ahora es el paso "Resistir" del LevelDirector).
    static void HideLegacyHud(Zombies_Manager mgr)
    {
        if (mgr.txt_Time) { mgr.txt_Time.gameObject.SetActive(false); EditorUtility.SetDirty(mgr.txt_Time.gameObject); }
        if (mgr.txt_Message_1) { mgr.txt_Message_1.SetActive(false); EditorUtility.SetDirty(mgr.txt_Message_1); }
    }

    // ------------------------------------------------------------------ Utilidades

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        if (!c) c = go.AddComponent<T>();
        return c;
    }

    // Objeto raíz de la escena con ese nombre (lo crea si no existe).
    static GameObject RootObject(Scene scene, string name, params Type[] components)
    {
        var go = scene.GetRootGameObjects().FirstOrDefault(r => r.name == name);
        if (go) return go;
        go = new GameObject(name, components);
        SceneManager.MoveGameObjectToScene(go, scene);
        return go;
    }

    static GameObject Child(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t) return t.gameObject;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go;
    }

    static GameObject StretchedChild(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        GameObject go = t ? t.gameObject : new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return go;
    }

    static IEnumerable<Transform> AllTransforms(Scene scene) =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true));

    static Transform Find(Scene scene, string name) => AllTransforms(scene).FirstOrDefault(t => t.name == name);

    static List<Transform> Markers(Scene scene, string prefix) =>
        AllTransforms(scene).Where(t => t.name.StartsWith(prefix, StringComparison.Ordinal))
                            .OrderBy(t => t.name, StringComparer.Ordinal).ToList();

    // ================================================================== Configuración de cada nivel
    // GDD §10 y §19: N1 4–6 enemigos por oleada (caminantes), N2 8–12 (+ corredores), N3 12–18 (+ tanques).

    class LevelPreset
    {
        public string title, subtitle, intro, timerCaption;
        public int nearestSpawnChoices = 3;
        public bool needsKeys;
        public Func<List<WaveDefinition>> Waves;
        public Func<bool, List<ObjectiveStep>> Steps;   // recibe si existe Marker_Keys

        public void ApplyTo(LevelDirector d, bool hasKeysMarker)
        {
            d.levelTitle = title;
            d.levelSubtitle = subtitle;
            d.radioSpeaker = "Dra. Sosa";
            d.introRadio = intro;
            d.steps = Steps(hasKeysMarker);
        }

        static WaveDefinition Wave(string name, float interval, bool endless, params WaveGroup[] groups) =>
            new WaveDefinition { name = name, spawnInterval = interval, endless = endless, groups = groups.ToList() };

        public static LevelPreset For(string scene) => scene switch
        {
            "Nivel_Game" => Level1(),
            "Nivel_2" => Level2(),
            "Nivel_3" => Level3(),
            _ => null,
        };

        // Nivel 1 · Calle Valle Gris: defender la barricada, resistir hasta el helicóptero, llaves y auto.
        static LevelPreset Level1() => new LevelPreset
        {
            title = "NIVEL 1",
            subtitle = "CALLE VALLE GRIS",
            timerCaption = "EL HELICÓPTERO LLEGA EN",
            nearestSpawnChoices = 0,   // la barricada se ataca desde todos lados
            needsKeys = true,
            intro = "Marco, ¿me escuchas? Soy la Dra. Elena Sosa, de Helix. La ciudad está en cuarentena y nadie " +
                    "vendrá a ayudarte. Defiende la barricada: ya vienen.",
            Waves = () => new List<WaveDefinition>
            {
                Wave("Oleada 1", 1.5f, false, new WaveGroup(ZombieType.Caminante, 4, 5)),
                Wave("Oleada 2", 1.2f, false, new WaveGroup(ZombieType.Caminante, 5, 6)),
                // La última oleada es la resistencia: repone zombies hasta que se acaba el tiempo.
                Wave("Resistencia", 1.0f, true, new WaveGroup(ZombieType.Caminante, 3, 4), new WaveGroup(ZombieType.Corredor, 2, 2)),
            },
            Steps = hasKeys =>
            {
                var steps = new List<ObjectiveStep>
                {
                    new ObjectiveStep
                    {
                        kind = StepKind.SobrevivirOleadas, firstWave = 0, amount = 2,
                        text = "Defiende la barricada: oleada {0}/3",
                        radioOnComplete = "Bien hecho. Tengo que decirte la verdad: el brote salió de Helix, un lote defectuoso de nuestro HX-9. " +
                                          "Pedí un helicóptero de evacuación, pero tarda. Aguanta un poco más.",
                    },
                    new ObjectiveStep
                    {
                        kind = StepKind.Resistir, firstWave = 2, seconds = 120f,   // los 2 minutos de la versión original
                        text = "Resiste hasta que llegue el helicóptero",
                        radioOnStart = "Viene una horda grande... y hay corredores entre ellos. ¡No dejes que rompan la barricada!",
                        radioOnComplete = "El helicóptero limpió la calle, pero no puede aterrizar. Hay un auto en el " +
                                          "estacionamiento: busca las llaves.",
                    },
                };
                if (hasKeys)
                    steps.Add(new ObjectiveStep
                    {
                        kind = StepKind.Recolectar, eventId = "llaves_auto", amount = 1,
                        text = "Busca las llaves del auto",
                        radioOnComplete = "¡Las tienes! Sube al auto y sal de ahí, Marco.",
                    });
                steps.Add(new ObjectiveStep
                {
                    kind = StepKind.Recolectar, eventId = "arma_escopeta", amount = 1,
                    text = "Recoge la escopeta junto a las llaves",
                    radioOnComplete = "Esa escopeta te va a servir. Tecla 2 para sacarla.",
                });
                steps.Add(new ObjectiveStep { kind = StepKind.LlegarA, text = "Llega al auto para escapar ({0} m)" });
                return steps;
            },
        };

        // Nivel 2 · Distrito Central: tres generadores; cada uno atrae una oleada. Luego, el puente.
        static LevelPreset Level2() => new LevelPreset
        {
            title = "NIVEL 2",
            subtitle = "DISTRITO CENTRAL",
            intro = "Llegaste al Distrito Central. La reja del puente es eléctrica: activa los tres generadores. " +
                    "El ruido va a atraerlos... y aquí hay corredores. Son rápidos, no los dejes acercarse.",
            Waves = () => new List<WaveDefinition>
            {
                Wave("Generador 1", 1.0f, false, new WaveGroup(ZombieType.Caminante, 6, 8), new WaveGroup(ZombieType.Corredor, 2, 3)),
                Wave("Generador 2", 0.9f, false, new WaveGroup(ZombieType.Caminante, 6, 7), new WaveGroup(ZombieType.Corredor, 3, 4)),
                Wave("Generador 3", 0.8f, false, new WaveGroup(ZombieType.Caminante, 6, 7), new WaveGroup(ZombieType.Corredor, 4, 5)),
            },
            Steps = _ => new List<ObjectiveStep>
            {
                new ObjectiveStep
                {
                    kind = StepKind.Recolectar, eventId = "arma_rifle", amount = 1,
                    text = "Consigue el rifle de asalto",
                    radioOnComplete = "Con ese rifle ya puedes defenderte. Tecla 3 para sacarlo; clic derecho para apuntar.",
                },
                new ObjectiveStep
                {
                    kind = StepKind.Recolectar, eventId = "generador", amount = 3, firstWave = 0, wavePerEvent = true,
                    text = "Activa los generadores {0}/{1}",
                    radioOnComplete = "Los generadores están en línea: la reja del puente ya tiene corriente. Se abre con la " +
                                      "tarjeta roja del puesto de control; la dejaron en el estacionamiento del norte.",
                },
                new ObjectiveStep
                {
                    kind = StepKind.Recolectar, eventId = "tarjeta_roja", amount = 1,
                    text = "Consigue la tarjeta roja (estacionamiento norte)",
                    radioOnComplete = "La tienes. Ve a la reja del puente y ábrela con la tarjeta.",
                },
                new ObjectiveStep
                {
                    kind = StepKind.Recolectar, eventId = "puerta_roja", amount = 1,
                    text = "Abre la reja del puente con la tarjeta roja",
                    radioOnComplete = "¡La reja está abierta! Cruza el puente, Marco.",
                },
                new ObjectiveStep { kind = StepKind.LlegarA, text = "Cruza el puente para salir ({0} m)" },
            },
        };

        // Nivel 3 · Laboratorio Helix: horda mixta con tanques y el Paciente Cero.
        static LevelPreset Level3() => new LevelPreset
        {
            title = "NIVEL 3",
            subtitle = "LABORATORIO HELIX",
            intro = "Aquí empezó todo. El Paciente Cero está en la cámara de contención: mientras viva, la infección " +
                    "no se detendrá. Hay tanques sueltos; apunta a la cabeza y usa los barriles.",
            Waves = () => new List<WaveDefinition>
            {
                Wave("Laboratorios", 0.8f, false, new WaveGroup(ZombieType.Caminante, 7, 9),
                     new WaveGroup(ZombieType.Corredor, 4, 6), new WaveGroup(ZombieType.Tanque, 1, 1)),
                Wave("Contención", 0.7f, false, new WaveGroup(ZombieType.Caminante, 6, 8),
                     new WaveGroup(ZombieType.Corredor, 5, 7), new WaveGroup(ZombieType.Tanque, 2, 2)),
            },
            Steps = _ => new List<ObjectiveStep>
            {
                new ObjectiveStep
                {
                    kind = StepKind.SobrevivirOleadas, firstWave = 0, amount = 2,
                    text = "Abre paso hacia la cámara de contención: oleada {0}/{1}",
                    radioOnComplete = "La cámara de contención está abierta. Es él... el Paciente Cero. Termina con esto, Marco.",
                },
                new ObjectiveStep { kind = StepKind.DerrotarJefe, eventId = "jefe_derrotado", text = "Derrota al Paciente Cero" },
            },
        };
    }
}
