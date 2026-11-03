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

Trazabilidad contra el GDD y la rúbrica: `TRAZABILIDAD.md`. Un bot no sustituye a personas: comprueba que las mecánicas funcionan y da datos de balance de un jugador artificial, pero no mide comodidad, orientación ni diversión.

## Última batería (3 de noviembre de 2026)

Se recompilaron los builds de macOS y Windows con el código final y se repitió todo sobre ellos.

| Prueba | Resultado |
|---|---|
| Builds de macOS y Windows | Correctos (código de salida 0); `NightShift_Windows.zip` regenerado |
| Verify Project y alcance del NavMesh | 0 scripts faltantes y 0 problemas en los 25 puntos de aparición. 39 marcadores alcanzables; `Marker_Exit` del Nivel 2 da camino parcial porque la reja sigue cerrada. Con la reja abierta, el bot y la prueba completa llegan a la salida |
| Corta, macOS | 0 errores y excepciones |
| Juego completo, macOS | 0 errores, 0 fallas, 23 de 23 recogibles alcanzados caminando con colisiones y salto reales |
| `.exe` de Windows con Wine, sin gráficos | Corta: 0 errores. Juego completo: 0 errores, 0 fallas, 23 de 23 recogibles |
| Bot Normal (semillas 61 y 62) | Campaña ganada, 0 fallas, 0 excepciones |
| Bot Difícil (semillas 63, 65 y 66) | Campaña ganada las 3 veces, con 7, 6 y 3 reintentos en el Nivel 3 (de 8). 0 excepciones. La semilla 66 registró un atasco de 15 s en combate hacia un botiquín en un andamio, y siguió |
| Bot Fácil (semilla 64) | Campaña ganada, 0 fallas, 0 excepciones |
| Animaciones en juego | El bot muestrea el Animator cada 0.1 s. Carrera del zombie, embestida y golpe del jefe: vistos en las 6 campañas. Aturdido: en 5 de 6; en la semilla 66 el jefe no chocó con ningún pilar. `-nightshiftPoses` muestra poses distintas por estado. Es un muestreo: nadie del equipo ha juzgado todavía cómo se ven |
| Avisos del HUD | 0 muestras con avisos encimados en las 6 campañas |
| Audio medido | Todos los clips asignados. Nivel máximo de salida por escena entre 0.06 y 0.45 en las dos plataformas, sin saturar. Es una medición: nadie lo ha escuchado todavía |

Una sesión aparte con ratón y teclado reales sobre un build anterior (mismo menú y flujo) recorrió Créditos, Opciones, Nueva partida, tutorial, recarga, salto, pausa, Nivel 1 y Continuar.

### Nivel 1 según el bot

| Dificultad (semilla) | Duración | Bajas | Vida mínima de la barricada (de 300) | Segundos sin munición | Munición de pistola al terminar |
|---|---|---|---|---|---|
| Fácil (64) | 2:38 | 83 | 254 | 0 | 90 % |
| Normal (61) | 2:41 | 63 | 174 | 0 | 87 % |
| Normal (62) | 2:40 | 67 | 238 | 0 | 95 % |
| Difícil (63) | 2:49 | 57 | 129 | 14 | 0 % |
| Difícil (65) | 2:48 | 53 | 123 | 15 | 32 % |
| Difícil (66) | 2:44 | 47 | 51 | 23 | 16 % |

### Duración y muertes en toda la campaña

| Nivel | Duración del bot | Muertes no provocadas en Normal |
|---|---|---|
| Nivel 1 | 2:38–2:49 | 0 |
| Nivel 2 | 3:33–4:39 | 0 |
| Nivel 3 | 2:20–3:05 en Normal y Fácil, 4:55–7:29 en Difícil | 1 |

### Uso de armas (% de bajas, meta del GDD: 20 % cada una)

| Corrida | Pistola | Escopeta | Rifle |
|---|---|---|---|
| Normal (61) | 51 % | 29 % | 20 % |
| Normal (62) | 47 % | 26 % | 27 % |
| Difícil (63) | 52 % | 14 % | 33 % |
| Difícil (65) | 56 % | 15 % | 29 % |
| Difícil (66) | 55 % | 27 % | 18 % |
| Fácil (64) | 56 % | 17 % | 27 % |

### Sensibilidad con peor puntería

El bot normal acierta 62–69 %, y una persona puede acertar menos. Se repitieron 6 campañas con el mismo build, pidiendo 40–50 % de precisión. El bot no llegó a esa cifra: su error tiene un tope y a corta distancia sigue acertando. En el Nivel 1 logró 51–61 %. Los reintentos no los limita el juego: el tope de 8 es del bot y aquí se subió a 30–40 en tres campañas.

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

**La simplificación no demuestra una mejora de FPS.** Una corrida en Media dio 532, pero las otras dos dieron 277–279, igual que antes. La variación entre corridas es mayor que cualquier diferencia. En Alta el 1 % más bajo subió a 67–89, y en Baja bajó a 98–133: con tan pocas corridas no se puede atribuir ninguno de los dos cambios a los colliders.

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

## Problemas abiertos

| Problema | Estado |
|---|---|
| El bot tuvo 1 atasco de 15 s en 6 campañas, a media rampa de un andamio del Nivel 3 (Difícil). Causa comprobada: las rampas de los andamios del Nivel 3 no tienen NavMesh, y desde ahí la ruta manda de regreso al pie. El jugador sube caminando (la prueba completa llega a las dos cajas) y las rampas del Nivel 2 sí tienen NavMesh. Un zombie podría entrar bajo la rampa si el jugador se queda a media subida: no se ha visto en juego | No se tocó: rehornear usaría los colliders simplificados y arriesga el nivel. Revisar con jugadores |
| En Normal la pistola termina el Nivel 1 entre 0 % y 95 % con las mismas semillas, según la batería, y el bot no muere ahí salvo a propósito. La meta del GDD es de 2–4 muertes y 10–30 %. Con la barricada en pie los zombies no atacan al jugador, así que en el Nivel 1 las muertes no pueden medir la dificultad | Medir con jugadores; ajustar con `Zombies_Manager.EmergencyAmmoInterval` y `walkerAmmoDropChance` |
| La escopeta llega a 26–29 % de las bajas en Normal, pero a 14–17 % en Fácil y en 2 de 3 corridas en Difícil. El rifle queda en 18 % en una corrida en Difícil | Medir con jugadores |
| Difícil es exigente: con la puntería normal el bot usó hasta 7 reintentos en el Nivel 3, y con peor puntería murió 10–12 veces. Ganó todas las campañas. El juego no limita los reintentos y el jefe conserva su fase | Medir con jugadores |
| El Nivel 2 sigue pesado: 4,762 `MeshCollider` (antes 5,293), 2.99 millones de triángulos de colisión (antes 3.28) y 28 luces. La reducción no demostró una mejora de FPS. En Alta el 1 % más bajo queda en 67–89 FPS en la Mac con M5 Pro | Medir en la PC de gama media |
| Un corredor quedó quieto más de 20 s junto a unos contenedores del Nivel 2, en 1 de 30 campañas registradas. A los 20 s `CheckTrapped` lo reubica | Sin corregir; ocurrió una sola vez |
| En una campaña con peor puntería el bot mató al jefe sin ver la invocación de corredores: moría antes de los 20 s de fase 2 y el contador se reinicia al reintentar. No es un error, pero un jugador así no vería esa mecánica | Sin cambio; revisar con jugadores |
| Aviso de Unity "Failed to create agent" al cargar el Nivel 3. No genera excepciones | Sin corregir |

## Pendiente

| Prueba | Responsable | Dónde se registra |
|---|---|---|
| Abrir y jugar el `.exe` con gráficos en Windows real (con Wine solo se probó sin gráficos) | Equipo | `PRUEBA_JUGADORES.md` |
| Medir FPS en una PC de gama media | Equipo | `PRUEBA_JUGADORES.md` |
| Prueba con 6 a 8 jugadores externos | Equipo | `PRUEBA_JUGADORES.md`; copiar aquí el resumen |
| Revisar el audio de oído | Equipo | `PRUEBA_JUGADORES.md` |

### Resultados con jugadores

Sin datos todavía.
