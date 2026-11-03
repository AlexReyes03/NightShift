# Documento de testing

Registro de pruebas, problemas y correcciones de Night Shift v1.3 (GDD, sección 27). Lo marcado como pendiente no se ha hecho: no hay resultados de personas ni de Windows todavía.

## Cómo se probó

| Prueba | Qué hace | Dónde está |
|---|---|---|
| Corta | Título, tutorial y Nivel 1; registra errores y excepciones | `Dev/NightShift_SmokeTest.cs`, `-nightshiftSmoke` |
| Juego completo | Título, tutorial, 3 niveles y jefe. Camina con colisiones reales, usa cada arma, comprueba barriles y que la barricada no se pueda cruzar | `Dev/NightShift_FullRunTest.cs`, `-nightshiftFull` |
| Bot | Juega la campaña con entrada simulada de teclado y ratón, con puntería imperfecta (unos 60 % de precisión) y reporte por nivel | `Dev/NightShift_BotPlay.cs`, `-nightshiftBot` |
| Rendimiento | Abre los 3 niveles, lanza oleadas y mide FPS | `Dev/NightShift_PerfTest.cs`, `-nightshiftPerf` |

Un bot no sustituye a personas: comprueba que las mecánicas funcionan y da datos de balance de un jugador artificial, pero no mide comodidad, orientación ni diversión.

## Última corrida (build de macOS, 2 de noviembre de 2026)

| Prueba | Resultado |
|---|---|
| Corta | 0 errores y excepciones |
| Juego completo | 0 errores. Barriles: explotan, reacción en cadena y daño al jefe. Barricada: el jugador colocado encima o detrás regresa a su lado. Tras ganar no aparece Continuar |
| Bot Normal (semillas 32 y 42) | Campaña ganada, 0 excepciones |
| Bot Difícil (semilla 23) | Campaña ganada, 0 excepciones |
| Bot Fácil (semilla 24) | Campaña ganada, 0 excepciones |

Estas cuatro corridas del bot se hicieron al mismo tiempo, y por eso no se usan para medir FPS.

### Nivel 1 según el bot

| Dificultad | Duración | Bajas | Vida mínima de la barricada | Segundos sin munición | Munición al terminar |
|---|---|---|---|---|---|
| Fácil | 2:42 | 81 | 284 | 0 | 95 % |
| Normal (32) | 2:41 | 80 | 279 | 0 | 73 % |
| Normal (42) | 2:40 | 76 | 287 | 0 | 95 % |
| Difícil | 2:59 | 72 | 242 | 0 | 89 % |

### Rendimiento en una Mac con M5 Pro (1920×1080, hasta 20 zombies)

Nivel 2, el más pesado. Es un equipo potente; no sustituye la medición en una PC de gama media.

| Calidad | FPS promedio | 1 % más bajo | Corridas |
|---|---|---|---|
| Baja | 523–534 | 138–173 | 2 |
| Media (por defecto) | 170–268 | 55–80 | 4 |
| Alta | 108–159 | 33–43 | 2 |

## Problemas encontrados y correcciones

| Problema | Cómo se encontró | Corrección |
|---|---|---|
| Sin balas, la partida en Difícil se quedaba 30 minutos atorada | Bot | Munición de emergencia: con menos de 6 balas y zombies vivos, aparece una caja cerca del jugador cada 12 s |
| Los zombies se detenían junto a la barricada sin dañarla | Bot | El golpe se aplica desde `Zombie_Controller`, a 2 de daño por golpe |
| Solo había 19 zombies disponibles y se perdían apariciones | Auditoría de código | `PrewarmPool` deja los 20 listos y la oleada espera si no hay zombie libre |
| Las transiciones de animación del zombie tenían duraciones distintas | Auditoría de código | Todas duran 0.2 s |
| La barra de vida de la barricada se cruzaba con los botones de pausa | Revisión de capturas | Se oculta con `Time.timeScale` en 0 |
| El jugador podía saltar la barricada: mide 1.35 m y alcanza 1.4 m | Registro del bot | Mientras resiste, si queda encima o detrás, regresa a su lado (`Object_Hitbox.KeepPlayerBehind`) |
| Parte del botín caía del lado de los zombies; el bot pasó hasta 92 s sin balas y la barricada bajó a 12 de vida | Registro del bot | Con la barricada en pie, el botín siempre cae cerca del jugador |
| Con el botín ya alcanzable sobraba munición | Bot | Probabilidad del caminante de 40 % a 20 % |

## Problemas abiertos

| Problema | Estado |
|---|---|
| El bot se detiene 15 s al buscar algunas cajas en el Nivel 1: de 1 a 2 veces en cada corrida de la última batería, y una vez en el Nivel 2 en la batería anterior. Ninguna impidió terminar. No se sabe si le pasaría a una persona | Revisar en la prueba con jugadores |
| Un caminante quedó más de 20 s sin moverse junto a su punto de aparición en una corrida en Difícil; el nivel terminó igual | Sin corregir |
| El bot termina el Nivel 1 con 73–95 % de munición y sin morir. La meta del GDD en Normal es de 2–4 muertes y 10–30 % de munición. La munición de emergencia pesa mucho en este resultado | Ajustar con jugadores: `Zombies_Manager.EmergencyAmmoInterval` y `Zombie_Controller.walkerAmmoDropChance` |
| El bot usa la escopeta en menos del 20 % de las bajas (meta del GDD: 20 % por arma) | Medir con jugadores; el bot prefiere el rifle |
| El Nivel 2 baja a 55 FPS en el 1 % más bajo en una corrida en calidad Media, y a 33–43 en Alta | Medir en la PC de gama media |
| Aviso de Unity "Failed to create agent" al cargar el Nivel 3. No genera excepciones | Sin corregir |

## Pendiente

| Prueba | Responsable | Dónde se registra |
|---|---|---|
| Abrir y jugar el `.exe` en Windows | Equipo | `PRUEBA_JUGADORES.md` |
| Medir FPS en una PC de gama media | Equipo | `PRUEBA_JUGADORES.md` |
| Prueba con 6 a 8 jugadores externos | Equipo | `PRUEBA_JUGADORES.md`; copiar aquí el resumen |
| Revisar el audio de oído | Equipo | `PRUEBA_JUGADORES.md` |

### Resultados con jugadores

Sin datos todavía.
