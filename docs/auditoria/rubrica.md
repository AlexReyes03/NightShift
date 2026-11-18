# Night Shift: auditoría contra la rúbrica

Auditoría independiente de solo lectura. No se usó ninguna calificación anterior.

**Referencias**
- `c8:N` = línea N de `gdd/docnow/c8.txt` (GDD v1.3).
- Rutas `.cs` relativas a `NightShift/Assets/Scripts/`.
- Capturas relativas a `final12/`.

**Escala de la rúbrica:** 100 % funciona bien, 75 % detalles menores, 50 % parcial, 25 % no funciona, 0 % no existe.

**Fuentes de la rúbrica:** `rubrica.md` y `chunk.json`. Se compararon bloque por bloque: el JSON no agrega texto normativo. La imagen adjunta no se descargó; es decorativa por su tamaño y su posición (`block_width` 336, debajo del título). No se pudo abrir para confirmarlo.

## 1. Resultado

| Sección | Máx. según suma de filas | Máx. declarado | Puntaje |
|---|---:|---:|---:|
| A. Generales sin defensa | 73 | 65 | 72.00 |
| A. Defensa individual | 5 | 5 | Sin evaluar |
| B2. Específicos 3D | 32 | 30 | 30.25 |
| **Total evaluado** | **105** | | **102.25** |

**La rúbrica no cuadra.** Declara 70 + 30 = 100, pero sus filas suman 78 + 32 = 110. Hay que preguntar al profesor cómo normaliza.

| Conversión a 100 (A × 70/78, B2 × 30/32) | Puntaje |
|---|---:|
| Con defensa 5/5 | 97.46 |
| Con defensa 0/5 | 92.97 |

## 2. Limitaciones de la evidencia

- **Cambios más nuevos que las builds.** `Boss/BossController.cs`, `UI/GameHUD.cs` y `Zombies_Manager.cs` son de las 23:48. `Scenes/Nivel_3.unity` es de las 23:53. La zip de Windows es de las 23:24 y la app de macOS de las 23:05.
- **Sin compilar al momento de revisar.** `Library/ScriptAssemblies/Assembly-CSharp.dll` es de las 23:25, anterior a esos scripts. El tambaleo del jefe, su luz, el aviso más chico y los 25 s de la munición se revisaron solo leyendo código.
- **Corridas usadas:** smoke, full, bot n1, n2, d y f, y media en macOS. Reportan 0 errores y excepciones. Cada bot registra entre 1 y 2 "fallas" de atasco, ninguna bloqueante.

## 3. Criterios generales

| # | Exige (cita) | GDD | Juego | Puntos | Justificación | Para el máximo o riesgo |
|---|---|---|---|---:|---|---|
| 1 | "un objetivo claro y una mecánica principal completamente funcional" | c8:107, 218, 151–157 | HUD de objetivo (`n1/08`, `n1/20`); `Weapons/Weapon.cs:63-86`; `Flow/LevelDirector.cs:106-120` | 5/5 | Objetivo visible con distancia y disparo probado con entrada simulada. | Ya en máximo. |
| 2 | "acción → consecuencia → progreso/recompensa" | c8:132, 512 | Botín en `Zombie_Controller.cs:682-688`; pasos en `LevelDirector.cs:106`; stats en `n1/13` | 5/5 | Combate, botín, objetivo, pantalla y siguiente nivel se vieron de punta a punta. | Ya en máximo. |
| 3 | "Las principales mecánicas descritas en el GDD fueron implementadas" | c8:144–215, 624–633 | Las 8 MVP en código. Cobertura en `n1/bot_report.txt`: 3 armas, V, saltos, recargas, cambios, E, recogidos | 5/5 | Todas las mecánicas MVP están y se ejercitaron. | Ya en máximo. Corregir c8:507 (ver sección 8). |
| 4 | "Los controles responden correctamente al input" | c8:380–416 | `Core/GameInput.cs` (teclado, ratón y control), `FPS_PlayerController.cs:74-116`, `WeaponManager.cs:68-92`; `Dev/NightShift_GamepadTest.cs`; bot con Keyboard y Mouse virtuales (`Dev/NightShift_BotPlay.cs:283-284`) | 3/3 | Toda acción pasa por el Input System y se probó con eventos de dispositivo. | Ya en máximo. |
| 5 | "velocidad y sensibilidad... permiten jugar cómodamente" | c8:148, 416 | 6 y 9 m/s; 0.12 °/px; multiplicador 0.2–3 (`GameSettings.cs:19-23`) | 2/2 | Valores razonables y configurables. | Ya en máximo. Comodidad no confirmada por personas. |
| 6 | "normalizado respecto al tiempo (deltaTime o equivalente)" | c8:148 | `FPS_PlayerController.cs:117,120`; el ratón sin dt es correcto (`:86`); NavMesh en los zombies | 3/3 | Movimiento y gravedad usan deltaTime. | Ya en máximo. |
| 7 | "sistema de vida, puntuación, recursos, tiempo, objetivos" | c8:207–215, 506 | `Player/PlayerHealth.cs`, `Weapons/Weapon.cs`, oleadas, temporizador, objetivos | 3/3 | Tiene todos esos sistemas salvo puntuación, que no es obligatoria. | Ya en máximo. |
| 8 | "Los valores reaccionan correctamente" | c8:210, 430–447 | `PlayerHealth.cs:55-72`; captura `full/04` (vida 70); armadura 5 y vida 85 en `n1/31` | 3/3 | Vida, armadura, munición, bajas y jefe cambian en vivo. | Ya en máximo. |
| 9 | "límites y validaciones adecuadas" | c8:210, 510 | Clamps en `Weapon.cs:37-52`, `PlayerHealth.cs:67,81,90,98`; `Pickup.cs:82-91`; `GameSettings.cs` | 2/2 | No hay valores fuera de rango y el objeto no se consume si el recurso está lleno. | Ya en máximo. |
| 10 | "condiciones claras de victoria y derrota" | c8:216–222 | `Flow/EndGameController.cs:40-73`; `n1/17`, `n1/41` | 2/2 | Vida 0 y jefe derrotado, con pantallas propias. | Ya en máximo. |
| 11 | "por lo menos 3 niveles/escenarios completamente jugables de inicio a fin" | c8:279–296 | Build list con 5 escenas; bots n1, n2, d y f ganan la campaña | 3/3 | Tres niveles completados con entrada simulada en tres dificultades. | Ya en máximo. |
| 12 | "progresión, incremento de dificultad o evolución" | c8:225–242, 515–536 | YAML: oleadas 4–6, 8–12, 12–17; intervalo de 1.5 a 0.7 s; escopeta, rifle y tanque | 3/3 | Coincide con el GDD; las tablas de oleadas se revisaron en YAML. | Ya en máximo. Ver riesgo de balance, sección 7. |
| 13 | "segundo nivel... que modifique la experiencia" | c8:287–290 | Nivel 2 abierto con generadores y tarjeta (`n1/16`, `n1/20`), distinto a la barricada | 2/2 | Cambia tipo de objetivo, espacio y arsenal. | Ya en máximo. |
| 14 | "información necesaria para jugar" | c8:428–459 | `n1/08`, `n1/28`: vida, armadura, munición, objetivo, marcador, jefe | 2/2 | No falta dato alguno. | Ya en máximo. |
| 15 | "HUD responde dinámicamente" | c8:431–456 | `UI/GameHUD.cs:208-281`; RECARGANDO y munición roja en `n1/37`; barra por fase en `n1/31` y `n1/36` | 2/2 | Reacciona a todos los estados. | Ya en máximo. |
| 16 | "legibles, correctamente distribuidos y no interfieren" | c8:428–459 | En `n1/08` y `n1/21` la estática casi borra el encabezado de radio y aún no aparece el texto. En `n1/08` se apilan "OLEADA 3" y "CHECKPOINT" sobre la zona de combate. `UI/HudRadio.cs:101` da hasta α 0.46 | 0.75/1 | Distribución buena, con dos detalles menores. La reducción del aviso no tiene captura. | Bajar la estática a α ≤ 0.2 y el encabezado por encima del ruido; recapturar. |
| 17 | "coherencia con la dirección artística" | c8:585 | Misma tipografía, panel oscuro y acentos en `n1/01`, `n1/07`, `n1/17`, `n1/41` | 2/2 | Sistema visual único. | Ya en máximo. |
| 18 | "menú principal funcional" | c8:461 | `Menu_Title.cs`; los 5 botones tienen OnClick en YAML; Nueva partida probada por el bot | 2/2 | Funciona. | Ya en máximo. Continuar, Opciones y Créditos no tienen captura de esta tanda. |
| 19 | "menú de pausa funcional" | c8:462 | `Pause_Menu.cs`; en las 4 escenas jugables; `smoke` da timeScale 0; bot prueba Continuar, Reiniciar y Menú | 2/2 | Funciona. Hasta se pausa solo al perder el foco. | Ya en máximo. |
| 20 | "iniciar, pausar, continuar, reiniciar y finalizar" | c8:222, 461–465 | `n1/bot_log.txt`: líneas 22, 73, 115, 170, 177 | 2/2 | Cada acción se ejecutó con los botones. | Ya en máximo. |
| 21 | "pantalla o estado de victoria / derrota / finalización" | c8:464–465 | `UI/EndScreen.cs:37-69`; `n1/13`, `n1/17`, `n1/41` | 2/2 | Tres pantallas con estadísticas. | Ya en máximo. |
| 22 | "algún desafío mediante enemigos, obstáculos, puzzles, tiempo" | c8:317–347, 350–378 | 3 tipos, jefe de 3 fases, resistencia de 2 min, 3 generadores y tarjeta | 2/2 | Hay desafío. | Ya en máximo. Ver riesgo del Nivel 1, sección 7. |
| 23 | "comportamiento automático o lógica propia" | c8:538–569 | `Zombie_Controller.cs:15,267-275`; `Boss/BossController.cs:25`. Bot: embestidas, aturdidos, invocaciones, charcos | 3/3 | Dos máquinas de estados reales y ejecutadas. | Ya en máximo. |
| 24 | "efectos de sonido relacionados con acciones importantes" | c8:614–619 | `Audio/GameSfx.cs:237-307`; clips asignados en YAML | 2/2 | Cableado completo. | Ya en máximo. Falta revisión de oído. |
| 25 | "música o ambientación sonora acorde" | c8:601–612 | `Audio/MusicManager.cs` y `AmbientSoundscape` en las 4 escenas jugables; clips asignados | 1/1 | Música por contexto con crossfade. | Ya en máximo. Falta revisión de oído. |
| 26 | "feedback visual, sonoro o de animación" | c8:124, 154, 420, 447 | Sangre y flash en `n1/31`; humo en `full/11`; daño en `full/04`; luz de embestida en `n1/29` | 2/2 | Redundante y visible. | Ya en máximo. |
| 27 | "se entrega como ejecutable/build funcional" | c8:97, 633 | macOS corrió la campaña; Windows dio `Build Finished, Result: Success` (`win.log:7524`) y `.exe` PE32+. **Ninguna build contiene el código actual** | 2.25/3 | Hay ejecutable funcional, pero desfasado respecto al código entregable. | Recompilar ambas, repetir smoke, full y un bot, ejecutar el `.exe`. |
| 28 | "comenzar y terminar una partida sin errores" | c8:750 | 4 campañas de bot y full; 0 excepciones | 2/2 | Sin bloqueos en macOS. | Ya en máximo. Confirmar en Windows. |
| 29 | "No se presentan errores graves, cierres inesperados" | c8:750 | 0 excepciones. Queda el aviso `Failed to create agent` al cargar Nivel 3 (1–2 por corrida), sin efecto observado | 2/2 | Nada rompió el juego. | Ya en máximo. Limpiar el aviso. |
| 30 | "demuestra conocer el código y las decisiones técnicas" | c8:654, 718; sin fila en c8:810–846 | `docs/DEFENSA.md` completa, pero **las 6 áreas siguen "(por asignar)"** (líneas 15–20) | Sin evaluar | Se califica en persona. | Asignar áreas y ensayar, ver sección 7. |

## 4. Criterios específicos 3D

| # | Exige (cita) | GDD | Juego | Puntos | Justificación | Para el máximo |
|---|---|---|---|---:|---|---|
| 31 | "movimiento... en los tres ejes" | c8:147–149 | `FPS_PlayerController.cs:114-120`; `Tarima_Tiro`, rampas, `Andamio_*` en YAML | 3/3 | Salto, gravedad y alturas utilizables. | Ya en máximo. |
| 32 | "Colliders, Character Controller, Rigidbody... correctamente configurados" | c8:146, 285, 289 | CC bien (altura 1.8, radio 0.35). Tres detalles: la barricada mide menos que el salto y se corrige teletransportando (`Object_Hitbox.cs` `KeepPlayerBehind`); quedan 4 `Revolver_1` activos del proyecto VR con Rigidbody y MeshCollider en `Nivel_Game`; atasco de 15 s hacia munición del Nivel 1 en las 4 corridas (TESTING lo deja abierto) | 2.25/3 | Funciona, con una solución alterna y restos que estorban. | Subir el collider de la barricada a ≥ 2.5 m; quitar los `Revolver_1`; averiguar el atasco. |
| 33 | "cámara responde... al género" | c8:418–424 | `FPS_PlayerController.cs:87-93,124-153`; límite ±85° | 3/3 | FPS estándar con retroceso y zoom. | Ya en máximo. |
| 34 | "Se evitan problemas graves de cámara" | c8:423 | `Weapons/ViewmodelCamera.cs`; caída del jefe en `full/28`. Vegetación atravesable en `n1/20`, no grave | 2/2 | Nada grave en capturas. | Ya en máximo. |
| 35 | "escala, orientación y posición coherentes" | Parcial: c8:313, 342, 576 | `n1/16`, `n1/31`, `full/16` | 2/2 | Escala coherente. | Ya en máximo. |
| 36 | "animaciones apropiadas cuando corresponde" | c8:579, 594 | Idle, caminar, atacar, morir. El corredor usa el clip de caminar acelerado (`Zombie_Controller.cs:218-222`). Jefe sin clips de aturdido, embestida ni golpe propios: reutiliza Attack (`BossController.cs:239,288,302`) y balanceo por código (`:395`). Armas por código | 1.5/2 | Suficiente, pero corredor y jefe reutilizan clips. | Agregar clip de carrera y un clip de golpe y de aturdido para el jefe. |
| 37 | "transiciones... correctas" | c8:594 | `AC_Zombie_1.controller`: todas 0.2 s, Die desde los tres estados, sin root motion; repetir ataque con crossfade 0.1 (`Zombie_Controller.cs:226-232`) | 2/2 | Revisado en YAML. | Ya en máximo. Observar la pelea del jefe en video. |
| 38 | "materiales/texturas correctamente configurados" | Parcial: c8:576–585 | Sin rosa ni materiales rotos en las capturas revisadas; pilares del jefe son primitivas (`n1/29`), pero teñidas y legibles | 2/2 | Correcto. | Ya en máximo. |
| 39 | "iluminación intencional y acorde" | c8:588 | Fogatas (`n1/05`), rojo de emergencia (`n1/20`), verde tóxico (`n1/28`), niebla en YAML. En `n1/32` el jefe se pierde en el verde; la luz correctiva no tiene captura | 3/3 | Claramente intencional. | Ya en máximo. Recapturar la fase 2 con la luz nueva. |
| 40 | "aprovecha... el espacio tridimensional" | c8:285, 289, 294 | `Tarima_Tiro`, contenedores, `Andamio_Sur`, `Andamio_Oeste`, cráter | 3/3 | Hay alturas con recompensa en los 3 niveles. | Ya en máximo. |
| 41 | "límites, obstáculos y elementos que guían" | c8:289, 444, 758 | `Limites`, `Cerca_*`; marcador con distancia (`n1/16`); `LevelDirector.cs:226-272` | 2/2 | Se ve a dónde ir. | Ya en máximo. Medir con personas. |
| 42 | "desplazarse... mediante NavMesh" | c8:538 | NavMesh por nivel; `Zombie_Controller.cs:562-567`; 0 zombies inmóviles > 20 s en esta tanda | 3/3 | Navegan y terminan oleadas; hay red de seguridad. | Ya en máximo. |
| 43 | "problemas evidentes... exceso de objetos, luces, físicas" | c8:569, 762; sin fila en c8:842 | `media/perf_report.txt`, M5 Pro: Nivel 2 con 170 FPS y 1 % bajo de 55; peor cuadro 64 ms. YAML: 5,995 objetos, 5,291 MeshCollider, 29 luces | 1.5/2 | Sin problema evidente en un equipo potente, pero el 1 % bajo ya queda bajo 60 allí. | Reducir MeshCollider y luces del Nivel 2; medir en PC de gama media. |

## 5. Condiciones mínimas

| # | Condición (cita) | Estado | Evidencia |
|---|---|---|---|
| 1 | "build ejecutable y funcional" | Cumple con reserva | Funciona en macOS; `.exe` sin ejecutar; ambas builds desfasadas |
| 2 | "gameplay real" | Cumple | Corridas del bot |
| 3 | "iniciarse una partida y llegar a una condición de victoria, derrota o finalización" | Cumple | `n1/17`, `n1/41` |
| 4 | "mecánicas principales declaradas como obligatorias en el GDD" | Cumple | c8:624–633, fila 3 |
| 5 | "No... error crítico que impida continuar la demostración" | Cumple en macOS | 0 excepciones; Windows pendiente |
| 6 | "integrantes deberán demostrar conocimiento" | **Pendiente** | `docs/DEFENSA.md:15-20` sin asignar |

**Otras reglas**
- "3 preguntas individuales... 10 % individual": las cubre `docs/DEFENSA.md`; se resuelven en persona.
- "Estos elementos no compensan": aquí no hay fundamentos que compensar.
- La rúbrica **no** fija número de mecánicas, formato del GDD, tamaño de equipo ni documentación adicional. Exige solo las "principales" y las "obligatorias en el GDD".

## 6. Elementos sobresalientes

| Elemento | GDD | Estado en el juego |
|---|---|---|
| Configuración de controles | c8:416 | Parcial: sensibilidad, Y, balanceo; teclado y ratón o control; sin reasignar botones |
| Soporte para gamepad | c8:638 | No |
| Opciones gráficas o de audio | c8:463 | Sí |
| Diálogos avanzados | c8:252 | No: radio en texto, sin ramificación |
| Inventario | c8:468 | No visible |
| Árbol de habilidades, procedural, multijugador | c8:224 | No |
| IA avanzada | c8:568 | Parcial: máquinas de estados, sin más |
| Jefe con fases | c8:352 | Sí |
| Cinemáticas | c8:424 | Sí (`full/28`) |
| Shaders | c8:644 | No |
| Partículas avanzadas | c8:124 | Parcial: Synty, no sistema propio |
| Localización | c8:644 | No |
| Accesibilidad | c8:642 | Básica |
| Tutorial integrado | c8:282 | Sí (`n1/03`) |
| Logros | c8:644 | No |
| Dificultad adaptativa | c8:520 | No: 3 modos fijos |

## 7. Riesgos sin descuento en esta rúbrica

1. **Defensa:** ningún integrante tiene área asignada y el GDD admite uso alto de IA (c8:654, 718). Vale 5 puntos más el 30 % individual, además de ser condición mínima.
2. **Nivel 1 sin peligro:** con la barricada en pie los zombies nunca atacan al jugador (`Zombie_Controller.cs:496`). Barricada mínima 242–287 de 300, según `docs/TESTING.md` (corridas previas al cambio a 25 s). Un profesor puede ver poco desafío en el primer nivel.
3. **Balance:** el bot termina el Nivel 1 con mucha munición y sin morir salvo a propósito. Esos datos son anteriores a los 25 s, así que hay que repetirlos.
4. **Licencias:** parte del audio tiene origen "por confirmar" (c8:621, `README.md`).

## 8. Discrepancias entre rúbrica, GDD y juego

**La rúbrica lo pide y el GDD no lo trata**

| Demanda | Estado | Corrección |
|---|---|---|
| Defensa individual | Sin fila en §29 (c8:810–846); solo se menciona en c8:654 y 718 | Agregar fila que apunte a `docs/DEFENSA.md` |
| Condiciones mínimas | No están en §29 | Agregar tabla de las 6 |
| Optimización y estabilidad 3D | §29 no la lista (c8:842), aunque sí c8:569 y 762 | Mencionarla en esa fila |
| Materiales y texturas; escala y orientación | Solo indirecto (c8:576–585) | Una línea por tema en §21 |

**El GDD lo dice y el juego o la entrega no lo cumplen**

| GDD | Realidad | Corrección |
|---|---|---|
| c8:507: munición de emergencia "cada 12 s" | `Zombies_Manager.cs:134` usa 25 s. También siguen en 12 s `docs/TESTING.md:51`, `ARQUITECTURA.md:161` y `DEFENSA.md:212`. **La caja del jefe sí es 12 s** (`BossController.cs:656`, c8:351) | Cambiar a 25 s solo la de c8:507 y esos 3 documentos |
| c8:718: "cada integrante es responsable de un área" | Sin asignar | Completar `DEFENSA.md:15-20` |
| c8:756: 2–4 muertes y 10–30 % de munición | El bot no lo alcanza | Medir con jugadores o ajustar la meta |
| c8:765: cada arma ≥ 20 % | Escopeta bajo la meta en el bot | Medir con jugadores |
| c8:633, 744: Windows y 6–8 jugadores | Pendientes, y el GDD lo declara | Ejecutar y registrar |

**Otras inconsistencias de documentación**
- `README.md:14` dice "GDD v1.2"; el vigente es v1.3.
- c8:362 no menciona el tambaleo ni la luz neutra del jefe (`BossController.cs:395,410`). Es opcional agregarlo.

## 9. Solo se puede confirmar en Windows

- Que el `.exe` abre sin instalar nada y renderiza con D3D.
- Cursor bloqueado, Alt-Tab y ratón real.
- Pantalla completa y calidad.
- Escritura del guardado y Continuar.
- Audio.
- 60 FPS en PC de gama media, sobre todo en el Nivel 2.

## 10. Brechas por puntos perdidos

| Orden | Puntos | Brecha | Corrección |
|---:|---:|---|---|
| 1 | 5 sin evaluar | Defensa sin áreas | Asignar y ensayar con `docs/DEFENSA.md` |
| 2 | 0.75 | Builds desfasadas | Recompilar, repetir pruebas y ejecutar el `.exe` |
| 3 | 0.75 | Colliders | Barricada ≥ 2.5 m; quitar `Revolver_1`; investigar el atasco |
| 4 | 0.5 | Animaciones | Clip de carrera; clips de golpe y aturdido del jefe |
| 5 | 0.5 | Optimización | Menos MeshCollider y luces en Nivel 2; medir en PC |
| 6 | 0.25 | Legibilidad | Bajar estática de radio y recapturar |

## Actualización del 3 de noviembre de 2026

Esta auditoría es una fotografía anterior a las correcciones. Cambios con evidencia en `docs/TESTING.md`:

| Fila | Antes | Ahora | Evidencia | Lo que falta |
|---|---|---|---|---|
| 16, legibilidad | 0.75/1 | 1/1 | Estática máxima de α 0.20; 0 muestras con avisos encimados en 8 campañas | Ver el HUD con personas |
| 36, animaciones | 1.5/2 | 2/2 | Carrera, embestida y golpe en 8 de 8 campañas; aturdido en 7 de 8 | Carrera y embestida derivan de `Walking_2`; el equipo debe juzgar cómo se ven |
| 43, optimización | 1.5/2 | 1.5/2, sin cambio | 639 colliders simplificados; 28 luces en el Nivel 2. Sin mejora de FPS demostrable | Medir en una PC de gama media |

Son estimaciones propias, no la calificación del profesor.

