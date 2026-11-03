# Trazabilidad: GDD, rúbrica y juego

Compara las tres fuentes. Las matrices completas están en `auditoria/`:

- `auditoria/gdd_vs_juego.md`: 389 requisitos del GDD v1.3 contra el código, las escenas y las corridas.
- `auditoria/rubrica.md`: las 43 filas de la rúbrica contra el GDD y el juego, más las condiciones mínimas.

Las dos son una fotografía tomada el 2 de noviembre de 2026, antes de las correcciones de esta página. Sus rutas `finalN/` y `c8` apuntan a carpetas de evidencia y a una exportación del GDD que no están en el repositorio. Los resultados vigentes están en `TESTING.md`.

## Resultado de la auditoría del GDD

| Estado | Filas |
|---|---:|
| Cumple | 354 |
| Difiere | 13 |
| Falta | 1 |
| No verificable aquí | 21 |

## Cómo se resolvió cada diferencia

| Línea del GDD | Diferencia | Resolución | Dónde |
|---|---|---|---|
| 128, 236, 338 | Corredores "en grupos": aparecen mezclados con caminantes | Se ajustó el GDD | GDD |
| 231, 283 | Escopeta "junto a las llaves": están a 9.6 m | Se ajustó el GDD | GDD |
| 251 | La Dra. Sosa no revelaba el origen del brote | Se agregó al juego | `FlowSetup`, `Nivel_Game.unity` |
| 273 | "Camiones" en el cráter: son autos chocados y un autobús | Se ajustó el GDD | GDD |
| 294 | "Andamios": son contenedores con rampa | Se ajustó el GDD | GDD |
| 313 | Tinte del jefe no se guardaba | Se corrigió el juego | `BossController.ApplyBossTint` |
| 371 | Grito de invocación mudo | Se corrigió el juego | `BossController.EnsureVoice` |
| 507 | Munición de emergencia "cada 12 s": son 25 s | Se ajustó el GDD | GDD |
| 619 | `Zombie_0` sin audio en el pool | Se corrigió el juego | `Nivel_2.unity`, `Nivel_3.unity` |
| 621 | "Disparo del revólver" no viene del proyecto base | Se ajustó el GDD | GDD |
| 744 | Reintento contra el jefe en la prueba completa: lo cubre el bot | Se ajustó el GDD | GDD |

## Lo que la rúbrica pide y el GDD no trataba

Se agregó a la sección 29 del GDD: defensa individual, condiciones mínimas y optimización. Materiales y escala se agregaron a la sección 21.

## Condiciones mínimas de la rúbrica

| Condición | Estado | Evidencia |
|---|---|---|
| Build ejecutable y funcional | Cumple en macOS. Windows: pruebas sin gráficos con Wine; falta abrirlo con gráficos | `TESTING.md` |
| Gameplay real | Cumple | Bots con teclado y ratón simulados; sesión con entrada real |
| Iniciar una partida y llegar a victoria, derrota o finalización | Cumple | 6 campañas ganadas; derrota probada |
| Mecánicas obligatorias del GDD | Cumple | Cobertura de mecánicas en los reportes del bot |
| Sin error crítico | Cumple | 0 excepciones en todas las corridas |
| Los integrantes demuestran conocimiento | **Pendiente** | `DEFENSA.md`: faltan las 6 áreas y el ensayo |

## Lo que no se puede comprobar sin personas o sin Windows real

| Requisito | Qué hace falta |
|---|---|
| `.exe` con gráficos, cursor, Alt-Tab y pantalla completa | Windows real |
| ≥ 60 FPS en gama media | PC de gama media |
| Audio al oído y coherencia de la mezcla | Escucharlo |
| Controles ≥ 80 % positivos, comprensión de objetivos, emociones, diversión | 6 a 8 jugadores (`PRUEBA_JUGADORES.md`) |
| Meta de 2–4 muertes y 10–30 % de munición; 20 % por arma | Jugadores: el bot da una referencia, no esta medida |
| Defensa individual | Asignar áreas y ensayar |
| Cómo se normalizan las filas de la rúbrica (78 + 32 contra 70 + 30) | Preguntar al profesor |
| Origen y licencia de parte del audio del proyecto base | Confirmar con el equipo |
