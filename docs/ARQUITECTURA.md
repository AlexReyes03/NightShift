# Arquitectura de NightShift

Documentación técnica de las partes principales del proyecto (`NightShift/`).

- **Motor**: Unity 6000.0.77f1, Universal Render Pipeline
- **Plataforma**: Android / Meta Quest (`com.UTEZ.NightShift`, Android mínimo API 24) con OpenXR y Oculus
- **Paquetes clave** (`Packages/manifest.json`): XR Interaction Toolkit (vía `com.unity.feature.vr`), Input System 1.19, AI Navigation 2.0 (NavMesh), Cinemachine 3.1, Splines, Timeline, TextMeshPro, Recorder

## Escenas

Ambas escenas están en *Build Settings* en este orden:

| # | Escena | Propósito |
|---|---|---|
| 0 | `Assets/Scenes/Nivel_Start.unity` | Menú / tutorial de disparo |
| 1 | `Assets/Scenes/Nivel_Game.unity` | Partida: defender la barricada 2 minutos |

Las demás escenas (`Models/PolygonApocalypse/Scenes`, `PolygonParticleFX/Scenes/Demo.unity`) son demos de los paquetes de assets y no forman parte del juego.

## Flujo del juego

```
Nivel_Start
  └─ Disparar objetivo "Ready" ×6   (Menu_Ready)
       └─ aparece objetivo "Start" + spline hacia la puerta
            └─ Disparar "Start"     (Menu_Start) → anim "Anim_Sphere_End" → 3.5 s
                 └─ Nivel_Game
                      ├─ Zombies_Manager: anim "Anim_Sphere_Start", temporizador 120 s, pool de 12 zombies
                      ├─ Zombies caminan hacia los targets (barricada) y la golpean
                      ├─ ¿Temporizador llega a 0? → EndMatch(): éxito, zombies mueren, barricada sin collider
                      └─ ¿Barricada a 0 de vida? → End_Fail(): fallo, zombies van al jugador
                           └─ GoToMenu(): 3 s + anim de esfera + 3.5 s → Nivel_Start
```

## Scripts (`Assets/Scripts/`)

### Jugador y armas

**`Revolver_Controller.cs`** — Arma principal. Requiere un `LineRenderer`.
- `PullTrigger()`: se conecta al evento *Activate* del XR Grab Interactable. Respeta `shotCooldown` (0.35 s); si se dispara antes, suena `sfx_Block`.
- `Shoot()`: animación `Anim_Revolver_Shoot`, sonido, y un **Raycast** desde `muzzleTransform`. Si golpea un `Zombie_Hitbox` → efecto de sangre + daño (`damage` = 35); si no → efecto de humo.
- Láser: en `Update()` dibuja la mira láser y mueve el punto `hitDot` al lugar de impacto.
- Efectos con *pool* de 2 partículas de sangre y 2 de humo (sin `Instantiate` en cada disparo).
- `isMenu = true` en el menú: permite activar los objetivos con tag `Ready` y `Start`.

**`HideHandOnGrab.cs`** — Oculta el modelo de la mano cuando el interactor agarra un objeto (el revólver) y la vuelve a mostrar al soltarlo.

### Zombies

**`Zombie_Controller.cs`** — IA de cada zombie (requiere `NavMeshAgent` y `Animator`).
- Estados: `Idle`, `Chase`, `Attack`, `Dead`.
- Espera 5 s al aparecer y luego ejecuta `TickAI()` 10 veces por segundo:
  - Dentro de `attackRange` (1.6) y con línea de visión → **Attack** (trigger `Attack`, cooldown 1.2 s).
  - Dentro de `sightRange` (15) y con línea de visión → **Chase** (`agent.SetDestination`).
  - Si no → **Idle**.
- Siempre gira hacia su `target`. Parámetros del Animator: `Speed` (float), `Attack`, `Die`, `Idle` (triggers).
- `TakeDamage()` resta vida (100 máx.); a 0 llama a `Die()`, que desactiva colliders y a los 3 s regresa al pool (`RecycleZombie`).
- `End_Die()`: muerte al final de la partida (sin regresar al pool).
- `ResetZombie()`: restaura vida, NavMeshAgent, colliders y Animator al reutilizarlo.

**`Zombie_Hitbox.cs`** — Va en los colliders de partes del cuerpo. Aplica `multiplier` al daño (ej. 2.5 cabeza, 1 torso) y lo reenvía a su `Zombie_Controller`.

**`Zombies_Manager.cs`** — Controla la partida en `Nivel_Game`.
- **Pool**: pre-instancia 12 zombies alternando los prefabs de `zombiePrefabs` (`Prefabs/Zombie_0…10`), y los activa uno a uno cada 0.5–1.2 s en un `spawnPoint` aleatorio.
- Asigna los `targets` de forma cíclica, para que los zombies se repartan alrededor de la barricada.
- Cuando un zombie muere se recicla y **reaparece inmediatamente**: siempre hay 12 zombies activos.
- Temporizador `matchDuration` (60 s por defecto en código; en `Nivel_Game` está configurado a **120 s**) mostrado en `txt_Time` como `m:ss`.
- `EndMatch()` (victoria) y `End_Fail()` (derrota) → `GoToMenu()`.

### Objetivos del jugador

**`Object_Hitbox.cs`** — La **barricada** que se debe defender (implementa `IDamageable`).
- Vida 100, con barra de vida (`Canvas_Vida.prefab`, un `Slider`).
- Recibe 15 de daño cada vez que choca con un collider con tag **`Zombie_Hit`** (el brazo/ataque del zombie).
- Al morir: llama a `zombies_Manager.End_Fail()`, instancia `destroyedPrefab`, se destruye y mueve todos los `targets` a la posición del jugador (los zombies ahora lo persiguen a él).

**`IDamageable.cs`** — Interfaz común `TakeDamage(amount, hitPoint, hitNormal)`, implementada por `Zombie_Hitbox` y `Object_Hitbox`.

### Menú y ambiente

| Script | Función |
|---|---|
| `Menu_Ready.cs` | Cuenta los disparos al objetivo *Ready*; al 6.º oculta el contenedor y activa *Start* y la spline hacia la puerta. |
| `Menu_Start.cs` | Desactiva el objetivo, reproduce `Anim_Sphere_End` y carga `Nivel_Game` tras 3.5 s. |
| `Menu_Rotate.cs` | Rotación continua y suave de un objeto del menú. |
| `FlickeringLight.cs` | Parpadeo aleatorio de una luz (ambiente de terror), con apagones ocasionales. |

La **esfera invertida** (`Models/Esfera_Invertida.fbx`, animaciones en `Animations/Sphere_Start`) rodea la cámara y sirve como fundido a negro entre escenas.

## Configuración del proyecto relevante

- **Tags**: `Zombie_Hit` (ataque del zombie), `Ready`, `Start` (objetivos del menú), `VideoCam`.
- **Layers**: `Zombie` (capa 6), además de las predeterminadas.
- **NavMesh**: los zombies necesitan un NavMesh horneado en `Nivel_Game`. Si cambian el escenario, vuelvan a hornearlo (*AI Navigation → NavMesh Surface → Bake*).
- **Input**: `Assets/InputSystem_Actions.inputactions` y los Starter Assets de XRI.

## Notas para el equipo

- Algunos scripts (`FlickeringLight`, `Menu_Rotate`, `Object_Hitbox`, `Revolver_Controller`, `Zombies_Manager`) guardan los acentos de los comentarios con una codificación antigua y se ven como `�`. Si los editan, guárdenlos en **UTF-8**.
- `Zombie_Controller.damage` (20) no se usa. El daño real a la barricada está fijo en `Object_Hitbox` (15 por golpe).
- `Zombies_Manager.poolSize` es privado (12). Para cambiar la dificultad hay que editarlo en código, o hacerlo `[SerializeField]`.
