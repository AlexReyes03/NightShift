# Audio CC0 de NightShift

Todo el audio de esta carpeta es de **dominio público (CC0 1.0)**:
<https://creativecommons.org/publicdomain/zero/1.0/>. Se puede usar, modificar y distribuir
sin pedir permiso ni dar crédito; aun así lo damos.

Hay dos orígenes:

1. **Descargado** de Kenney.nl y OpenGameArt.org (sólo publicaciones marcadas CC0). Los `.ogg`
   son los archivos originales renombrados. Los `.wav` se recortaron (un solo disparo, sin
   silencios), se pasaron a mono 16 bits / 44.1 kHz y se normalizaron con
   `Herramientas~/process_sfx.py`.
2. **Generado** por el equipo con `Herramientas~/gen_music.py` (Python + numpy/scipy:
   osciladores, ruido filtrado, envolventes y reverb por convolución). Son obras originales
   y las publicamos como CC0.

La carpeta `Herramientas~` termina en `~`, así que Unity la ignora (no entra al build).

## Descargado

| Archivo(s) | Fuente | Autor | Licencia |
|---|---|---|---|
| `Armas/SFX_Pistola_Disparo.wav` (de "22 Pistol.wav"), `Armas/SFX_Escopeta_Disparo.wav` (de "Black Powder.wav"), `Armas/SFX_Rifle_Disparo.wav` (de "Unkown.wav") | <https://opengameart.org/content/gunshots> | kurt (usuario de OpenGameArt) | CC0 |
| `Armas/SFX_Pistola_Recarga.wav` (de "reload.wav") | <https://opengameart.org/content/handgun-reload-sound-effect> | zer0sol (usuario de OpenGameArt) | CC0 |
| `Armas/SFX_Rifle_Recarga.wav` (de "assaultriflereload1.wav"), `Armas/SFX_Escopeta_Recarga.wav` (de "shotguncock.wav") | <https://opengameart.org/content/gun-reload-sounds> | springyspringo (usuario de OpenGameArt) | CC0 |
| `Armas/SFX_Cargador_Vacio.ogg` (metalClick) | Kenney "RPG Audio" <https://kenney.nl/assets/rpg-audio> | Kenney | CC0 |
| `Armas/SFX_Melee_Golpe.ogg` (impactPunch_heavy_000) | Kenney "Impact Sounds" <https://kenney.nl/assets/impact-sounds> | Kenney | CC0 |
| `Impactos/SFX_Impacto_Carne_1..3.ogg` (impactSoft_heavy_000..002) | Kenney "Impact Sounds" | Kenney | CC0 |
| `Impactos/SFX_Impacto_Pared_1..3.ogg` (impactMining_000..002) | Kenney "Impact Sounds" | Kenney | CC0 |
| `Impactos/SFX_Headshot.ogg` (impactBell_heavy_001) | Kenney "Impact Sounds" | Kenney | CC0 |
| `Impactos/SFX_Danio_Recibido_1..2.ogg` (impactPunch_medium_000..001) | Kenney "Impact Sounds" | Kenney | CC0 |
| `Pasos/SFX_Paso_Concreto_1..5.ogg` (footstep_concrete_000..004) | Kenney "Impact Sounds" | Kenney | CC0 |
| `Pasos/SFX_Paso_Metal_1..5.ogg` (impactMetal_light_000..004) | Kenney "Impact Sounds" | Kenney | CC0 |
| `Objetos/SFX_Recoger_Municion.ogg` (metalLatch), `SFX_Recoger_Chaleco.ogg` (clothBelt), `SFX_Recoger_Llave.ogg` (handleCoins), `SFX_Recoger_Arma.ogg` (beltHandle1), `SFX_Puerta_Abrir.ogg` (doorOpen_1) | Kenney "RPG Audio" | Kenney | CC0 |
| `Objetos/SFX_Recoger_Botiquin.ogg` (confirmation_001), `SFX_Checkpoint.ogg` (confirmation_003) | Kenney "Interface Sounds" <https://kenney.nl/assets/interface-sounds> | Kenney | CC0 |
| `Objetos/SFX_Puerta_Metal_Abrir.ogg` (doorOpen_000), `SFX_Generador_Arranque.ogg` (spaceEngineLarge_000), `SFX_Barril_Explosion.ogg` (lowFrequency_explosion_000) | Kenney "Sci-fi Sounds" <https://kenney.nl/assets/sci-fi-sounds> | Kenney | CC0 |
| `UI/SFX_UI_Hover.ogg` (tick_001), `SFX_UI_Confirmar.ogg` (select_003), `SFX_UI_Cancelar.ogg` (back_001), `SFX_UI_Pausa.ogg` (open_001), `SFX_UI_Reanudar.ogg` (close_001) | Kenney "Interface Sounds" | Kenney | CC0 |
| `Zombies/SFX_Zombie_Grito_1..4.wav` (zombie-16, 17, 18, 21), `Zombies/SFX_Zombie_Ataque_1..4.wav` (zombie-3, 5, 6, 13) | <https://opengameart.org/content/zombies-sound-pack> | artisticdude (usuario de OpenGameArt) | CC0 |
| `Zombies/SFX_Zombie_Gemido_1..4.wav` (undead-1..4) | <https://opengameart.org/content/undead-moans> | antumdeluge (usuario de OpenGameArt) | CC0 |
| `Zombies/SFX_Jefe_Rugido_1..3.wav` (monster.11, monster.8, monster.7) | <https://opengameart.org/content/16-monster-growls> | starninjas (usuario de OpenGameArt) | CC0 |

## Generado por el equipo (CC0)

| Archivo | Qué es |
|---|---|
| `Musica/MUS_Menu.wav` | Menú: pads de sintetizador graves (La menor → Fa → Re → Mi bemol), campanas lejanas y pulso de latido. 60 BPM, loop de 32 s. |
| `Musica/MUS_Exploracion.wav` | Exploración: drones (Mi grave + armónicos desafinados), viento de ruido filtrado, sin percusión. Loop de 40 s. |
| `Musica/MUS_Combate.wav` | Combate: percusión industrial rápida (bombo, caja, hats, lámina de metal, toms) + "guitarra" distorsionada en Mi. 140 BPM, loop de 16 compases. |
| `Musica/MUS_Jefe_Capa1..3.wav` | Jefe: 3 capas de igual duración (drone + tambores pesados / riff distorsionado / percusión rápida + sirena). Se activan una por fase. 120 BPM, loop de 24 s. |
| `Musica/MUS_Victoria.wav` | Fanfarria corta de metales sintetizados (10 s). |
| `Musica/MUS_Derrota.wav` | Sting grave que desciende (5 s). |
| `Armas/SFX_Melee_Aire.wav` | Golpe al aire (ruido con filtro que barre). |
| `Ambiente/AMB_Zumbido_Luces.wav` | Zumbido de lámparas (60 Hz + armónicos), loop de 4 s. |
| `Ambiente/AMB_Goteo_1..2.wav` | Gotas de agua con eco. |
| `Ambiente/AMB_Alarma_Lejana.wav` | Alarma de dos tonos muy filtrada y con reverb (suena lejos). |

## Origen por confirmar (fuera de esta carpeta)

Estos clips de `Assets/Audio/` **no son parte del CC0 de arriba**. Están desde el commit inicial del repositorio
(`6b9b6f5`, 2026-09-30), que no registra autor ni licencia, y los archivos tampoco traen esos datos
(solo marcas del codificador, como LAME o Lavf). El equipo debe confirmar de dónde salieron.

| Archivo | Dónde está asignado | Origen | Licencia |
|---|---|---|---|
| `Audio_Start.wav` | `Nivel_Game` (`Radio_Start`) | Por confirmar | Por confirmar |
| `Audio_Player_ Extraccion.wav`, `Audio_Heli_2Min.wav`, `Audio_Heli_Fail.wav`, `Audio_Heli_Success.wav` | `Nivel_Game` | Por confirmar | Por confirmar |
| `SFX_Environment_1.mp3` | `Nivel_3` | Por confirmar | Por confirmar |
| `SFX_Environment_2.mp3` | `Nivel_Start`, `Nivel_Game` (`Environment`) | Por confirmar | Por confirmar |
| `SFX_Radio_Static_1.wav` | `Nivel_Start`, `Nivel_Game`, `Nivel_2`, `Nivel_3` | Por confirmar | Por confirmar |
| `SFX_Revolver_Shoot_1.wav` (asignado, pero el juego no lo reproduce: el disparo que se oye es `SFX_Pistola_Disparo.wav`, CC0) | `Player_FPS.prefab`, `Nivel_Start`, `Nivel_Game`, `Nivel_2`, `Nivel_3` | Por confirmar | Por confirmar |
| `SFX_Zombie_1.mp3`, `SFX_Zombie_2.mp3`, `SFX_Zombie_3.mp3` | Prefabs `Zombie_1` a `Zombie_10` | Por confirmar | Por confirmar |
| `SFX_Zombie_Death_1.mp3` | Prefabs `Zombie_1` a `Zombie_10` | Por confirmar | Por confirmar |
| `Audio_Heli_1Min.wav` | Sin asignar en escenas ni prefabs | Por confirmar | Por confirmar |

`Nivel_2.unity` es binaria: se revisó buscando el GUID de cada clip en el archivo, no leyendo sus campos.
