using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Director del nivel: ejecuta en orden los pasos del objetivo (ObjectiveStep), actualiza el texto del objetivo
// en el HUD, manda los mensajes de radio de la Dra. Sosa (GDD §8) y avisa cuando el nivel se completa.
// La configuración por defecto de cada nivel la pone FlowSetup; se puede ajustar en el Inspector.
public class LevelDirector : MonoBehaviour
{
    public static LevelDirector Instance { get; private set; }

    [Header("Nivel")]
    public string levelTitle = "NIVEL 1";
    public string levelSubtitle = "CALLE VALLE GRIS";

    [Header("Radio")]
    public string radioSpeaker = "Dra. Sosa";
    [TextArea] public string introRadio;
    public float introDelay = 2f;

    [Header("Objetivo")]
    public List<ObjectiveStep> steps = new List<ObjectiveStep>();
    public float timeBetweenWaves = 5f;

    [Header("Referencias")]
    public Zombies_Manager zombies;
    public ExitZone exitZone;

    // Paso actual (índice en steps) y texto que muestra el HUD.
    public int CurrentStep { get; private set; }
    public string ObjectiveText { get; private set; } = "";
    // Segundos que faltan en un paso Resistir; -1 si no hay temporizador.
    public float TimeRemaining { get; private set; } = -1f;
    public bool Completed { get; private set; }

    // Marcador del HUD: objetivo pendiente más cercano (Recolectar) o la salida (LlegarA); nada en los demás pasos.
    public bool HasObjectiveTarget { get { RefreshObjectiveTarget(); return hasObjectiveTarget; } }
    public Vector3 ObjectiveTargetPosition { get { RefreshObjectiveTarget(); return objectiveTargetPosition; } }

    // Lo escucha EndGameController para mostrar la pantalla de victoria.
    public event Action LevelCompleted;

    // Cuántas veces llegó cada ObjectiveEvent desde que empezó el nivel. Se cuenta siempre (aunque el paso
    // todavía no esté activo) para que recoger las llaves antes de tiempo no deje el nivel atorado.
    readonly Dictionary<string, int> eventCounts = new Dictionary<string, int>();
    Coroutine stepsRoutine;
    Transform player;

    const float FallLimitY = -15f;                // más abajo, el jugador cayó fuera del mapa
    const float CheckpointNoticeCooldown = 3f;    // lo que dura el aviso en el HUD: dos capturas seguidas muestran uno
    const float ObjectiveTargetInterval = 0.25f;  // busca el objetivo como máximo 4 veces por segundo
    float lastCheckpointNotice = float.NegativeInfinity;
    bool hasObjectiveTarget;
    Vector3 objectiveTargetPosition;
    float nextObjectiveTargetSearch;

    public bool IsFinalLevel => SaveSystem.NextLevel(SceneManager.GetActiveScene().name) == null;

    void Awake()
    {
        Instance = this;
        if (!zombies) zombies = FindFirstObjectByType<Zombies_Manager>();
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void OnEnable() => GameEvents.ObjectiveEvent += OnObjectiveEvent;
    void OnDisable() => GameEvents.ObjectiveEvent -= OnObjectiveEvent;

    IEnumerator Start()
    {
        player = PlayerHealth.Instance ? PlayerHealth.Instance.transform
               : (Camera.main ? Camera.main.transform : null);

        // Esperar un cuadro para que armas y vida terminen de inicializarse antes de tocarlas.
        yield return null;
        string scene = SceneManager.GetActiveScene().name;
        ApplySavedWeapons(scene);
        SaveSystem.MarkLevelReached(scene);

        // Checkpoint inicial: "Reintentar" siempre tiene a dónde regresar.
        CheckpointSystem.Capture("inicio", 0);

        stepsRoutine = StartCoroutine(RunSteps(0));

        if (!string.IsNullOrEmpty(introRadio))
        {
            yield return new WaitForSeconds(introDelay);
            Radio(introRadio);
        }
    }

    // Se empieza el nivel con las armas con las que se terminó el anterior (GDD §7: el arsenal se conserva).
    void ApplySavedWeapons(string scene)
    {
        var data = SaveSystem.Data;
        if (!data.hasWeapons || !WeaponManager.Instance) return;
        if (SaveSystem.LevelIndex(scene) != data.highestLevel) return;
        WeaponManager.Instance.SetState(data.weapons);
    }

    // ------------------------------------------------------------------ Pasos

    IEnumerator RunSteps(int from)
    {
        for (int i = from; i < steps.Count; i++)
        {
            CurrentStep = i;
            nextObjectiveTargetSearch = 0f;
            ObjectiveStep step = steps[i];
            Radio(step.radioOnStart);
            yield return RunStep(step);
            Radio(step.radioOnComplete);
            if (i < steps.Count - 1) AutoCheckpoint(i + 1);
        }
        stepsRoutine = null;
        CompleteLevel();
    }

    IEnumerator RunStep(ObjectiveStep step)
    {
        switch (step.kind)
        {
            case StepKind.SobrevivirOleadas: return SurviveWaves(step);
            case StepKind.Resistir: return HoldOut(step);
            case StepKind.Recolectar: return Collect(step);
            case StepKind.LlegarA: return ReachExit(step);
            case StepKind.DerrotarJefe: return DefeatBoss(step);
            default: return null;
        }
    }

    // Juega las oleadas una tras otra; las ya agotadas (p. ej. antes de un checkpoint) se saltan.
    IEnumerator SurviveWaves(ObjectiveStep step)
    {
        for (int n = 0; n < step.amount; n++)
        {
            int wave = step.firstWave + n;
            SetObjective(step.Format(n + 1, step.amount));
            if (!zombies || zombies.IsWaveCleared(wave)) continue;

            if (!zombies.IsWaveRunning(wave))
            {
                yield return new WaitForSeconds(n == 0 ? 4.5f : timeBetweenWaves); // la primera deja ver el título del nivel
                zombies.StartWave(wave);
            }
            while (!zombies.IsWaveCleared(wave)) yield return null;
        }
    }

    // Nivel 1: resistir hasta que llegue el helicóptero. La oleada repone zombies mientras corre el tiempo.
    IEnumerator HoldOut(ObjectiveStep step)
    {
        if (!zombies || zombies.IsWaveCleared(step.firstWave)) yield break;

        SetObjective(step.Format(0, 0));
        zombies.StartWave(step.firstWave);

        for (float t = step.seconds; t > 0f; t -= Time.deltaTime)
        {
            TimeRemaining = t;
            yield return null;
        }
        TimeRemaining = -1f;

        // Llega el helicóptero y barre la calle: los zombies que quedan caen.
        zombies.StopEndlessWave(step.firstWave, killSurvivors: true);
        zombies.PlayExtractionEffects();
        // El helicóptero despejó la calle: ya se puede cruzar la barricada para buscar las llaves.
        if (Object_Hitbox.Main) Object_Hitbox.Main.OpenPassage();
        while (!zombies.IsWaveCleared(step.firstWave)) yield return null;
    }

    // Recolectar objetos / activar mecanismos. Con wavePerEvent, cada uno dispara su oleada (generadores del Nivel 2).
    IEnumerator Collect(ObjectiveStep step)
    {
        while (true)
        {
            int have = Mathf.Min(CountOf(step.eventId), step.amount);

            if (step.wavePerEvent && zombies)
                for (int k = 0; k < have; k++) zombies.StartWave(step.firstWave + k); // no hace nada si ya empezó o se agotó

            bool wavesDone = !step.wavePerEvent || AllWavesCleared(step.firstWave, have);
            if (have >= step.amount && wavesDone) yield break;

            if (have >= step.amount)
                SetObjective($"Elimina a los infectados restantes ({(zombies ? zombies.AliveCount : 0)})");
            else
                SetObjective(step.Format(have, step.amount) + DistanceHint());
            yield return null;
        }
    }

    // Llegar a la salida. El texto muestra la distancia para que el jugador sepa hacia dónde ir.
    IEnumerator ReachExit(ObjectiveStep step)
    {
        if (!exitZone)
        {
            Debug.LogWarning("[LevelDirector] No hay ExitZone (Marker_Exit); se da el paso por cumplido.");
            yield break;
        }
        exitZone.SetHighlighted(true);
        while (!exitZone.PlayerInside)
        {
            int meters = player ? Mathf.RoundToInt(Vector3.Distance(player.position, exitZone.transform.position)) : 0;
            SetObjective(step.Format(meters, 0));
            yield return null;
        }
        exitZone.SetHighlighted(false);
    }

    // Jefe final: BossController avisa con ObjectiveEvent("jefe_derrotado"). Si murió antes de este paso
    // el evento ya está contado y el paso se cumple de inmediato.
    IEnumerator DefeatBoss(ObjectiveStep step)
    {
        SetObjective(step.Format(0, 1));
        GameEvents.RaiseObjectiveEvent("jefe_inicio"); // por si el jefe espera la señal para despertar
        string id = string.IsNullOrEmpty(step.eventId) ? "jefe_derrotado" : step.eventId;
        while (CountOf(id) < 1) yield return null;
    }

    // Distancia al objetivo pendiente más cercano, para que el jugador sepa hacia dónde ir (rúbrica: guía al jugador).
    string DistanceHint()
    {
        if (!HasObjectiveTarget || !player) return "";
        return $" ({Mathf.RoundToInt(Vector3.Distance(player.position, objectiveTargetPosition))} m)";
    }

    void RefreshObjectiveTarget()
    {
        if (Time.unscaledTime < nextObjectiveTargetSearch) return;
        nextObjectiveTargetSearch = Time.unscaledTime + ObjectiveTargetInterval;

        hasObjectiveTarget = false;
        if (Completed || !player || CurrentStep < 0 || CurrentStep >= steps.Count) return;

        ObjectiveStep step = steps[CurrentStep];
        if (step.kind == StepKind.LlegarA && exitZone)
        {
            hasObjectiveTarget = true;
            objectiveTargetPosition = exitZone.transform.position;
        }
        else if (step.kind == StepKind.Recolectar && CountOf(step.eventId) < step.amount)
        {
            FindNearestPending(step.eventId);
        }
    }

    void FindNearestPending(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        float best = float.MaxValue;
        foreach (var it in FindObjectsByType<Interactable>(FindObjectsSortMode.None))
        {
            bool match = (id == "generador" && it is Generator g && !g.IsOn)
                      || (id == "llaves_auto" && it is CarKeys)
                      || (it is Keycard k && id == "tarjeta_" + k.color)
                      || (it is Door d && !d.IsOpen && id == "puerta_" + d.requiredKey)
                      || (it is WeaponPickup w && id == "arma_" + w.type.ToString().ToLowerInvariant());
            if (!match) continue;
            float distance = Vector3.Distance(player.position, it.transform.position);
            if (distance < best)
            {
                best = distance;
                hasObjectiveTarget = true;
                objectiveTargetPosition = it.transform.position;
            }
        }
    }

    // Red de seguridad: si el jugador cae fuera del mapa, regresa al último checkpoint.
    void Update()
    {
        if (player && player.position.y < FallLimitY) CheckpointSystem.TeleportToLast();
    }

    bool AllWavesCleared(int first, int count)
    {
        for (int k = 0; k < count; k++)
            if (!zombies.IsWaveCleared(first + k)) return false;
        return true;
    }

    // ------------------------------------------------------------------ Eventos y checkpoints

    void OnObjectiveEvent(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        eventCounts.TryGetValue(id, out int n);
        eventCounts[id] = n + 1;
        nextObjectiveTargetSearch = 0f; // el objetivo pudo cambiar: el marcador no espera
    }

    public int CountOf(string id) => !string.IsNullOrEmpty(id) && eventCounts.TryGetValue(id, out int n) ? n : 0;

    // Lo llama Checkpoint al cruzar su trigger.
    public void ReachCheckpoint(string id)
    {
        if (Completed) return;
        SaveCheckpoint(id, CurrentStep);
    }

    // Al completar un paso: reintentar regresa aquí y sigue en el paso siguiente.
    void AutoCheckpoint(int nextStep)
    {
        if (PlayerHealth.Instance && PlayerHealth.Instance.IsDead) return;
        // Cayendo fuera del mapa no se guarda: TeleportToLast regresaría al vacío una y otra vez.
        if (player && player.position.y < FallLimitY + 5f) return;
        SaveCheckpoint("paso_" + nextStep, nextStep);
    }

    // Siempre guarda; el aviso no se repite si un paso termina justo sobre otro checkpoint.
    void SaveCheckpoint(string id, int objectiveStep)
    {
        CheckpointSystem.Capture(id, objectiveStep);
        if (Time.unscaledTime - lastCheckpointNotice < CheckpointNoticeCooldown) return;
        lastCheckpointNotice = Time.unscaledTime;
        GameEvents.RaiseCheckpointReached(id);
    }

    // "Reintentar desde checkpoint": regresa al jugador y repite el paso actual desde su inicio.
    public void RetryFromCheckpoint()
    {
        var snapshot = CheckpointSystem.Last;
        if (stepsRoutine != null) { StopCoroutine(stepsRoutine); stepsRoutine = null; }
        TimeRemaining = -1f;
        nextObjectiveTargetSearch = 0f;
        if (exitZone) exitZone.SetHighlighted(false);

        if (zombies) zombies.ResetForCheckpoint(snapshot?.clearedWaves);
        CheckpointSystem.RestorePlayer();
        // Si la barricada se restauró, los zombies nuevos vuelven a atacarla a ella.
        if (zombies && Object_Hitbox.BarricadeStanding) zombies.ResetBarricadeTargets();
        var boss = FindFirstObjectByType<BossController>();
        if (boss) boss.OnRetry();

        // El mundo no se reinicia (puertas, generadores, llaves), así que el objetivo nunca retrocede.
        int from = Mathf.Max(CurrentStep, snapshot != null ? snapshot.objectiveStep : 0);
        stepsRoutine = StartCoroutine(RunSteps(from));
    }

    // ------------------------------------------------------------------ Fin

    void CompleteLevel()
    {
        if (Completed) return;
        Completed = true;
        SetObjective("Nivel completado");
        if (GameStats.Instance) GameStats.Instance.StopClock();
        SaveSystem.CompleteLevel(SceneManager.GetActiveScene().name, GameStats.Instance);
        LevelCompleted?.Invoke();
    }

    void SetObjective(string text)
    {
        if (text == ObjectiveText) return;   // solo avisar cuando cambia
        ObjectiveText = text;
        GameEvents.RaiseObjectiveChanged(text);
    }

    void Radio(string text)
    {
        if (!string.IsNullOrEmpty(text)) GameEvents.RaiseRadioMessage(radioSpeaker, text);
    }
}
