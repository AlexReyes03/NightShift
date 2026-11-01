# NightShift

Proyecto integrador de Videojuegos (UTEZ). Juego de supervivencia contra zombies **en primera persona** para PC, hecho en Unity por **NightShift Studio**.

> El juego empezó como un proyecto de realidad virtual (Meta Quest) y se convirtió a primera persona con teclado y ratón. Ya no se necesita visor.

## Equipo — NightShift Studio

Alejandro Reyes · Martín Landa · Jafet Bahena · Daniela Carrate · Loreley Carrillo · Miguel Sanchez

## Requisitos

| Herramienta | Versión |
|---|---|
| **Unity Editor** | **6000.0.77f1** (Unity 6) — usar exactamente esta versión, indicada por el profesor |
| Módulos de Unity Hub | Mac Build Support y/o Windows Build Support (según la plataforma a compilar) |
| Plataforma | PC (macOS / Windows), teclado y ratón |
| IDE | Visual Studio, VS Code o JetBrains Rider |

> ⚠️ Abrir el proyecto con otra versión de Unity puede modificar cientos de archivos y generar conflictos para todo el equipo.

## Cómo empezar

```bash
git clone git@github.com:AlexReyes03/NightShift.git
```

1. En **Unity Hub → Add → Add project from disk**, seleccionar la carpeta `NightShift/`.
2. Abrir con la versión **6000.0.77f1**. La primera vez tarda varios minutos porque Unity regenera la carpeta `Library/` (no está en el repositorio a propósito).
3. Abrir la escena `Assets/Scenes/Nivel_Title.unity` y presionar Play.

## Controles

| Acción | Tecla |
|---|---|
| Moverse | **WASD** o flechas |
| Mirar | Ratón |
| Disparar | Clic izquierdo |
| Correr | **Shift** |
| Saltar | **Espacio** |
| Pausa | **Esc** |

## Estructura del repositorio

```
.
├── README.md                 ← este archivo
├── docs/
│   ├── ARQUITECTURA.md       ← documentación técnica del juego
│   └── branding/             ← logo de NightShift Studio en vector (.svg)
├── .gitignore
└── NightShift/               ← proyecto de Unity
    ├── Assets/
    │   ├── Scenes/           Nivel_Title (inicio), Nivel_Start (menú/tutorial) y Nivel_Game (partida)
    │   ├── Scripts/          Código C# del juego
    │   ├── Editor/           Herramientas de editor (conversión a primera persona, constructor de UI)
    │   ├── Prefabs/          Zombie_0…Zombie_10, Canvas_Vida (barra de vida)
    │   ├── Animations/       Revolver, Zombie, Sphere_Start, flechas del menú, Cinemachine
    │   ├── Audio/            Radio del helicóptero, disparo, zombies, ambiente
    │   ├── Models/           Assets de Synty (PolygonApocalypse, PolygonZombies, PolygonParticleFX) y esfera
    │   ├── Img/Logo/         Logo de NightShift Studio (PNG, con y sin halo)
    │   ├── Fonts/            TurnoDeNoche/ (Bebas Neue, Barlow Condensed) y NightShiftStudio/ (logo)
    │   └── Materials/
    ├── Packages/manifest.json
    └── ProjectSettings/
```

Qué **no** se sube (ver `.gitignore`): `Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/`, archivos `.csproj`/`.sln` (Unity los regenera), la carpeta `Recordings/` y archivos comprimidos (`.rar`, `.zip`).

## Resumen del juego

1. **Menú principal (`Nivel_Title`)**: Nueva partida, Opciones (sensibilidad, eje Y, volumen, pantalla completa, calidad), Créditos y Salir. Abajo a la derecha, el logo de NightShift Studio.
2. **Menú / tutorial (`Nivel_Start`)**: el jugador dispara al objetivo **Ready** 6 veces; aparece el objetivo **Start**, y al dispararle se reproduce la transición de la esfera y se carga la partida.
3. **Partida (`Nivel_Game`)**: los zombies aparecen y atacan la **barricada**. El jugador debe defenderla durante **2 minutos** (`matchDuration` = 120 s en la escena) hasta que llegue el helicóptero de extracción.
   - **Victoria**: se acaba el tiempo → radio de éxito, todos los zombies mueren, se regresa al menú.
   - **Derrota**: la barricada llega a 0 de vida → radio de fallo, los zombies van hacia el jugador, se regresa al menú.

En cualquier momento, **Esc** abre el menú de pausa (Reanudar / Menú principal / Salir).

La explicación completa de escenas, scripts y cómo se conectan está en **[docs/ARQUITECTURA.md](docs/ARQUITECTURA.md)**.

## Créditos de assets

| Asset | Ubicación | Licencia |
|---|---|---|
| Logo de NightShift Studio | `Assets/Img/Logo/NightShiftStudio_Logo.png` (+ `_SinHalo`), fuentes en `docs/branding/*.svg` | Propio del equipo |
| Fuentes Bebas Neue y Barlow Condensed (UI del juego) | `Assets/Fonts/TurnoDeNoche/` | SIL Open Font License (OFL) |
| Fuente Creepster (logo del estudio) | `Assets/Fonts/NightShiftStudio/` | SIL Open Font License (OFL) |
| Fuente Irish Grover | `Assets/Fonts/NightShiftStudio/` | Apache 2.0 |
| Polygon Apocalypse / Zombies / Particle FX | `Assets/Models/` | Synty Studios |

## Flujo de trabajo del equipo

- **No trabajar directo en `main`.** Crear una rama por tarea:
  ```bash
  git checkout main && git pull
  git checkout -b feature/nombre-de-la-tarea
  ```
- Subir la rama y abrir un **Pull Request** hacia `main`.
- **Escenas (`.unity`) y prefabs**: son muy difíciles de fusionar. Avisen al equipo antes de editar una escena y eviten que dos personas modifiquen la misma escena al mismo tiempo. Para trabajo independiente, usen prefabs o una escena de prueba propia.
- Siempre hacer commit de los archivos `.meta` junto con su asset.
- No subir archivos de más de 100 MB (GitHub los rechaza).
- Los scripts están en **UTF-8**; guárdenlos siempre con esa codificación.
