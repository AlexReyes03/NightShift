# Guía para la defensa individual

Cada integrante debe demostrar que conoce el código y las decisiones técnicas. En la rúbrica pesa de dos formas: el criterio **Defensa individual** (5 de los 70 puntos generales) y **3 preguntas individuales de 10 % cada una** (30 % del saber de la unidad). "Demostrar conocimiento" también es condición mínima para aprobar el proyecto.

Las referencias `archivo:línea` son de `NightShift/Assets/Scripts/` en la rama `dev-mejoras`; `Editor/` es `NightShift/Assets/Editor/`. Si el código cambia, las líneas pueden moverse. Para el detalle de cada sistema, ver [ARQUITECTURA.md](ARQUITECTURA.md).

## Asignación

El equipo decide quién toma cada área.

| Integrante | Área |
|---|---|
| Reyes Vargas Isael Alejandro | (por asignar) |
| Sánchez Pérez Miguel Ángel | (por asignar) |
| Carrillo Juárez Loreley | (por asignar) |
| Joaquín Landa Martín Antonio | (por asignar) |
| Bahena González Jafet | (por asignar) |
| Carrate Bahena Daniela | (por asignar) |

**Áreas:** 1 Jugador · 2 Armas y combate · 3 Enemigos e IA · 4 Flujo, objetivos y guardado · 5 UI, HUD, menús y audio · 6 Jefe, niveles y herramientas.

**Cómo estudiar:** abre cada archivo de tu área y explica en voz alta cada método sin leer los comentarios; cambia un valor, juega y comprueba el efecto; responde las preguntas sin mirar la respuesta. Las preguntas pueden salir de otra área, así que todos deben dominar la sección siguiente.

## Lo que todos deben saber

**El ciclo del juego:** llegar a la zona → oleadas → combatir → recoger munición/botiquín/chaleco → cumplir el objetivo → llegar a la salida → pantalla de nivel completado → siguiente nivel.

**El recorrido de un disparo** cruza casi todo el proyecto: `WeaponManager` lee el clic → `Weapon.Fire` lanza el Raycast → `HitResolver.Apply` aplica el daño → `Zombie_Hitbox` → `Zombie_Controller.TakeDamage` → si muere, `ZombieKilled`, botín y regreso al pool. En paralelo, `ShotFired`/`ShotHit` llegan a `GameSfx` (sonido), `GameHUD` (hitmarker), `GameStats` (precisión) y `CrosshairSpread` (retícula).

| Pregunta | Respuesta |
|---|---|
| ¿Cómo se comunican los sistemas? | Con `GameEvents`, un bus de eventos estático: quien produce llama `Raise...` y quien escucha se suscribe en `OnEnable`. El arma no conoce al HUD ni al audio. Para datos directos hay singletons (`PlayerHealth.Instance`, `WeaponManager.Instance`). |
| ¿Por qué hay una herramienta que genera las escenas? | Las escenas casi no se pueden fusionar en Git. Con los `Setup` del menú *NightShift* la escena se reconstruye de forma repetible y cada área trabaja en su rama `mejoras/*`. |
| ¿Se usó IA en el desarrollo? | Sí, el GDD §25 lo declara: desarrollo asistido por IA para generar y revisar código, con la regla de que cada integrante entiende y explica su área. Responde con honestidad y demuéstralo explicando el código. |
| ¿Qué es `Time.deltaTime`? | Los segundos que tardó el cuadro anterior. Multiplicar por él hace que el movimiento dependa del tiempo y no de los FPS. Vale 0 con `Time.timeScale = 0`, por eso la pausa detiene todo lo que lo usa. |
| ¿Cuántos niveles hay y cómo gana o pierde el jugador? | Tutorial + 3 niveles. Se pierde con vida 0. Se gana cada nivel cumpliendo sus pasos y el juego derrotando al Paciente Cero. |
| ¿Cómo sabes que funciona de punta a punta? | `NightShift_FullRunTest` (`-nightshiftFull`) recorre todo el juego en la build y falla si hay errores en el log; `Check Reachability` revisa que cada objetivo sea alcanzable por NavMesh. |

### Diferencias entre el GDD y el código

Si preguntan por estos puntos, di lo que realmente hace el código.

| Tema | GDD | Código |
|---|---|---|
| Render pipeline | URP | Built-in: no hay paquete URP en `Packages/` ni pipeline asignado en `GraphicsSettings`. |
| Vida al reintentar | §6 y §24: restaura la vida guardada | `Flow/CheckpointSystem.cs:82` restaura la vida a 100; armadura, armas y munición sí vienen del checkpoint. |
| Daño por dificultad | §19: daño de enemigos | Solo en zombies (`Zombie_Controller.cs:323`, `:358`). Jefe, ácido y barriles usan daño fijo. |
| Daño a la cabeza | ×2 | ×2 exacto, pero el prefab trae `multiplier` 1.5 y `HitResolver` lo compensa (`Weapons/HitResolver.cs:39`). |
| Armas, enemigos y jefe | Tablas §5, §12 y §13 | Los valores coinciden con el código. |

### Limitación conocida

Si el jugador muere peleando contra el jefe y reintenta desde checkpoint, el jefe queda en `Dormido` (`Boss/BossController.cs:572`) y `BossArenaTrigger` ya no vuelve a dispararse porque `fired` sigue en `true`. El jefe despierta al recibir un disparo (`BossController.cs:492`) y conserva la vida y fase que tenía. No impide terminar el juego.

---

## Área 1 · Jugador: movimiento, cámara y opciones

**Archivos:** `FPS_PlayerController.cs`, `Weapons/CameraRecoil.cs`, `GameSettings.cs`, `Options_Panel.cs`. También conviene conocer `Player/PlayerHealth.cs` y `Player/PlayerDeathCamera.cs`.

**Qué hace**
- Mueve al jugador con `CharacterController`: 6 m/s caminando y 9 m/s corriendo, sin correr hacia atrás.
- Aplica gravedad propia (−19.6 m/s²) y salto calculado con `v = √(2·g·h)`.
- Gira el cuerpo en horizontal y la cámara en vertical, con límite de ±85°.
- Agrega head bob desactivable, zoom del rifle (FOV 75°) y conversión del FOV horizontal de 90° a vertical.
- `CameraRecoil` calcula retroceso y sacudida como una rotación aparte que se suma a la mirada.
- Guarda las opciones en PlayerPrefs y las aplica antes de cargar la primera escena.

**Conceptos clave:** `CharacterController.Move` con `deltaTime` · por qué el delta del ratón no lleva `deltaTime` · normalización con `ClampMagnitude` · jerarquía cuerpo/cámara y cuaterniones · suavizado exponencial `1 - e^(-k·dt)` · PlayerPrefs · propiedades con validación · `RuntimeInitializeOnLoadMethod`.

**Cubre:** GDD §5 (movimiento), §14, §15, §16 (opciones), §24. Rúbrica: Controles; Movimiento y físicas 3D; Cámara 3D; sobresalientes (configuración de controles, opciones gráficas y de audio, accesibilidad).

**Preguntas probables**

1. **¿Cómo normalizas el movimiento respecto al tiempo?** `controller.Move(move * Time.deltaTime)` (`FPS_PlayerController.cs:119`): `move` está en m/s, así que recorre lo mismo a cualquier FPS. La gravedad también lo usa, para sumar velocidad (`:116`).
2. **¿Por qué `mouse.delta` no se multiplica por `deltaTime`?** Porque ya son píxeles movidos en ese cuadro. Multiplicarlo haría que la sensibilidad cambiara con los FPS (`:85-92`).
3. **¿Por qué el jugador no corre más en diagonal?** `Vector2.ClampMagnitude(input, 1f)` limita la longitud del input a 1 (`:105`). Sin eso, W+D daría una magnitud de ≈1.41.
4. **¿Cómo funciona el salto?** Si está en el suelo y se presiona Espacio, `verticalVelocity = √(jumpHeight · −2 · gravity)` (`:114-115`), la fórmula que alcanza 1 m de altura. Después la gravedad la reduce en cada cuadro. En el suelo se fija en −2 para mantenerlo pegado (`:113`).
5. **¿Por qué usar `CharacterController` y no `Rigidbody`?** Da control directo y respuesta inmediata, resuelve colisiones y escalones sin fuerzas, y a cambio la gravedad se programa a mano. La cámara, hija de la cápsula, tiene near clip de 0.05.
6. **¿Cómo evitas que el retroceso pelee con el ratón?** `CameraRecoil` no mueve la cámara: expone `Offset`, y el controlador hace `Quaternion.Euler(pitch, 0, 0) * kick` (`FPS_PlayerController.cs:141-142`). El `pitch` del ratón no se altera y el retroceso regresa solo (`CameraRecoil.cs:57-70`).
7. **¿Cómo se guardan y validan las opciones?** Propiedades estáticas sobre PlayerPrefs con `Clamp` en el `set`, por ejemplo sensibilidad 0.2–3 (`GameSettings.cs:19-23`). `ApplyOnStart` corre con `BeforeSceneLoad` (`:71-77`). En `Options_Panel` la bandera `loading` evita volver a guardar mientras se llenan los controles (`Options_Panel.cs:23-35`).
8. **¿Cómo funciona la armadura?** `absorbed = Min(Armor, amount · 0.5)`: la armadura paga hasta la mitad y la vida paga el resto (`Player/PlayerHealth.cs:60-67`). Con 20 de daño y 10 de armadura, se pierden 10 y 10. La vida se limita a 0 con `Max`.

---

## Área 2 · Armas y combate

**Archivos:** `Weapons/WeaponData.cs`, `Weapon.cs`, `WeaponManager.cs`, `HitResolver.cs`, `MeleeAttack.cs`, `WeaponViewmodel.cs`, `MuzzleFlash.cs`, `ImpactEffects.cs`, `IDamageable.cs`.

**Qué hace**
- Define tres armas por datos (`WeaponData`), con los valores del GDD §5.
- `Weapon` dispara por Raycast desde el centro de la cámara; la escopeta lanza 8 rayos dentro de un cono de 6°.
- `WeaponManager` lee el input y controla recarga y cambio de arma con corrutinas.
- `HitResolver` concentra las reglas de daño: crítico ×2 a la cabeza, sangre o humo.
- `MeleeAttack`: tecla V, 40 de daño en un cono de 1.5 m, con empuje; funciona aunque se esté recargando.
- Animaciones del arma por código y un pool de partículas de impacto.

**Conceptos clave:** Raycast y `RaycastNonAlloc` · interfaz `IDamageable` y polimorfismo · `GetComponentInParent` · corrutinas y `StopCoroutine` · cadencia con `Time.time` · `OverlapSphere` + ángulo · pooling de partículas · `[Serializable]` y datos separados de la lógica.

**Cubre:** GDD §5 (disparo, recarga, cambio, melee), §17, §18. Rúbrica: Gameplay principal; Sistemas de juego (límites y validaciones); Audio y feedback.

**Preguntas probables**

1. **Explica un disparo paso a paso.** `TryFire` valida recarga, cambio, cadencia y munición (`Weapons/WeaponManager.cs:102-121`). `Fire` fija la siguiente hora de disparo, resta una bala y, por cada perdigón, calcula dirección, busca impacto y llama a `HitResolver.Apply`; al final lanza eventos (`Weapons/Weapon.cs:63-86`).
2. **¿Cómo funciona `IDamageable` y por qué se usa?** Es un contrato: `TakeDamage(amount, hitPoint, hitNormal)`. Zombies, jefe, barriles, barricada y jugador lo implementan, así el arma daña sin conocer el tipo concreto: `col.GetComponentInParent<IDamageable>()` (`HitResolver.cs:25`).
3. **¿Cómo se controla la cadencia?** `nextShotTime = Time.time + 1 / fireRate` e `IsReadyToFire` compara contra `Time.time` (`Weapon.cs:35`, `:65`). No hace falta un temporizador por cuadro.
4. **¿Cómo funciona la recarga y qué pasa si cambias de arma?** Es una corrutina que anima durante `reloadTime` y al final llama `FinishReload` (`WeaponManager.cs:133-152`). Las balas se transfieren solo al terminar, y `CancelReload` detiene la corrutina (`:155-164`): cancelar no da balas.
5. **¿Qué significa 15+1?** Una bala en la recámara: con balas restantes caben 16; con el arma vacía, solo 15 (`Weapon.cs:29`). `CanReload` exige reserva > 0 y espacio (`:32`).
6. **¿Por qué se divide el daño entre `hitbox.multiplier`?** La cabeza del prefab trae 1.5 y `Zombie_Hitbox` lo aplica. Para que el resultado sea el ×2 del GDD, `HitResolver` calcula el daño final y lo divide antes (`HitResolver.cs:33-39`). Pistola: 15 al cuerpo, 30 a la cabeza.
7. **¿Cómo funciona la dispersión?** `insideUnitCircle * tan(ángulo)` da un desvío dentro del cono, que se suma a `forward` y se normaliza (`Weapon.cs:109-114`). Un caminante (60) puede morir de un escopetazo: 8 × 12 = 96 si entran todos los perdigones.
8. **¿Cómo detecta enemigos el golpe cuerpo a cuerpo?** `OverlapSphereNonAlloc` de 1.5 m, filtra con `Vector3.Angle` a la mitad de un cono de 100° y usa un `HashSet` para golpear una sola vez a cada zombie, que tiene varios colliders (`MeleeAttack.cs:55-72`).

---

## Área 3 · Enemigos e IA

**Archivos:** `Zombie_Controller.cs`, `Zombie_Hitbox.cs`, `Object_Hitbox.cs`, `Zombies_Manager.cs`.

**Qué hace**
- Máquina de estados con `enum` + `switch`: Idle, Siege, Chase, Attack, Search, Charge y Dead.
- Tres tipos configurados por datos: Caminante, Corredor (zigzag) y Tanque (embestida).
- Detección por radio de 15 m y camino completo en el NavMesh.
- Optimización: decide cada 0.2 s, cada 1 s a más de 40 m, y apaga el Animator si además no se ve.
- `Zombies_Manager`: object pooling, máximo 20 activos, oleadas y selección de spawners.
- Barricada del Nivel 1 con vida 300, 5 de daño por golpe y un golpe por zombie cada 2.5 s.

**Conceptos clave:** `NavMeshAgent`, `SetDestination`, `CalculatePath` y `NavMeshPathStatus` · FSM · object pooling · corrutinas con `WaitForSeconds` · `Animator` y `StringToHash` · colliders por parte del cuerpo · `MaterialPropertyBlock` · `SamplePosition` y `Warp`.

**Cubre:** GDD §5 (oleadas), §12, §19, §20. Rúbrica: Enemigos / obstáculos / IA; IA / Navegación; Optimización; Nivel y progresión.

**Preguntas probables**

1. **Explica la máquina de estados.** `enum State` (`Zombie_Controller.cs:15`) y `switch` en `TickAI` (`:206-224`). Idle → Chase si detecta o recibe daño; Chase → Attack en alcance; Chase → Search si lo pierde 5 s; Search → Idle tras esperar 3 s; cualquiera → Dead.
2. **¿Por qué la IA no decide en cada `Update`?** Por costo. `Update` compara contra `nextTickTime` y ejecuta `TickAI` cada 0.2 s (`:199-203`). `UpdateLod` sube a 1 s a más de 40 m y apaga el Animator si no se ve (`:472-477`).
3. **¿Cómo detecta al jugador?** `dist <= detectionRadius && PathToPlayerComplete()` (`:436`). El camino se calcula con `agent.CalculatePath` como máximo dos veces por segundo (`:440-451`). Si no es `PathComplete`, no lo persigue.
4. **¿Qué es object pooling y por qué usarlo?** Reutilizar objetos en lugar de crear y destruir, para evitar picos de `Instantiate` y basura. `TakeFromPool` saca de un `Stack` o crea uno nuevo hasta el límite (`Zombies_Manager.cs:216-231`); `RecycleZombie` lo desactiva y regresa (`:234-241`). Al reutilizarlo, `ResetZombie` restaura todo su estado (`Zombie_Controller.cs:631-667`).
5. **¿Cómo se respeta el límite de 20?** `RunWave` espera con `while (active.Count >= maxActive) yield return null` (`Zombies_Manager.cs:137`), y la oleada sigue cuando se libera un lugar.
6. **¿Por qué el daño llega 0.4 s después?** Para coincidir con el golpe de la animación y permitir esquivar: `HitPlayerAfterDelay` espera y vuelve a medir la distancia (`Zombie_Controller.cs:318-324`).
7. **¿Cómo funcionan el zigzag y la embestida?** El corredor elige un desvío lateral con `Cross(up, forward)` cada 0.5 s (`:454-468`). El tanque embiste si está a 6–10 m, pasó el cooldown de 6 s y un Raycast confirma línea directa (`:327-336`), con velocidad ×4.
8. **¿Qué pasa cuando cae la barricada?** `Object_Hitbox.Die` baja `standingCount` y se oculta sin destruirse (`Object_Hitbox.cs:90-101`, `:123-130`). `BarricadeStanding` queda falso y los zombies pasan a `ForcedOnPlayer` (`Zombie_Controller.cs:425`). No es derrota: la derrota es vida 0.

---

## Área 4 · Flujo de juego, objetivos, checkpoints y guardado

**Archivos:** `Flow/*` (`LevelDirector`, `ObjectiveStep`, `WaveDefinition`, `CheckpointSystem`, `Checkpoint`, `SaveSystem`, `Difficulty`, `GameStats`, `EndGameController`, `ExitZone`, `PlayerZone`, `ObjectivePickup`), `Interaction/*`, `Pickups/*`, `Player/PlayerInteractor.cs`, `Player/PlayerInventory.cs`.

**Qué hace**
- `LevelDirector` ejecuta los pasos de cada nivel en una corrutina y actualiza objetivo y radio.
- `EndGameController` decide derrota, victoria de nivel y victoria final.
- Checkpoints en memoria; reintentar no recarga la escena.
- Guardado de progreso en JSON y de dificultad en PlayerPrefs.
- Interacción con E por Raycast y una clase base abstracta (`Interactable`).
- Objetos con la regla "si está al máximo, no se consume".

**Conceptos clave:** corrutinas anidadas (`yield return` de otro `IEnumerator`) · datos serializables · PlayerPrefs vs. JSON (`JsonUtility`, `persistentDataPath`) · clases abstractas y herencia · triggers y Rigidbody cinemático · `Time.timeScale` · `try/catch` en E/S de archivos.

**Cubre:** GDD §4, §5 (interactuar, vida), §6, §7, §10, §17, §18, §19, §24. Rúbrica: Gameplay principal (ciclo); Sistemas de juego; Nivel y progresión; Menús y flujo; sobresalientes (dificultad seleccionable).

**Preguntas probables**

1. **¿Cómo avanza un nivel?** `RunSteps` recorre la lista y hace `yield return RunStep(step)`; el `switch` devuelve la corrutina según `StepKind` (`Flow/LevelDirector.cs:94-119`). Al terminar la lista llama a `CompleteLevel` (`:254-262`).
2. **¿Cómo cuentan los generadores?** `Generator` lanza `ObjectiveEvent("generador")` y `LevelDirector` lo cuenta en un diccionario (`:217-222`). `Collect` compara contra la meta e inicia una oleada por cada generador (`:161-179`). Se cuenta desde el inicio del nivel, así que recoger algo antes de tiempo no atora el objetivo.
3. **¿PlayerPrefs o JSON? ¿Qué va en cada uno?** PlayerPrefs para valores sueltos: opciones y dificultad. JSON para el progreso, que incluye estructuras y arreglos: nivel, armas (`WeaponManager.State`) y estadísticas (`Flow/SaveSystem.cs:11-27`, `:114-125`). Un archivo dañado no rompe el menú: `Load` lo captura y empieza de cero (`:127-140`).
4. **¿Cómo funciona reintentar desde checkpoint?** No recarga la escena, de modo que puertas, generadores y llaves se conservan. Detiene la corrutina, reinicia las oleadas a medias, restaura al jugador y repite el paso actual (`LevelDirector.cs:235-250`). La vida vuelve a 100 y lo demás viene del `Snapshot` (`Flow/CheckpointSystem.cs:60-92`).
5. **¿Por qué se apaga el `CharacterController` al teletransportar?** Porque si está activo sobrescribe la posición asignada por `transform`; se apaga, se mueve y se enciende (`CheckpointSystem.cs:69-72`).
6. **¿Cómo se pausa el juego en las pantallas de fin? ¿Cómo funcionan sus animaciones?** `Freeze` pone `Time.timeScale = 0`, apaga el input, libera el cursor y desactiva `Pause_Menu` (`Flow/EndGameController.cs:111-117`). Lo que debe seguir animándose usa tiempo sin escala, como `WaitForSecondsRealtime` (`:52`) y `unscaledDeltaTime`.
7. **¿Cómo funciona la interacción con E?** `RaycastNonAlloc` de 2.5 m que busca un `Interactable` en el collider o sus padres; un sólido más cercano lo tapa (`Player/PlayerInteractor.cs:55-79`). Cada subclase (`Door`, `Generator`, `KeyItem`, `WeaponPickup`) define `Prompt` e `Interact`.
8. **¿Cómo evitas gastar un botiquín con la vida llena?** `Heal`/`AddArmor`/`AddAmmo` devuelven `false` si ya está al máximo (`Player/PlayerHealth.cs:78-93`). `Pickup` solo se destruye si `Apply` devuelve `true`; si no, muestra un aviso (`Pickups/Pickup.cs:76-92`).

---

## Área 5 · UI, HUD, menús y audio

**Archivos:** `UI/*`, `Menu_Title.cs`, `Pause_Menu.cs`, `HUD_Hint.cs`, `Audio/*`, `Editor/NightShiftUIBuilder.cs`.

**Qué hace**
- `GameHUD` construye el HUD por código y lo actualiza por eventos.
- Retícula dinámica, hitmarker, indicador direccional de daño y radio con estática.
- Menú principal con Continuar y Nueva partida; pausa con `Time.timeScale = 0`; pantallas de fin.
- `MusicManager`: música por contexto con crossfade y capas del jefe.
- `GameSfx`: efectos disparados por eventos, con pools de `AudioSource` 2D y 3D.
- `NightShiftUIBuilder`: genera el menú y el HUD de pausa con la dirección de arte del GDD.

**Conceptos clave:** patrón observador (suscripción y desuscripción) · Canvas, anclas y `CanvasScaler` · TextMeshPro · `Time.timeScale` y tiempo sin escala · singleton con `DontDestroyOnLoad` · histéresis · audio 2D vs. 3D (`spatialBlend`) · `PlayScheduled` · producto punto.

**Cubre:** GDD §3, §16, §21, §22. Rúbrica: UI / HUD; Menús y flujo; Audio y feedback.

**Preguntas probables**

1. **¿Cómo se actualiza el HUD?** Se suscribe en `OnEnable` y se desuscribe en `OnDisable` (`UI/GameHUD.cs:51-83`). Solo el temporizador, las bajas y los restantes se consultan en `Update`, y el texto solo se reescribe si el valor cambió (`:101-130`).
2. **¿Por qué desuscribirse?** El evento es estático y conservaría la referencia a un objeto destruido; al lanzarse, llamaría a un método de un objeto que ya no existe. `GameEvents.Clear` solo corre al entrar a Play (`Core/GameEvents.cs:75-76`), así que no reemplaza la desuscripción.
3. **¿Cómo funciona la pausa?** `SetPaused`: `timeScale` a 0, `AudioListener.pause`, `InputEnabled = false` y cursor libre (`Pause_Menu.cs:36-45`). `OnDestroy` restaura `timeScale` para no dejar congelada la siguiente escena (`:83-88`).
4. **¿Cómo sabe el indicador de daño de dónde viene el golpe?** Pasa la dirección del atacante al espacio local de la cámara y usa el producto punto contra cada borde (`UI/HudDamageIndicator.cs:43-62`). La viñeta se apaga en 0.5 s.
5. **¿Cómo cambia la música a combate?** `Zombie_Controller` lanza `ChasingCountChanged`. Con ≥ 3 entra a combate; regresa cuando hay ≤ 1 durante 4 s, una histéresis que evita que parpadee (`Audio/MusicManager.cs:194-207`). El crossfade usa dos fuentes y `MoveTowards` (`:212-237`).
6. **¿Por qué la música sobrevive al cambio de escena y cómo evitas duplicados?** `DontDestroyOnLoad`; si una escena trae otra copia, esta se destruye en `Awake` (`MusicManager.cs:65-76`).
7. **¿Cómo van sincronizadas las capas del jefe?** Arrancan en el mismo instante de audio con `PlayScheduled(dspTime + 0.1)` y siempre suenan; la fase solo cambia cuáles tienen volumen (`:224-229`, `:285-297`).
8. **¿Por qué un pool de `AudioSource`?** Para no crear objetos en cada disparo: toma una fuente libre o reutiliza la siguiente en turno (`Audio/GameSfx.cs:99`, `:196`). El pool 3D usa `spatialBlend = 1` para oír de dónde viene un sonido. Ningún sistema conoce a `GameSfx`: solo lanzan eventos.

---

## Área 6 · Jefe, niveles y herramientas de editor

**Archivos:** `Boss/*`, `Hazards/*`, `Editor/NightShiftLevelBuilder.cs`, `Editor/NightShiftFPSConverter.cs`, `Editor/NightShiftVerify.cs`, `Editor/Setup/BossSetup.cs`, `Editor/Setup/FlowSetup.cs` (presets), `Dev/*`.

**Qué hace**
- Jefe con FSM propia y 3 fases según su porcentaje de vida.
- Embestida, golpe de área, invocación, regeneración y charcos de ácido, cada uno con telegrafía.
- Barriles con daño por distancia y reacción en cadena; pilares que aturden al jefe.
- Cinemática de muerte de 5 s con cámara temporal.
- `NightShiftLevelBuilder` genera los niveles 2 y 3 a partir de la ciudad de demo de Synty.
- Verificación, revisión de alcance y pruebas automáticas.

**Conceptos clave:** FSM con `enterState` y temporizadores · fases monotónicas · `agent.Move` vs. `SetDestination` · `OverlapSphere` · `Invoke` · `Mathf.Lerp` para atenuar daño · scripts de editor (`MenuItem`, `EditorSceneManager`) · idempotencia · horneado de NavMesh · `-executeMethod` y argumentos de línea de comandos.

**Cubre:** GDD §9, §10, §13, §20, §23, §26, §27. Rúbrica: Nivel y progresión; Diseño del escenario 3D; IA / Navegación; Build y estabilidad; sobresalientes (jefe con fases, cinemática).

**Preguntas probables**

1. **¿Cómo cambia de fase el jefe?** `UpdatePhase` calcula `health / maxHealth` contra 0.60 y 0.25; `if (newPhase <= phase) return` impide regresar a una fase anterior (`Boss/BossController.cs:504-523`).
2. **¿En qué se distingue su FSM de la de los zombies?** Tiene otros estados, corre en `Update` con `stateTimer` y separa la entrada al estado (`EnterState`, `:216-292`) de su tick (`:199-209`). Las mecánicas de fase corren en paralelo (`:410-427`).
3. **¿Cómo funciona la regeneración de la fase 3 y por qué tiene tope?** Suma 5 HP/s con `Min(cap, ...)`, donde `cap` es el 25 % (`:417-420`), para que no vuelva a acercarse a la fase 2.
4. **Explica la embestida.** Se detiene 1 s con rugido y luz roja, fija `chargeDir` y avanza con `agent.Move` respetando el NavMesh (`:343-351`). Daña una sola vez; si detecta un `BossPillar` con `OverlapSphere` pasa a `Aturdido` 3 s (`:364-368`, `:653-661`).
5. **¿Cómo se calcula el daño del barril?** `damage * Lerp(1, 0.5, distancia / radio)` (`Hazards/ExplosiveBarrel.cs:96`). Un diccionario guarda la distancia mínima por enemigo para no dañarlo por cada collider (`:110-122`). La cadena usa `ExplodeDelayed` con 0.15 s (`:146`) y reaparece con `Invoke` a los 40 s (`:86`).
6. **¿Cómo funciona la cinemática?** Corrutina estática que crea una cámara, copia los ajustes de la principal, la apaga, bloquea el input e interpola 5 s con `SmoothStep`; al final restaura todo (`Boss/BossDeathCinematic.cs:10-49`). Después se lanza `jefe_derrotado` (`BossController.cs:559-564`).
7. **¿Cómo se construyeron los niveles 2 y 3?** `Build` copia la ciudad de demo, recorta lo que queda fuera de la zona, la hace de noche, agrega colliders y muros invisibles, hornea el NavMesh, coloca al jugador y los marcadores (`Editor/NightShiftLevelBuilder.cs:129`, `:156-258`). `Snap` mueve cada marcador al punto más cercano alcanzable a pie (`:320`).
8. **¿Qué hace la prueba completa y cómo no afecta al juego normal?** Solo se activa si existe el argumento `-nightshiftFull` (`Dev/NightShift_FullRunTest.cs:18-27`). Recorre todo el juego con las mismas APIs, teletransportando al jugador; registra errores del log y cierra con código 0 si no hubo. Limitación: no prueba la puntería ni la sensación de juego.

---

## Demo de 5 minutos

**Antes de presentar**
- Usa la build de `NightShift/Builds/` y prueba el volumen.
- En esa máquina, termina los niveles 1 y 2 en **Fácil** para que **Continuar** cargue el Nivel 3 con todas las armas. Hazlo al final de tus pruebas: **Nueva partida** y las pruebas automáticas borran ese guardado.
- Respalda `nightshift_save.json` (en `Application.persistentDataPath`). Para restaurarlo hay que cerrar el juego, porque `SaveSystem` mantiene los datos en memoria.
- Graba un video del recorrido completo por si algo falla.

El Nivel 3 va primero porque **Nueva partida** borra el guardado que permite llegar a él con **Continuar**.

| Minuto | Qué mostrar | Qué decir |
|---|---|---|
| 0:00–0:30 | Menú: Opciones (sensibilidad, head bob, volúmenes) y Créditos. Abrir **Nueva partida**, ver las dificultades y **Cancelar**. | Concepto y motor. Opciones en PlayerPrefs, progreso en JSON. |
| 0:30–2:30 | **Continuar** → Nivel 3: rifle con zoom, tanque, barril explosivo, jefe, embestida contra un pilar. | NavMesh + FSM, `IDamageable`, fases del jefe, telegrafía y música por capas. |
| 2:30–3:00 | Esc: pausa y opciones. Regresar al menú principal. | `Time.timeScale = 0`, audio en pausa e input bloqueado. |
| 3:00–3:30 | **Nueva partida** → tutorial: 6 disparos al Target y la puerta de SALIDA. | Tutorial integrado; se conservan las opciones y se reinicia el progreso. |
| 3:30–4:30 | Nivel 1: barricada, oleada, hitmarker, recarga, culatazo con V, recoger munición. | Pooling, oleadas y HUD por eventos. |
| 4:30–5:00 | Pasar un checkpoint, dejarse morir y usar **Reintentar desde checkpoint**. | Derrota con estadísticas y restauración sin recargar la escena. |

**Cuidados**
- **HAS SOBREVIVIDO** requiere eliminar las 2 oleadas del Nivel 3 además del jefe, así que quizá no alcance el tiempo: muestra esa pantalla en el video.
- No mueras contra el jefe durante la demo (ver *Limitación conocida*); la derrota se muestra en el Nivel 1.
- **Plan B:** si falla la build, usa el video. En el editor se puede abrir la escena de un nivel y presionar Play, pero sin guardado se empieza solo con pistola.
