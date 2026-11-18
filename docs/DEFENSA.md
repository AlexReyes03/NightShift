# Guía para la defensa individual

Cada integrante debe demostrar que conoce el código y las decisiones técnicas. En la rúbrica pesa de dos formas: el criterio **Defensa individual** (5 de los 70 puntos generales) y **3 preguntas individuales de 10 % cada una** (30 % del saber de la unidad). "Demostrar conocimiento" también es condición mínima para aprobar el proyecto.

Las referencias citan archivo y método de `NightShift/Assets/Scripts/` en la rama `dev-mejoras`; `Editor/` es `NightShift/Assets/Editor/`. Para el detalle de cada sistema, ver [ARQUITECTURA.md](ARQUITECTURA.md).

Las respuestas marcadas con **Se encontró y corrigió** cuentan un defecto real que apareció en las revisiones. Vale la pena contarlos: explican por qué el código es como es.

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

**El ciclo del juego:** iniciar el nivel o activar un objetivo → oleadas → combatir → recoger munición/botiquín/chaleco → cumplir el objetivo → llegar a la salida → pantalla de nivel completado → siguiente nivel.

**El recorrido de un disparo** cruza casi todo el proyecto: `WeaponManager` lee el clic → `Weapon.Fire` lanza el Raycast → `HitResolver.Apply` aplica el daño → `Zombie_Hitbox` → `Zombie_Controller.TakeDamage` → si muere, `ZombieKilled`, botín y regreso al pool. En paralelo, `ShotFired`/`ShotHit` llegan a `GameSfx` (sonido), `GameHUD` (hitmarker), `GameStats` (precisión) y `CrosshairSpread` (retícula).

| Pregunta | Respuesta |
|---|---|
| ¿Cómo se comunican los sistemas? | Con `GameEvents`, un bus de eventos estático: quien produce llama `Raise...` y quien escucha se suscribe en `OnEnable`. El arma no conoce al HUD ni al audio. Para datos directos hay singletons (`PlayerHealth.Instance`, `WeaponManager.Instance`). |
| ¿Por qué hay una herramienta que genera las escenas? | Las escenas casi no se pueden fusionar en Git. Con los `Setup` del menú *NightShift* la escena se reconstruye de forma repetible y cada área trabaja en su rama `mejoras/*`. |
| ¿Se usó IA en el desarrollo? | Sí, el GDD §25 lo declara: desarrollo asistido por IA para generar y revisar código, con la regla de que cada integrante entiende y explica su área. Responde con honestidad y demuéstralo explicando el código. |
| ¿Qué es `Time.deltaTime`? | Los segundos que tardó el cuadro anterior. Multiplicar por él hace que el movimiento dependa del tiempo y no de los FPS. Vale 0 con `Time.timeScale = 0`, por eso la pausa detiene todo lo que lo usa. |
| ¿Cuántos niveles hay y cómo gana o pierde el jugador? | Tutorial + 3 niveles. Se pierde con vida 0. Se gana cada nivel cumpliendo sus pasos y el juego derrotando al Paciente Cero. |
| ¿Usan URP? ¿Tienen post-procesado? | No a las dos. El proyecto usa Built-in Render Pipeline: no hay paquete URP en `Packages/manifest.json` ni pipeline asignado en `GraphicsSettings`. La iluminación nocturna es en tiempo real, con niebla y luces puntuales. |
| ¿Cómo sabes que funciona de punta a punta? ¿Es estable? | Hay dos pruebas que solo se activan por argumento: `-nightshiftSmoke` (tutorial y Nivel 1) y `-nightshiftFull` (juego completo). Revisan el recorrido, guardan capturas y cuentan errores y excepciones del log. `-nightshiftBot` juega la campaña con teclado y ratón virtuales y daño real. La última corrida guardada terminó con 0 errores en macOS. `NightShiftVerify.CheckReachability` revisa que cada objetivo sea alcanzable por NavMesh. Nada de esto sustituye las pruebas de *Limitaciones conocidas*: dilas sin que te las pregunten. |

### Diferencias entre el GDD y el código

El GDD vigente es la **v1.3** (su sección 28 lista los cambios). Si el maestro tiene la **v1.1**, los puntos de esta tabla no coinciden; desde la v1.2 el GDD dice lo mismo que el código.

| Tema | GDD v1.1 | Código y GDD v1.2 / v1.3 |
|---|---|---|
| Render pipeline | URP con post-procesado | Built-in, sin post-procesado. |
| Vida al reintentar | §6 y §24: restaura la vida guardada | `CheckpointSystem.RestorePlayer` deja la vida en 100 y la armadura del checkpoint. Armas: conserva lo recogido después; munición: la mayor entre la guardada y la actual. |
| Vida del jefe | §13: 1500 | `BossController.baseHealth` = 4000 × dificultad. Con 1500, el rifle (315 de daño/s) lo mataba en unos 4.8 s. |
| Daño del zombie | §20: 0.4 s después | `Zombie_Controller.hitDelay` = 0.8 s, para acercarse al golpe de la animación. |
| Escopeta y rifle | No son pasos del objetivo | Pasos obligatorios del objetivo (`FlowSetup`, `Level1` y `Level2`). |
| Cinemática | §13: cámara fija | Cámara que se acerca lentamente y sigue la caída, sin HUD ni arma. |

Diferencias que siguen contra la v1.3. Si preguntan por estos puntos, di lo que realmente hace el código.

| Tema | GDD v1.3 | Código |
|---|---|---|
| Daño a la cabeza | ×2 | ×2 exacto, pero el prefab trae `multiplier` 1.5 y `HitResolver.Apply` lo compensa. |
| Daño por dificultad | §19: daño de enemigos | Zombies, jefe y charcos de ácido lo aplican. Los barriles usan daño fijo. |
| Momento del golpe | §20: 0.8 s, cuando la mano conecta | `hitDelay` = 0.8 s, ajustado a ojo al golpe del clip; no se ha revisado cuadro por cuadro. |
| Armas y enemigos | Tablas §5 y §12 | Los valores coinciden con el código. |

### Limitaciones conocidas

Dilas con honestidad. Son lo que todavía **no** se ha comprobado:

- **Windows:** el `.exe` compiló y pasó la prueba corta y la del juego completo con Wine en modo sin gráficos, con 0 excepciones. No se ha abierto con gráficos en un Windows real.
- **Rendimiento:** se midió con `NightShift_PerfTest` (contador propio, sin VSync, 1920×1080, hasta 20 zombies activos) en una Mac con M5 Pro. Nivel 2, el más pesado: en Media (High de Unity, la calidad por defecto) 284–297 FPS de promedio y 85–90 en el 1 % más bajo; en Alta 165–194 y 59–60; en Baja 468–740 y 147–223. Es un equipo potente: falta la PC de gama media.
- **Control:** las acciones y los menús se probaron con un control virtual. Aún falta confirmar los botones físicos, la comodidad al apuntar con palanca (no hay ayuda de puntería) y la detección en Windows con un control real.
- **Jugadores:** no hay prueba externa con jugadores, así que el balance de munición y dificultad no está validado con personas. El bot indica que en la resistencia del Nivel 1 se gasta mucha munición si se dispara sin parar, y que la caja de emergencia ayuda.
- **Duraciones:** falta cronometrar una partida humana. El bot, que juega con daño real, tardó 2:38–2:47 en el Nivel 1, 3:28–5:09 en el Nivel 2 y 2:35–8:12 en el Nivel 3 (lo más largo es Difícil con 7 reintentos). El GDD estima 3–5, 5–10 y 4–8 minutos para personas.
- **Bot en Difícil:** ganó las 3 corridas de la última batería, con 7, 5 y 2 reintentos de 8 en el Nivel 3. Hubo 2 atascos de 15 s en las 6 campañas, ninguno bloqueante (ver `TESTING.md`).
- **Colisiones decorativas:** troncos y postes ya tienen collider (`LevelColliderSetup`); el filtro anterior buscaba "tree" y también descartaba lo que dice "street". Los alambres y cables siguen sin collider por decisión: son decorativos y bloquearlos podría cerrar rutas.
- **Animator y combate manual:** no se revisaron de punta a punta a mano.

**Qué agrega el bot:** apunta, recibe daño real y muere de verdad, así que encontró bloqueos que la prueba completa no podía ver (zombies encerrados, falta de munición). Sigue siendo un programa: no dice si el juego es cómodo, claro o divertido.

**Qué no cubre la prueba completa:** camina con colisiones reales, pero no apunta. Mata zombies y baja la vida del jefe llamando a sus métodos directamente, mantiene vivo al jugador, acelera las oleadas ×4, se salta los disparos del tutorial y llama a los métodos de los menús en lugar de pulsar botones. Por eso no prueba la puntería ni la sensación de juego.

---

## Área 1 · Jugador: movimiento, cámara y opciones

**Archivos:** `FPS_PlayerController.cs`, `Core/GameInput.cs`, `UI/GamepadMenus.cs`, `Weapons/CameraRecoil.cs`, `GameSettings.cs`, `Options_Panel.cs`. También conviene conocer `Player/PlayerHealth.cs` y `Player/PlayerDeathCamera.cs`.

**Qué hace**
- Mueve al jugador con `CharacterController`: 6 m/s caminando y 9 m/s corriendo, sin correr hacia atrás.
- Aplica gravedad propia (−19.6 m/s²) y salto calculado con `v = √(2·g·h)`.
- Gira el cuerpo en horizontal y la cámara en vertical, con límite de ±85°.
- Agrega head bob desactivable, zoom del rifle (FOV 75°) y conversión del FOV horizontal de 90° a vertical.
- `CameraRecoil` calcula retroceso y sacudida como una rotación aparte que se suma a la mirada.
- Guarda las opciones en PlayerPrefs y las aplica antes de cargar la primera escena.
- Acepta teclado y ratón o control sin elegir nada: `GameInput` los lee y `GamepadMenus` adapta menús y textos.

**Conceptos clave:** `CharacterController.Move` con `deltaTime` · por qué el delta del ratón no lleva `deltaTime` · normalización con `ClampMagnitude` · jerarquía cuerpo/cámara y cuaterniones · suavizado exponencial `1 - e^(-k·dt)` · PlayerPrefs · propiedades con validación · `RuntimeInitializeOnLoadMethod`.

**Cubre:** GDD §5 (movimiento), §14, §15, §16 (opciones), §24. Rúbrica: Controles; Movimiento y físicas 3D; Cámara 3D; sobresalientes (configuración de controles, opciones gráficas y de audio, accesibilidad).

**Preguntas probables**

1. **¿Cómo normalizas el movimiento respecto al tiempo?** `controller.Move(move * Time.deltaTime)` en `FPS_PlayerController.Move`: `move` está en m/s, así que recorre lo mismo a cualquier FPS. La gravedad también lo usa, para sumar velocidad.
2. **¿Por qué `mouse.delta` no se multiplica por `deltaTime`?** Porque ya son píxeles movidos en ese cuadro. Multiplicarlo haría que la sensibilidad cambiara con los FPS (`FPS_PlayerController.Look`).
3. **¿Por qué el jugador no corre más en diagonal? ¿Y por qué no corre hacia atrás?** `Vector2.ClampMagnitude(input, 1f)` limita la longitud del input a 1. Sin eso, W+D daría ≈1.41, un 41 % más rápido. Correr exige `input.y > 0`, así que hacia atrás no se puede.
4. **¿Cómo funciona el salto?** Si está en el suelo y se presiona Espacio, `verticalVelocity = √(jumpHeight · −2 · gravity)`, la fórmula que alcanza 1 m de altura. Después la gravedad la reduce en cada cuadro. En el suelo se fija en −2 para mantenerlo pegado.
5. **¿Por qué usar `CharacterController` y no `Rigidbody`?** Da control directo y respuesta inmediata, resuelve colisiones y escalones sin fuerzas, y a cambio la gravedad se programa a mano. La cámara, hija de la cápsula, tiene near clip de 0.05.
6. **¿Cómo evitas que el retroceso pelee con el ratón?** `CameraRecoil` no mueve la cámara: expone `Offset`, y `FPS_PlayerController.UpdateCamera` hace `Quaternion.Euler(pitch, 0, 0) * kick`. El `pitch` del ratón no se altera y el retroceso regresa solo (`CameraRecoil.Update`).
7. **¿Cómo se guardan y validan las opciones?** Propiedades estáticas sobre PlayerPrefs con `Clamp` en el `set`, por ejemplo sensibilidad 0.2–3 en `GameSettings`. `ApplyOnStart` corre con `BeforeSceneLoad`. En `Options_Panel` la bandera `loading` evita volver a guardar mientras se llenan los controles.
8. **¿Cómo funciona la armadura? Ejemplo con 40 de daño y 10 de armadura.** `absorbed = Min(Armor, amount · 0.5)` en `PlayerHealth.TakeDamage`: la armadura paga hasta la mitad y la vida paga el resto. Con 40 y 10, absorbe 10: la armadura queda en 0 y la vida baja 30. La vida se limita a 0 con `Max`.
9. **¿Cómo funciona la cámara?** El cuerpo gira en Y y la cámara, hija del jugador, en X con límite de ±85°. El GDD da el FOV horizontal (90°) y Unity usa el vertical, así que se convierte con `Camera.HorizontalToVerticalFieldOfView` según la proporción de la pantalla. El zoom del rifle se suaviza con `1 − e^(−k·dt)`, que no depende de los FPS.

10. **¿Cómo funciona con control y con teclado a la vez?** El juego no pregunta por el dispositivo, sino por la acción: `GameInput.Jump` es verdadero con Espacio o con A. `GamepadMenus` recuerda cuál se tocó al último, solo para cambiar los textos y seleccionar botones en los menús.
11. **¿Por qué la palanca sí usa `deltaTime` y el ratón no?** El ratón entrega píxeles movidos en ese cuadro. La palanca entrega una posición que se traduce en velocidad (grados por segundo), así que hay que multiplicarla por el tiempo para que gire igual a cualquier FPS (`GameInput.StickLook`).
12. **¿Por qué en Mac hace falta un puente?** El Acer NGR200 se conecta en modo XInput y macOS no lo reconoce. `puente_control.py` lo lee por USB y `NightShift_PadBridge` lo presenta como un `Gamepad`, así que el juego usa el mismo código. Es solo para probar; en Windows no debería hacer falta, aunque falta comprobarlo con un control real.

---

## Área 2 · Armas y combate

**Archivos:** `Weapons/WeaponData.cs`, `Weapon.cs`, `WeaponManager.cs`, `HitResolver.cs`, `MeleeAttack.cs`, `WeaponViewmodel.cs`, `ViewmodelCamera.cs`, `MuzzleFlash.cs`, `ImpactEffects.cs`, `IDamageable.cs`, `Interaction/WeaponPickup.cs`.

**Qué hace**
- Define tres armas por datos (`WeaponData`), con los valores del GDD §5.
- `Weapon` dispara por Raycast desde el centro de la cámara; la escopeta lanza 8 rayos dentro de un cono de 6°.
- `WeaponManager` lee el input y controla recarga y cambio de arma con corrutinas.
- `HitResolver` concentra las reglas de daño: crítico ×2 a la cabeza, sangre o humo.
- `MeleeAttack`: tecla V, 40 de daño en un cono de 1.5 m, con empuje; funciona aunque se esté recargando.
- Animaciones del arma por código, un pool de partículas de impacto y una segunda cámara que dibuja solo el arma.

**Conceptos clave:** Raycast y `RaycastNonAlloc` · interfaz `IDamageable` y polimorfismo · `GetComponentInParent` · corrutinas y `StopCoroutine` · cadencia con `Time.time` · `OverlapSphere` + ángulo · pooling de partículas · `[Serializable]` y datos separados de la lógica · capas y `cullingMask`.

**Cubre:** GDD §5 (disparo, recarga, cambio, melee), §17, §18. Rúbrica: Gameplay principal; Sistemas de juego (límites y validaciones); Audio y feedback.

**Preguntas probables**

1. **Explica un disparo paso a paso.** `WeaponManager.TryFire` valida recarga, cambio, cadencia y munición. `Weapon.Fire` fija la siguiente hora de disparo, resta una bala y, por cada perdigón, calcula dirección, busca impacto y llama a `HitResolver.Apply`; al final lanza eventos.
2. **¿Cómo funciona `IDamageable` y por qué se usa?** Es un contrato: `TakeDamage(amount, hitPoint, hitNormal)`. Lo implementan `Zombie_Hitbox`, `BossHitbox`, `BossController`, `ExplosiveBarrel`, `Object_Hitbox` y `PlayerHealth`, así el arma daña sin conocer el tipo concreto: `col.GetComponentInParent<IDamageable>()` en `HitResolver.Apply`. `Zombie_Controller` no la implementa directamente: el daño le llega por su hitbox.
3. **¿Cómo se controla la cadencia?** `nextShotTime = Time.time + 1 / fireRate` e `IsReadyToFire` compara contra `Time.time` (`Weapon.Fire`). No hace falta un temporizador por cuadro.
4. **¿Cómo funciona la recarga y qué pasa si cambias de arma?** `WeaponManager.ReloadRoutine` es una corrutina que anima durante `reloadTime` y al final llama `FinishReload`. Las balas se transfieren solo al terminar, y `CancelReload` detiene la corrutina: cancelar no da balas.
5. **¿Qué significa 15+1?** Una bala en la recámara: con balas restantes caben 16; con el arma vacía, solo 15 (`Weapon.ReloadCapacity`). `CanReload` exige reserva > 0 y espacio.
6. **¿Por qué se divide el daño entre `hitbox.multiplier`?** La cabeza del prefab trae 1.5 y `Zombie_Hitbox` lo aplica. Para que el resultado sea el ×2 del GDD, `HitResolver.Apply` calcula el daño final y lo divide antes. Pistola: 15 al cuerpo, 30 a la cabeza.
7. **¿Cómo funciona la dispersión?** `insideUnitCircle * tan(ángulo)` da un desvío dentro del cono, que se suma a `forward` y se normaliza (`Weapon.SpreadDirection`). Un caminante (60) puede morir de un escopetazo: 8 × 12 = 96 si entran todos los perdigones.
8. **¿Cómo detecta enemigos el golpe cuerpo a cuerpo?** `OverlapSphereNonAlloc` de 1.5 m, filtra con `Vector3.Angle` a la mitad de un cono de 100° y usa un `HashSet` para golpear una sola vez a cada zombie, que tiene varios colliders (`MeleeAttack.Swing`).
9. **¿Por qué el arma no atraviesa las paredes?** Porque se dibuja con otra cámara. `CombatSetup.SetupViewmodelCamera` pone las armas en la capa `Gun`, la quita de la cámara principal y crea `Camara_Arma`, que dibuja solo esa capa, encima de todo y limpiando solo la profundidad. `ViewmodelCamera` copia el FOV de la principal para que el zoom del rifle también se aplique al arma. **Se encontró y corrigió:** con una sola cámara, el arma se metía en las paredes.
10. **¿Cómo se consiguen la escopeta y el rifle?** `WeaponPickup` se recoge con E, llama a `WeaponManager.Unlock` y lanza `arma_escopeta` o `arma_rifle`. `FlowSetup` los pone como pasos del objetivo. **Se encontró y corrigió:** eran opcionales y se podía llegar al final sin ellos; ahora la escopeta es obligatoria en el Nivel 1 y el rifle en el Nivel 2.

---

## Área 3 · Enemigos e IA

**Archivos:** `Zombie_Controller.cs`, `Zombie_Hitbox.cs`, `Object_Hitbox.cs`, `Zombies_Manager.cs`, `Editor/Setup/ZombieAnimatorSetup.cs`.

**Qué hace**
- Máquina de estados con `enum` + `switch`: Idle, Siege, Chase, Attack, Search, Charge y Dead.
- Tres tipos configurados por datos: Caminante, Corredor (zigzag) y Tanque (embestida; nunca pierde al jugador).
- Los zombies de oleada van por el jugador o a la barricada; pierden al jugador a más de 25 m o sin camino durante 5 s.
- Optimización: decide cada 0.2 s, cada 1 s a más de 40 m, y apaga el Animator si además no se ve.
- `Zombies_Manager`: object pooling, máximo 20 activos, oleadas y selección de spawners.
- Barricada del Nivel 1 con vida 300, 2 de daño por golpe (× dificultad) y un golpe por zombie cada 2.5 s.

**Conceptos clave:** `NavMeshAgent`, `SetDestination`, `CalculatePath` y `NavMeshPathStatus` · FSM · object pooling · corrutinas con `WaitForSeconds` · `Animator` y `StringToHash` · colliders por parte del cuerpo · `MaterialPropertyBlock` · `SamplePosition` y `Warp` · `NavMeshObstacle` con carve.

**Cubre:** GDD §5 (oleadas), §12, §19, §20. Rúbrica: Enemigos / obstáculos / IA; IA / Navegación; Optimización; Nivel y progresión.

**Preguntas probables**

1. **Explica la máquina de estados.** `enum State` y `switch` en `Zombie_Controller.TickAI`. Idle → Chase si quiere al jugador o recibe daño; Chase → Attack en alcance; Chase → Search si lo pierde 5 s; Search → Idle tras esperar 3 s; cualquiera → Dead. `SetState` centraliza el cambio y lleva la cuenta de perseguidores para la música.
2. **¿Por qué la IA no decide en cada `Update`?** Por costo. `Update` compara contra `nextTickTime` y ejecuta `TickAI` cada 0.2 s. `UpdateLod` sube a 1 s a más de 40 m y apaga el Animator si no se ve.
3. **¿Cómo detecta al jugador?** `WantsPlayer` decide. En el Nivel 1, con la barricada en pie, siempre es falso. Los zombies de oleada tienen al jugador como `target`, así que `ForcedOnPlayer` los manda por él a cualquier distancia. La regla `dist <= detectionRadius && PathToPlayerComplete()` aplica en un zombie sin `target` y al buscarlo. `PathToPlayerComplete` usa `agent.CalculatePath` como máximo dos veces por segundo.
4. **Muéstrame el estado Busca.** Es real y se puede ver. En `UpdateChase`, si el zombie no recibió daño y el jugador está a más de 25 m o sin camino, suma tiempo; a los 5 s entra `StartSearch`: va a la última posición conocida y espera 3 s. Si lo detecta (15 m y camino completo), vuelve a perseguir. Si no, pasa a Idle, y como un zombie de oleada tiene al jugador como `target`, en el siguiente tick reanuda la persecución; así la oleada nunca se atora. **Se encontró y corrigió:** antes no se activaba nunca, porque `ForcedOnPlayer` impedía perderlo. Ahora solo el daño (`provoked`) lo mantiene pegado y el Tanque nunca lo pierde.
5. **¿Qué es object pooling y por qué usarlo?** Reutilizar objetos en lugar de crear y destruir, para evitar picos de `Instantiate` y basura. `Zombies_Manager.TakeFromPool` saca de un `Stack` o crea uno nuevo hasta el límite; `RecycleZombie` lo desactiva y regresa. Al reutilizarlo, `ResetZombie` restaura todo su estado.
6. **¿Cómo se respeta el límite de 20?** `RunWave` espera con `while (active.Count >= maxActive) yield return null`, y la oleada sigue cuando se libera un lugar. Ojo: los que están en animación de muerte cuentan como activos durante 3 s.
7. **¿Por qué el daño llega 0.8 s después?** Para acercarse al golpe de la animación y permitir esquivar: `HitPlayerAfterDelay` espera `hitDelay` y vuelve a medir la distancia. Si el jugador ya se alejó más de `attackRange + 0.5`, no hay daño.
8. **¿Cómo funcionan el zigzag y la embestida?** El corredor elige un desvío lateral con `Cross(up, forward)` cada 0.5 s y a menos de 4 m va directo. El tanque embiste si está a 6–10 m, pasó el cooldown de 6 s y un Raycast confirma línea directa (`CanCharge`), con velocidad ×4 hasta 1.6 s. **Se encontró y corrigió:** recibir un disparo interrumpía la embestida; ahora `Provoke` no cambia de estado si ya está en Chase, Attack o Charge.
9. **¿Por qué en el Nivel 1 los zombies no me atacan aunque les dispare?** Es una decisión de diseño: mientras la barricada está en pie, `HasBarricadeGoal` hace que `WantsPlayer` sea falso. Recibir daño lo marca `provoked` y lo manda a Chase, pero `UpdateChase` lo regresa a golpear la barricada. Cuando cae, todos van por el jugador.
10. **¿Qué pasa cuando cae la barricada?** `Object_Hitbox.Die` baja `standingCount` y `Collapse` la oculta sin destruirla. `BarricadeStanding` queda falso y los zombies pasan a `ForcedOnPlayer`. No es derrota: la derrota es vida 0.
11. **¿Qué es el NavMesh y cómo se genera aquí?** Es una malla de zonas caminables. `NightShiftLevelBuilder.BakeNavMesh` agrega un `NavMeshSurface` en modo Volume del tamaño de la región, usando colliders físicos. En ejecución, la reja, la cerca y los pilares usan `NavMeshObstacle` con carve para abrir o cerrar huecos sin volver a hornear.
12. **¿Qué pasa si un zombie aparece fuera del NavMesh?** `Zombies_Manager.Spawn` usa `NavMesh.SamplePosition` a 3 m para ponerlo sobre la malla. `ResetZombie` intenta `Warp` y, si sigue fuera, registra una advertencia. `AgentReady` protege toda llamada al agente para no generar excepciones.
13. **¿Cómo funcionan las animaciones?** El Animator recibe `Speed` para decidir entre quieto, caminar y correr, y `MoveSpeed` para ajustar el clip y que el corredor no patine (`Zombie_Controller.SetLocomotion`). La carrera y la embestida del jefe son clips generados a partir de `Walking_2`; el aturdido y el golpe usan `Agonizing_1` y `Attack_2`. `PlayAttack` reinicia el clip si ya está atacando, para no dejar un trigger armado. **Se encontró y corrigió:** las mezclas tardaban más de 2 s y al detenerse seguía caminando en su lugar; `ZombieAnimatorSetup` dejó transiciones de 0.2 s y un regreso a quieto. Falta revisarlo a mano de punta a punta.
14. **¿Qué hicieron para optimizar?** Pool de 20 zombies, creado completo al cargar (`PrewarmPool`) para no instanciar durante la oleada; IA a 0.2 s y 1 s; Animator apagado si está lejos y fuera de cámara; consultas `NonAlloc`; pool de partículas; ciudad recortada en `CullOutside`; sin sombras en las luces puntuales de nivel; `farClipPlane` de 250 m. Los colliders de la ciudad son estáticos: no se simulan, solo participan en consultas. `LevelOptimizeSetup` cambió 639 `MeshCollider` de utilería por cajas, sin una mejora de FPS demostrable; una versión más agresiva cerró un paso y se descartó. Los FPS medidos están en *Limitaciones conocidas*. Pendiente: las herramientas no hornean occlusion culling.
15. **¿Qué pasa si un zombie queda encerrado?** La oleada no terminaría nunca. `CheckTrapped` revisa cada zombie: si lleva 20 s casi en el mismo lugar sin poder atacar, `Zombies_Manager.RelocateTrapped` lo regresa a un punto de aparición. Además, si lleva 10 s sin camino completo hacia el jugador, `RelocateToReachable` lo regresa a un punto desde donde sí lo hay; si no existe ninguno, se queda donde está. **Se encontró y corrigió:** el bot quedó atorado porque un punto del Nivel 2 estaba en una isla del NavMesh; se movió ese punto y se dejó esta red de seguridad.
16. **¿Cómo daña un zombie a la barricada?** En `UpdateIdle`, al iniciar el golpe, programa el daño 0.5 s después y llama a `Object_Hitbox.StrikeFrom`; `Strike` permite un golpe por zombie cada 2.5 s. **Se encontró y corrigió:** el daño dependía de que la mano chocara con el collider; en una corrida, dos zombies pasaron casi media hora junto a la barricada y apenas bajó. Al hacer el golpe confiable se bajó de 5 a 2 de daño, porque con 5 caía demasiado rápido.

---

## Área 4 · Flujo de juego, objetivos, checkpoints y guardado

**Archivos:** `Flow/*` (`LevelDirector`, `ObjectiveStep`, `WaveDefinition`, `CheckpointSystem`, `Checkpoint`, `SaveSystem`, `Difficulty`, `GameStats`, `EndGameController`, `ExitZone`, `PlayerZone`, `ObjectivePickup`), `Interaction/*`, `Pickups/*`, `Player/PlayerInteractor.cs`, `Player/PlayerInventory.cs`.

**Qué hace**
- `LevelDirector` ejecuta los pasos de cada nivel en una corrutina y actualiza objetivo y radio.
- `EndGameController` decide derrota, victoria de nivel y victoria final.
- Checkpoints en memoria: los de los marcadores y uno automático al cumplir cada paso del objetivo; reintentar no recarga la escena.
- En el Nivel 2 los generadores piden el rifle y la reja roja pide tarjeta y los 3 generadores encendidos.
- Guardado de progreso en JSON y de dificultad en PlayerPrefs (y en el JSON, para **Continuar**).
- Interacción con E por Raycast y una clase base abstracta (`Interactable`).
- Objetos con la regla "si está al máximo, no se consume".

**Conceptos clave:** corrutinas anidadas (`yield return` de otro `IEnumerator`) · datos serializables · PlayerPrefs vs. JSON (`JsonUtility`, `persistentDataPath`) · clases abstractas y herencia · triggers y Rigidbody cinemático · `Time.timeScale` · `try/catch` en E/S de archivos.

**Cubre:** GDD §4, §5 (interactuar, vida), §6, §7, §10, §17, §18, §19, §24. Rúbrica: Gameplay principal (ciclo); Sistemas de juego; Nivel y progresión; Menús y flujo; sobresalientes (dificultad seleccionable).

**Preguntas probables**

1. **¿Cómo avanza un nivel?** `LevelDirector.RunSteps` recorre la lista y hace `yield return RunStep(step)`; el `switch` devuelve la corrutina según `StepKind`. Al terminar la lista llama a `CompleteLevel`.
2. **¿Cómo cuentan los generadores? ¿Qué pasa si recojo algo antes de tiempo?** `Generator` lanza `ObjectiveEvent("generador")` y `LevelDirector.OnObjectiveEvent` lo cuenta en un diccionario, esté activo el paso o no. `Collect` compara contra la meta e inicia una oleada por cada generador. Si recogiste las llaves antes, el paso ve el conteo y sigue de inmediato: el nivel no se atora.
3. **¿PlayerPrefs o JSON? ¿Qué va en cada uno? ¿Y si el archivo está dañado?** PlayerPrefs para valores sueltos: opciones y dificultad. JSON (`nightshift_save.json` en `persistentDataPath`) para el progreso, que incluye estructuras y arreglos: nivel, dificultad, armas (`WeaponManager.State`) y estadísticas. `SaveSystem.Load` captura el error y empieza de cero; si `Save` no puede escribir, el juego sigue sin guardar.
4. **¿Cómo funciona reintentar desde checkpoint?** `LevelDirector.RetryFromCheckpoint` no recarga la escena, de modo que puertas, generadores y llaves se conservan. Detiene la corrutina, reinicia las oleadas a medias, restaura al jugador, devuelve al jefe a su lugar y repite el paso actual. `CheckpointSystem.RestorePlayer` deja la vida en 100 y la armadura del checkpoint. Después `EndGameController` lanza `PlayerRespawned`. **Se encontró y corrigió:** se perdían las armas recogidas después del checkpoint, y como el objeto ya no existía, no se podían recuperar. Ahora se conservan y, por arma, queda la mayor munición entre la guardada y la actual.
5. **¿Por qué se apaga el `CharacterController` al teletransportar?** Porque si está activo sobrescribe la posición asignada por `transform`; se apaga, se mueve y se enciende (`CheckpointSystem.RestorePlayer`).
6. **¿Qué evita que una oleada se repita al reintentar?** Cada oleada tiene un estado `NotStarted`, `Running` o `Cleared`. `Zombies_Manager.ResetForCheckpoint` deja `Cleared` las terminadas y regresa a `NotStarted` las incompletas. `SurviveWaves` salta las `Cleared`, y en `RetryFromCheckpoint` el `Mathf.Max` entre el paso actual y el del checkpoint impide que el objetivo retroceda.
7. **¿Qué diferencia hay entre Reintentar y Reiniciar nivel?** Reintentar sigue en el mismo mundo. Reiniciar (`EndGameController.RestartLevel`) borra el checkpoint y recarga la escena con `SceneManager.LoadScene`: todo vuelve a empezar. Los checkpoints están en memoria; el progreso, en JSON.
8. **¿Cómo se pausa el juego en las pantallas de fin? ¿Cómo funcionan sus animaciones?** `EndGameController.Freeze` pone `Time.timeScale = 0`, apaga el input, libera el cursor y desactiva `Pause_Menu`. Lo que debe seguir animándose usa tiempo sin escala, como `WaitForSecondsRealtime` y `unscaledDeltaTime`.
9. **¿Qué evita que el juego quede congelado al cambiar de escena?** Tres puntos restablecen `timeScale`: `EndGameController.Load`, `Pause_Menu.OnDestroy` y `Menu_Title.Start`. `FPS_PlayerController` restaura el input en `Awake` y el cursor en `Start`.
10. **¿Cómo funciona la interacción con E?** `PlayerInteractor.FindTarget` lanza un `RaycastNonAlloc` de 2.5 m que busca un `Interactable` en el collider o sus padres; un sólido más cercano lo tapa. Cada subclase (`Door`, `Generator`, `KeyItem`, `WeaponPickup`) define `Prompt` e `Interact`.
11. **¿Cómo evitas gastar un botiquín con la vida llena?** `Heal`/`AddArmor`/`AddAmmo` devuelven `false` si ya está al máximo. `Pickup.TryCollect` solo destruye el objeto si `Apply` devuelve `true`; si no, muestra un aviso. `OnTriggerStay` reintenta cada 0.5 s por si recibes daño encima.
12. **¿Cómo se aplica la dificultad y qué afecta?** `Difficulty` guarda el modo en PlayerPrefs y expone multiplicadores: Fácil ×0.75 vida y daño, ×1.5 munición; Difícil ×1.25 vida, ×1.5 daño, ×0.75 munición. Los usan `Zombie_Controller` (vida y daño), `BossController` (vida en `Activate`, daño en `DamagePlayer`), `AcidPool` (daño) y `Pickup` (munición, con mínimo 1). Los barriles no. **Continuar** la recupera con `SaveSystem.ApplySavedDifficulty`.
13. **¿Cómo se cruza la barricada para buscar las llaves?** Al terminar la resistencia, `LevelDirector.HoldOut` llama a `Object_Hitbox.OpenPassage`, que apaga sus colliders, su obstáculo y su barra de vida. **Se encontró y corrigió:** si la barricada seguía en pie, su collider cerraba el paso a las llaves y a la escopeta. `passageOpen` evita que se vuelva a cerrar al reintentar.
14. **¿Qué pasa si me quedo sin balas?** Queda el golpe V y, si hay zombies vivos y te quedan menos de 6 balas en total, `Zombies_Manager.UpdateEmergencyAmmo` crea una caja de pistola cerca de ti, una a la vez y cada 25 s como máximo; `PickupFactory.PointNearPlayer` revisa con NavMesh y `Linecast` que puedas llegar. Contra el jefe, `BossController.UpdateAmmoSupply` hace lo mismo con el rifle. **Se encontró y corrigió:** con la barricada en pie, el golpe V no alcanzaba a los zombies del otro lado y sin balas la partida se atoraba.
15. **¿Puedo saltar la barricada?** No mientras resiste: el jugador alcanza 1.4 m y `Object_Hitbox.RaiseBlockingCollider` sube el collider a 2.5 m (los disparos lo ignoran); `KeepPlayerBehind` queda de respaldo. El botín, mientras resiste, siempre cae de este lado (`Zombie_Controller.ReachableDropPoint`).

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

1. **¿Cómo se actualiza el HUD?** `GameHUD` se suscribe en `OnEnable` y se desuscribe en `OnDisable`. Solo el temporizador, las bajas y los zombies vivos se consultan en `Update`, y el texto solo se reescribe si el valor cambió.
2. **¿Por qué desuscribirse?** El evento es estático y conservaría la referencia a un objeto destruido; al lanzarse, llamaría a un método de un objeto que ya no existe. `GameEvents.Clear` solo corre al entrar a Play (`ResetOnPlay`), así que no reemplaza la desuscripción.
3. **¿Cómo funciona la pausa?** `Pause_Menu.SetPaused`: `timeScale` a 0, `AudioListener.pause`, `InputEnabled = false` y cursor libre. Guarda el input previo en `inputBeforePause` y lo devuelve al reanudar. Durante la cinemática del jefe no entra en juego, porque `BossDeathCinematic` desactiva `Pause_Menu`, igual que `EndGameController` en las pantallas de fin. `Pause_Menu.IsPaused` distingue la pausa de esas pantallas, que también congelan el juego: lo usan `GameSfx` para el clip de pausa y `GameHUD` para esconderse detrás del menú. Al perder el foco (`OnApplicationFocus`) se pausa solo. `OnDestroy` restaura `timeScale` para no dejar congelada la siguiente escena.
4. **¿Por qué la UI sigue funcionando en pausa?** Porque usa tiempo sin escala: `unscaledDeltaTime` y `WaitForSecondsRealtime`, por ejemplo en `GameHUD.Fade`. La música y los clics usan `ignoreListenerPause`, así que se oyen con el juego detenido; la música baja al 40 % (`pausedVolumeFactor`).
5. **¿Cómo sabe el indicador de daño de dónde viene el golpe?** `HudDamageIndicator.Flash` pasa la dirección del atacante al espacio local de la cámara y usa el producto punto contra cada borde. La viñeta se apaga en 0.5 s.
6. **¿Cómo cambia la música a combate?** `Zombie_Controller` lanza `ChasingCountChanged`; también cuentan los que golpean la barricada. Con ≥ 3 entra a combate; regresa cuando hay ≤ 1 durante 4 s, una histéresis que evita que parpadee (`MusicManager.Update`). El crossfade usa dos fuentes y `MoveTowards` (`UpdateVolumes`).
7. **¿Por qué la música sobrevive al cambio de escena y cómo evitas duplicados?** `DontDestroyOnLoad`; si una escena trae otra copia, esta se destruye en `Awake`.
8. **¿Cómo van sincronizadas las capas del jefe?** Arrancan en el mismo instante de audio con `PlayScheduled(dspTime + 0.1)` y siempre suenan; la fase solo cambia cuáles tienen volumen (`StartBossLayers` y `UpdateVolumes`).
9. **¿Por qué un pool de `AudioSource`?** Para no crear objetos en cada disparo. `GameSfx` crea 10 fuentes 2D y 12 3D; `Take` toma una libre o reutiliza la siguiente en turno. El pool 3D usa `spatialBlend = 1` para oír de dónde viene un sonido, y hay 0.6 s entre gritos de alerta para que no griten todos a la vez. Ningún sistema conoce a `GameSfx`: solo lanzan eventos.
10. **¿Por qué `GameSfx` se suscribe en `Start` y no en `OnEnable`?** `Start` corre después de todos los `Awake` y `OnEnable`, lo que protege frente a un `GameEvents.Clear()` durante la carga. Hoy `Clear` solo se llama al entrar a Play, así que es una medida defensiva, no una necesidad.
11. **¿Qué controla el deslizador de efectos?** `GameSettings.SfxVolume` multiplica el volumen en `GameSfx`, `UIAudio`, `PlayerFootsteps`, `AmbientSoundscape`, las voces de zombies y del jefe, y los sonidos de radio y pausa. Las fuentes `Environment` y `Radio_Start`, y las del ambiente, llevan `SfxVolumeBinder`: lo agrega `AmbientSoundscape` al iniciar y aplica `base * SfxVolume` en cada `Update`, así que el cambio se oye en vivo. No cubre lo que ya se lanzó con `PlayOneShot` desde otras fuentes: esos sonidos cortos conservan su volumen hasta terminar. **Se encontró y corrigió:** la estática de radio, los sonidos de pausa, los pasos, el ambiente y los botones lo ignoraban; después, con EFECTOS en 0 % todavía sonaban `Environment` y `Radio_Start`.
12. **¿Qué pasa con el HUD al morir y reintentar?** En las pantallas de fin, `GameHUD`, `ViewmodelCamera` y `CrosshairSpread` escuchan `GameEnded` y se ocultan para no encimarse con los botones. Al reintentar, `PlayerRespawned` vuelve a mostrar HUD y arma, y regresa la música a exploración; la mira revisa en su `Update` que el jugador ya esté vivo. **Se encontró y corrigió:** tras reintentar se quedaba sin mira y con la música de derrota, y en las pantallas de fin el HUD y el arma se encimaban con los botones.
13. **¿Qué pasa en el HUD al recoger munición de otra arma?** `GameHUD.OnAmmo` ignora el evento si no es del arma equipada. **Se encontró y corrigió:** el HUD cambiaba de nombre y de munición, como si hubieras cambiado de arma.

---

## Área 6 · Jefe, niveles y herramientas de editor

**Archivos:** `Boss/*`, `Hazards/*`, `Editor/NightShiftLevelBuilder.cs`, `Editor/NightShiftFPSConverter.cs`, `Editor/NightShiftVerify.cs`, `Editor/Setup/BossSetup.cs`, `Editor/Setup/FlowSetup.cs` (presets), `Editor/Setup/PlayerSetup.cs` (reja y cerca), `Dev/*`.

**Qué hace**
- Jefe de 4000 HP (× dificultad) con FSM propia y 3 fases según su porcentaje de vida.
- Embestida, golpe de área, invocación, regeneración y charcos de ácido, cada uno con telegrafía.
- Barriles con daño por distancia y reacción en cadena; pilares visibles que aturden al jefe.
- Cinemática de muerte de 5 s con cámara temporal, sin HUD ni arma.
- `NightShiftLevelBuilder` genera los niveles 2 y 3 a partir de la ciudad de demo de Synty.
- Verificación, revisión de alcance y pruebas automáticas.

**Conceptos clave:** FSM con `EnterState` y temporizadores · fases monotónicas · `agent.Move` vs. `SetDestination` · `OverlapSphere` · `Invoke` · `Mathf.Lerp` para atenuar daño · scripts de editor (`MenuItem`, `EditorSceneManager`) · idempotencia · horneado de NavMesh · `-executeMethod` y argumentos de línea de comandos.

**Cubre:** GDD §9, §10, §13, §20, §23, §26, §27. Rúbrica: Nivel y progresión; Diseño del escenario 3D; IA / Navegación; Build y estabilidad; sobresalientes (jefe con fases, cinemática).

**Preguntas probables**

1. **¿Cómo cambia de fase el jefe?** `BossController.UpdatePhase` calcula `health / maxHealth` contra 0.60 y 0.25; `if (newPhase <= phase) return` impide regresar a una fase anterior, y `Min(phase + 1, newPhase)` avanza una sola por impacto. El cambio activa `pendingPhaseRoar`: ruge cuando vuelve a Persigue, sin interrumpir un ataque.
2. **¿Por qué tiene 4000 de vida y es inmune al rugir?** **Se encontró y corrigió:** con 1500, el rifle (35 × 9 = 315 de daño/s) lo mataba en unos 4.8 s y las fases apenas se veían. Se subió a 4000, `ApplyDamage` ignora el daño en `Rugido` y cada impacto avanza una fase. Si le disparan dormido, el primer impacto solo lo despierta.
3. **¿En qué se distingue su FSM de la de los zombies?** Tiene otros estados, corre en `Update` con `stateTimer` y separa la entrada al estado (`EnterState`) de su tick (`TickChase`, `TickCharge`...). Las mecánicas de fase corren en paralelo (`UpdatePhaseMechanics`).
4. **¿Cómo funciona la regeneración de la fase 3 y por qué tiene tope?** Suma 5 HP/s con `Min(cap, ...)`, donde `cap` es el 25 % de la vida máxima, para que se acerque al umbral sin sobrepasarlo.
5. **Explica la embestida.** `CargaEmbestida` se detiene 1 s con rugido y luz roja. `Embestida` fija `chargeDir` y avanza con `agent.Move`, que respeta los bordes del NavMesh. Daña una sola vez. Si `HitPillarAhead` detecta un `BossPillar` delante, pasa a `Aturdido` 3 s; si recorrió 16 m o se atoró 0.15 s, a `Recupera`. No usa física de Rigidbody.
6. **¿Cómo ve el jugador los pilares?** `BossSetup.SetupPillars` crea un cilindro con franja verde (`Pilar_Visual`) sobre cada `Marker_Pillar_*`, además del collider y el `NavMeshObstacle`. **Se encontró y corrigió:** eran colliders invisibles; el jefe chocaba con algo que nadie veía.
7. **¿Qué pasa si muero contra el jefe y reintento?** `BossController.OnRetry` limpia corredores y charcos, oculta la barra, lo regresa a su lugar dormido con la vida del inicio de su fase (100, 60 o 25 %) y rearma `BossArenaTrigger`. Despierta al volver a 12 m, si ya toca ese objetivo, o al recibir un disparo. **Se encontró y corrigió:** se quedaba dormido y solo despertaba con un disparo, porque el trigger no se volvía a activar, y conservaba la vida que tenía. La prueba completa ya revisa este caso (`TestBossRetry`).
8. **¿El daño del jefe depende de la dificultad?** Sí. `DamagePlayer` multiplica por `Difficulty.EnemyDamageMultiplier`, y `AcidPool` también. En Difícil, una embestida quita 60 antes de la armadura. **Se encontró y corrigió:** antes su daño era fijo.
9. **¿Cómo se calcula el daño del barril?** `damage * Lerp(1, 0.5, distancia / radio)` (`ExplosiveBarrel.DamageAt`). Un diccionario guarda la distancia mínima por enemigo para no dañarlo por cada collider. La cadena usa `ExplodeDelayed` con 0.15 s y reaparece con `Invoke` a los 40 s.
10. **¿Cómo funciona la cinemática?** `BossDeathCinematic.Play` es una corrutina estática: crea una cámara, copia los ajustes de la principal, la apaga, oculta la cámara del arma y los Canvas, y bloquea el input. Prueba 8 ángulos con `Linecast` para no quedar tapada e interpola 5 s con `SmoothStep`; al final restaura todo. Después `DeathSequence` lanza `jefe_derrotado`. Durante la muerte, `BossController.Die` apaga el daño al jugador, mata a los corredores y borra los charcos.
11. **¿Cómo se construyeron los niveles 2 y 3?** `NightShiftLevelBuilder.Build` copia la ciudad de demo, recorta lo que queda fuera de la zona, la hace de noche, agrega colliders y muros invisibles, hornea el NavMesh, coloca al jugador y los marcadores. `Snap` mueve cada marcador al punto más cercano alcanzable a pie.
12. **¿Cómo evitan que se salten la reja del Nivel 2?** **Se encontró y corrigió, al poner la prueba a caminar:** la reja de 12 m dejaba huecos de 1.6 m, se rodeaba por la montaña y la playa, y la zona de salida quedaba debajo del puente, de modo que cruzarlo por arriba no contaba. `PlayerSetup` ensanchó la reja a 15 m y agrega `MakePerimeterFence` con carve; `FlowSetup` hizo la `ExitZone` tan ancha y alta como el puente. `CheckGateBlocks` falla si con la reja cerrada existe camino a la salida.
13. **¿Por qué el NavMesh tiene radio 0.45?** El jugador mide 0.35 de radio. **Se encontró y corrigió:** con 0.2 salían pasillos por donde el agente pasaba pero el jugador no cabía, y con 0.4 el bot aún se atoraba entre unos barriles. Se cambió en `NavMeshAreas.asset` y `LevelPolishSetup.Rebake` volvió a hornear los tres niveles.
14. **¿Qué hace la prueba completa y cómo no afecta al juego normal?** Solo se activa si existe `-nightshiftFull` (`NightShift_FullRunTest.Boot`). `WalkTo` camina con `CharacterController.Move` siguiendo el NavMesh, con colisiones reales. `ExerciseWeapon` dispara y recarga cada arma recogida, y hay reintento en el Nivel 1 y contra el jefe. Cierra con código 0 si no hubo errores. Si no logra llegar caminando, lo registra como falla y solo entonces se teletransporta para seguir. Límites: ver *Limitaciones conocidas*.

---

## Demo de 5 minutos

**Antes de presentar**
- Usa la build de `NightShift/Builds/` y prueba el volumen. **Si la defensa es en Windows, ejecuta el `.exe` antes en esa máquina:** compiló, pero nunca se ha corrido en Windows.
- En esa máquina, termina los niveles 1 y 2 en **Fácil** para que **Continuar** cargue el Nivel 3 con todas las armas. Hazlo al final de tus pruebas: **Nueva partida** y las pruebas automáticas borran ese guardado.
- Respalda `nightshift_save.json` (en `Application.persistentDataPath`). Para restaurarlo hay que cerrar el juego, porque `SaveSystem` mantiene los datos en memoria.
- Graba un video del recorrido completo por si algo falla.

El Nivel 3 va primero porque **Nueva partida** borra el guardado que permite llegar a él con **Continuar**.

| Minuto | Qué mostrar | Qué decir |
|---|---|---|
| 0:00–0:30 | Menú: Opciones (sensibilidad, head bob, volúmenes) y Créditos. Abrir **Nueva partida**, ver las dificultades y **Cancelar**. | Concepto y motor (Unity 6, Built-in). Opciones en PlayerPrefs, progreso en JSON. |
| 0:30–2:00 | **Continuar** → Nivel 3: rifle con zoom, tanque, barril explosivo, jefe, embestida contra un pilar. | NavMesh + FSM, `IDamageable`, fases del jefe, inmunidad al rugir, telegrafía y música por capas. |
| 2:00–2:30 | Morir contra el jefe y usar **Reintentar desde checkpoint**. | Derrota con estadísticas y restauración sin recargar la escena: el jefe vuelve dormido con la vida del inicio de su fase y las armas se conservan. |
| 2:30–3:00 | Esc: pausa y opciones. Regresar al menú principal. | `Time.timeScale = 0`, efectos en pausa, música al 40 % e input bloqueado. |
| 3:00–3:30 | **Nueva partida** → tutorial: 6 disparos al Target y la puerta de SALIDA. | Tutorial integrado; se conservan las opciones y se reinicia el progreso. |
| 3:30–5:00 | Nivel 1: barricada, oleada, hitmarker, recarga, culatazo con V, recoger munición. | Pooling, oleadas, HUD por eventos y por qué los zombies golpean la barricada aunque les dispares. |

**Cuidados**
- **El jefe no despierta al acercarte hasta terminar las 2 oleadas.** Terminarlas antes es la ruta normal. Si no alcanza el tiempo, puedes dispararle desde lejos, porque el primer impacto solo lo despierta, pero tiene consecuencias: pelearás contra él con las oleadas corriendo, y matarlo no termina el nivel, porque aún hay que eliminar esas oleadas.
- **Para morir rápido:** deja que el jefe te golpee. Un barril a tu lado también sirve: quita casi toda la vida (100 de daño, menos al alejarte). Al reintentar, una oleada a medias empieza de nuevo.
- **No muestres la derrota en el Nivel 1:** mientras la barricada esté en pie, los zombies no atacan al jugador, y hacerla caer toma demasiado tiempo.
- **HAS SOBREVIVIDO** requiere eliminar las 2 oleadas del Nivel 3 además del jefe, así que quizá no alcance el tiempo: muestra esa pantalla en el video.
- **Esc no hace nada durante la cinemática del jefe:** `BossDeathCinematic` desactiva `Pause_Menu` hasta que termina, así que no parece un fallo si alguien lo prueba.
- **Plan B:** si falla la build, usa el video. En el editor se puede abrir la escena de un nivel y presionar Play, pero sin guardado se empieza solo con pistola.
