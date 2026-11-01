using System;
using System.Collections.Generic;
using UnityEngine;

// Un grupo dentro de una oleada: "entre 4 y 6 caminantes".
[Serializable]
public class WaveGroup
{
    public ZombieType type = ZombieType.Caminante;
    [Min(0)] public int min = 4;
    [Min(0)] public int max = 6;

    public WaveGroup() { }
    public WaveGroup(ZombieType type, int min, int max) { this.type = type; this.min = min; this.max = max; }

    // Cantidad real de esta partida (incluye el máximo).
    public int Roll() => UnityEngine.Random.Range(Mathf.Min(min, max), Mathf.Max(min, max) + 1);
}

// Oleada definida por el diseñador (GDD §5): tipo, cantidad e intervalo entre apariciones.
// Una oleada se juega una sola vez: al eliminarla queda "agotada" y no se repite.
[Serializable]
public class WaveDefinition
{
    public string name = "Oleada";
    public List<WaveGroup> groups = new List<WaveGroup>();
    [Tooltip("Segundos entre la aparición de un zombie y el siguiente.")]
    public float spawnInterval = 1.2f;

    [Tooltip("Oleada de resistencia: mientras dure, repone a los zombies que mueren (la detiene el LevelDirector).")]
    public bool endless;

    // Lista de tipos en orden aleatorio, p. ej. [Caminante, Corredor, Caminante, ...].
    public List<ZombieType> BuildSpawnList()
    {
        var list = new List<ZombieType>();
        foreach (var g in groups)
            for (int i = 0, n = g.Roll(); i < n; i++) list.Add(g.type);

        // Mezcla (Fisher-Yates) para que los corredores no salgan todos juntos al final.
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }
}
