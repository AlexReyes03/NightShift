using System.Collections.Generic;
using UnityEngine;

// Llaves que lleva el jugador (GDD §17: tarjetas de acceso y llaves del auto).
// No hay inventario de objetos: solo se recuerdan las llaves por su id ("roja", "azul", "llaves_auto").
public class PlayerInventory : MonoBehaviour
{
    public static PlayerInventory Instance { get; private set; }

    readonly HashSet<string> keys = new HashSet<string>();

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    public bool HasKey(string id) => !string.IsNullOrEmpty(id) && keys.Contains(id);

    // Devuelve false si ya la tenía.
    public bool AddKey(string id) => !string.IsNullOrEmpty(id) && keys.Add(id);

    // Para checkpoints: copia de las llaves y restauración.
    public string[] GetKeys()
    {
        var list = new string[keys.Count];
        keys.CopyTo(list);
        return list;
    }

    public void SetKeys(IEnumerable<string> ids)
    {
        keys.Clear();
        if (ids == null) return;
        foreach (var id in ids) AddKey(id);
    }
}
