# Documento de testing

Registro de pruebas, problemas y correcciones de Night Shift v1.3 (GDD, sección 27). Lo marcado como pendiente no se ha hecho: no hay resultados de personas ni del `.exe` con gráficos en Windows real.

## Cómo se probó

| Prueba | Qué hace | Dónde está |
|---|---|---|
| Corta | Título, tutorial y Nivel 1; registra errores y excepciones | `Dev/NightShift_SmokeTest.cs`, `-nightshiftSmoke` |
| Juego completo | Título, tutorial, 3 niveles y jefe. Camina con colisiones y salto reales hasta cada objetivo y cada recogible, mide el audio, usa cada arma, comprueba barriles y que la barricada no se pueda cruzar | `Dev/NightShift_FullRunTest.cs`, `-nightshiftFull` |
| Bot | Juega la campaña con entrada simulada de teclado y ratón, con puntería imperfecta (unos 60 % de precisión) y reporte por nivel | `Dev/NightShift_BotPlay.cs`, `-nightshiftBot` |
| Rendimiento | Abre los 3 niveles, lanza oleadas y mide FPS | `Dev/NightShift_PerfTest.cs`, `-nightshiftPerf` |
| Poses | Dibuja 5 animaciones en 8 cuadros con el Animator real, dentro del build. Cambia el guardado: hay que restaurarlo después | `Dev/NightShift_PoseTest.cs`, `-nightshiftPoses` |
| Zombie sin camino | En el punto del atasco del Nivel 2: jugador sin balas junto al edificio y zombie sin ruta. Comprueba que recupera el camino, que llega y que la caja de emergencia se puede recoger | `Dev/NightShift_TrappedTest.cs`, `-nightshiftTrappedTest` |
| Rampas | En cada rampa del Nivel 3: jugador a media subida y zombie al pie. Cuenta los cuadros sobre y debajo de la rampa | `Dev/NightShift_RampTest.cs`, `-nightshiftRampTest` |

Trazabilidad contra el GDD y la rúbrica: `TRAZABILIDAD.md`. Un bot no sustituye a personas: comprueba que las mecánicas funcionan y da datos de balance de un jugador artificial, pero no mide comodidad, orientación ni diversión.

## Última batería (3 de noviembre de 2026)

Se recompilaron los builds de macOS y Windows y se repitió todo sobre ellos. Después se agregó la prueba de rampas, que no cambia el juego: se recompilaron ambos builds y se repitió la prueba corta en macOS y Wine, con 0 errores.

| Prueba | Resultado |
|---|---|
| Builds de macOS y Windows | Correctos (código de salida 0); `NightShift_Windows.zip` regenerado |
| Verify Project y alcance del NavMesh | 0 scripts faltantes y 0 problemas en los 25 puntos de aparición. 39 marcadores alcanzables; `Marker_Exit` del Nivel 2 da camino parcial porque la reja sigue cerrada; con la reja abierta, el bot y la prueba completa llegan. `CheckRamps`: 0 problemas en las 4 rampas |
| Corta, macOS | 0 errores y excepciones |
| Juego completo, macOS | 0 errores, 0 fallas, 23 de 23 recogibles alcanzados caminando con colisiones y salto reales |
| `.exe` de Windows con Wine, sin gráficos | Corta: 0 errores. Juego completo: 0 errores, 0 fallas, 23 de 23 recogibles |
| Bot Normal (semillas 61 y 62) | Campaña ganada, 0 fallas, 0 excepciones |
| Bot Difícil (semillas 63, 65, 66 dos veces y 67) | Campaña ganada las 5 veces, con 5, 2, 3, 5 y 1 reintentos en el Nivel 3 (de 8). 0 excepciones. Una corrida con la semilla 66 registró 3 atascos de 15 s en el Nivel 2 y siguió (ver problemas abiertos) |
| Bot Fácil (semilla 64) | Campaña ganada, 0 fallas, 0 excepciones |
| Animaciones en juego | El bot muestrea el Animator cada 0.1 s. Carrera del zombie, embestida y golpe del jefe: vistos en las 8 campañas. Aturdido: en 7 de 8; en la semilla 62 el jefe no chocó con ningún pilar. `-nightshiftPoses` no se repitió en esta batería: no se tocaron animaciones |
| Avisos del HUD | 0 muestras con avisos encimados en las 8 campañas |
| Zombie sin camino (macOS) | 0 fallas. Recuperó el camino a los 8.7 s y llegó a los 31.8 s; caja de emergencia a nivel del suelo y con ruta. La causa quedó reproducida: desde la cámara, 193 de 200 puntos caían en el piso superior; desde los pies, 0 |
| Rampas (macOS) | 0 fallas. Con el jugador a media subida, el zombie subió por las 2 rampas del Nivel 3 (98 y 101 cuadros encima, 0 debajo) y llegó en 4.1 y 4.8 s. Las 8 campañas: 688 muestras de zombies sobre una rampa y 0 debajo, sin distinguir nivel |
| Audio medido | Todos los clips asignados, según la prueba completa de las dos plataformas. Es una medición: nadie lo ha escuchado todavía |

Una sesión aparte con ratón y teclado reales sobre un build anterior (mismo menú y flujo) recorrió Créditos, Opciones, Nueva partida, tutorial, recarga, salto, pausa, Nivel 1 y Continuar.

### Nivel 1 según el bot

| Dificultad (semilla) | Duración | Bajas | Vida mínima de la barricada (de 300) | Segundos sin munición | Munición de pistola al terminar |
|---|---|---|---|---|---|
| Fácil (64) | 3:04 | 89 | 288 | 0 | 88 % |
| Normal (61) | 2:42 | 65 | 166 | 0 | 17 % |
| Normal (62) | 2:43 | 66 | 190 | 1 | 89 % |
| Difícil (63) | 2:48 | 52 | 0 (cayó) | 30 | 24 % |
| Difícil (65) | 2:51 | 53 | 45 | 15 | 0 % |
| Difícil (66) | 2:47 | 51 | 102 | 20 | 0 % |
| Difícil (66, repetida) | 2:48 | 55 | 105 | 16 | 6 % |
| Difícil (67) | 2:42 | 51 | 66 | 14 | 0 % |

### Duración y muertes en toda la campaña

| Nivel | Duración del bot | Muertes no provocadas en Normal |
|---|---|---|
| Nivel 1 | 2:42–3:04 | 0 |
| Nivel 2 | 3:22–4:07 en Normal y Fácil, 4:04–7:40 en Difícil | 0 |
| Nivel 3 | 2:36–2:48 en Normal y Fácil, 3:43–5:43 en Difícil | 1 |

### Uso de armas (% de bajas, meta del GDD: 20 % cada una)

| Corrida | Pistola | Escopeta | Rifle |
|---|---|---|---|
| Normal (61) | 53 % | 21 % | 26 % |
| Normal (62) | 53 % | 12 % | 34 % |
| Difícil (63) | 51 % | 15 % | 34 % |
| Difícil (65) | 55 % | 15 % | 29 % |
| Difícil (66) | 43 % | 34 % | 24 % |
| Difícil (66, repetida) | 65 % | 17 % | 18 % |
| Difícil (67) | 44 % | 28 % | 28 % |
| Fácil (64) | 56 % | 19 % | 25 % |

### Sensibilidad con peor puntería

Estos datos son de un build anterior a la corrección de la caja de emergencia y de los zombies sin camino.

El bot normal acierta 62–69 %, y una persona puede acertar menos. Se repitieron 6 campañas, pidiendo 40–50 % de precisión. El bot no llegó a esa cifra: su error tiene un tope y a corta distancia sigue acertando. En el Nivel 1 logró 51–61 %. Los reintentos no los limita el juego: el tope de 8 es del bot y aquí se subió a 30–40 en tres campañas.

| Dificultad (semilla, precisión pedida) | Campaña | Precisión en el Nivel 1 | Pistola al terminar el Nivel 1 | Muertes no provocadas en el Nivel 3 | Armas: pistola / escopeta / rifle |
|---|---|---|---|---|---|
| Normal (61, 50 %) | Ganada | 61 % | 52 % | 4 | 43 / 25 / 32 |
| Normal (62, 50 %) | Ganada | 58 % | 14 % | 0 | 51 / 22 / 28 |
| Normal (67, 50 %) | Ganada | 60 % | 71 % | 0 | 52 / 24 / 24 |
| Normal (68, 40 %) | Ganada | 51 % | 20 % | 5 | 48 / 25 / 27 |
| Difícil (66, 50 %) | Ganada | 54 % | 10 % | 12 | 51 / 11 / 38 |
| Difícil (63, 40 %) | Ganada | 55 % | 12 % | 10 | 47 / 37 / 15 |

- **Dificultad:** Difícil se gana con menos puntería, a costa de muchas muertes. En la semilla 63 la barricada cayó una vez y el nivel se ganó al reintentar.
- **Munición:** la pistola termina el Nivel 1 entre 10 % y 71 %, y con las mismas semillas varía entre baterías. No se ajustó: el 87–95 % de la batería anterior fue una racha y la cifra depende de la puntería y de cuántas cajas recoge.
- **Armas:** en Normal las tres armas llegan a 20 % en estas 4 campañas. Las diferencias aparecen en Fácil y Difícil, y el arma la decide una regla del bot.

### Rendimiento en una Mac con M5 Pro (1920×1080, hasta 20 zombies)

Nivel 2, el más pesado, después de simplificar colliders. Media y Baja se midieron 3 veces y Alta 2 veces, sobre el mismo build. Es un equipo potente; no sustituye la medición en una PC de gama media.

| Calidad | FPS promedio | 1 % más bajo | Baterías anteriores (promedio / 1 %) |
|---|---|---|---|
| Baja | 411–649 | 98–133 | 468–740 / 147–223 |
| Media (por defecto) | 277–532 | 85–146 | 284–297 / 85–90 |
| Alta | 181–277 | 67–89 | 165–194 / 59–60 |

En la última batería, con el código final, el Nivel 2 dio 481 / 181 en Baja, 299 / 123 en Media y 257 / 77 en Alta (promedio / 1 %), dentro de esos rangos salvo el 1 % de Baja, que salió mejor. Los cambios en los zombies no bajaron los FPS de forma visible.

**La simplificación no demuestra una mejora de FPS.** Una corrida en Media dio 532, pero las otras dos dieron 277–279, igual que antes. La variación entre corridas es mayor que cualquier diferencia. En Alta el 1 % más bajo subió a 67–89, y en Baja bajó a 98–133: con tan pocas corridas no se puede atribuir ninguno de los dos cambios a los colliders.

## Soporte para control (3 de noviembre de 2026)

Se agregó el control de juego a la lectura de entradas y a los menús. Sobre los builds nuevos se repitió lo siguiente. La prueba con control virtual se corrigió después para correr a 60 FPS, y se repitieron esa prueba y la corta en macOS sobre el build resultante.

| Prueba | Resultado |
|---|---|
| Control virtual, macOS (`-nightshiftGamepadTest`) | 47 comprobaciones, 0 fallas, 0 excepciones |
| Control virtual, `.exe` de Windows con Wine, sin gráficos | 0 fallas, 0 excepciones, a 60 FPS |
| Teclado y ratón, bot en Fácil, Normal y Difícil (semillas 73, 71 y 72) | 3 de 3 campañas ganadas, 0 fallas, 0 atascos, 0 avisos del HUD encimados |
| Corta y juego completo, macOS | 0 errores y excepciones |
| Corta, `.exe` de Windows con Wine, antes del ajuste a la prueba de control | 0 errores y excepciones |
| Verificación de escenas, alcance, puntos de aparición y rampas | Terminó sin errores: 0 scripts faltantes, 0 problemas en 25 puntos de aparición y 0 en rampas |
| Control real Acer NGR200 en macOS | Por USB se leyeron palancas, gatillos y algunos botones (X, Y, B y cruz a la izquierda). Unity recibió el control por el puente. Falta que una persona confirme cada acción en juego |

**Falla encontrada al probar:** en Wine sin gráficos, a miles de cuadros por segundo, fallaron el salto y usar un objeto porque 4 cuadros no alcanzaban para un paso de física. A 60 FPS pasan. Con esto no se comprobó el salto a esos FPS con teclado ni con control; un jugador normal no llega ahí con VSync.

## Problemas encontrados y correcciones

| Problema | Cómo se encontró | Corrección |
|---|---|---|
| Sin balas, la partida en Difícil se quedaba 30 minutos atorada | Bot | Munición de emergencia: con menos de 6 balas y zombies vivos, aparece una caja cerca del jugador cada 25 s |
| Los zombies se detenían junto a la barricada sin dañarla | Bot | El golpe se aplica desde `Zombie_Controller`, a 2 de daño por golpe |
| Solo había 19 zombies disponibles y se perdían apariciones | Auditoría de código | `PrewarmPool` deja los 20 listos y la oleada espera si no hay zombie libre |
| Las transiciones de animación del zombie tenían duraciones distintas | Auditoría de código | Todas duran 0.2 s |
| La barra de vida de la barricada se cruzaba con los botones de pausa | Revisión de capturas | Se oculta con `Time.timeScale` en 0 |
| El jugador podía saltar la barricada: medía 1.35 m y alcanza 1.4 m | Registro del bot | El collider sube a 2.5 m (los disparos lo ignoran) y, como respaldo, `Object_Hitbox.KeepPlayerBehind` lo regresa a su lado |
| Parte del botín caía del lado de los zombies; el bot pasó hasta 92 s sin balas y la barricada bajó a 12 de vida | Registro del bot | Con la barricada en pie, el botín siempre cae cerca del jugador |
| Con el botín ya alcanzable sobraba munición | Bot | Probabilidad del caminante de 40 % a 20 % |
| El botín podía caer sobre barriles, cajas o escombros, porque el NavMesh también los cubre, y el bot se atoraba | Bot | `PickupFactory`: a ras del suelo del jugador (±0.15 m) y con el cuerpo del jugador barrido hasta el punto |
| 3 cajas de munición colocadas quedaban pegadas o debajo de otros objetos | Prueba completa caminando | Se movieron en los 3 niveles; la prueba ahora camina hasta cada recogible |
| La barricada tenía poco peligro y sobraba munición | Bot | Munición de emergencia cada 25 s en vez de 12 s |
| 4 revólveres del proyecto base seguían activos con física en el Nivel 1 | Auditoría contra la rúbrica | Se quitaron su `Rigidbody` y `MeshCollider` |
| El GDD decía que la Dra. Sosa revela a Helix como origen del brote y ningún mensaje lo decía | Auditoría contra el GDD | Mensaje de radio en el Nivel 1, al terminar las dos primeras oleadas |
| El jefe no tenía voz, su tinte no se guardaba y se perdía en la luz verde | Auditoría contra el GDD | `BossController`: voz 3D, tinte al iniciar y luz de visibilidad |
| `Zombie_0` no tenía audio y estaba en el pool de los Niveles 2 y 3 | Auditoría contra el GDD | Se quitó de las listas |
| En Difícil el bot agotaba reintentos contra el jefe | Bot | Era del bot: ahora esquiva toda la embestida y va por cajas y botiquines durante la pelea |
| El bot se quedó 30 min a 2 m del rifle en dos corridas en Difícil | Bot | Era del bot: llegaba a un punto a 1.7–2.0 m sin mirar el objeto. Ahora se arrima y mira; la campaña pasa con esas mismas semillas |
| La primera simplificación de colliders del Nivel 2 (1,292 objetos) cerró un hueco de una barrera rota: el bot se atoró 40 y 50 veces en Difícil | Bot | Se restauraron las escenas y se repitió con reglas más seguras: se conservan barreras y escombros, y ningún objeto se simplifica si su caja cubre zona caminable (531 objetos en el Nivel 2, 108 en el Nivel 3) |
| El corredor usaba el clip de caminar acelerado y el jefe reutilizaba clips | Auditoría contra la rúbrica | Estado de carrera con transición por velocidad; embestida, aturdido y golpe propios del jefe. Carrera y embestida se generan a partir de `Walking_2` |
| La estática del radio tapaba el encabezado y "Oleada" podía encimarse con "Checkpoint" | Auditoría contra la rúbrica | Estática máxima de α 0.20; cada aviso espera a que el otro termine, con 0.2 s de margen |
| El Nivel 2 se quedó 30 min en "Elimina a los infectados restantes (1)" en 1 de 6 campañas: el bot, sin balas, empujaba una pared | Bot, semilla 66 | La caja de emergencia se calculaba desde la cámara y, junto a un edificio, caía en el piso superior, inalcanzable: ahora se calcula desde los pies. Un zombie con 10 s sin camino regresa a un punto de aparición con ruta (`RelocateToReachable`). El bot ya va por la caja. No se confirmó que ese último zombie estuviera sin camino: su posición no quedó registrada; ahora el registro la guarda |
| El NavMesh del Nivel 3 estaba desactualizado: las 2 rampas de los andamios no tenían zona caminable y el suelo debajo sí. Causaba el atasco del bot a media rampa | Revisión de los puntos débiles | `LevelPolishSetup.RebakeNivel3`. `CheckRamps` lo revisa en las 4 rampas y `-nightshiftRampTest` lo comprueba en juego |

## Problemas abiertos

| Problema | Estado |
|---|---|
| Una campaña en Difícil (semilla 66) tuvo 3 atascos de 15 s en el Nivel 2, pegado a un poste, una cerca y un árbol. Las otras 7 tuvieron 0. El bot se recuperó solo y ganó. No se sabe si influyó que ahora camine más hacia las cajas | Sin corregir; revisar al jugar el Nivel 2 |
| Un zombie sin camino desaparece y regresa desde un punto de aparición. Se escoge el lugar con las reglas de aparición, pero nadie ha visto cómo se nota al jugar. Si el jugador está sobre un auto o una caja, no se mueve | Revisar con jugadores |
| En Normal la pistola termina el Nivel 1 entre 0 % y 95 % con las mismas semillas, según la batería, y el bot no muere ahí salvo a propósito. La meta del GDD es de 2–4 muertes y 10–30 %. Con la barricada en pie los zombies no atacan al jugador, así que en el Nivel 1 las muertes no pueden medir la dificultad | Medir con jugadores; ajustar con `Zombies_Manager.EmergencyAmmoInterval` y `walkerAmmoDropChance` |
| La escopeta queda entre 12 y 34 % de las bajas y bajo la meta de 20 % en 5 de 8 corridas. El rifle queda en 18 % en una corrida en Difícil | Medir con jugadores |
| Difícil es exigente: con la puntería normal el bot usó hasta 7 reintentos en el Nivel 3, y con peor puntería murió 10–12 veces. Ganó todas las campañas. El juego no limita los reintentos y el jefe conserva su fase | Medir con jugadores |
| El Nivel 2 sigue pesado: 4,762 `MeshCollider` (antes 5,293), 2.99 millones de triángulos de colisión (antes 3.28) y 28 luces. La reducción no demostró una mejora de FPS. En Alta el 1 % más bajo queda en 67–89 FPS en la Mac con M5 Pro | Medir en la PC de gama media |
| Un corredor quedó quieto más de 20 s junto a unos contenedores del Nivel 2, en 1 de 30 campañas anteriores a esta batería. A los 20 s `CheckTrapped` lo reubica. En las 8 campañas de esta batería no se repitió | Sin corregir; ocurrió una sola vez |
| En una campaña con peor puntería el bot mató al jefe sin ver la invocación de corredores: moría antes de los 20 s de fase 2 y el contador se reinicia al reintentar. No es un error, pero un jugador así no vería esa mecánica | Sin cambio; revisar con jugadores |
| No se han confirmado en juego los botones físicos de un control real, la detección en Windows ni la comodidad al apuntar con palanca. No hay ayuda de puntería | Probar con personas |
| Aviso de Unity "Failed to create agent" al cargar el Nivel 3. No genera excepciones | Sin corregir |

## Pendiente

| Prueba | Responsable | Dónde se registra |
|---|---|---|
| Abrir y jugar el `.exe` con gráficos en Windows real (con Wine solo se probó sin gráficos) | Equipo | `PRUEBA_JUGADORES.md` |
| Medir FPS en una PC de gama media | Equipo | `PRUEBA_JUGADORES.md` |
| Prueba con 6 a 8 jugadores externos | Equipo | `PRUEBA_JUGADORES.md`; copiar aquí el resumen |
| Revisar el audio de oído | Equipo | `PRUEBA_JUGADORES.md` |
| Probar un control real: botones en juego, comodidad al apuntar y detección en Windows sin puente | Equipo | `PRUEBA_JUGADORES.md` |

### Resultados con jugadores

Sin datos todavía.
