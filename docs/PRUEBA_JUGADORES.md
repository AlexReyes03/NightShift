# Prueba con jugadores

El GDD (sección 27) pide una prueba externa con 6 a 8 jugadores. Esta guía sirve para hacerla en una sesión y llevar los resultados al documento de testing. Los resultados deben venir de personas reales: las tablas están vacías a propósito.

## Antes de empezar

- [ ] Jugadores que no hayan participado en el desarrollo: 6 a 8.
- [ ] Equipo con Windows, la última `NightShift_Windows.zip` descomprimida y ratón.
- [ ] Audífonos o bocinas.
- [ ] Antes de cada jugador, borrar el guardado desde "Nueva partida".
- [ ] Una persona del equipo observa y anota; no da pistas salvo que el jugador lleve más de 3 minutos atorado.
- [ ] Pedir permiso si se va a grabar la pantalla.

## Comprobación técnica en Windows

Se hace una sola vez, antes de la sesión.

| Comprobación | Resultado | Notas |
|---|---|---|
| El `.exe` abre sin instalar nada más | | |
| Menú, opciones y créditos funcionan | | |
| Se escucha música y efectos | | |
| Se completa el tutorial y el Nivel 1 | | |
| Guardar, salir y "Continuar" funcionan | | |
| Pantalla completa y calidad cambian bien | | |
| Al conectar un control compatible con Xbox, el juego responde sin instalar nada | | |
| Con control: botones de la tabla del README, menús y comodidad al apuntar | | |

**Medición de FPS.** En una terminal, dentro de la carpeta del juego:

```
NightShift.exe -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -nightshiftPerf resultados_fps
```

La prueba abre los tres niveles, lanza las oleadas sin intervención y se cierra sola en unos 2 minutos. Para medir otra calidad, agrega `-nightshiftQuality 3` (Media) o `-nightshiftQuality 0` (Baja). El archivo queda en `resultados_fps/perf_report.txt`. Copia aquí el modelo del equipo y los resultados:

| Equipo | Nivel | FPS promedio | 1 % más bajo | Peor cuadro |
|---|---|---|---|---|
| | Nivel 1 | | | |
| | Nivel 2 | | | |
| | Nivel 3 | | | |

La meta del GDD es de 60 FPS o más en una PC de gama media. Si no se alcanza, repetir con calidad más baja y anotarlo.

## Durante la partida

Instrucción para el jugador: "Juega como lo harías en casa y di en voz alta lo que piensas. Estamos probando el juego, no a ti."

Registro por jugador (una tabla por persona):

| Dato | Nivel 1 | Nivel 2 | Nivel 3 |
|---|---|---|---|
| Tiempo (lo muestra la pantalla final) | | | |
| Muertes | | | |
| Munición al terminar (% aproximado) | | | |
| Minutos perdidos sin saber a dónde ir | | | |
| Arma que más usó | | | |
| Errores o cosas raras | | | |

## Cuestionario al terminar

Escala del 1 (nada de acuerdo) al 5 (totalmente de acuerdo). Una respuesta es positiva si es 4 o 5.

| # | Afirmación | J1 | J2 | J3 | J4 | J5 | J6 | J7 | J8 |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Los controles respondieron como esperaba | | | | | | | | |
| 2 | La sensibilidad del ratón fue cómoda | | | | | | | | |
| 3 | Siempre supe cuál era mi objetivo | | | | | | | | |
| 4 | La dificultad me pareció justa | | | | | | | | |
| 5 | Las tres armas se sintieron diferentes y útiles | | | | | | | | |
| 6 | La pelea contra el jefe fue clara y emocionante | | | | | | | | |
| 7 | El audio ayudó a sentir tensión | | | | | | | | |

Preguntas abiertas:

1. ¿Qué sentiste mientras jugabas?
2. ¿Qué momento te gustó más?
3. ¿Qué te frustró?
4. ¿Qué cambiarías primero?

## Cómo comparar con las metas del GDD

| Aspecto | Meta | Cómo se obtiene | Resultado |
|---|---|---|---|
| Controles | ≥ 80 % de respuestas positivas | Afirmaciones 1 y 2 | |
| Dificultad | 2 a 4 muertes por nivel en Normal, terminar con 10–30 % de munición | Registro por jugador | |
| Comprensión de objetivos | Menos de 1 minuto perdido por nivel | Registro y afirmación 3 | |
| Rendimiento | ≥ 60 FPS en PC de gama media | Medición de FPS | |
| Balance | Cada arma con al menos 20 % de uso | Registro por jugador (aproximado) | |
| Experiencia | Las emociones coinciden con la sección 3 del GDD | Preguntas abiertas | |

Si una meta no se cumple, se anota como hallazgo con su corrección o con la razón para dejarla. Reportar un hallazgo honesto vale más que una tabla perfecta. Después se actualizan las duraciones de la sección 10 y las pruebas de la sección 27 del GDD.
