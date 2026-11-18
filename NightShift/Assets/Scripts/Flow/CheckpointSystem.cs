using UnityEngine;
using UnityEngine.SceneManagement;

// Checkpoints (GDD §24): se guardan EN MEMORIA durante la sesión, no en disco.
//
// Decisión de diseño: "Reintentar desde checkpoint" NO recarga la escena. Se regresa al jugador al checkpoint
// dentro del mismo mundo. Así las puertas abiertas, los generadores activados, los objetos de objetivo ya
// recogidos y los spawners agotados se conservan solos (el mundo no se reinicia), y aquí solo hace falta
// guardar el estado del jugador: posición, vida, armadura, armas y munición.
// Lo que sí se deshace al reintentar: las oleadas que estaban a medias (Zombies_Manager.ResetForCheckpoint).
// Se captura al cruzar un trigger Checkpoint y, de forma automática, al completar cada paso (LevelDirector.RunSteps).
public static class CheckpointSystem
{
    public class Snapshot
    {
        public string scene;
        public string id;
        public Vector3 position;
        public float yaw;
        public float health;
        public float armor;
        public bool hasWeapons;
        public WeaponManager.State weapons;
        public bool[] clearedWaves;   // oleadas agotadas al capturar
        public int objectiveStep;     // paso del objetivo desde el que se reintenta
        public float barricadeHealth = -1f; // vida de la barricada (Nivel 1); -1 = no hay
    }

    static Snapshot last;

    // Hay checkpoint de la escena actual.
    public static bool HasCheckpoint => last != null && last.scene == SceneManager.GetActiveScene().name;
    public static Snapshot Last => HasCheckpoint ? last : null;

    public static void Clear() => last = null;

    // Toma la foto del estado actual del jugador.
    public static void Capture(string id, int objectiveStep)
    {
        var player = FindPlayer();
        var health = PlayerHealth.Instance;
        var weapons = WeaponManager.Instance;

        last = new Snapshot
        {
            scene = SceneManager.GetActiveScene().name,
            id = id,
            position = player ? player.position : Vector3.zero,
            yaw = player ? player.eulerAngles.y : 0f,
            health = health ? health.Health : 100f,
            armor = health ? health.Armor : 0f,
            hasWeapons = weapons != null,
            weapons = weapons ? weapons.GetState() : default,
            clearedWaves = Zombies_Manager.Instance ? Zombies_Manager.Instance.GetClearedWaves() : null,
            objectiveStep = objectiveStep,
            barricadeHealth = Object_Hitbox.Main ? Object_Hitbox.Main.Health : -1f,
        };
    }

    // Regresa al jugador al checkpoint. GDD §6: la vida vuelve a 100; de la munición queda la mayor entre la guardada y la actual.
    public static bool RestorePlayer()
    {
        if (!HasCheckpoint) return false;
        var s = last;

        var player = FindPlayer();
        if (player)
        {
            // El CharacterController sobrescribe la posición si está activo: se apaga para teletransportar.
            var cc = player.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            player.SetPositionAndRotation(s.position, Quaternion.Euler(0f, s.yaw, 0f));
            if (cc) cc.enabled = true;

            // Por si la muerte apagó el control del jugador.
            var fps = player.GetComponent<FPS_PlayerController>();
            if (fps) fps.enabled = true;
        }

        var health = PlayerHealth.Instance;
        if (health)
        {
            health.Restore(health.maxHealth, s.armor);
            // Avisar al HUD de los valores restaurados.
            GameEvents.RaiseHealthChanged(health.Health, health.maxHealth);
            GameEvents.RaiseArmorChanged(health.Armor, health.maxArmor);
        }

        if (s.hasWeapons && WeaponManager.Instance)
        {
            // El mundo no se reinicia: lo recogido después del checkpoint no reaparece, así que se conserva.
            var now = WeaponManager.Instance.GetState();
            for (int i = 0; i < 3; i++)
            {
                s.weapons.unlocked[i] |= now.unlocked[i];
                s.weapons.reserve[i] = Mathf.Max(s.weapons.reserve[i], now.reserve[i]);
                s.weapons.magazine[i] = Mathf.Max(s.weapons.magazine[i], now.magazine[i]);
            }
            WeaponManager.Instance.SetState(s.weapons);
        }
        // La barricada vuelve a como estaba en el checkpoint (si seguía en pie).
        if (s.barricadeHealth > 0f && Object_Hitbox.Main) Object_Hitbox.Main.Restore(s.barricadeHealth);
        return true;
    }

    // Red de seguridad: regresa al jugador a la posición del checkpoint sin tocar vida ni armas.
    public static void TeleportToLast()
    {
        var player = FindPlayer();
        if (!HasCheckpoint || !player) return;
        var cc = player.GetComponent<CharacterController>();
        if (cc) cc.enabled = false;
        player.position = last.position;
        if (cc) cc.enabled = true;
    }

    static Transform FindPlayer()
    {
        if (PlayerHealth.Instance) return PlayerHealth.Instance.transform;
        var fps = Object.FindFirstObjectByType<FPS_PlayerController>();
        return fps ? fps.transform : null;
    }
}
