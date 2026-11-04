# Night Shift · Turno de Noche

Proyecto integrador de Videojuegos (UTEZ). Shooter en primera persona de zombies para PC, hecho en Unity por **NightShift Studio**.

Marco Reyes, guardia del turno de noche, sobrevive a un brote zombie en Valle Gris guiado por radio por la Dra. Elena Sosa:

| Escena | Contenido |
|---|---|
| **Tutorial** (`Nivel_Start`) | Cuarto de seguridad: disparar 6 veces al *Target* y luego a la puerta de SALIDA. |
| **Nivel 1 · Calle Valle Gris** (`Nivel_Game`) | 2 oleadas defendiendo la barricada, resistencia de 2 min hasta el helicóptero, llaves del auto (con la escopeta al lado) y escape en el auto. |
| **Nivel 2 · Distrito Central** (`Nivel_2`) | Rifle de asalto al inicio. Activar 3 generadores (cada uno atrae una oleada), conseguir la tarjeta roja, abrir la reja y cruzar el puente. |
| **Nivel 3 · Laboratorio Helix** (`Nivel_3`) | 2 oleadas con tanques y el jefe final **Paciente Cero** (3 fases, barriles explosivos, pilares y charcos de ácido). |

Incluye menú principal (Continuar / Nueva partida con dificultad / Opciones / Créditos / Salir), pausa, checkpoints, guardado en JSON, HUD dinámico, música por contexto y pantallas de derrota y victoria. El documento de diseño es el GDD v1.3; la documentación técnica está en **[docs/ARQUITECTURA.md](docs/ARQUITECTURA.md)** y la guía para la defensa individual en **[docs/DEFENSA.md](docs/DEFENSA.md)** y el guion de la prueba con jugadores en **[docs/PRUEBA_JUGADORES.md](docs/PRUEBA_JUGADORES.md)**.

## Equipo — NightShift Studio

Reyes Vargas Isael Alejandro · Sánchez Pérez Miguel Ángel · Carrillo Juárez Loreley · Joaquín Landa Martín Antonio · Bahena González Jafet · Carrate Bahena Daniela

## Requisitos

| Herramienta | Versión |
|---|---|
| **Unity Editor** | **6000.0.77f1** exactamente (la indicó el profesor). Otra versión reescribe cientos de archivos. |
| Módulos de Unity Hub | Mac Build Support y/o Windows Build Support |
| macOS con Apple Silicon | **Rosetta 2** instalado (`softwareupdate --install-rosetta`); Unity 6000.0 lo necesita |
| Plataforma del juego | PC (Windows / macOS), teclado y ratón o control |

## Abrir y jugar

```bash
git clone https://github.com/AlexReyes03/NightShift.git
cd NightShift && git checkout dev-mejoras
```

1. Unity Hub → **Add → Add project from disk** → carpeta `NightShift/`. Abrir con **6000.0.77f1** (la primera vez tarda porque regenera `Library/`).
2. Abrir `Assets/Scenes/Nivel_Title.unity` y presionar **Play**.

## Controles

| Acción | Teclado y ratón | Control |
|---|---|---|
| Moverse | **WASD** o flechas | Palanca izquierda |
| Mirar | Ratón (sensibilidad e invertir Y en Opciones) | Palanca derecha (mismas opciones) |
| Disparar | Clic izquierdo (mantener con el rifle) | **R2** (mantener con el rifle) |
| Apuntar (zoom) | Clic derecho, solo con el rifle | **L2**, solo con el rifle |
| Recargar | **R** (también al disparar con el cargador vacío) | **X** |
| Cambiar de arma | **1 / 2 / 3** o rueda del ratón | **L1 / R1** |
| Golpe con la culata | **V** | **B** |
| Correr | **Shift** (solo hacia adelante) | Presionar la palanca izquierda (**L3**); dura hasta dejar de avanzar |
| Saltar | **Espacio** | **A** |
| Interactuar | **E** (generadores, puertas, tarjeta, llaves, armas) | **Y** |
| Pausa | **Esc** | **Start** |
| Menús | Ratón; **Esc** regresa | Cruz o palancas; **A** confirma y **B** regresa |

No hay que elegir el dispositivo: se puede cambiar de uno a otro durante la partida y los textos de pantalla se ajustan solos.

**Control en Windows:** Unity debería detectar un control compatible con Xbox al conectarlo. Todavía no se ha probado con uno real.

**Control en Mac:** macOS no reconoce los controles USB en modo Xbox, como el Acer NGR200. Para probarlo, después de compilar `Builds/NightShift.app`, ejecuta `tools/control_mac/probar_en_mac.sh`, que abre el juego y lee el control por USB. La primera vez descarga dos paquetes de Python (`pyusb` y `libusb-package`). El script solo reconoce ese modelo: para otro, cambia `VENDOR` y `PRODUCT` en `puente_control.py`.

## Builds

Los ejecutables **no están en git** (`Builds/` está en `.gitignore`). Se compilan para el target activo con *NightShift → Build Player (PC)*. Las builds actuales están en:

- macOS: `NightShift/Builds/NightShift.app`
- Windows: `NightShift/Builds/NightShift_Windows.zip`

## Ramas

| Rama | Contenido |
|---|---|
| `main` | Versión original (un solo nivel, convertida de VR a primera persona). |
| `dev-mejoras` | **Esta versión**: 3 niveles + tutorial + jefe. Integra las ramas de área. |
| `mejoras/*` | Una rama por área: `combate`, `jugador-ia`, `flujo-hud`, `audio`, `jefe`. Se integraron en `dev-mejoras`. |

## Estructura del repositorio

```
.
├── README.md
├── docs/
│   ├── ARQUITECTURA.md       documentación técnica (escenas, sistemas, eventos, herramientas)
│   ├── DEFENSA.md            guía para la defensa individual
│   ├── PRUEBA_JUGADORES.md   guion y plantilla de la prueba con jugadores
│   ├── TESTING.md            pruebas realizadas, problemas, correcciones y pendientes
│   ├── TRAZABILIDAD.md       GDD contra rúbrica contra juego, con las matrices en auditoria/
│   └── branding/             logo de NightShift Studio (.svg)
└── NightShift/               proyecto de Unity
    ├── Assets/
    │   ├── Scenes/           Nivel_Title, Nivel_Start, Nivel_Game, Nivel_2, Nivel_3
    │   ├── Scripts/          código del juego (Core, Player, Weapons, Flow, UI, Audio, Boss, Hazards, ...)
    │   ├── Editor/           herramientas del menú NightShift (niveles, conversión, UI, verificación)
    │   ├── Prefabs/          Player_FPS, Zombie_0…10, Canvas_Vida, Video_Create
    │   ├── Audio/            audio del proyecto + CC0/ (efectos Kenney/OpenGameArt y música del equipo)
    │   ├── Models/           Synty POLYGON Apocalypse, Zombies y Particle FX
    │   ├── Fonts/            TurnoDeNoche/ (UI), NightShiftStudio/ (logo), Jolly_Lodger/ y Zombie/
    │   └── Img/              logo, ícono y fondo del menú
    ├── Packages/
    └── ProjectSettings/
```

No se suben: `Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/`, `Builds/`, `Recordings/`, `.csproj`/`.sln`.

## Créditos y licencias

| Recurso | Ubicación | Licencia |
|---|---|---|
| POLYGON Apocalypse, POLYGON Zombies, POLYGON Particle FX | `Assets/Models/` | Synty Studios (licencia de uso de Synty) |
| Bebas Neue, Barlow Condensed (UI) | `Assets/Fonts/TurnoDeNoche/` | SIL Open Font License (OFL) |
| Creepster (logo del estudio) | `Assets/Fonts/NightShiftStudio/` | OFL |
| Irish Grover (logo del estudio) | `Assets/Fonts/NightShiftStudio/` | Apache 2.0 |
| Jolly Lodger (solo en textos inactivos del Nivel 1) | `Assets/Fonts/Jolly_Lodger/` | Por confirmar: el repositorio no incluye su licencia |
| Curse of the Zombie (sin usar en escenas de texto ni prefabs) | `Assets/Fonts/Zombie/` | Por confirmar: el repositorio no incluye su licencia |
| Efectos de sonido | `Assets/Audio/CC0/` | CC0 — Kenney.nl y OpenGameArt; detalle por archivo en `Assets/Audio/CC0/LICENSES.md` |
| Música (menú, exploración, combate, jefe en 3 capas, victoria, derrota) | `Assets/Audio/CC0/Musica/` | Generada por el equipo (`Herramientas~/gen_music.py`), publicada como CC0 |
| Audio del proyecto (voces de radio, ambiente, zombies, disparo de respaldo) | `Assets/Audio/` | Por confirmar: está desde el commit inicial, sin autor ni licencia registrados; lista en `Assets/Audio/CC0/LICENSES.md` |
| Logo de NightShift Studio | `Assets/Img/Logo/`, `docs/branding/` | Propio del equipo |

## Flujo de trabajo del equipo

- No trabajar directo en `main` ni en `dev-mejoras`: una rama por tarea o área y Pull Request hacia `dev-mejoras`.
- **Escenas y prefabs** casi no se pueden fusionar. Las escenas se regeneran con las herramientas del menú **NightShift** (orden en `docs/ARQUITECTURA.md`); avisen antes de tocar una escena a mano y no la editen dos personas a la vez.
- Commit de cada `.meta` junto con su asset. Nada mayor a 100 MB.
- Scripts en **UTF-8**, comentarios en español. Regla del GDD: nadie integra código que no pueda explicar.
- Antes de entregar una build: *Verify Project*, *Check Reachability* y la prueba automática `-nightshiftFull`.
