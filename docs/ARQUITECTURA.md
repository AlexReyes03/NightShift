# Arquitectura de Night Shift

Documentación técnica de la versión de la rama `dev-mejoras` (tutorial + 3 niveles + jefe). Las rutas son relativas a `NightShift/`.

- **Motor**: Unity 6000.0.77f1. Render pipeline **Built-in**, sin post-procesado (el GDD v1.1 decía URP; la v1.2 y la v1.3 ya están corregidas).
- **Plataforma**: PC Standalone (Windows / macOS), teclado y ratón o control.
- **Paquetes usados por el código**: Input System 1.19 (lectura directa de `Keyboard.current`, `Mouse.current` y `Gamepad.current`, casi toda en `GameInput`, sin `.inputactions`), AI Navigation 2.0 (`NavMeshSurface`, `NavMeshAgent`, `NavMeshObstacle`), TextMeshPro / uGUI. También están Cinemachine, Splines, Timeline y Recorder (heredados de la versión original).
- **Idea general**: cada sistema es un `MonoBehaviour` pequeño; se comunican por un **bus de eventos estático** (`GameEvents`) y unos pocos singletons (`Instance`). Las escenas no se arman a mano: las **herramientas de editor** del menú *NightShift* las generan y conectan.

---

## 1. Escenas y orden de build

`ProjectSettings/EditorBuildSettings.asset`:

| # | Escena | Qué es | Sistemas principales |
|---|---|---|---|
| 0 | `Assets/Scenes/Nivel_Title.unity` | Menú principal | `Menu_Title`, `Options_Panel`, `Title_Background`, `NewGameDialog`, `MusicManager` |
| 1 | `Assets/Scenes/Nivel_Start.unity` | Tutorial (cuarto de seguridad) | `Player` sin daño, solo pistola (`WeaponManager.isMenu`), `Menu_Ready`, `Menu_Start`, `HUD_Hint` |
| 2 | `Assets/Scenes/Nivel_Game.unity` | Nivel 1 · Calle Valle Gris | barricada (`Object_Hitbox`), oleadas, resistencia 120 s, llaves, escopeta, salida |
| 3 | `Assets/Scenes/Nivel_2.unity` | Nivel 2 · Distrito Central | rifle, 3 `Generator`, `Keycard` roja, `Door` roja, cerca perimetral, salida sobre el puente |
| 4 | `Assets/Scenes/Nivel_3.unity` | Nivel 3 · Laboratorio Helix | tanques, `BossController`, `ExplosiveBarrel`, `BossPillar` |

`SaveSystem.LevelScenes = { "Nivel_Game", "Nivel_2", "Nivel_3" }` define el orden de los niveles guardables (el tutorial no cuenta). Las escenas de `Models/*/Scenes` son demos de Synty; `Demo_City_Standard` es la base de los niveles 2 y 3.

## 2. Flujo del juego

```
Nivel_Title (Menu_Title)
 ├─ CONTINUAR (solo si SaveSystem.HasProgress) → ApplySavedDifficulty → carga SaveSystem.ContinueScene
 ├─ NUEVA PARTIDA → NewGameDialog (Fácil/Normal/Difícil; avisa si borra progreso)
 │                  → SaveSystem.NewGame(modo) → Nivel_Start
 ├─ OPCIONES (Options_Panel → GameSettings / PlayerPrefs) · CRÉDITOS · SALIR
 │
Nivel_Start (tutorial)
 └─ 6 disparos al Target "Ready" (Menu_Ready) → aparece la puerta "Start"
    └─ disparo a "Start" (Menu_Start) → anim Anim_Sphere_End → 3.5 s → Nivel_Game
 │
Nivel_Game / Nivel_2 / Nivel_3  (LevelDirector ejecuta los ObjectiveStep en orden)
 ├─ Start: aplica armas guardadas, MarkLevelReached, checkpoint "inicio", radio de introducción
 ├─ Checkpoint (trigger) → CheckpointSystem.Capture → "CHECKPOINT ALCANZADO"
 ├─ Vida = 0 → PlayerDied → EndGameController (1.5 s) → pantalla HAS MUERTO
 │     ├─ REINTENTAR DESDE CHECKPOINT → LevelDirector.RetryFromCheckpoint (sin recargar escena) → PlayerRespawned
 │     ├─ REINICIAR NIVEL → recarga la escena
 │     └─ MENÚ PRINCIPAL → Nivel_Title
 └─ último paso cumplido → CompleteLevel → SaveSystem.CompleteLevel → LevelCompleted
       ├─ niveles 1 y 2: NIVEL COMPLETADO (estadísticas) → CONTINUAR (siguiente nivel) / MENÚ
       └─ nivel 3: HAS SOBREVIVIDO (totales de toda la partida) → MENÚ

En cualquier nivel: Esc → Pause_Menu (Continuar · Reiniciar nivel · Opciones · Menú principal · Salir)
```

Pasos de objetivo de cada nivel (los define `FlowSetup.LevelPreset`):

| Nivel | Pasos (`StepKind`) | Oleadas (`WaveDefinition`) |
|---|---|---|
| 1 | `SobrevivirOleadas` (2) → `Resistir` 120 s (al terminar, `Object_Hitbox.OpenPassage`) → `Recolectar llaves_auto` → `Recolectar arma_escopeta` → `LlegarA` salida | Oleada 1: 4–5 caminantes (1.5 s) · Oleada 2: 5–6 caminantes (1.2 s) · Resistencia (endless): 3–4 caminantes + 2 corredores (1.0 s) |
| 2 | `Recolectar arma_rifle` → `Recolectar generador ×3` (cada uno inicia su oleada) → `Recolectar tarjeta_roja` → `Recolectar puerta_roja` → `LlegarA` puente | Generador 1: 6–8 cam. + 2–3 corr. · Generador 2: 6–7 + 3–4 · Generador 3: 6–7 + 4–5 |
| 3 | `SobrevivirOleadas` (2) → `DerrotarJefe` | Laboratorios: 7–9 cam. + 4–6 corr. + 1 tanque · Contención: 6–8 cam. + 5–7 corr. + 2 tanques |

## 3. Bus de eventos (`Scripts/Core/GameEvents.cs`)

Clase estática con `event Action<...>`. Quien produce llama `GameEvents.RaiseX(...)`; quien escucha se suscribe en `OnEnable` y se desuscribe en `OnDisable` (o en `Start`/`OnDestroy` en `GameSfx`). `Clear()` se ejecuta una vez al entrar a Play (`[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`), para no arrastrar suscriptores entre sesiones del editor. También define `enum WeaponType { Pistola, Escopeta, Rifle }` y `enum ZombieType { Caminante, Corredor, Tanque, Jefe }`.

| Evento | Parámetros | Lo lanza | Lo escuchan |
|---|---|---|---|
| `HealthChanged` | vida, máx. | PlayerHealth, CheckpointSystem | GameHUD |
| `ArmorChanged` | armadura, máx. | PlayerHealth, CheckpointSystem | GameHUD |
| `PlayerDamaged` | posición del atacante, daño | PlayerHealth | GameHUD (indicador), CameraRecoil (sacudida), GameSfx |
| `PlayerDied` | — | PlayerHealth | EndGameController, GameStats, BossController, CrosshairSpread, MusicManager, GameSfx |
| `PlayerRespawned` | — | EndGameController (al reintentar) | GameHUD, MusicManager, ViewmodelCamera |
| `AmmoChanged` | arma, cargador, reserva | WeaponManager | GameHUD |
| `WeaponChanged` | arma | WeaponManager | GameHUD |
| `ReloadStateChanged` | arma, recargando | WeaponManager | GameHUD, GameSfx |
| `ShotFired` | arma | Weapon | GameStats, CrosshairSpread, GameSfx |
| `ShotHit` | ¿cabeza? | Weapon | GameHUD (hitmarker), GameStats, GameSfx |
| `WeaponUnlocked` | — | WeaponManager | (nadie por ahora) |
| `DryFire` | arma | WeaponManager | GameSfx |
| `MeleeSwung` | ¿golpeó? | MeleeAttack | GameSfx |
| `ZombieKilled` | tipo, ¿cabeza? | Zombie_Controller, BossController | GameStats |
| `ChasingCountChanged` | n.º de perseguidores | Zombie_Controller | MusicManager |
| `ZombieAlerted` | tipo, posición | Zombie_Controller, BossController | GameSfx |
| `ZombieAttacked` | tipo, posición | Zombie_Controller, BossController | GameSfx |
| `WaveStarted` | oleada, total | Zombies_Manager | GameHUD, GameSfx |
| `ObjectiveChanged` | texto | LevelDirector | GameHUD, GameSfx |
| `ObjectiveEvent` | id | Generator, KeyItem, Door, WeaponPickup, ObjectivePickup, ExitZone, Object_Hitbox, BossController, LevelDirector | LevelDirector (cuenta), GameSfx |
| `InteractPrompt` | texto o null | PlayerInteractor | GameHUD |
| `RadioMessage` | quién, texto | LevelDirector, Zombies_Manager, Object_Hitbox, BossArenaTrigger, BossController | GameHUD (HudRadio), GameSfx |
| `GameEnded` | ¿victoria? | EndGameController | MusicManager, CrosshairSpread, GameHUD, ViewmodelCamera |
| `BossHealthChanged` | 0–1, fase (< 0 = ocultar) | BossController | GameHUD, MusicManager |
| `PickupCollected` | tipo | Pickup, KeyItem, WeaponPickup, ObjectivePickup | GameSfx |
| `Interacted` | id | Door, Generator | GameSfx |
| `CheckpointReached` | id | LevelDirector | GameHUD, GameSfx |

Ids de `ObjectiveEvent` en uso: `generador`, `tarjeta_roja`, `puerta_roja`, `llaves_auto`, `arma_escopeta`/`arma_rifle`, `salida`, `barricada_caida`, `jefe_inicio`, `jefe_derrotado`.

Además del bus hay eventos C# normales: `Zombies_Manager.WaveCleared(int)` y `LevelDirector.LevelCompleted`.

## 4. Sistemas

### 4.1 Jugador (`FPS_PlayerController`, `Player/*`, `GameSettings`, `Options_Panel`)

Jerarquía generada por `CombatSetup`/`PlayerSetup`:

```
Player   CharacterController · FPS_PlayerController · WeaponManager · MeleeAttack · ImpactEffects
         PlayerHealth · PlayerDeathCamera · PlayerInventory · PlayerInteractor · PlayerFootsteps
└─ Main Camera (1.7 m, near clip 0.05, sin la capa Gun)  CameraRecoil
   ├─ Camara_Arma              Camera (solo capa Gun, near clip 0.02) · ViewmodelCamera
   ├─ Revolver_FPS (pistola)   Weapon · WeaponViewmodel · MuzzleFlash · Revolver_Controller (capa Gun)
   ├─ Escopeta / Rifle         Weapon · WeaponViewmodel · MuzzleFlash (capa Gun; ocultos hasta recogerlos)
   └─ Esfera_Invertida         fundido a negro entre escenas
```

| Script | Qué hace | API / valores |
|---|---|---|
| `FPS_PlayerController` | Movimiento con `CharacterController.Move(move * Time.deltaTime)`, gravedad propia, salto `v = √(2·g·h)`, mirada con el ratón (yaw en el cuerpo, pitch en la cámara), head bob, zoom del rifle. Convierte el FOV horizontal del GDD a vertical. | `walkSpeed 6`, `sprintSpeed 9` (no hacia atrás), `jumpHeight 1`, `gravity −19.6`, pitch ±85°, FOV 90° / zoom 75°. `static bool InputEnabled`, `static LockCursor(bool)`, `LookAt(Vector3)`, `IsMoving/IsSprinting/IsAiming` |
| `CameraRecoil` | Calcula una rotación extra (`Offset`) que el controlador suma a la mirada: retroceso que regresa solo y sacudida con ruido Perlin; suavizado exponencial independiente de los FPS. | `AddRecoil(pitch, yaw, shake)`, `static ShakeCamera(amount)`; escucha `PlayerDamaged` |
| `PlayerHealth` | Vida 100, armadura 50 que absorbe el 50 % del golpe. Sin regeneración. Al morir: `InputEnabled = false`, cae la cámara, `PlayerDied` una sola vez. | `TakeDamage(amount, source)`, `Heal`, `AddArmor` (devuelven `false` si ya está al máximo), `Restore(health, armor)`, `damageEnabled` (falso en el tutorial) |
| `PlayerDeathCamera` | Corrutina con tiempo sin escala que baja y ladea la cámara. | `Play()`, `ResetPose()` |
| `PlayerInteractor` | `RaycastNonAlloc` de 2.5 m desde la cámara; busca un `Interactable` en el collider o sus padres; un sólido delante lo tapa. Muestra el texto por `InteractPrompt` y con **E** llama `Interact`. | `range 2.5` |
| `PlayerInventory` | `HashSet<string>` de llaves (`roja`, `llaves_auto`). | `HasKey`, `AddKey`, `GetKeys/SetKeys` |
| `GameSettings` | Opciones en **PlayerPrefs**: sensibilidad (0.2–3), invertir Y, head bob, volumen general (`AudioListener.volume`), música, efectos, pantalla completa, calidad Baja/Media/Alta (→ primer, central y último nivel de `QualitySettings`). Se aplican antes de cargar la primera escena. | propiedades estáticas con `Clamp` |
| `GameInput` | Lectura única de teclado, ratón y control: movimiento, mirada, botones y pausa. La palanca es una velocidad (200°/s y 130°/s con sensibilidad 1, curva cuadrática, 60 % con zoom) y por eso usa `deltaTime`, a diferencia del ratón. `IgnoreButtonsThisFrame` evita que la A o la B que cierran la pausa también salten o golpeen. Las teclas 1/2/3 siguen en `WeaponManager`. | `Move`, `StickLook`, `Jump`, `FireHeld`, `FormatPrompt`, `UsingGamepad` |
| `GamepadMenus` | Objeto que sobrevive entre escenas. Detecta el último dispositivo usado y, con control en un menú, activa la navegación de los botones (en las escenas está apagada), resalta la selección y la mantiene dentro de un diálogo abierto. También cambia los textos que explican los controles. | `ModalRoot` |
| `Options_Panel` | Panel de opciones del menú y de la pausa; bandera `loading` para no escribir al poblar los controles. | `OnSensitivity`, `OnVolume`, `NextQuality`, ... |

### 4.2 Armas y combate (`Scripts/Weapons/*`, `Zombie_Hitbox`)

| Script | Qué hace | API / valores |
|---|---|---|
| `WeaponData` | Datos serializables de cada arma; fábricas con los valores del GDD §5. | Pistola 15 daño, 3/s, 15+1, reserva 105, 50 m, recarga 1.2 s · Escopeta 12×8 perdigones, 6°, 1/s, 6+1, 42, 20 m, 2.0 s · Rifle 35, 9/s auto, 30+1, 210, 100 m, 1.8 s |
| `ViewmodelCamera` | Segunda cámara que dibuja solo el arma encima de todo, para que no atraviese paredes. Copia el FOV de la principal (zoom del rifle) y se apaga en las pantallas de fin. | Escucha `GameEnded` y `PlayerRespawned` |
| `Weapon` | Munición (cargador + recámara) y disparo: uno o varios `Raycast` desde el centro de la cámara con dispersión en cono; ignora al jugador y la barricada; aplica daño con `HitResolver`; lanza `ShotFired` / `ShotHit`. | `Fire(aim, isMenu, impacts)`, `CanReload`, `FinishReload`, `AddReserve`, `SetAmmo` |
| `WeaponManager` | Lee el input (clic, R, 1/2/3, rueda), decide cuándo disparar, recarga (corrutina) y cambio de arma (corrutina 0.5 s: baja/sube). Gatillo en vacío → `DryFire` + recarga automática. Cambiar de arma cancela la recarga. | `Instance`, `PullTrigger`, `TryReload`, `SwitchTo`, `Unlock(type, equip)`, `AddAmmo(type, n)`, `GetState/SetState` (struct `State` para checkpoints y guardado) |
| `HitResolver` | Reglas de daño en un solo lugar: zombies → crítico ×2 a la cabeza (divide entre el `multiplier` 1.5 del prefab para que el resultado sea exacto), otros `IDamageable` (jefe, barriles) reciben el daño base. Sangre o humo. Activa los objetivos del tutorial. | `Apply(col, point, normal, damage, fx, canHeadshot)`, `TriggerMenuTarget` |
| `MeleeAttack` | Tecla **V**: `OverlapSphereNonAlloc` de 1.5 m, filtro por cono de 100°, 40 de daño una vez por enemigo, empuje (`Zombie_Controller.Knockback`). Funciona durante recarga/cambio. | `damage 40`, `cooldown 0.8`, `Swing()` |
| `WeaponViewmodel` | Animación por código del arma en mano: bajar/subir, retroceso visual, culatazo. | `SetLowered`, `PlayShot`, `PlayMelee` |
| `MuzzleFlash`, `ImpactEffects` | Flash de boca; pool de 10 partículas de sangre y 10 de humo reutilizadas en orden. | `Flash()`, `PlayBlood/PlaySmoke` |
| `Zombie_Hitbox` | Collider de una parte del cuerpo; multiplica y reenvía el daño al `Zombie_Controller`. | `multiplier`, `IsHead` |
| `IDamageable` | Interfaz `TakeDamage(amount, hitPoint, hitNormal)`: `Zombie_Hitbox`, `BossHitbox`, `BossController`, `ExplosiveBarrel`, `Object_Hitbox`, `PlayerHealth`. `Zombie_Controller` recibe el daño por su hitbox. | |
| `FPS_Weapon`, `Revolver_Controller` | Heredados de la versión original. Ya no tienen lógica de disparo; `Revolver_Controller.PullTrigger()` delega a `WeaponManager` (lo usa la prueba automática). | |

### 4.3 Enemigos e IA (`Zombie_Controller`, `Zombies_Manager`, `Object_Hitbox`)

**`Zombie_Controller`** — `NavMeshAgent` + máquina de estados `enum State { Idle, Siege, Chase, Attack, Search, Charge, Dead }` con `switch` en `TickAI()`, que corre cada 0.2 s (1 s si está a más de 40 m; además apaga el `Animator` si no se ve).

| Tipo | Vida | Velocidad | Daño | Alcance | Particularidad |
|---|---|---|---|---|---|
| Caminante | 60 | 2 m/s | 10 | 1.5 m | 20 % de soltar munición de pistola |
| Corredor | 35 | 6 m/s | 15 | 1.5 m | zigzag lateral cada 0.5 s; escala 0.95, ojos verdes |
| Tanque | 400 | 1.8 m/s | 35 | 2 m | nunca pierde al jugador; embiste a 6–10 m en línea recta (×4 velocidad, cada 6 s); escala 1.3, tinte rojo; prioridad de evasión 10; suelta botiquín |

- Detección (`WantsPlayer`): los zombies de oleada tienen al jugador como `target`, así que `ForcedOnPlayer` los manda por él a cualquier distancia. La regla de radio 15 m **y** camino completo por el NavMesh (`CalculatePath`, máximo 2 veces por segundo) aplica en un zombie sin `target` y en `UpdateSearch`.
- Recibir daño lo "provoca" (`provoked`): ya no lo pierde. El Tanque nunca lo pierde. `Provoke` no interrumpe Chase, Attack ni Charge.
- Pierde al jugador a más de 25 m o sin camino durante 5 s → `Search` (última posición conocida, espera 3 s, con límite de 10 s para llegar) → `Idle`. Si su `target` es el jugador, en el siguiente tick reanuda la persecución.
- `Attack`: el daño llega `hitDelay` (0.8 s) después del trigger de animación y solo si el jugador sigue a alcance + 0.5 m (corrutina `HitPlayerAfterDelay`).
- Animator: `Speed` decide entre quieto, caminar y correr (a caminar sobre 0.1, a correr sobre 4.2 y de regreso bajo 3.8) y `MoveSpeed` ajusta la velocidad del clip para no patinar (`ZombieAnimatorSetup`, `SetLocomotion`). El jefe entra por `CrossFade` a `Boss_Embestida`, `Boss_Aturdido` y `Boss_Golpe`.
- `Siege` (Nivel 1): mientras `Object_Hitbox.BarricadeStanding`, va a su `Marker_Target_*` y golpea la barricada; cuando cae, todos van por el jugador.
- Vida y daño se multiplican por `Difficulty`. Aspecto por tipo con `MaterialPropertyBlock` (sin crear materiales).
- API: `Configure(ZombieType)`, `TakeDamage(..., headshot)`, `Knockback(dir, force)`, `ResetZombie()`, `End_Die()`, `static Kills`.

**`Zombies_Manager`** — oleadas y **object pooling**: `Stack<Zombie_Controller>` de inactivos, se instancian al cargar el nivel (`PrewarmPool`) hasta `maxActive = 20` y se reciclan 3 s después de morir (`RecycleZombie`). Elige al azar entre los 3 spawners más cercanos al jugador que estén a ≥ 20 m; si no hay, entre los cercanos fuera de su vista (≥ 6 m); si tampoco, el más lejano. `RelocateTrapped` regresa a un punto de aparición al zombie que lleva 20 s sin moverse ni poder atacar (`Zombie_Controller.CheckTrapped`). `UpdateEmergencyAmmo` crea una caja de pistola cerca del jugador si hay zombies vivos y le quedan menos de 6 balas en total, una a la vez y cada 25 s como máximo. Estados de oleada `NotStarted / Running / Cleared`: una oleada agotada no se repite. Oleadas `endless` reponen zombies hasta `StopEndlessWave`. API: `StartWave(i)`, `IsWaveCleared/Running`, `AliveCount`, `AliveInWave`, `SpawnAt(type, pos)` (lo usa el jefe), `GetClearedWaves`, `ResetForCheckpoint`, `End_Fail`, `PlayExtractionEffects`.

**`Object_Hitbox`** (barricada del Nivel 1) — no se puede cruzar mientras resiste (collider de 2.5 m y `KeepPlayerBehind` de respaldo); vida 300 (valor guardado en `Nivel_Game.unity`; el default del script es 100), 2 de daño por golpe × `Difficulty.EnemyDamageMultiplier`, máximo un golpe por zombie cada 2.5 s. El golpe lo aplica `Zombie_Controller` con `StrikeFrom`, a 0.5 s de iniciar la animación; el choque del collider `Zombie_Hit` comparte ese mismo límite y no suma otro golpe. Al caer ya no es derrota: se oculta (renderers, colliders, `NavMeshObstacle`), lanza `ObjectiveEvent("barricada_caida")` y radio. `Restore(health)` la levanta al reintentar desde checkpoint. `OpenPassage()` apaga sus colliders, obstáculo y barra al terminar la resistencia, para poder ir por las llaves. Las balas del jugador la ignoran.

### 4.4 Flujo, objetivos, checkpoints y guardado (`Scripts/Flow/*`, `Interaction/*`, `Pickups/*`)

| Script | Qué hace | API / valores |
|---|---|---|
| `LevelDirector` | Corrutina que ejecuta la lista de `ObjectiveStep` en orden (`SobrevivirOleadas`, `Resistir`, `Recolectar`, `LlegarA`, `DerrotarJefe`), actualiza el objetivo del HUD y manda la radio. Cuenta todos los `ObjectiveEvent` desde el inicio (recoger algo antes de tiempo no traba el nivel). Además de los `Marker_Checkpoint_*`, guarda un checkpoint automático al cumplir cada paso (`AutoCheckpoint`). | `Instance`, `CurrentStep`, `TimeRemaining`, `ReachCheckpoint(id)`, `RetryFromCheckpoint()`, `CountOf(id)`, `event LevelCompleted`, `IsFinalLevel` |
| `ObjectiveStep`, `WaveDefinition`/`WaveGroup` | Datos serializables de pasos y oleadas (tipo, mín–máx, intervalo, `endless`); la lista de aparición se mezcla con Fisher-Yates. | `Format(progress, total)`, `BuildSpawnList()` |
| `CheckpointSystem` | Estático, **en memoria**: `Snapshot` con escena, posición, giro, vida, armadura, armas (`WeaponManager.State`), oleadas agotadas, paso del objetivo y vida de la barricada. Al reintentar no se recarga la escena: el mundo (puertas, generadores, llaves) se conserva; se apaga el `CharacterController` para teletransportar; la vida vuelve a 100, la armadura es la del checkpoint, las armas recogidas después se conservan y, por arma, queda la mayor munición entre la guardada y la actual. | `Capture(id, step)`, `RestorePlayer()`, `Last`, `HasCheckpoint`, `Clear()` |
| `Checkpoint`, `ExitZone`, `PlayerZone` | Triggers (con respaldo por `bounds.Contains`) en `Marker_Checkpoint_*` y `Marker_Exit` (luz verde cuando es el objetivo). En el Nivel 2, la zona de salida cubre todo el ancho y alto del puente (`FlowSetup`). | |
| `SaveSystem` | Una ranura JSON en `Application.persistentDataPath/nightshift_save.json` (`JsonUtility`): nivel más alto, dificultad, armas al terminar el nivel y totales. Se guarda al entrar a un nivel y al completarlo; `try/catch` si el archivo falla. | `Data`, `HasProgress`, `ContinueScene`, `NextLevel`, `MarkLevelReached`, `CompleteLevel`, `NewGame(mode)` |
| `Difficulty` | Modo en PlayerPrefs (`ns_difficulty`). Fácil ×0.75 vida/daño enemigo, ×1.5 munición · Normal ×1 · Difícil ×1.25 vida, ×1.5 daño, ×0.75 munición. Lo aplican `Zombie_Controller` (vida y daño), `BossController` (vida y daño), `AcidPool` (daño) y `Pickup` (munición). Los barriles usan daño fijo. | `Current`, `EnemyHealthMultiplier`, `EnemyDamageMultiplier`, `AmmoMultiplier` |
| `GameStats` | Solo escucha eventos: tiempo, bajas, disparos, aciertos, headshots, muertes; precisión limitada a 1. | `Instance`, `Accuracy`, `FormatTime` |
| `EndGameController` | Decide derrota / victoria de nivel / victoria final; congela con `Time.timeScale = 0`, libera cursor y desactiva `Pause_Menu`. | `RetryFromCheckpoint`, `RestartLevel`, `ContinueToNextLevel`, `GoToMenu` |
| `Interactable` (abstracta) | Base de lo que se usa con E: `Prompt` y `Interact(PlayerInteractor)`. | |
| `Generator` | Se enciende una vez (luz roja → verde), `ObjectiveEvent("generador")`. Antes de tener el rifle muestra "Consigue el rifle primero" y no se activa. | |
| `Door` | Pide una tarjeta (`requiredKey`) y, en la reja roja, los 3 generadores encendidos ("Sin corriente (n/3 generadores)"); al abrir apaga su `NavMeshObstacle` (carve) y lanza `puerta_<color>`. | `Prompt` "Requiere tarjeta roja" |
| `KeyItem` → `Keycard`, `CarKeys` | Se recogen con E, guardan la llave en `PlayerInventory`, lanzan `tarjeta_roja` / `llaves_auto`. | |
| `WeaponPickup` | `WeaponManager.Unlock(type)` + `arma_<tipo>`. | |
| `Pickup` | Botiquín +25, chaleco +25, munición +24/+12/+60 (× dificultad) al tocarlo (trigger + Rigidbody cinemático). Si el recurso está al máximo **no se consume** y avisa. | `PickupKind` |
| `PickupFactory` | Crea lo que sueltan los zombies (dura 30 s). Si el zombie muere donde el jugador no llega, el objeto cae cerca del jugador. El punto debe estar a ras del suelo del jugador (`IsGroundLevel`, ±0.15 m, porque el NavMesh también cubre barriles y escombros) y libre al barrer el cuerpo del jugador. | `static Spawn(kind, ammoType, pos)`, `static PointNearPlayer(player)` |
| `ObjectivePickup` | Objeto de objetivo que se recoge al tocarlo (respaldo de `FlowSetup` si no hay otro objeto en `Marker_Keys`). | |

### 4.5 UI, HUD, menús y audio (`Scripts/UI/*`, `Menu_*`, `Pause_Menu`, `Scripts/Audio/*`)

| Script | Qué hace |
|---|---|
| `GameHUD` | HUD construido por código (`UIFactory`) dentro del canvas `Flow_HUD`. Vida (parpadea < 25), armadura (solo si > 0), arma y munición (rojo con cargador vacío, RECARGANDO), objetivo, oleada/vivos/bajas, temporizador de la resistencia o barra del jefe con fase, avisos (título del nivel, oleada, checkpoint), mensaje de interacción. Todo por eventos excepto temporizador, bajas y restantes (consultados en `Update`). Se oculta con `GameEnded`, vuelve con `PlayerRespawned`, e ignora `AmmoChanged` de un arma que no es la equipada. |
| `HudHitmarker`, `HudDamageIndicator`, `HudRadio`, `CrosshairSpread` | Hitmarker (×1.6 en headshot), viñeta roja hacia el atacante (0.5 s, producto punto por borde), radio con texto letra por letra y estática en cola, retícula que se abre al moverse/correr/disparar y se oculta en las pantallas de fin (al reintentar, su `Update` la vuelve a mostrar cuando el jugador ya está vivo). |
| `EndScreen`, `NewGameDialog`, `UIFactory` | Pantallas de fin (tiempo sin escala), diálogo de nueva partida con dificultad, y la "fábrica" de piezas de UI con los colores del GDD (#C0392B, #2ECC71). |
| `Menu_Title` | Menú principal: `NewGame`, `Continue`, `Play`, `ShowOptions/ShowCredits/ShowMain`, `Quit`. Esc regresa. |
| `Pause_Menu` | Esc: `Time.timeScale = 0`, `AudioListener.pause = true`, `InputEnabled = false`, cursor libre. `Resume`, `Restart`, `ShowOptions`, `GoToTitle`, `Quit`. En `OnDestroy` restaura `timeScale`. |
| `HUD_Hint`, `Menu_Ready`, `Menu_Start`, `Title_Background`, `FlickeringLight`, `Menu_Rotate` | Texto de ayuda, tutorial, fondo animado del menú, luces parpadeantes. |
| `MusicManager` | Singleton con `DontDestroyOnLoad`. Contextos Menú / Exploración / Combate (≥ 3 perseguidores; regresa con ≤ 1 durante 4 s) / Jefe (3 capas arrancadas con `PlayScheduled`, una más por fase) / Victoria / Derrota. Crossfade con dos `AudioSource`. Volumen × `GameSettings.MusicVolume`. En pausa baja al 40 %. `PlayerRespawned` la regresa a Exploración. |
| `GameSfx` | Efectos por eventos con pools de `AudioSource` 2D y 3D; volumen × `GameSettings.SfxVolume`. Detecta pausa por `AudioListener.pause`. `static PlayExplosion(pos)`. |
| `PlayerFootsteps`, `AmbientSoundscape`, `UIButtonSound` | Pasos por distancia recorrida y superficie (concreto/metal), sonidos 3D aleatorios alrededor del jugador, hover/confirmar/cancelar en botones (también en los creados por `UIFactory`). Volumen × `GameSettings.SfxVolume`. |

### 4.6 Jefe y peligros (`Scripts/Boss/*`, `Scripts/Hazards/*`)

**`BossController`** (Paciente Cero, modelo `Zombie_0` a escala ×2.5) — FSM propia `enum BossState { Dormido, Rugido, Persigue, CargaEmbestida, Embestida, Aturdido, PreparaGolpe, Recupera, Invoca, Muerto }` con `switch` en `Update`. Vida 4000 × dificultad (se fija en `Activate`); el rifle hace 315 de daño/s y con 1500 las fases apenas se veían.

| Fase | Vida | Mecánicas |
|---|---|---|
| 1 | 100–60 % | Embestida (rugido + luz roja 1 s, 40 de daño, 12 m/s, a 6–22 m con línea de visión, cada 6 s) y golpe de área (brazos arriba 0.8 s, 30 de daño a < 4 m) |
| 2 | 60–25 % | + invoca 6 corredores cada 20 s con `Zombies_Manager.SpawnAt`; embestida a 17 m/s |
| 3 | 25–0 % | + regenera 5 HP/s sin pasar del 25 %; cada 7 s marca la posición del jugador, 1 s de telegrafía y crea un `AcidPool` |

- Las fases solo avanzan, una por impacto. Si choca con un `BossPillar` durante la embestida → `Aturdido` 3 s. Los pilares son visibles (`Pilar_Visual`, creado por `BossSetup`).
- Daño recibido: `IDamageable.TakeDamage` o `BossHitbox` (cabeza ×2). `ApplyDamage(amount, headshot)` es el punto único de entrada: ignora el daño en `Rugido`, y si está `Dormido` solo lo despierta.
- Daño causado: `DamagePlayer` lo multiplica por `Difficulty.EnemyDamageMultiplier`.
- Muerte: mueren los corredores invocados, se borran los charcos, se apaga el daño al jugador, `BossDeathCinematic.Play` (cámara temporal 5 s, `InputEnabled = false`, sin cámara del arma ni Canvas), luego `ObjectiveEvent("jefe_derrotado")`.
- Reintento (`OnRetry`): limpia corredores y charcos, oculta la barra, regresa dormido a su lugar con la vida del inicio de su fase y rearma el trigger.
- `BossArenaTrigger`: lo despierta cuando el paso actual es `DerrotarJefe` y el jugador entra a 12 m (por distancia, sin física); `Rearm()` lo prepara otra vez. `BossTube`: brillo/latido de los tubos HX-9 como telegrafía.

**`ExplosiveBarrel`** — explota con cualquier daño: 100 en el centro a 50 % en el borde de 4 m (`Mathf.Lerp`), al jugador, zombies (con empuje) y jefe; reacción en cadena con 0.15 s de retraso; `AddExplosionForce` a rigidbodies; reaparece a los 40 s. **`AcidPool`** — 8 de daño/s × dificultad en ticks de 0.5 s, se encoge y desaparece a los 10 s.

### 4.7 Utilidades de prueba (`Scripts/Dev/*`)

Solo se activan con un argumento de línea de comandos; en un juego normal no hacen nada.

| Argumento | Script | Recorrido | Salida |
|---|---|---|---|
| `-nightshiftSmoke <carpeta>` | `NightShift_SmokeTest` | Título → tutorial (6 disparos a Ready + Start) → Nivel 1 (dispara a zombies) → pausa | capturas + `smoke_report.txt` |
| `-nightshiftFull <carpeta>` | `NightShift_FullRunTest` | Título → tutorial (sin los disparos) → Nivel 1 (incluye morir y reintentar desde checkpoint) → Nivel 2 → Nivel 3 con jefe y reintento contra él → victoria final → menú | capturas + `full_report.txt` |
| `-nightshiftFull <carpeta> -nightshiftRealtime` | `NightShift_FullRunTest` | La misma prueba a velocidad normal, para obtener un tiempo mínimo por nivel | Tiempos en el log |
| `-nightshiftPerf <carpeta>` | `NightShift_PerfTest` | Mide FPS en los 3 niveles con todas las oleadas, sin VSync | `perf_report.txt` |
| `-nightshiftTrappedTest <carpeta>` | `NightShift_TrappedTest` | En el Nivel 2, jugador sin balas junto a un edificio y zombie sin camino: comprueba que el zombie recupera la ruta y llega, y dónde cae la caja de emergencia | `trapped_report.txt` |
| `-nightshiftRampTest <carpeta>` | `NightShift_RampTest` | En las 2 rampas del Nivel 3, jugador a media subida y zombie al pie: cuenta cuadros sobre y debajo de la rampa | `ramp_report.txt` |
| `-nightshiftGamepadTest <carpeta>` | `NightShift_GamepadTest` | Con un control virtual, comprueba cada acción del jugador, la navegación de menús y el regreso al teclado. No juzga la comodidad al apuntar | `gamepad_report.txt` y capturas |
| `-padBridge` | `NightShift_PadBridge` | No es una prueba: recibe por UDP (puerto local 47777) el control que lee `tools/control_mac/puente_control.py` y lo presenta como un `Gamepad`. En el editor está siempre activo. Hace falta porque macOS no reconoce el modo XInput | — |
| `-nightshiftPoses <carpeta>` | `NightShift_PoseTest` | Dibuja 5 estados de animación en 8 cuadros con el Animator real. Cambia el guardado | `poses.png` |
| `-nightshiftBot <carpeta> -nightshiftBotDifficulty Facil\|Normal\|Dificil -nightshiftBotSeed n` | `NightShift_BotPlay` | Juega la campaña desde el título con teclado y ratón virtuales (`InputSystem.QueueStateEvent`): sin atajos, con el daño real, y registra muertes, munición, armas y jefe. No sustituye a personas: no mide comodidad, orientación ni diversión | capturas, `bot_log.txt`, `bot_report.txt` |

Ambas cuentan los `Error`/`Exception` del log y cierran con código 0 si no hubo ninguno. Empiezan con `Menu_Title.Play()`, que llama `SaveSystem.NewGame`: **borran el guardado** de esa máquina.

En el editor, `NightShiftVerify.CheckRamps` comprueba que las rampas de los Niveles 2 y 3 tengan NavMesh encima y no debajo, y `LevelPolishSetup.RebakeNivel3` vuelve a generar el NavMesh del Nivel 3.

La prueba completa camina con `CharacterController.Move` siguiendo el NavMesh (`WalkTo`), con colisiones reales: si no llega, lo registra como falla y solo entonces se teletransporta. Dispara y recarga cada arma recogida (`ExerciseWeapon`) y falla si la reja del Nivel 2 se puede rodear (`CheckGateBlocks`). Sus límites: no apunta, mata zombies y baja la vida del jefe llamando a sus métodos, mantiene vivo al jugador, acelera las oleadas ×4 y llama a los métodos de los menús sin pulsar botones.

```bash
Builds/NightShift.app/Contents/MacOS/NightShift -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -nightshiftFull /tmp/ns_full
```

## 5. Herramientas de editor (menú *NightShift*)

Todas son idempotentes (se pueden volver a correr). Las de `Setup/` no tienen menú: las llama el conversor por escena.

| Script | Menú | Qué hace |
|---|---|---|
| `NightShiftLevelBuilder` | *Levels → Build Nivel 2 (Distrito Central)* / *Build Nivel 3 (Laboratorio Helix)* | **Borra y vuelve a crear** la escena copiando `Demo_City_Standard`, quita lo que está fuera de la zona jugable, la pone de noche (cielo, luna, niebla, luces de objetivos), agrega colliders y muros invisibles, hornea el NavMesh, coloca el `Player` (prefab `Player_FPS`) y los `Marker_*` ajustados a puntos alcanzables, y la agrega a Build Settings. |
| | *Levels → Add Markers Nivel 1* | Agrega los `Marker_*` a `Nivel_Game` (spawns y targets a partir del `Zombies_Manager` existente, llaves, escopeta, salida, checkpoints, objetos). |
| `NightShiftFPSConverter` | *Convert Scenes To First Person* | Convierte `Nivel_Start` y `Nivel_Game` de VR a primera persona (si ya están convertidas solo limpia y pule) y aplica `Polish` a todas: HUD de pausa, `CombatSetup`, `PlayerSetup`, `FlowSetup`, `AudioSetup`, `BossSetup`. Crea `Nivel_Title` solo si no existe. |
| `Setup/CombatSetup` | (conversor) | Cámara 1.7 m, `CameraRecoil`, valores del controlador; pistola = revólver; escopeta y rifle Synty en la cámara (no en el tutorial); `Camara_Arma` y capa `Gun`; `farClipPlane` de 250 m; `WeaponManager`, `MeleeAttack`, `ImpactEffects`. |
| `Setup/PlayerSetup` | (conversor) | `PlayerHealth`, `PlayerDeathCamera`, `PlayerInventory`, `PlayerInteractor`; crea objetos en cada marcador; en el Nivel 2, reja de 15 m y cerca perimetral (`MakePerimeterFence`); `PickupFactory`; conecta la barricada. |
| `Setup/FlowSetup` | (conversor) | `Zombies_Manager` con las oleadas del nivel, `LevelDirector` con sus pasos y radio, `GameStats`, `EndGameController`, checkpoints, salida y canvas `Flow_HUD` con `GameHUD` + `EndScreen`. |
| `Setup/AudioSetup` | *Apply Audio To Title* (y conversor) | Importadores de audio, `MusicManager`, `GameSfx`, `AmbientSoundscape`, `PlayerFootsteps`, `UIButtonSound` en todos los botones. |
| `Setup/BossSetup` | (conversor, solo `Nivel_3`) | Arena del jefe bajo `Boss_Arena`: jefe dormido + `BossArenaTrigger`, hitboxes del jefe, tubos, charco de ácido plantilla, barriles y pilares visibles. |
| `Setup/ZombieAnimatorSetup` | *Night Shift → Aplicar animaciones de zombie y jefe* y conversor | Ajusta `AC_Zombie_1.controller`: transiciones de 0.2 s, regreso a quieto, etiqueta `Attack`, parámetro `MoveSpeed`, estado de carrera y estados del jefe. Genera `Anim_Zombie_Run` y `Anim_Boss_Embestida` a partir de `Walking_2`. |
| `Setup/LevelOptimizeSetup` | (solo batch, `Apply`) | Niveles 2 y 3: cambia `MeshCollider` de utilería pequeña por un `BoxCollider` orientado y une luces direccionales duplicadas. Conserva rampas, barreras, escombros y lo caminable: no simplifica si la caja cubre NavMesh. |
| `NightShiftUIBuilder` | *Capture Menu Background* / *Build Title Scene* | Foto del escenario para el fondo del menú; construye `Nivel_Title` (menú, opciones, créditos); `CreateGameplayHUD()` arma la mira y la pausa. |
| `NightShiftVerify` | *Verify Project* / *Build Player (PC)*; `CheckReachability`, `ReachMap` y `ViewmodelShots` por `-executeMethod` | Pone el target en PC, busca scripts faltantes y captura cada escena; calcula caminos de NavMesh desde el jugador a cada marcador importante; compila a `Builds/`. **Cuidado:** el atributo del menú *Check Reachability* quedó sobre `RebakeNivel2`, así que ese menú vuelve a hornear y guarda el Nivel 2 en lugar de revisar el alcance. Para revisar el alcance usa `-executeMethod NightShiftVerify.CheckReachability`. |
| `Setup/LevelPolishSetup` | (solo batch, `ApplyAll`) | Acabado de los 3 niveles bajo la raíz `Acabado`: auto de escape y tarima (N1), azoteas y andamios con rampa, cerca perimetral visible, luces de ruta (N2), despeje de la arena (N3), colliders de troncos y postes, puntos de aparición revisados y nuevo horneado del NavMesh. |
| `NightShiftLevelPreview` | (solo batch) | Vista aérea de una escena para diseñar niveles. |

### Orden para regenerar todo

1. *NightShift → Levels → Build Nivel 2 (Distrito Central)*
2. *NightShift → Levels → Build Nivel 3 (Laboratorio Helix)*
3. *NightShift → Levels → Add Markers Nivel 1*
4. *NightShift → Convert Scenes To First Person*
5. *NightShift → Build Title Scene* (opcional antes: *Capture Menu Background*)
6. *NightShift → Apply Audio To Title*
7. *NightShift → Verify Project*, `-executeMethod NightShiftVerify.CheckReachability` y *Build Player (PC)*

Los pasos 1–2 recrean `Nivel_2`/`Nivel_3` desde cero: cualquier cambio hecho a mano en esas escenas (por ejemplo, la iluminación horneada) se pierde y hay que volver a hacerlo.

## 6. Marcadores (`Marker_*`)

Objetos vacíos bajo una raíz de marcadores en cada nivel. Los coloca `NightShiftLevelBuilder` y los consumen los `Setup`. El nombre define el comportamiento:

| Prefijo | Lo usa | Crea |
|---|---|---|
| `Marker_Spawn_N` | FlowSetup | punto de aparición del `Zombies_Manager` |
| `Marker_Target_N` | FlowSetup | punto de la barricada (Nivel 1) |
| `Marker_Checkpoint_N` | FlowSetup | trigger `Checkpoint` (id = nombre del marcador) |
| `Marker_Exit` | FlowSetup | `ExitZone` con luz verde |
| `Marker_Keys` | PlayerSetup (FlowSetup de respaldo) | `CarKeys` |
| `Marker_Medkit_N` / `Marker_Armor_N` | PlayerSetup | `Pickup` botiquín / chaleco |
| `Marker_Ammo_<Arma>_N` | PlayerSetup | `Pickup` de munición (`Pistola`, `Escopeta`, `Rifle`) |
| `Marker_Weapon_<Arma>` | PlayerSetup | `WeaponPickup` |
| `Marker_Keycard_<Color>` / `Marker_Door_<Color>` | PlayerSetup | `Keycard` / `Door` con `NavMeshObstacle` (carve) |
| `Marker_Generator_N` | PlayerSetup | `Generator` |
| `Marker_Boss_Spawn`, `Marker_Pillar_N`, `Marker_Barrel_N` | BossSetup | jefe + trigger, `BossPillar`, `ExplosiveBarrel` |

## 7. Configuración del proyecto

- **Tags**: `Zombie_Hit` (mano del zombie), `Ready` y `Start` (tutorial), `Player`.
- **Capas**: `Gun` (arma en mano; solo la dibuja `Camara_Arma`).
- **NavMesh**: horneado por nivel con `NavMeshSurface` (lo hace el LevelBuilder en 2 y 3). Si se cambia la geometría, volver a hornear. El radio del agente es 0.45 m (`NavMeshAreas.asset`; el jugador mide 0.35 m). Los tres niveles están horneados con ese radio (`LevelPolishSetup.Rebake`).
- **Calidad**: 6 niveles (Very Low…Ultra); Opciones usa Baja = 0, Media = 3, Alta = 5.

## 8. Notas para el equipo

- No editar a mano lo que generan las herramientas (`Flow_Sistemas`, `Flow_HUD`, `Boss_Arena`, hijos de los marcadores): se reemplaza al regenerar. Cambiar valores en el `Setup` o en el `LevelPreset` correspondiente.
- La vida de la barricada (300) vive en la escena `Nivel_Game`, no en el código.
- `GameEvents` solo se limpia al entrar a Play; cada suscriptor debe desuscribirse en `OnDisable`/`OnDestroy`.
- El multiplicador de daño de dificultad se aplica a los zombies, al jefe y al ácido; los barriles usan su daño fijo.
- Al reintentar, la vida del jugador vuelve a 100 (`CheckpointSystem.RestorePlayer`), no al valor guardado en el `Snapshot`.
- **Sin comprobar todavía**: el `.exe` de Windows compiló pero no se ha ejecutado en Windows; los FPS solo se han medido en una Mac con M5 Pro y sin Profiler (ver DEFENSA); no hay prueba externa con jugadores; las duraciones de nivel del GDD no se han cronometrado en partida humana; el combate manual no se ha revisado de punta a punta con personas (el bot lo recorre con entrada simulada).
- `FPS_Weapon`, `Revolver_Controller.shotCooldown/laser`, `Zombies_Manager.txt_Time/txt_Message_1` son restos de la versión original que siguen referenciados por el conversor o la prueba corta.
- Scripts en UTF-8 (sin BOM, salvo `Zombie_Controller`).
