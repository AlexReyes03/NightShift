# NightShift

Proyecto integrador de Videojuegos (UTEZ). Juego de realidad virtual de supervivencia contra zombies hecho en Unity. Parte de un proyecto base de un profesor anterior de la materia, usado con su autorización.

## Requisitos

| Herramienta | Versión |
|---|---|
| **Unity Editor** | **6000.0.77f1** (Unity 6) — usar exactamente esta versión, indicada por el profesor |
| Módulos de Unity Hub | Android Build Support (con OpenJDK y Android SDK/NDK) |
| Visor VR | Meta Quest (OpenXR / Oculus) — opcional; se puede probar con el XR Device Simulator |
| IDE | Visual Studio o JetBrains Rider |

> ⚠️ Abrir el proyecto con otra versión de Unity puede modificar cientos de archivos y generar conflictos para todo el equipo.

## Cómo empezar

```bash
git clone git@github.com:AlexReyes03/NightShift.git
```

1. En **Unity Hub → Add → Add project from disk**, seleccionar la carpeta `NightShift/`.
2. Abrir con la versión **6000.0.77f1**. La primera vez tarda varios minutos porque Unity regenera la carpeta `Library/` (no está en el repositorio a propósito).
3. Abrir la escena `Assets/Scenes/Nivel_Start.unity` y presionar Play.

## Estructura del repositorio

```
.
├── README.md                 ← este archivo
├── docs/ARQUITECTURA.md      ← documentación técnica del juego
├── .gitignore
└── NightShift/               ← proyecto de Unity
    ├── Assets/
    │   ├── Scenes/           Nivel_Start (menú) y Nivel_Game (partida)
    │   ├── Scripts/          Código C# del juego (11 scripts)
    │   ├── Prefabs/          Zombie_0…Zombie_10, Canvas_Vida (barra de vida)
    │   ├── Animations/       Revolver, Zombie, Sphere_Start, flechas del menú, Cinemachine
    │   ├── Audio/            Radio del helicóptero, disparo, zombies, ambiente
    │   ├── Models/           Assets de Synty (PolygonApocalypse, PolygonZombies, PolygonParticleFX), manos y esfera
    │   ├── Materials/, Img/, Fonts/
    │   ├── XR/, XRI/         Configuración de OpenXR / Oculus y XR Interaction Toolkit
    │   └── Samples/          Starter Assets del XR Interaction Toolkit
    ├── Packages/manifest.json
    └── ProjectSettings/
```

Qué **no** se sube (ver `.gitignore`): `Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/`, archivos `.csproj`/`.sln` (Unity los regenera), la carpeta `Recordings/` y archivos comprimidos (`.rar`, `.zip`).

## Resumen del juego

1. **Menú (`Nivel_Start`)**: el jugador toma el revólver y dispara al objetivo **Ready** 6 veces; aparece el objetivo **Start**, y al dispararle se reproduce la transición de la esfera y se carga la partida.
2. **Partida (`Nivel_Game`)**: los zombies aparecen y atacan la **barricada**. El jugador debe defenderla durante **2 minutos** (`matchDuration` = 120 s en la escena) hasta que llegue el helicóptero de extracción.
   - **Victoria**: se acaba el tiempo → radio de éxito, todos los zombies mueren, se regresa al menú.
   - **Derrota**: la barricada llega a 0 de vida → radio de fallo, los zombies van hacia el jugador, se regresa al menú.

La explicación completa de escenas, scripts y cómo se conectan está en **[docs/ARQUITECTURA.md](docs/ARQUITECTURA.md)**.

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
