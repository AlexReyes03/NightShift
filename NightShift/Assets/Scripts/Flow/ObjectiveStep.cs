using System;
using UnityEngine;

// Tipos de paso de objetivo que entiende el LevelDirector.
public enum StepKind
{
    SobrevivirOleadas, // juega las oleadas [firstWave, firstWave + amount) una tras otra
    Resistir,          // oleada de resistencia (firstWave) con temporizador de `seconds`
    Recolectar,        // juntar `amount` eventos ObjectiveEvent(eventId); opcional: cada uno dispara una oleada
    LlegarA,           // entrar a la zona de salida (Marker_Exit)
    DerrotarJefe,      // esperar ObjectiveEvent("jefe_derrotado")
}

// Un paso del objetivo del nivel, configurable desde el Inspector (FlowSetup pone los valores por defecto).
[Serializable]
public class ObjectiveStep
{
    public StepKind kind = StepKind.SobrevivirOleadas;

    [Tooltip("Texto del HUD. {0} = progreso, {1} = total (en LlegarA {0} son los metros a la salida).")]
    public string text = "Sobrevive a las oleadas {0}/{1}";

    [Header("Oleadas")]
    public int firstWave;                  // índice en Zombies_Manager.waves

    [Header("Cantidad / evento")]
    [Min(1)] public int amount = 1;        // oleadas a sobrevivir u objetos a recolectar
    public string eventId;                 // Recolectar: "llaves_auto", "generador"...
    [Tooltip("Recolectar: cada objeto recogido inicia la oleada firstWave + n.")]
    public bool wavePerEvent;

    [Header("Resistir")]
    public float seconds = 120f;

    [Header("Radio de la Dra. Sosa")]
    [TextArea] public string radioOnStart;
    [TextArea] public string radioOnComplete;

    // Texto con el progreso aplicado: "Activa los generadores 1/3".
    public string Format(int progress, int total)
    {
        if (string.IsNullOrEmpty(text)) return "";
        try { return string.Format(text, progress, total); }
        catch (FormatException) { return text; }   // texto mal escrito en el Inspector: se muestra tal cual
    }
}
