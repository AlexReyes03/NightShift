using System;
using UnityEngine;

// Valores de un arma (GDD §5, tabla de disparo y recarga). Es una clase serializable para poder
// ajustarla desde el Inspector; los métodos estáticos dan los valores del GDD.
[Serializable]
public class WeaponData
{
    public WeaponType type = WeaponType.Pistola;

    [Header("Daño")]
    public float damage = 15f;          // daño por proyectil (en la escopeta, por perdigón)
    public int pellets = 1;             // proyectiles por disparo (escopeta: 8)
    public float spreadAngle = 0f;      // dispersión en grados (0 = siempre al centro de la mira)
    public float range = 50f;           // alcance del Raycast en metros

    [Header("Cadencia y munición")]
    public float fireRate = 3f;         // disparos por segundo
    public bool automatic = false;      // true = dispara mientras se mantiene el clic
    public int magazineSize = 15;       // cargador (+1 en la recámara)
    public int maxReserve = 105;        // reserva máxima
    public int startReserve = 45;       // reserva al obtener el arma
    public float reloadTime = 1.2f;     // segundos

    [Header("Sensación")]
    public float recoilPitch = 2f;      // grados que sube la cámara por disparo
    public float recoilYaw = 0.5f;      // desvío horizontal aleatorio máximo
    public float shake = 0.25f;         // sacudida de cámara (0–1)
    public float viewKick = 1f;         // golpe hacia atrás del modelo en mano

    // Alcance "medio" (GDD): 50 m.
    public static WeaponData Pistola() => new WeaponData
    {
        type = WeaponType.Pistola, damage = 15f, pellets = 1, spreadAngle = 0f, range = 50f,
        fireRate = 3f, automatic = false, magazineSize = 15, maxReserve = 105, startReserve = 45, reloadTime = 1.2f,
        recoilPitch = 2f, recoilYaw = 0.5f, shake = 0.25f, viewKick = 1f,
    };

    // Alcance "corto": 20 m. 8 perdigones de 12 de daño con dispersión de 6°.
    public static WeaponData Escopeta() => new WeaponData
    {
        type = WeaponType.Escopeta, damage = 12f, pellets = 8, spreadAngle = 6f, range = 20f,
        fireRate = 1f, automatic = false, magazineSize = 6, maxReserve = 42, startReserve = 12, reloadTime = 2f,
        recoilPitch = 6f, recoilYaw = 1.5f, shake = 0.7f, viewKick = 1.8f,
    };

    // Alcance "largo": 100 m. Automático a 9 disparos por segundo.
    public static WeaponData Rifle() => new WeaponData
    {
        type = WeaponType.Rifle, damage = 35f, pellets = 1, spreadAngle = 0.7f, range = 100f,
        fireRate = 9f, automatic = true, magazineSize = 30, maxReserve = 210, startReserve = 60, reloadTime = 1.8f,
        recoilPitch = 0.6f, recoilYaw = 0.35f, shake = 0.15f, viewKick = 0.5f,
    };

    public static WeaponData For(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Escopeta: return Escopeta();
            case WeaponType.Rifle: return Rifle();
            default: return Pistola();
        }
    }
}
