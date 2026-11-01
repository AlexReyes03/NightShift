using System;
using UnityEngine;

// Bus de eventos del juego. Los sistemas (combate, jugador, enemigos, HUD, audio, niveles)
// se comunican por aquí para no depender unos de otros.
// Regla: quien produce el evento llama Raise...; quien lo usa se suscribe en OnEnable y se
// desuscribe en OnDisable. Clear() se llama al cargar escena para no dejar suscriptores muertos.
public static class GameEvents
{
    // ---------------- Jugador
    public static event Action<float, float> HealthChanged;      // (vida actual, vida máxima)
    public static event Action<float, float> ArmorChanged;       // (armadura actual, armadura máxima)
    public static event Action<Vector3, float> PlayerDamaged;    // (posición del atacante, daño)
    public static event Action PlayerDied;

    // ---------------- Armas
    public static event Action<WeaponType, int, int> AmmoChanged; // (arma, cargador, reserva)
    public static event Action<WeaponType> WeaponChanged;
    public static event Action<WeaponType, bool> ReloadStateChanged; // (arma, recargando)
    public static event Action<WeaponType> ShotFired;
    public static event Action<bool> ShotHit;                     // (fue a la cabeza)
    public static event Action WeaponUnlocked;

    // ---------------- Enemigos
    public static event Action<ZombieType, bool> ZombieKilled;    // (tipo, a la cabeza)
    public static event Action<int> ChasingCountChanged;          // zombies persiguiendo al jugador (música de combate)

    // ---------------- Nivel / flujo
    public static event Action<int, int> WaveStarted;             // (oleada, total de oleadas)
    public static event Action<string> ObjectiveChanged;          // texto del objetivo actual
    public static event Action<string> ObjectiveEvent;            // id de algo que avanza el objetivo ("generador", "tarjeta_roja"...)
    public static event Action<string> InteractPrompt;            // texto "[E] Abrir"; null o vacío = ocultar
    public static event Action<string, string> RadioMessage;      // (quién habla, texto)
    public static event Action<bool> GameEnded;                   // true = victoria
    public static event Action<float, int> BossHealthChanged;     // (0–1, fase); valor < 0 = ocultar barra

    public static void RaiseHealthChanged(float cur, float max) => HealthChanged?.Invoke(cur, max);
    public static void RaiseArmorChanged(float cur, float max) => ArmorChanged?.Invoke(cur, max);
    public static void RaisePlayerDamaged(Vector3 from, float amount) => PlayerDamaged?.Invoke(from, amount);
    public static void RaisePlayerDied() => PlayerDied?.Invoke();

    public static void RaiseAmmoChanged(WeaponType w, int mag, int reserve) => AmmoChanged?.Invoke(w, mag, reserve);
    public static void RaiseWeaponChanged(WeaponType w) => WeaponChanged?.Invoke(w);
    public static void RaiseReloadStateChanged(WeaponType w, bool reloading) => ReloadStateChanged?.Invoke(w, reloading);
    public static void RaiseShotFired(WeaponType w) => ShotFired?.Invoke(w);
    public static void RaiseShotHit(bool headshot) => ShotHit?.Invoke(headshot);
    public static void RaiseWeaponUnlocked() => WeaponUnlocked?.Invoke();

    public static void RaiseZombieKilled(ZombieType t, bool headshot) => ZombieKilled?.Invoke(t, headshot);
    public static void RaiseChasingCountChanged(int n) => ChasingCountChanged?.Invoke(n);

    public static void RaiseWaveStarted(int wave, int total) => WaveStarted?.Invoke(wave, total);
    public static void RaiseObjectiveChanged(string text) => ObjectiveChanged?.Invoke(text);
    public static void RaiseObjectiveEvent(string id) => ObjectiveEvent?.Invoke(id);
    public static void RaiseInteractPrompt(string text) => InteractPrompt?.Invoke(text);
    public static void RaiseRadioMessage(string who, string text) => RadioMessage?.Invoke(who, text);
    public static void RaiseGameEnded(bool victory) => GameEnded?.Invoke(victory);
    public static void RaiseBossHealthChanged(float t, int phase) => BossHealthChanged?.Invoke(t, phase);

    // Suscriptores de una escena anterior que ya no existen.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => Clear();

    public static void Clear()
    {
        HealthChanged = null; ArmorChanged = null; PlayerDamaged = null; PlayerDied = null;
        AmmoChanged = null; WeaponChanged = null; ReloadStateChanged = null; ShotFired = null; ShotHit = null; WeaponUnlocked = null;
        ZombieKilled = null; ChasingCountChanged = null;
        WaveStarted = null; ObjectiveChanged = null; ObjectiveEvent = null; InteractPrompt = null; RadioMessage = null;
        GameEnded = null; BossHealthChanged = null;
    }
}

// Armas del GDD §5 (tabla de disparo).
public enum WeaponType { Pistola = 0, Escopeta = 1, Rifle = 2 }

// Enemigos del GDD §12 (+ jefe §13).
public enum ZombieType { Caminante = 0, Corredor = 1, Tanque = 2, Jefe = 3 }
