# Documento de testing

Registro de pruebas, problemas y correcciones de Night Shift v1.3 (GDD, sección 27). Lo marcado como pendiente no se ha hecho: no hay resultados de personas ni del `.exe` con gráficos en Windows real.

## Cómo se probó

| Prueba | Qué hace | Dónde está |
|---|---|---|
| Corta | Título, tutorial y Nivel 1; registra errores y excepciones | `Dev/NightShift_SmokeTest.cs`, `-nightshiftSmoke` |
| Juego completo | Título, tutorial, 3 niveles y jefe. Camina con colisiones y salto reales hasta cada objetivo y cada recogible, mide el audio, usa cada arma, comprueba barriles y que la barricada no se pueda cruzar | `Dev/NightShift_FullRunTest.cs`, `-nightshiftFull` |
| Bot | Juega la campaña con entrada simulada de teclado y ratón, con puntería imperfecta (unos 60 % de precisión) y reporte por nivel | `Dev/NightShift_BotPlay.cs`, `-nightshiftBot` |
| Rendimiento | Abre los 3 niveles, lanza oleadas y mide FPS | `Dev/NightShift_PerfTest.cs`, `-nightshiftPerf` |

Trazabilidad contra el GDD y la rúbrica: `TRAZABILIDAD.md`. Un bot no sustituye a personas: comprueba que las mecánicas funcionan y da datos de balance de un jugador artificial, pero no mide comodidad, orientación ni diversión.

## Última batería (3 de noviembre de 2026)

Se recompilaron los builds de macOS y Windows con el código final y se repitió todo sobre ellos.

| Prueba | Resultado |
|---|---|
| Builds de macOS y Windows | Correctos (código de salida 0); `NightShift_Windows.zip` regenerado |
| Verify Project y alcance del NavMesh | 0 problemas, incluidos los 25 puntos de aparición |
| Corta, macOS | 0 errores y excepciones |
| Juego completo, macOS | 0 errores, 0 fallas. El jugador caminó con colisiones y salto reales hasta los 23 recogibles colocados en los niveles: 23 alcanzados, 0 sin comprobar |
| `.exe` de Windows con Wine, sin gráficos | Corta: 0 errores. Juego completo: 0 errores, 0 fallas, 23 de 23 recogibles (uno, al segundo intento desde el inicio del nivel) |
| Bot Normal (semillas 61 y 62) | Campaña ganada, 0 fallas, 0 excepciones |
| Bot Difícil (semillas 63, 65 y 66) | Campaña ganada las 3 veces, con 7, 5 y 2 reintentos en el Nivel 3 (de 8). 0 excepciones. La semilla 65 registró un atasco de 15 s durante la pelea contra el jefe y siguió |
| Bot Fácil (semilla 64) | Campaña ganada, 0 excepciones. Un atasco de 15 s buscando una caja sobre los escombros del Nivel 1, y siguió |
| Audio medido | Todos los clips asignados. Nivel máximo de salida por escena entre 0.06 y 0.44 en las dos plataformas, sin saturar. El disparo sube sobre el fondo (rifle 0.09 → 0.22, escopeta 0.11 → 0.20). Es una medición: nadie lo ha escuchado todavía |

Una sesión aparte con ratón y teclado reales sobre un build anterior (mismo menú y flujo) recorrió Créditos, Opciones, Nueva partida, tutorial, recarga, salto, pausa, Nivel 1 y Continuar.

### Nivel 1 según el bot

| Dificultad (semilla) | Duración | Bajas | Vida mínima de la barricada (de 300) | Segundos sin munición | Munición de pistola al terminar |
|---|---|---|---|---|---|
| Fácil (64) | 2:38 | 76 | 264 | 0 | 100 % |
| Normal (61) | 2:44 | 62 | 172 | 3 | 31 % |
| Normal (62) | 2:45 | 65 | 166 | 0 | 79 % |
| Difícil (63) | 2:47 | 47 | 6 | 25 | 26 % |
| Difícil (65) | 2:40 | 54 | 153 | 6 | 17 % |
| Difícil (66) | 2:47 | 46 | 99 | 15 | 29 % |

### Duración y muertes en toda la campaña

| Nivel | Duración del bot | Muertes no provocadas en Normal |
|---|---|---|
| Nivel 1 | 2:38–2:47 | 0 |
| Nivel 2 | 3:28–5:09 | 0 |
| Nivel 3 | 2:35–3:10 en Normal y Fácil, 3:32–8:12 en Difícil | 0–1 |

### Uso de armas (% de bajas, meta del GDD: 20 % cada una)

| Corrida | Pistola | Escopeta | Rifle |
|---|---|---|---|
| Normal (61) | 52 % | 23 % | 25 % |
| Normal (62) | 49 % | 24 % | 27 % |
| Difícil (63) | 51 % | 12 % | 36 % |
| Difícil (65) | 55 % | 13 % | 31 % |
| Difícil (66) | 45 % | 30 % | 24 % |
| Fácil (64) | 56 % | 16 % | 28 % |

### Rendimiento en una Mac con M5 Pro (1920×1080, hasta 20 zombies)

Nivel 2, el más pesado, en las dos últimas baterías. Es un equipo potente; no sustituye la medición en una PC de gama media.

| Calidad | FPS promedio | 1 % más bajo |
|---|---|---|
| Baja | 468–740 | 147–223 |
| Media (por defecto) | 284–297 | 85–90 |
| Alta | 165–194 | 59–60 |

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

## Problemas abiertos

| Problema | Estado |
|---|---|
| El bot tuvo 2 atascos de 15 s en 6 campañas: uno hacia una caja sobre los escombros (Fácil) y otro hacia una caja en un andamio durante la pelea contra el jefe (Difícil). Ninguno impidió terminar. El bot subió a esos escombros con un salto en la misma corrida, y la prueba completa llegó caminando a la caja del andamio | Revisar en la prueba con jugadores |
| En Normal el bot termina el Nivel 1 con 31–79 % de munición y no muere salvo a propósito. La meta del GDD es de 2–4 muertes y 10–30 %. Con la barricada en pie los zombies no atacan al jugador, así que en el Nivel 1 las muertes no pueden medir la dificultad | Medir con jugadores; ajustar con `Zombies_Manager.EmergencyAmmoInterval` y `walkerAmmoDropChance` |
| La escopeta llega a 23–24 % de las bajas en Normal, pero a 12–16 % en Fácil y en 2 de 3 corridas en Difícil | Medir con jugadores |
| En Difícil la barricada bajó hasta 6 de 300 en una corrida, y en otra el bot usó 7 de sus 8 reintentos: es exigente y la ganó las 3 veces, pero con poco margen | Medir con jugadores |
| El Nivel 2 tiene 5,291 `MeshCollider` y 29 luces. En Alta baja a unos 60 FPS en el 1 % más bajo, incluso en la Mac con M5 Pro | Medir en la PC de gama media |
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
