# Arquitectura de NightShift

Documentación técnica de las partes principales del proyecto (`NightShift/`).

- **Motor**: Unity 6000.0.77f1, Universal Render Pipeline
- **Plataforma**: PC Standalone (macOS / Windows), teclado y ratón, en primera persona
- **Paquetes clave** (`Packages/manifest.json`): Input System 1.19 (lectura directa de `Keyboard.current` / `Mouse.current`), AI Navigation 2.0 (NavMesh), Cinemachine 3.1, Splines, Timeline, TextMeshPro, Recorder
- **Ya no se usan**: `com.unity.feature.vr`, XR Interaction Toolkit, OpenXR / Oculus, ni las carpetas `Assets/XR/`, `Assets/XRI/` y `Assets/Samples/` (Starter Assets de XRI). Se están eliminando del proyecto.

## Escenas

Las tres escenas están en *Build Settings* en este orden:

| # | Escena | Propósito |
|---|---|---|
| 0 | `Assets/Scenes/Nivel_Title.unity` | Menú principal con el estilo del juego (GDD §16 y §21): **Nueva partida**, **Opciones**, **Créditos**, **Salir** (`Menu_Title`). El logo de NightShift Studio aparece como casa desarrolladora. |
| 1 | `Assets/Scenes/Nivel_Start.unity` | Menú 3D / tutorial de disparo |
| 2 | `Assets/Scenes/Nivel_Game.unity` | Partida: defender la barricada 2 minutos |

Las demás escenas (`Models/PolygonApocalypse/Scenes`, `PolygonParticleFX/Scenes/Demo.unity`) son demos de los paquetes de assets y no forman parte del juego.

## Flujo del juego

```
Nivel_Title
  └─ NUEVA PARTIDA (Menu_Title.Play)   OPCIONES · CRÉDITOS · SALIR → Application.Quit()
       └─ Nivel_Start
            └─ Disparar objetivo "Ready" ×6   (Menu_Ready)
                 └─ aparece objetivo "Start" + spline hacia la puerta
                      └─ Disparar "Start"     (Menu_Start) → anim "Anim_Sphere_End" → 3.5 s
                           └─ Nivel_Game
                                ├─ Zombies_Manager: anim "Anim_Sphere_Start", temporizador 120 s, pool de 12 zombies
                                ├─ Zombies caminan hacia los targets (barricada) y la golpean
                                ├─ ¿Temporizador llega a 0? → EndMatch(): éxito, zombies mueren, barricada sin collider
                                └─ ¿Barricada a 0 de vida? → End_Fail(): fallo, zombies van al jugador
                                     └─ GoToMenu(): 3 s + anim de esfera + 3.5 s → Nivel_Start

En Nivel_Start y Nivel_Game: Esc → Pause_Menu (Reanudar / Menú principal → Nivel_Title / Salir)
```

## El jugador (`Player`)

En `Nivel_Start` y `Nivel_Game` el antiguo *XR Origin* se reemplazó por un objeto **`Player`**:

```
Player                 CharacterController + FPS_PlayerController + FPS_Weapon
└─ Main Camera         a 1.6 m de altura (cameraPivot, aimOrigin del revólver)
   ├─ Revólver         viewmodel pegado a la cámara (Revolver_Controller, láser apagado)
   └─ Esfera_Invertida fundido a negro entre escenas
HUD (Canvas en Screen Space)  mira (crosshair), tiempo, menú de pausa (Pause_Menu)
```

## Scripts (`Assets/Scripts/`)

### Jugador y armas

**`FPS_PlayerController.cs`** — Movimiento en primera persona (requiere `CharacterController`).
- **WASD / flechas** para caminar (`walkSpeed` 3.5), **Shift** para correr (`sprintSpeed` 6), **Espacio** para saltar (`jumpHeight` 1 m, `gravity` −19.6).
- **Ratón** para mirar: gira el cuerpo en Y y la cámara (`cameraPivot`) en X, limitado a ±80°. Sensibilidad `mouseSensitivity` (0.12 °/px).
- `static bool InputEnabled`: si es `false` se ignora el input (lo usa `Pause_Menu`). La gravedad sigue aplicándose.
- `static LockCursor(bool)`: bloquea y oculta el cursor (o lo libera). Se bloquea al iniciar la escena.

**`FPS_Weapon.cs`** — Con **clic izquierdo** llama a `Revolver_Controller.PullTrigger()`. Si no tiene asignado el revólver, lo busca en sus hijos. No dispara si `InputEnabled` es `false`.

**`Revolver_Controller.cs`** — Arma principal. Requiere un `LineRenderer`.
- `PullTrigger()`: lo llama `FPS_Weapon` (antes era el evento *Activate* del XR Grab Interactable). Respeta `shotCooldown` (0.35 s); si se dispara antes, suena `sfx_Block`.
- `Shoot()`: animación `Anim_Revolver_Shoot`, sonido, y un **Raycast**. Si `aimOrigin` está asignado (la cámara), el rayo sale del **centro de la pantalla**, así que el disparo pega donde está la mira; si no, sale de `muzzleTransform`. Si golpea un `Zombie_Hitbox` → efecto de sangre + daño (`damage` = 35); si no → efecto de humo.
- Láser: `laserEnabled` dibuja la mira láser y mueve `hitDot`; en primera persona está **apagado** (se usa la mira del HUD).
- Efectos con *pool* de 2 partículas de sangre y 2 de humo (sin `Instantiate` en cada disparo).
- `isMenu = true` en el menú: permite activar los objetivos con tag `Ready` y `Start`.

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
- `EndMatch()` (victoria) y `End_Fail()` (derrota) → `GoToMenu()` (regresa a `Nivel_Start`).

### Objetivos del jugador

**`Object_Hitbox.cs`** — La **barricada** que se debe defender (implementa `IDamageable`).
- Vida 100, con barra de vida (`Canvas_Vida.prefab`, un `Slider`).
- Recibe 15 de daño cada vez que choca con un collider con tag **`Zombie_Hit`** (el brazo/ataque del zombie).
- Al morir: llama a `zombies_Manager.End_Fail()`, instancia `destroyedPrefab`, se destruye y mueve todos los `targets` a la posición del jugador (los zombies ahora lo persiguen a él).

**`IDamageable.cs`** — Interfaz común `TakeDamage(amount, hitPoint, hitNormal)`, implementada por `Zombie_Hitbox` y `Object_Hitbox`.

### Menús, UI y ambiente

| Script | Función |
|---|---|
| `Menu_Title.cs` | Menú principal (`Nivel_Title`). Libera el cursor y restaura `timeScale`. `Play()` carga `firstScene` (`Nivel_Start`); `ShowOptions()` / `ShowCredits()` / `ShowMain()` cambian de panel (Esc regresa); `Quit()` cierra el juego. |
| `GameSettings.cs` | Opciones guardadas en **PlayerPrefs** (GDD §24): sensibilidad del ratón, invertir eje Y, volumen general, pantalla completa y calidad (Baja / Media / Alta). Se aplican al arrancar el juego y al cambiar. |
| `Options_Panel.cs` | Panel de opciones (menú principal y pausa): sliders y toggles conectados a `GameSettings`. |
| `Title_Background.cs` | Fondo animado del menú: acercamiento lento a la foto del escenario y parpadeo de luz roja de emergencia. |
| `Pause_Menu.cs` | **Esc** alterna la pausa: `Time.timeScale = 0`, `AudioListener.pause`, desactiva `InputEnabled`, libera el cursor y muestra `panel`. Botones (GDD §16): `Resume()` (Continuar), `Restart()` (Reiniciar nivel), `ShowOptions()` (Opciones), `GoToTitle()` (Menú principal → `Nivel_Title`), `Quit()` (Salir). Si el jugador pierde el cursor al hacer clic fuera de la ventana, lo vuelve a bloquear. Al destruirse restaura `timeScale` y el audio. |
| `Menu_Ready.cs` | Cuenta los disparos al objetivo *Ready* (muestra "Target n / 6"); al 6.º oculta el contenedor, activa *Start* (la puerta de **SALIDA**, unos 64° a la derecha del jugador) y la spline hacia la puerta, y avisa en pantalla hacia dónde girar. |
| `HUD_Hint.cs` | Texto de ayuda abajo al centro (`HUD_Hint.Show(mensaje, segundos)`), con fondo que aparece y se desvanece. `startMessage` se muestra al entrar a la escena. Lo crea el conversor dentro de `FPS_HUD`. |
| `Menu_Start.cs` | Desactiva el objetivo, reproduce `Anim_Sphere_End` y carga `Nivel_Game` tras 3.5 s. |
| `Menu_Rotate.cs` | Rotación continua y suave de un objeto del menú. |
| `FlickeringLight.cs` | Parpadeo aleatorio de una luz (ambiente de terror), con apagones ocasionales. |

La **esfera invertida** (`Models/Esfera_Invertida.fbx`, animaciones en `Animations/Sphere_Start`) rodea la cámara (es hija de la cámara del `Player`) y sirve como fundido a negro entre escenas.

## Herramientas de editor (`Assets/Editor/`)

Se ejecutan desde el menú **NightShift** de Unity y se pueden volver a correr sin problema.

| Script | Menú | Qué hace |
|---|---|---|
| `NightShiftFPSConverter.cs` | *NightShift → Convert Scenes To First Person* | En `Nivel_Start` y `Nivel_Game` reemplaza el XR Origin por el `Player` (CharacterController + cámara a 1.6 m, revólver como viewmodel, HUD), quita los componentes de XR y convierte el canvas del HUD de la partida a *Screen Space*. |
| `NightShiftUIBuilder.cs` | *NightShift → Capture Menu Background* / *Build Title Scene* | Toma la foto del escenario para el fondo del menú, construye `Nivel_Title` (menú, opciones, créditos) y el HUD de primera persona (mira y pausa). Usa la dirección de arte del GDD. |
| `NightShiftVerify.cs` | *NightShift → Verify Project* / *Build Player (PC)* | Pone el target en PC (Standalone), busca scripts faltantes en escenas y prefabs, y guarda una captura de cada escena del build. `BuildPlayer` compila el juego (por defecto en `NightShift/Builds/`, ignorada por git). |

### Prueba automática (`Scripts/Dev/NightShift_SmokeTest.cs`)

Solo se activa si el juego compilado se abre con `-nightshiftSmoke <carpeta>`; en un juego normal no hace nada. Recorre título → menú (6 disparos a *Ready* y uno a *Start*) → partida (dispara a los zombies durante 25 s) → pausa, guarda capturas y `smoke_report.txt`, y cierra con código 0 si no hubo errores ni excepciones.

```bash
NightShift.app/Contents/MacOS/NightShift -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -nightshiftSmoke /tmp/nightshift_smoke
```

## Dirección de arte de la UI (GDD §21)

| Recurso | Ubicación |
|---|---|
| Tipografías del juego | `Assets/Fonts/TurnoDeNoche/`: **Bebas Neue** (títulos y botones) y **Barlow Condensed** (texto), ambas OFL |
| Colores | Acento rojo `#C0392B`, verde tóxico `#2ECC71`, paneles oscuros semitransparentes, paleta desaturada |
| Fondo del menú | `Assets/Img/Menu/Menu_Background.png` (foto de `Nivel_Game`), degradado y viñeta |

## Casa desarrolladora (NightShift Studio)

Solo el logo del estudio usa su propia identidad (en el menú principal como "Un juego de", en el ícono de la app y en los letreros del escenario).

| Recurso | Ubicación |
|---|---|
| Logo (PNG) | `Assets/Img/Logo/NightShiftStudio_Logo.png` y `NightShiftStudio_Logo_SinHalo.png` |
| Logo (vector) | `docs/branding/nightshift_studio_logo.svg` y `nightshift_studio_logo_sin_halo.svg` |
| Fuentes | `Assets/Fonts/NightShiftStudio/`: **Creepster** (OFL) e **Irish Grover** (Apache 2.0), con sus licencias |
| Ícono de la app | `Assets/Img/Icon_1.png` (logo sobre fondo morado) |
| Letrero de la tienda (`Nivel_Game`) | Celda inferior izquierda de `Models/PolygonApocalypse/Textures/Misc/Billboard_Publicidad.png` |
| Caballete "Publicidad" (`Nivel_Start`) | Región x 1689–1929, y 3771–4013 de `Models/PolygonApocalypse/Textures/PolygonApocalypse_Texture_01_A_Mod_1.png` (el logo va aplastado al 78 % de alto porque el UV lo estira) |

> Los letreros tenían antes la marca anterior del equipo (*Rayoz Entertainment*). Los `.psd` de `Assets/Img/Textures/` son las fuentes viejas de esas texturas y no se usan en el juego.

## Configuración del proyecto relevante

- **Build target**: PC, Mac & Linux Standalone (macOS / Windows).
- **Tags**: `Zombie_Hit` (ataque del zombie), `Ready`, `Start` (objetivos del menú), `VideoCam`.
- **Layers**: `Zombie` (capa 6), además de las predeterminadas.
- **NavMesh**: los zombies necesitan un NavMesh horneado en `Nivel_Game`. Si cambian el escenario, vuelvan a hornearlo (*AI Navigation → NavMesh Surface → Bake*).
- **Input**: los scripts de primera persona leen directamente el teclado y el ratón con el Input System (`Keyboard.current`, `Mouse.current`); no dependen de un `.inputactions`.

## Notas para el equipo

- Todos los scripts están en **UTF-8** (sin BOM, salvo `Zombie_Controller`). Si los editan, guárdenlos con esa codificación.
- `Zombie_Controller.damage` (20) no se usa. El daño real a la barricada está fijo en `Object_Hitbox` (15 por golpe).
- `Zombies_Manager.poolSize` es privado (12). Para cambiar la dificultad hay que editarlo en código, o hacerlo `[SerializeField]`.
- Si cambian la jerarquía del `Player` o del HUD a mano, tengan en cuenta que volver a correr las herramientas de `Assets/Editor/` puede regenerarla.
