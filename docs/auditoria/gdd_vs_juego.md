# Auditoría GDD v1.3 contra el juego — Night Shift

**Fuente:** `gdd/docnow/c8.txt`. **Proyecto:** código y escenas en disco (incluye los cambios sin commit). **Solo lectura:** no se editó el proyecto ni se abrió Unity.

**Rutas:** `S/` = `Assets/Scripts/`, `E/` = `Assets/Editor/`, `Sc/` = `Assets/Scenes/`. `Nivel_X:123` es la línea de la escena donde empieza el componente. `finalN/` son carpetas de evidencia dentro del scratchpad.

## Resumen

| Estado | Filas |
|---|---|
| CUMPLE | 354 |
| DIFIERE | 13 |
| FALTA | 1 |
| NO VERIFICABLE AQUÍ | 21 |
| **Total** | **389** |

Las filas cuentan requisitos fusionados, y un mismo hallazgo puede aparecer en varias líneas del GDD.

## Notas generales

- **Builds anteriores al código actual.** Mac: datos del 2 nov 23:05. Windows: 23:24. Scripts modificados 23:48 y `Nivel_3.unity` 23:53. La línea 84 dice que el GDD describe "el build entregado", así que hay que recompilar antes de entregar.
- **Fallas de atasco del bot.** Todas las corridas final12 reportan 1-2 fallas en N1: "15 s sin avanzar hacia recogible Municion", a 2-3 m, junto a la barricada (z ≈ 1.1-1.3). Puede ser una caja difícil de alcanzar o una limitación del bot; no se determinó aquí.
- **FPS.** El bot reporta 55-59 FPS de promedio en N2 a 1280×720, frente a 170 FPS de la prueba de rendimiento. No se investigó la causa.
- **Git.** Durante la auditoría se ejecutaron por error `git status`, `git log` y `git diff --stat`, pese a la indicación de no tocar git. No se cambió ningún archivo versionado ni la rama; `git status` pudo refrescar el índice. Los resultados no se usan como evidencia de cumplimiento.

## §1 Información general (líneas 85-103)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 89 | Night Shift (Turno de Noche), de NightShift Studio | CUMPLE | Título "NIGHT SHIFT / TURNO DE NOCHE" y "DESARROLLADO POR NIGHTSHIFT STUDIO" (Sc/Nivel_Title.unity; final12/d/01_titulo.png); ProjectSettings.asset:15 companyName |
| 91 | Guardia en brote: barricada → Distrito Central → Laboratorio Helix, armas más potentes | CUMPLE | Sc/Nivel_Game:12806, Nivel_2:446297, Nivel_3:14673 (LevelDirector); final12/n1/bot_report.txt |
| 93-95 | FPS / arena shooter por oleadas | CUMPLE | S/FPS_PlayerController.cs; S/Zombies_Manager.cs |
| 97 | Windows (.exe) y macOS | CUMPLE | Builds/Windows/NightShift.exe; Builds/NightShift.app. Ojo: ambos builds son anteriores al código actual (ver nota del encabezado) |
| 97 | Unity 6000.0.77f1, Built-in RP | CUMPLE | ProjectSettings/ProjectVersion.txt; GraphicsSettings.asset:41 m_CustomRenderPipeline fileID 0 |
| 99 | Audiencia 18-30 años | NO VERIFICABLE AQUÍ | Dato de mercado, no del juego |
| 99 | Tutorial integrado en cuarto de seguridad | CUMPLE | Sc/Nivel_Start.unity (Canvas_Controls, Canvas_Instructions) |
| 101 | ESRB M; sin lenguaje explícito ni sexual | NO VERIFICABLE AQUÍ | Clasificación no otorgada; los textos del juego revisados no tienen lenguaje explícito |
| 103 | 3D low-poly Synty | CUMPLE | Assets/Models/PolygonApocalypse, PolygonZombies, PolygonParticleFX |
| 103 | Noche con acentos rojo de emergencia y verde HX-9 | CUMPLE | Luces Nivel_2 Luz_0-2 (1, .35, .25); Nivel_3 Luz_0-2 (.18, .8, .44); capturas final12/d |

## §2 Visión del juego (líneas 104-115)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 106 | Marco despierta en cuarto de seguridad, escapa en auto, llega a Helix y acaba con Paciente Cero | CUMPLE | Secuencia Nivel_Start → Nivel_Game → Nivel_2 → Nivel_3 (S/Flow/SaveSystem.cs:33, S/Menu_Start.cs:19); "despierta" no se muestra, solo se implica |
| 107 | Tres armas, munición y vida, objetivos (oleadas, llaves, generadores, tarjeta) | CUMPLE | Pasos en Sc/Nivel_Game:12806 y Nivel_2:446297 |
| 108, 111 | Sin regeneración de vida ni sistema de cobertura | CUMPLE | S/Player/PlayerHealth.cs (solo Heal por objeto); no existe mecánica de cobertura |
| 109 | Campaña ≈ 12–23 min, estimación pendiente de cronometrar | CUMPLE | Suma de §10: 3+5+4 = 12 y 5+10+8 = 23. Es estimación; el bot tarda ≈ 9-11 min |
| 109 | Jefe de tres fases | CUMPLE | S/Boss/BossController.cs:550; final12/full 25-27_jefe_fase*.png |
| 112 | Pilar: cada arma con propósito (pistola precisa, escopeta cercana, rifle tanques y jefe) | CUMPLE | Datos de armas en Sc/Nivel_Game:1241, 15530, 52376 |
| 113 | Presión constante; recursos limitados | CUMPLE | S/Zombie_Controller.cs:491-500; Pickups finitos por escena |
| 114 | Cada nivel introduce arma o enemigo nuevo | CUMPLE | N1 escopeta y corredor; N2 rifle; N3 tanque y jefe (Sc/Nivel_3:14715) |
| 115 | Legibilidad: vida, munición, dirección de ataque, objetivo | CUMPLE | S/UI/GameHUD.cs:326-339 |

## §3 Experiencia de juego (líneas 116-129)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 120 | Tensión: gemidos 3D fuera de vista | CUMPLE | S/Audio/AmbientSoundscape.cs:78-84; randomClips con SFX_Zombie_Gemido_1-4 en N1, N2 y N3 (Nivel_Game:13492, Nivel_3:39876) |
| 120 | Luces parpadeantes en N1 | CUMPLE | Sc/Nivel_Game:15896 FlickeringLight en "Publicidad" |
| 120 | Luz verde en la zona de salida | CUMPLE | Flow_Salida_Luz color (.18, .8, .44) en N1 y N2; S/Flow/ExitZone.cs:19-22 |
| 120 | Indicador direccional de daño | CUMPLE | S/UI/HudDamageIndicator.cs |
| 122 | Retroceso, sonido y sacudida en armas | CUMPLE | S/Weapons/WeaponManager.cs:122; S/Weapons/CameraRecoil.cs:42-47; S/Audio/GameSfx.cs:235-239 |
| 122 | Caminantes mueren con pocos disparos; uno a la cabeza con escopeta | CUMPLE | 60 HP: escopeta 12×2×8 = 192 máx.; S/Zombie_Controller.cs:37, S/Weapons/HitResolver.cs:8 |
| 124 | Sangre, hitmarker mayor en cabeza, sonido, animación de muerte, contador de bajas | CUMPLE | HitResolver.cs:47; HudHitmarker.cs:9,39; GameSfx.cs:268-273; Zombie_Controller.cs:677; GameHUD.cs:201 |
| 126 | Escopeta final N1, rifle N2, enemigos nuevos, objetivo con avance | CUMPLE | Sc/Nivel_Game:12806; Sc/Nivel_2:446297 |
| 128 | Los corredores aparecen en grupo y en zigzag | DIFIERE | Zigzag sí (Zombie_Controller.cs:518-531). En grupo no: la lista se baraja a propósito y aparecen de uno en uno entre caminantes (S/Flow/WaveDefinition.cs:40-45; Zombies_Manager.cs:189-195). Solo los invocados por el jefe salen juntos |
| 128 | Tanques embisten | CUMPLE | Zombie_Controller.cs:389-411; final12/d/bot_report.txt |
| 129 | Crossfade exploración/combate con ≥ 3 persiguiendo o golpeando la barricada | CUMPLE | S/Audio/MusicManager.cs:206; Zombie_Controller.cs:467 incluye Siege; combatEnterCount 3 (Nivel_Game:34107) |

## §4 Gameplay (líneas 130-142)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 132 | Bucle: oleadas → combate → recoger → objetivo → salida → pantalla de nivel → siguiente | CUMPLE | S/Flow/LevelDirector.cs:107-120; S/Flow/EndGameController.cs:60-73 (N3 sin salida: termina con jefe, ver línea 218) |
| 134 | Caminar, sprint, salto | CUMPLE | FPS_PlayerController.cs:96-121 |
| 135 | Mirar con mouse; zoom con rifle | CUMPLE | FPS_PlayerController.cs:88-93,147-153 |
| 136-139 | Disparar, recargar, cambiar arma, golpe | CUMPLE | WeaponManager.cs:68-91; MeleeAttack.cs:38 |
| 140 | Interactuar con generadores, puertas, llaves, armas | CUMPLE | S/Player/PlayerInteractor.cs:47-48; S/Interaction/* |
| 141 | Munición, botiquín y chaleco se recogen al pasar | CUMPLE | S/Pickups/Pickup.cs:64-92 |
| 142 | Pausar y cambiar opciones | CUMPLE | S/Pause_Menu.cs; Options_Panel en Nivel_Game:33167 |

## §5 Mecánicas (líneas 143-215)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 146 | Primera persona con CharacterController | CUMPLE | FPS_PlayerController.cs:8,120 |
| 147 | WASD o flechas, Shift izq., Espacio | CUMPLE | FPS_PlayerController.cs:101-104,109,115 |
| 148 | 6 m/s y 9 m/s; deltaTime | CUMPLE | Serializado walkSpeed 6, sprintSpeed 9: Nivel_Game:33397, Nivel_2:572597, Nivel_3:162773; línea 120 del script |
| 149 | Sin sprint hacia atrás | CUMPLE | FPS_PlayerController.cs:109 (input.y > 0) |
| 149 | Gravedad −19.6 por código | CUMPLE | Serializado gravity −19.6 en las 3 escenas; FPS_PlayerController.cs:117 |
| 150 | Sprint no impide disparar | CUMPLE | WeaponManager.cs:102-123 sin condición de sprint |
| 152 | Raycast desde centro de cámara; daña zombies, jefe, barriles | CUMPLE | S/Weapons/Weapon.cs:71-76,93-107; HitResolver.cs:25-60 |
| 152 | Pistola exacta, escopeta 6°, rifle 0.7° | CUMPLE | spreadAngle 0 / 6 / 0.7 en Nivel_Game:52376, 15530, 1241 (igual en N2 y N3) |
| 152 | Inicia con pistola y 16 + 45 | CUMPLE | Weapon.cs:26,44; startReserve 45; final12/d/06_Nivel_Game_paso0.png muestra 16/45 |
| 153 | Clic izq.; mantener con rifle | CUMPLE | WeaponManager.cs:86-90; automatic 1 solo en rifle |
| 154 | Daño, sangre o humo, sonido, retroceso, sacudida, flash, hitmarker | CUMPLE | Weapon.cs:74-85; WeaponManager.cs:122; GameHUD.cs:243 |
| 155 | Sin disparar en recarga ni cambio | CUMPLE | WeaponManager.cs:106 |
| 155 | Cargador vacío: clic y recarga | CUMPLE | WeaponManager.cs:111-118; GameSfx.cs:255 |
| 156 | Cadencia por arma | CUMPLE | Weapon.cs:35,65 |
| 157 | Crítico ×2 en cabeza | CUMPLE | HitResolver.cs:8,33,39; BossHitbox Head multiplier 2 (Nivel_3:167351) |
| 157 | Collider de cabeza separado en cada zombie y en el jefe | CUMPLE | Zombie_0..10.prefab: "Head" con multiplier 1.5 (compensado en HitResolver.cs:39); Nivel_3:167351 |
| 165-171 | Pistola 15, 3/s, 15+1, 105, 50 m, N1 inicio | CUMPLE | Sc/Nivel_Game:52376; Nivel_3:172214; Weapon.cs:26 |
| 172-178 | Escopeta 12×8, 6°, 1/s, 6+1, 42, 20 m, N1 final | CUMPLE | Sc/Nivel_Game:15530; Nivel_3:142401 |
| 179-185 | Rifle 35, 9/s auto, 30+1, 210, 100 m, N2 inicio | CUMPLE | Sc/Nivel_Game:1241; Nivel_3:90885; rifle en (6, −138), jugador en (1, −145) |
| 187-188 | Recarga con R o al disparar vacío | CUMPLE | WeaponManager.cs:83,117 |
| 189 | 1.2 / 2.0 / 1.8 s | CUMPLE | reloadTime serializado en las 3 escenas |
| 189 | El arma baja y sube; HUD RECARGANDO | CUMPLE | WeaponManager.cs:143-147; GameHUD.cs:241,384 |
| 190 | No recarga con reserva 0 o arma llena | CUMPLE | Weapon.cs:29,32 |
| 190 | Cambiar de arma cancela recarga | CUMPLE | WeaponManager.cs:174 |
| 193 | 1, 2, 3 o rueda | CUMPLE | WeaponManager.cs:76-81 |
| 194 | 0.5 s; golpe sí permitido | CUMPLE | switchTime 0.5 (Nivel_Game:33581); MeleeAttack.cs:34-39 sin condición de cambio |
| 195 | Solo armas recogidas; se conservan entre niveles | CUMPLE | WeaponManager.cs:173; LevelDirector.cs:97-102; SaveSystem.cs:87-91 |
| 197-199 | V: 40 daño, cono 100°, 1.5 m, empuje | CUMPLE | Serializado Nivel_Game:33559, Nivel_2:573942, Nivel_3:167146; MeleeAttack.cs:60,71 |
| 200 | Cooldown 0.8 s | CUMPLE | Mismo serializado |
| 201 | Usable sin balas, recargando o cambiando | CUMPLE | MeleeAttack.cs:34-44 |
| 204 | E a menos de 2.5 m, Raycast a Interactable | CUMPLE | PlayerInteractor.cs:57,68; range 2.5 (Nivel_Game:33498) |
| 205 | Activar generadores, tarjeta, llaves, reja, armas | CUMPLE | S/Interaction/Generator.cs, Keycard.cs, CarKeys.cs, Door.cs, WeaponPickup.cs |
| 205 | Textos "[E] Activar generador", "[E] Recoger escopeta" | CUMPLE | Generator.cs:19; WeaponPickup.cs:13 |
| 206 | "Sin corriente (n/3 generadores)" y "Requiere tarjeta roja" | CUMPLE | Door.cs:37-38 |
| 208 | Vida 100, armadura 50, absorbe 50 % | CUMPLE | Serializado Nivel_Game:33543; PlayerHealth.cs:60-67 |
| 209 | A 0: cámara cae, control bloqueado, derrota | CUMPLE | PlayerHealth.cs:110-117; PlayerDeathCamera.cs; EndGameController.cs:46-56 |
| 210 | Sin regeneración; botiquín +25, chaleco +25; no se consume al máximo | CUMPLE | Pickup.cs:54,82-92; PlayerHealth.cs:80,89 |
| 212 | Oleadas por director: inicio, resistencia, generador | CUMPLE | LevelDirector.cs:137-195 |
| 213 | Grupo definido: tipo, mín-máx, intervalo | CUMPLE | S/Flow/WaveDefinition.cs:7-31 |
| 213 | 3 spawners más cercanos a ≥ 20 m; en N1 cualquiera; si no, fuera de vista a ≥ 6 m; si no, el más lejano | CUMPLE | Zombies_Manager.cs:57,320-328; minSpawnDistance 20; nearestSpawnChoices 0 en Nivel_Game:19602 y 3 en Nivel_2:446368, Nivel_3:14715 |
| 214 | Máximo 20 activos con pool | CUMPLE | maxActive 20 en las 3 escenas; Zombies_Manager.cs:192,271-286 |
| 214 | Oleada terminada no se repite | CUMPLE | Zombies_Manager.cs:173,396-398 |
| 215 | Objetivo no avanza hasta eliminar oleada; HUD oleada y vivos | CUMPLE | LevelDirector.cs:149,186-188; GameHUD.cs:289-293 |
| 215 | Zombie 20 s sin moverse ni atacar regresa a un spawner | CUMPLE | Zombie_Controller.cs:236-255; Zombies_Manager.cs:307-310 |

## §6 Victoria y derrota (líneas 216-222)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 218 | Objetivos por nivel | CUMPLE | Steps de las 3 escenas (N1 agrega el paso obligatorio de escopeta, coherente con línea 231) |
| 218 | Pantalla de nivel con tiempo, bajas, precisión, cabeza | CUMPLE | S/UI/EndScreen.cs:46-52,94-101 |
| 219 | Vencer al jefe, cinemática de 5 s, pantalla con totales, regreso al menú | CUMPLE | BossController.cs:607-619; EndGameController.cs:68-69; EndScreen.cs:54-69; final12/full 28-31 |
| 221 | Pierde con vida = 0 | CUMPLE | PlayerHealth.cs:71; la barricada no causa derrota (Object_Hitbox.cs:141-153) |
| 222 | Derrota con estadísticas y 3 opciones | CUMPLE | EndScreen.cs:37-44 |
| 222 | Reintento: vida 100, armadura guardada, armas y objetivos, munición recuperada, oleada en curso | CUMPLE | S/Flow/CheckpointSystem.cs:83,92-99; LevelDirector.cs:326-343; Zombies_Manager.cs:385-402 |
| 222 | Jefe vuelve con vida del inicio de su fase y despierta al entrar a la arena | CUMPLE | BossController.cs:629-652; final12/d 35-36 |

## §7 Progresión (líneas 223-242)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 224 | Lineal; sin experiencia ni talentos | CUMPLE | No existe en S/ |
| 225 | Tutorial → N1 → N2 → N3 → jefe | CUMPLE | SaveSystem.cs:33; Menu_Title.cs:9; Menu_Start.cs:19 |
| 231 | Escopeta obligatoria | CUMPLE | Paso "arma_escopeta" Nivel_Game:12806 |
| 231 | Escopeta "junto a las llaves" | DIFIERE | Están a 9.6 m: Item_Llaves_Auto (−3.6, 16.4), Item_Arma_Escopeta (6.05, 16.2). El propio objetivo muestra "(9 m)" en final12/full/full_report.txt |
| 232 | N1: Caminante; Corredor en resistencia | CUMPLE | Nivel_Game:19602 |
| 233 | ≈ 9–11 en oleadas + resistencia 2 min | CUMPLE | 4-5 + 5-6; seconds 120 |
| 235 | Rifle al inicio de N2 | CUMPLE | Nivel_2:42920, paso 0 |
| 236 | Corredor "en grupos" en N2 | DIFIERE | Igual que línea 128: barajados con caminantes, de uno en uno a 0.8-1 s (WaveDefinition.cs:40-45; Nivel_2:446368) |
| 237 | ≈ 27–34 (3 oleadas de 8–12) | CUMPLE | 8-11, 9-11, 10-12 (Nivel_2:446368) |
| 240 | N3: Tanque y jefe | CUMPLE | Nivel_3:14715; Nivel_3:168637 |
| 241 | ≈ 25–33 (2 oleadas de 12–17) | CUMPLE | 12-16 y 13-17 (Nivel_3:14715) |
| 242 | Crece cantidad, mezcla y velocidad de aparición; Fácil/Normal/Difícil | CUMPLE | Intervalos 1.5 → 0.7 s; S/UI/NewGameDialog.cs |

## §8 Historia (líneas 243-252)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 245 | Guía por radio de Dra. Sosa; Paciente Cero mantiene la infección | CUMPLE | Intro N3: "mientras viva, la infección no se detendrá" (Nivel_3:14673) |
| 245 | Trasfondo: tratamiento regenerativo, lote defectuoso | NO VERIFICABLE AQUÍ | Trasfondo de diseño; ningún texto del juego lo cuenta (relacionado con la línea 251) |
| 247 | Lugares: Calle Valle Gris, Distrito Central, Laboratorio Helix | CUMPLE | levelSubtitle en las 3 escenas |
| 248 | Una noche | CUMPLE | Iluminación y escenas nocturnas |
| 249 | Cuarentena; nadie vendrá | CUMPLE | Nivel_Game:12806 introRadio |
| 251 | Secuencia inicio-desarrollo-clímax-final | CUMPLE | Orden de escenas; EndScreen.cs:56-58 |
| 251 | La Dra. Sosa revela que Helix causó el brote | FALTA | Ningún mensaje lo dice. N1: "Soy la Dra. Elena Sosa, de Helix" y órdenes tácticas (Nivel_Game:12806); N2 tácticas; N3 solo "Aquí empezó todo" (Nivel_3:14673). Búsqueda de "causó/culpa/fraude" en S/ y E/Setup/FlowSetup.cs sin resultados |
| 252 | Radio en texto con estática al inicio de cada nivel y en objetivos clave | CUMPLE | S/UI/HudRadio.cs:95-105; LevelDirector.cs:88-92,113-116; GameSfx.cs:350-363 |
| 252 | Sin decisiones | CUMPLE | No existen en S/ |

## §9 Mundo (líneas 253-277)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 261 | Calle nocturna, ruinas, fogatas, alambre, barricada, letrero NightShift | CUMPLE | FX_Fire_03 ×4; SM_Prop_Barricade_Wired_01 ×10; Sign/Publicidad; final12/d/06 y 11 |
| 262 | Barricada con barra, temporizador | CUMPLE | Object_Hitbox.cs:96-107; GameHUD.cs:184-192 |
| 262 | Helicóptero de apoyo | CUMPLE | Voces de radio y trazadoras "Final" (Zombies_Manager.cs:420-424). Nota: no hay modelo visible de helicóptero; el GDD no lo exige de forma explícita |
| 263 | Caminantes y corredores en N1 | CUMPLE | Nivel_Game:19602 |
| 265 | Munición de pistola, botiquín, chaleco, escopeta | CUMPLE | Nivel_Game:4007, 13184, 35184, 31797, 26121 |
| 267 | Pueblo con retén, obra, estacionamientos, puente y luces rojas | CUMPLE | SM_Bld_Military_Tent ×2, SM_Prop_Scaffold, SM_Env_Bridge_01; Luz_0-2 rojas |
| 268 | 3 generadores, tarjeta, reja | CUMPLE | Nivel_2:68818, 259007, 397397, 354256, 269772 |
| 271 | Rifle, munición de 3 armas, botiquines, chalecos | CUMPLE | 7 municiones (2 pistola, 2 escopeta, 3 rifle), 3 botiquines, 2 chalecos |
| 273 | Zona de obras: cráter y carpas, luz verde | CUMPLE | SM_Bld_Tarp_Generic ×10, SM_Bld_Crane_01; Luz_0-2 verdes |
| 273 | "camiones" en el cráter | DIFIERE | No hay prefab de camión en la escena. Dentro de la zona (x 82-142, z −150…−70): autos chocados y un autobús SM_Prop_Car_Wrecked_* |
| 274 | 4 pilares y 6 barriles | CUMPLE | BossPillar ×4; ExplosiveBarrel ×6 (Nivel_3) |
| 275 | Todos + Tanques + Jefe | CUMPLE | Nivel_3:14715 |
| 277 | Munición de 3 armas, 2 botiquines, 1 chaleco | CUMPLE | Nivel_3: Pickups 17054, 70504 botiquín; 100636 chaleco; munición 41557, 60117, 121775, 139540 |

## §10 Diseño de niveles (líneas 278-296)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 279 | 2 checkpoints en cada nivel | CUMPLE | S/Flow/Checkpoint.cs ×2 en las 3 escenas |
| 279 | Uno automático al inicio y otro al cumplir cada paso | CUMPLE | LevelDirector.cs:84,116 |
| 279 | Guarda al completarse | CUMPLE | LevelDirector.cs:353 |
| 279 | Bot: N1 2:40-3:00, N2 3:05-4:15, N3 2:10-3:15 | CUMPLE | final12: N1 2:41, 2:40, 2:59, 2:42; N2 3:40, 3:42, 3:24, 3:06; N3 2:53, 2:42, 2:24, 2:25 |
| 279 | Hasta 8:00 en Difícil con reintentos | NO VERIFICABLE AQUÍ | En final12 Difícil N3 da 0:38 + 2:24. El 7:57 solo aparece en final9, un build anterior |
| 279 | Falta cronometrar a jugadores | CUMPLE | Declarado como pendiente; no hay datos de personas en el proyecto |
| 281 | N1 duración 3-5 min | NO VERIFICABLE AQUÍ | Estimación para personas; el bot tarda ≈ 2:40-3:00 |
| 282 | Tutorial con carteles, 6 disparos, "Target n / 6", puerta de SALIDA | CUMPLE | Nivel_Start Canvas_Controls; S/Menu_Ready.cs:11-22; S/Weapons/HitResolver.cs:94-105 |
| 283 | Oleada 1 → Oleada 2 → Resistencia 2 min con "El helicóptero llega en" | CUMPLE | Nivel_Game:12806; GameHUD.cs:31 |
| 283 | Helicóptero limpia la calle | CUMPLE | LevelDirector.cs:169-173 |
| 283 | Llaves en la tienda junto a la escopeta | DIFIERE | 9.6 m entre ambos; ver línea 231 |
| 284 | Oleada 1: 4-5; oleada 2: 5-6 caminantes | CUMPLE | Nivel_Game:19602 |
| 284 | Resistencia: caminantes y corredores que se reponen | CUMPLE | 3-4 + 2, endless 1; Zombies_Manager.cs:198-205 |
| 284 | No se puede cruzar mientras resiste | CUMPLE | Object_Hitbox.cs:59-86; final12/full/full_report.txt "Barricada: terminó a −0.50 m" |
| 284 | Si cae, van directo al jugador | CUMPLE | Zombie_Controller.cs:489; Zombies_Manager.cs:407-417 |
| 285 | Checkpoints junto a la barricada y frente a la tienda | CUMPLE | (0, 7) y (0, 12); barricada en z ≈ 2.6, tienda en z ≈ 16. Quedan del otro lado de la barricada: solo se alcanzan tras la resistencia |
| 285 | Tarima escalonada con munición | CUMPLE | Tarima_Tiro; Marker_Ammo_Pistola_2 en y 1.2 |
| 287 | N2: 5-10 min | NO VERIFICABLE AQUÍ | Estimación para personas |
| 287 | Rifle, 3 generadores en cualquier orden, tarjeta, reja, cruzar | CUMPLE | Nivel_2:446297; S/Flow/LevelDirector.cs:178-195 |
| 288 | Retén al inicio; generadores en 3 zonas; tarjeta en estacionamiento norte | CUMPLE | Generadores (95, −78), (43.5, 50.5), (−39, −71); tarjeta (46.7, 57.3) |
| 289 | Reja y cerca bloquean; reja pide tarjeta y 3 generadores | CUMPLE | Door.cs:47-48,64; Cerca_Perimetral_*; final12/full "Reja cerrada: PathPartial" |
| 289 | Generadores piden rifle | CUMPLE | Generator.cs:19-36 |
| 289 | Dos contenedores con rampa y munición; cerca visible | CUMPLE | Azotea_* con SM_Prop_Shipping_Container_02 y Rampa; Marker_Ammo_Rifle_1 y _3 en y 2.9; Perimetro_Visible |
| 290 | 3 oleadas de 8-12, más corredores en cada generador | CUMPLE | Corredores 2-3, 3-4, 4-5 (Nivel_2:446368) |
| 290 | Checkpoints centro y oeste | CUMPLE | (40, −60) y (−60, 0) |
| 292 | N3: 4-8 min | NO VERIFICABLE AQUÍ | Estimación para personas |
| 293 | Entrada → Laboratorios → Contención → arena al acercarse | CUMPLE | Nivel_3:14715; S/Boss/BossArenaTrigger.cs:16-30 |
| 294 | Barriles, pilares aturden, ácido en F3 | CUMPLE | ExplosiveBarrel.cs; BossController.cs:379-383,456-468 |
| 294 | "Dos andamios con rampa" | DIFIERE | Andamio_Oeste y Andamio_Sur son SM_Prop_Shipping_Container_02 con rampa y barandal: contenedores, no andamios. Munición y botiquín sí, en y 2.9 |
| 295 | 2 oleadas 12-17, 1-2 tanques | CUMPLE | Nivel_3:14715 |
| 295 | Checkpoints entrada y borde de arena | CUMPLE | (92, −128) y (104, −115) |

## §11 Personajes (líneas 297-315)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 298 | 1 jugable, 1 NPC por radio, 3 enemigos, 1 jefe | CUMPLE | S/Core/GameEvents.cs:94 |
| 301 | Solo se ven sus armas | CUMPLE | Capturas final12/d (se ven arma y mano) |
| 301, 303-304, 307-310, 315 | Biografías y motivaciones | NO VERIFICABLE AQUÍ | Texto de diseño, sin reflejo comprobable en el juego |
| 302 | Armas, sprint, salto, golpe | CUMPLE | §5 |
| 306 | Sosa por radio en texto | CUMPLE | radioSpeaker "Dra. Sosa"; HudRadio.cs |
| 313 | Jefe ≈ 4.5 m, escala ×2.5 | CUMPLE | Paciente_Cero scale 2.5; modelHeight 4.5 (Nivel_3:168637) |
| 313 | Tinte verde grisáceo | DIFIERE | TintBoss usa MaterialPropertyBlock solo al construir la escena (E/Setup/BossSetup.cs:131-143), y ese dato no se guarda (nota en S/Interaction/Door.cs:53). BossController no aplica tinte. Se ve el traje verde del modelo (final12/d/33_jefe_invoca.png) |
| 313 | Tubos de HX-9 brillantes | CUMPLE | BossTube ×4 (Nivel_3:28574, 38365, 62422, 127186) |
| 313 | Rugidos graves | CUMPLE | SFX_Jefe_Rugido_1-3 con pitch 0.85 vía GameSfx.cs:375-377,387 |
| 314 | Embestida, golpe de área, invocación, regeneración | CUMPLE | BossController.cs:358,424,440,462 |

## §12 Enemigos (líneas 316-348)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 327-329 | Caminante: 60 HP, 2 m/s, 10 de daño, 1.5 m | CUMPLE | Zombie_Controller.cs:37; prefabs no sobrescriben (sin campo "walker") |
| 330 | Oleada ya conoce la posición; radio 15 m para los demás; barricada; busca última posición | CUMPLE | Zombie_Controller.cs:37,489-500,430-452 |
| 331 | 1 de escopeta o 2 de pistola en cabeza | CUMPLE | 15×2×2 = 60; escopeta hasta 96 sin cabeza |
| 332 | 20 % suelta munición de pistola; si no se llega o hay barricada, cae cerca | CUMPLE | Zombie_Controller.cs:66,683-702 |
| 335-337 | Corredor: 35 HP, 6 m/s, 15 de daño | CUMPLE | Zombie_Controller.cs:38 |
| 334 | Ojos verdes | CUMPLE | Zombie_Controller.cs:188-193 (_EmissiveColor verde, propiedad presente en POLYGON_Zombies.shader) |
| 338 | Zigzag cada 0.5 s | CUMPLE | Zombie_Controller.cs:50,518-531 (no zigzaguea a menos de 4 m) |
| 338 | "aparece en grupos" | DIFIERE | Igual que línea 128 |
| 339 | Recompensa: ninguna | CUMPLE | Zombie_Controller.cs:683-688 |
| 342 | Tanque ×1.3, tinte rojo | CUMPLE | Zombie_Controller.cs:178-187. Nota: _BaseColor no existe en ese shader, así que el rojo llega por sangre y emisión; el cuerpo no cambia |
| 343-345 | 400 HP, 1.8 m/s, 35 de daño | CUMPLE | Zombie_Controller.cs:39 |
| 345 | Embestida 6-10 m en línea recta | CUMPLE | Zombie_Controller.cs:55-59,389-397 |
| 346 | No deja de perseguir; le abren paso | CUMPLE | Zombie_Controller.cs:321,341,169 |
| 348 | Suelta botiquín | CUMPLE | Zombie_Controller.cs:684-685 |

## §13 Jefe (líneas 349-378)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 351 | 4000 × dificultad | CUMPLE | baseHealth 4000 (Nivel_3:168637); BossController.cs:187; final12/full "jefe 5000" en Difícil |
| 351 | Inmune al rugir; una fase por impacto | CUMPLE | BossController.cs:535,553 |
| 351 | Barriles reaparecen cada 40 s | CUMPLE | respawnTime 40 (Nivel_3:54610, 106806) |
| 351 | < 30 balas de rifle: caja cada 12 s máx. | CUMPLE | BossController.cs:655-656,668-682 |
| 351 | Al reintentar conserva al menos 60 | CUMPLE | BossController.cs:685-690 |
| 352 | F1 100-60: embestida y golpe | CUMPLE | phase2Threshold 0.6; BossController.cs:340-349 |
| 352 | F2 60-25: 6 corredores cada 20 s; embestida más rápida | CUMPLE | summonCount 6, summonInterval 20; chargeSpeed 12 → 17 |
| 352 | F3: 5 HP/s sin pasar de 25 % | CUMPLE | regenPerSecond 5; BossController.cs:459-462 |
| 352 | Cada 8 s tubos 1 s y charco donde estaba el jugador | CUMPLE | acidInterval 7 + acidTelegraphTime 1 = 8; BossController.cs:475-489 |
| 352 | Barriles 50-100 según distancia | CUMPLE | ExplosiveBarrel.cs:97 |
| 359-362 | Embestida F1-3, 40 de daño, rugido + luz roja + 1 s; pilar aturde 3 s | CUMPLE | Nivel_3:168637; BossController.cs:252-259,379-383; Luz_Telegrafia roja; bot: 6 embestidas, 2 aturdidos |
| 363-367 | Golpe 30 de daño; 0.8 s; alejarse más de 4 m | CUMPLE | slamDamage 30, slamWindup 0.8, slamRadius 4; BossController.cs:430 |
| 368-369 | Invocación en F2 | CUMPLE | BossController.cs:336 |
| 371 | Telegrafía de invocación: grito agudo | DIFIERE | voice y deathVoice están vacíos (Nivel_3.unity:168691-168692), así que PlayVoice(1.4f) no suena (BossController.cs:303,828). Suena el rugido normal con pitch 0.85 (GameSfx.cs:375-377; zombiePitch[3]). También quedan mudos el rugido de cambio de fase (:240) y la muerte (:586-587) |
| 373-377 | Ácido F3, 8/s, tubos 1 s, 10 s | CUMPLE | Nivel_3:45681; AcidPool.cs:48 |
| 378 | Muere a 0; cinemática 5 s con acercamiento, sin HUD ni arma | CUMPLE | BossDeathCinematic.cs:28-34,55-65; final12/full 28_jefe_cinematica.png |
| 378 | Mueren corredores invocados; pantalla de victoria | CUMPLE | BossController.cs:593-595,618 |

## §14 Controles (líneas 379-416)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 384 | WASD o flechas | CUMPLE | FPS_PlayerController.cs:101-104 |
| 387 | Mouse con sensibilidad e inversión Y | CUMPLE | FPS_PlayerController.cs:89-90; GameSettings.cs:19-29 |
| 390-402 | Clic izq., clic der. con rifle, R, 1/2/3/rueda, V | CUMPLE | WeaponManager.cs:76-90; FPS_PlayerController.cs:147; MeleeAttack.cs:38 |
| 405-411 | Shift, Espacio, E | CUMPLE | FPS_PlayerController.cs:109,115; PlayerInteractor.cs:47 |
| 414 | ESC | CUMPLE | Pause_Menu.cs:27 |
| 416 | Keyboard.current / Mouse.current; Shift izquierdo | CUMPLE | FPS_PlayerController.cs:75-76,109 |
| 416 | Sensibilidad, inversión y balanceo en Opciones | CUMPLE | Options_Panel.cs:37-39 |
| 416 | Sin gamepad | CUMPLE | Sin "Gamepad" en S/ ni E/ |

## §15 Cámara (líneas 417-424)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 418 | Hija del jugador, 1.7 m, FOV horizontal 90° | CUMPLE | cameraHeight 1.7, fieldOfView 90; FPS_PlayerController.cs:139,153 |
| 419 | Horizontal en cuerpo, vertical en cámara, ±85° | CUMPLE | FPS_PlayerController.cs:91-92,144; min/maxPitch ±85 |
| 420 | Shake al disparar (más en escopeta), al recibir daño y en embestida | CUMPLE | shake .25/.7/.15; CameraRecoil.cs:39; BossController.cs:262 |
| 420 | Retroceso; script CameraRecoil | CUMPLE | CameraRecoil.cs:42-47 |
| 421 | Head bob desactivable | CUMPLE | FPS_PlayerController.cs:132; GameSettings.cs:32 |
| 422 | Rifle 75° con clic derecho | CUMPLE | zoomFieldOfView 75; FPS_PlayerController.cs:147-150 |
| 423 | Cámara dentro de la cápsula | CUMPLE | CharacterController altura 1.8, radio .35; cámara a 1.7 |
| 423 | Segunda cámara capa Gun, near 0.02 | CUMPLE | Camara_Arma near .02, máscara 128 (capa 7 Gun, TagManager.asset:19); Main Camera máscara 375 la excluye |
| 424 | Cinemática solo en muerte del jefe | CUMPLE | Único uso: BossController.cs:613 |

## §16 UI, HUD y GUI (líneas 425-466)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 431-432 | Vida abajo izq.; parpadea rojo bajo 25 | CUMPLE | GameHUD.cs:345,178-181; lowHealth 25 |
| 434-435 | Armadura sobre vida; visible si > 0 | CUMPLE | GameHUD.cs:218,359 |
| 437-438 | Munición abajo der.; nombre; rojo vacío; RECARGANDO | CUMPLE | GameHUD.cs:230-232,241,375-386 |
| 440-441 | Retícula dinámica; hitmarker rojo, mayor en cabeza | CUMPLE | S/UI/CrosshairSpread.cs:71-80; HudHitmarker.cs:9-10 |
| 443-444 | Objetivo arriba izq. con avance, oleada, vivos, bajas | CUMPLE | GameHUD.cs:391-416; final12/d/12 |
| 444 | Marcador con dirección y distancia | CUMPLE | S/UI/ObjectiveMarker.cs |
| 444 | Barra sobre la barricada | CUMPLE | Object_Hitbox.cs:96-107; GameHUD.cs:141-160 |
| 446-447 | Viñeta 0.5 s hacia el atacante | CUMPLE | HudDamageIndicator.cs:9,43-61 |
| 449-450 | Mensaje centro inferior | CUMPLE | GameHUD.cs:478-485 |
| 452-453 | Radio arriba der. con estática | CUMPLE | HudRadio.cs:26,95-105 |
| 455-456 | Temporizador o barra del jefe con fase, arriba centro | CUMPLE | GameHUD.cs:264-271,420-446 |
| 458-459 | "Oleada n de N", "Checkpoint alcanzado", título | CUMPLE | GameHUD.cs:133,251,471 |
| 461 | Menú: Continuar (si hay partida), Nueva partida, Opciones, Créditos, Salir | CUMPLE | Botones en Nivel_Title conectados a Continue, NewGame, ShowOptions, ShowCredits, Quit; Menu_Title.cs:28; SaveSystem.cs:52 |
| 461 | Dificultad; aviso de borrado y cancelar | CUMPLE | NewGameDialog.cs:37-47 |
| 461 | Logo NightShift Studio | CUMPLE | E/NightShiftUIBuilder.cs:339; final12/d/01_titulo.png |
| 462 | Pausa: Continuar, Reiniciar, Opciones, Menú, Salir | CUMPLE | Botones conectados en Nivel_Game; final12/d/07_pausa.png |
| 462 | timeScale 0, efectos en pausa, música 40 %, input bloqueado | CUMPLE | Pause_Menu.cs:62-65; MusicManager.cs:224; pausedVolumeFactor .4 |
| 463 | Opciones completas; calidad Baja/Media/Alta con Media por defecto | CUMPLE | Options_Panel.cs:8-19; GameSettings.cs:16,67 |
| 464 | Derrota | CUMPLE | EndScreen.cs:37-44 |
| 465 | Victoria de nivel y pantalla final con totales | CUMPLE | EndScreen.cs:46-69 |
| 466 | Créditos: equipo y licencias | CUMPLE | Nivel_Title Panel_Creditos (Equipo, Recursos); los 6 nombres coinciden con líneas 8-13 |

## §17 Objetos (líneas 467-504)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 468 | Sin inventario visible; llaves internas | CUMPLE | S/Player/PlayerInventory.cs |
| 476-478 | Armas permanentes; escopeta N1, rifle N2; con E | CUMPLE | WeaponPickup.cs; WeaponManager.cs:242-253 |
| 478 | Escopeta "en la tienda" | CUMPLE | Marcador frente a la tienda en (6.05, 16.2), a 9.6 m de las llaves (ver línea 231) |
| 481 | +24/+12/+60 × dificultad | CUMPLE | Pickup.cs:55-60,100; amount 0 en escenas |
| 483 | Repartidas; caminantes a veces | CUMPLE | Pickups en escena; Zombie_Controller.cs:686 |
| 486-488 | Botiquín +25, no excede 100; tanques | CUMPLE | PlayerHealth.cs:81; Zombie_Controller.cs:685 |
| 491-493 | Chaleco +25, máx. 50 | CUMPLE | PlayerHealth.cs:90 |
| 496-498 | Llaves y tarjeta con E | CUMPLE | KeyItem.cs:27-36 |
| 501 | Barril: 100 de daño, 50 % borde, 4 m, cadena, 40 s | CUMPLE | Nivel_3:54610; ExplosiveBarrel.cs:97,147 |
| 503 | Arena del jefe | CUMPLE | Hijos de Boss_Arena |
| 504 | Al máximo no se consume | CUMPLE | Pickup.cs:82-91; Weapon.cs:49 |
| 504 | Lo soltado desaparece a 30 s | CUMPLE | dropLifetime 30; PickupFactory.cs:35; Pickup.cs:45 |

## §18 Economía (líneas 505-512)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 506 | Sin monedas ni tienda | CUMPLE | No existen en S/ |
| 507 | Enemigos que sueltan: caminantes y tanques | CUMPLE | Zombie_Controller.cs:683-688 |
| 507 | Emergencia: zombies vivos y < 6 balas, caja de pistola, una a la vez | CUMPLE | Zombies_Manager.cs:135,143-148 |
| 507 | Emergencia "cada 12 s como máximo" | DIFIERE | Zombies_Manager.cs:134 EmergencyAmmoInterval = 25f; condición en :143. Cambio reciente sin reflejar en el GDD; final12 aún corrió con 12 s |
| 508 | Munición, vida y armadura se gastan | CUMPLE | Weapon.cs:66; PlayerHealth.cs:63,67 |
| 509 | Reintento recupera lo gastado y conserva lo recogido | CUMPLE | CheckpointSystem.cs:92-99. Nota de redacción: dice "¿Se pueden perder? Sí", pero describe recuperación; en código la munición no se pierde |
| 510 | Límites 105/42/210, 100, 50 | CUMPLE | Weapon.cs:40,50; PlayerHealth.cs:81,90 |
| 511 | Revisado con bot a 60 % de precisión | CUMPLE | bot_report: "precisión buscada 60 %" |
| 511 | Bot termina con munición de sobra | CUMPLE | final12/n1 pistola 73 %. Medido con 12 s de emergencia, no con los 25 s actuales |
| 511 | Pendiente de ajustar con jugadores | CUMPLE | Sigue pendiente |

## §19 Dificultad (líneas 513-536)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 515 | Por oleada: N1 4-6, N2 8-12, N3 12-17 | CUMPLE | Nivel_Game:19602; Nivel_2:446368; Nivel_3:14715 |
| 516-517 | Tipos nuevos y mezcla | CUMPLE | Mismas oleadas |
| 518 | Aparición más rápida | CUMPLE | 1.5, 1.2, 1 / 1, .9, .8 / .8, .7 |
| 519 | Jefe despierta en su objetivo a 12 m o si le disparan | CUMPLE | radius 12 (Nivel_3:55110); BossArenaTrigger.cs:21; BossController.cs:534 |
| 520 | Se eligen y se guardan | CUMPLE | NewGameDialog.cs:45; S/Flow/Difficulty.cs:23; SaveSystem.cs:107-108 |
| 525-536 | Tabla de multiplicadores | CUMPLE | Difficulty.cs:26-45; aplicados en Zombie_Controller.cs:163,384,419; BossController.cs:187,725; AcidPool.cs:48; Pickup.cs:100 |

## §20 IA (líneas 537-569)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 538 | NavMeshAgent y máquina enum + switch | CUMPLE | Zombie_Controller.cs:15,268-275 |
| 538 | NavMeshSurface por nivel, radio 0.45 | CUMPLE | Surface en las 3 escenas; ProjectSettings/NavMeshAreas.asset agentRadius .45; assets NavMesh_Acabado binarios, generados por E/Setup/LevelPolishSetup.cs:417-444 |
| 538 | Reja y cerca con NavMeshObstacle carve | CUMPLE | Nivel_2: Hoja, Cerca_Perimetral_Norte y Sur con m_Carve 1 |
| 540 | Detección: oleada a cualquier distancia; demás 15 m con camino o daño | CUMPLE | Zombie_Controller.cs:489-500,632-638 |
| 540 | Daño 0.8 s después | CUMPLE | Zombie_Controller.cs:48,380-385 |
| 540 | Pierde: > 25 m o sin camino 5 s; busca 3 s; Idle | CUMPLE | Zombie_Controller.cs:45-47,340-346,430-451 |
| 547-548 | Idle cada 0.2 s; N1 a la barricada; solo a ella aunque reciban daño | CUMPLE | Zombie_Controller.cs:42,282-312,497,632-636 |
| 551-552 | Persigue con SetDestination; transiciones | CUMPLE | Zombie_Controller.cs:325-354 |
| 555-556 | Ataca: se detiene, mira, animación, daño; vuelve a perseguir | CUMPLE | Zombie_Controller.cs:357-376 |
| 559-560 | Busca | CUMPLE | Zombie_Controller.cs:439-451 |
| 563 | Muere: apaga agente y colliders, animación, botín, pool a 3 s | CUMPLE | Zombie_Controller.cs:640-679,705-708 |
| 566 | Corredor zigzag 0.5 s | CUMPLE | Zombie_Controller.cs:522-525 |
| 567 | Tanque sin Busca; Embiste 6-10 m, ×4, 35 de daño, cada 6 s | CUMPLE | Zombie_Controller.cs:55-59,321,341,417-420 |
| 568 | Estados del jefe | CUMPLE | BossController.cs:25 (coinciden los 10) |
| 568 | Invocados con IA normal | CUMPLE | BossController.cs:518 |
| 569 | > 40 m piensa 1/s y apaga Animator fuera de cámara | CUMPLE | Zombie_Controller.cs:43-44,536-541 |
| 569 | Pool, máximo 20 | CUMPLE | Zombies_Manager.cs:24,105-117 |

## §21 Arte (líneas 570-596)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 576 | Variaciones de tipo por escala y tinte | CUMPLE | Zombie_Controller.cs:178-195 |
| 576 | Jefe ×2.5 con tubos | CUMPLE | Nivel_3:168637 |
| 577 | Synty Zombies / Apocalypse | CUMPLE | Assets/Models |
| 579 | Armas animadas por código | CUMPLE | S/Weapons/WeaponViewmodel.cs |
| 580 | Revólver, escopeta, rifle Synty | CUMPLE | Revolver_FPS, VM_Escopeta, VM_Rifle |
| 582-583 | Calle, pueblo, obras; adaptados y con límites | CUMPLE | Perimetro_Visible, Limites; E/NightShiftLevelBuilder.cs |
| 585 | Bebas Neue / Barlow Condensed, paneles, #C0392B, #2ECC71 | CUMPLE | Fonts/TurnoDeNoche; GameHUD.cs:22-26 |
| 586 | UI generada por editor | CUMPLE | E/NightShiftUIBuilder.cs; GameHUD.cs:326 |
| 588 | Tiempo real Built-in; luna fría | CUMPLE | Directional (0, .08, .3) N1; (.55, .65, .95) N2-N3 |
| 588 | Niebla en N2 y N3 | CUMPLE | m_Fog 1 (Nivel_2:17, Nivel_3:17); 0 en N1 |
| 588 | Fogatas N1, rojas N2, verde N3 | CUMPLE | FX_Fire_03 ×4; Luz_0-2 |
| 588 | Sin post-procesado; viñeta en HUD | CUMPLE | Packages/manifest.json sin el paquete; HudDamageIndicator.cs |
| 591 | Paleta desaturada; rojo y verde reservados | NO VERIFICABLE AQUÍ | Criterio visual. N3 usa verde intenso en el entorno (final12/d/29), lo que relativiza "reservados" |
| 594 | Animator compartido: 4 estados, Speed, MoveSpeed, Attack, Die, Idle | CUMPLE | Animations/Zombie/AC_Zombie_1.controller |
| 594 | Transiciones 0.2 s; 0.1 al repetir ataque | CUMPLE | 11 transiciones a .2; Zombie_Controller.cs:231 |
| 594 | Sin root motion | CUMPLE | Zombie_Controller.cs:124; BossController.cs:157 |
| 596 | Logo en menú, ícono y letreros | CUMPLE | Icon_1.png (ProjectSettings.asset:300); Sign en N1, final12/d/06 |

## §22 Audio (líneas 597-621)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 602 | Menú: sintetizadores graves, lento | CUMPLE | MUS_Menu.wav; Audio/CC0/Herramientas~/gen_music.py:148. No se escuchó |
| 604 | Exploración: drones sin percusión, loop | CUMPLE | gen_music.py:173-174; MusicManager.cs:261 |
| 606 | Combate: percusión rápida, ≥ 3, regresa a ≤ 1 por 4 s | CUMPLE | gen_music.py:217-223; MusicManager.cs:206-214; valores 3, 1, 4 |
| 608 | Jefe: 3 capas por fase | CUMPLE | MUS_Jefe_Capa1-3 de 24 s; MusicManager.cs:235,294-306 |
| 610 | Fanfarria 10 s | CUMPLE | MUS_Victoria.wav 10.0 s (afinfo) |
| 612 | Sting 5 s | CUMPLE | MUS_Derrota.wav 5.0 s (afinfo) |
| 614 | Disparo por arma, recarga, clic, golpe | CUMPLE | GameSfx.cs:235,255,257,262; clips asignados en las 4 escenas |
| 615 | Pasos por superficie y velocidad | CUMPLE | PlayerFootsteps.cs:66-79,91-105; walkSpeed 6/9 serializados; defaultSurface 1 en N3 |
| 616 | Impacto carne y pared, cabeza, daño | CUMPLE | GameSfx.cs:243-253,268-280 |
| 617 | Hover, confirmar, cancelar, pausa | CUMPLE | UIButtonSound.cs:33-38; UIFactory.cs:118-126; GameSfx.cs:395-402 |
| 618 | Sonidos de objetos | CUMPLE | GameSfx.cs:286-308; ExplosiveBarrel.cs:82; GameSfx.cs:345 |
| 619 | Zumbido, goteo, alarmas, radio de helicóptero | CUMPLE | Loop AMB_Zumbido_Luces N2; AMB_Goteo N2-N3; AMB_Alarma N1 y N3; Radio_Success/Fail N1 |
| 619 | Gemidos en 3D de zombies | DIFIERE | Parcial: Zombie_1-10 sí, y ambiente en 3D. Zombie_0.prefab no tiene AudioSource ni sFX_Normal/sFX_Die, y está en el pool de N2 y N3 (Nivel_2:446368, Nivel_3:14715): ≈ 1 de cada 11 sin gemido ni sonido de muerte |
| 621 | Sosa por texto con estática | CUMPLE | HudRadio.cs; GameSfx.cs:350-363 |
| 621 | N1: voces al pedir extracción y responder helicóptero | CUMPLE | extractionRadioClips: Audio_Player_ Extraccion, Audio_Heli_2Min; GameSfx.cs:313-333 |
| 621 | Gemidos, gritos, rugidos sin palabras | CUMPLE | GameSfx zombieAlert, zombieAttack, bossRoar |
| 621 | Efectos CC0; música del equipo | CUMPLE | Audio/CC0; gen_music.py |
| 621 | Licencias en LICENSES.md | CUMPLE | Assets/Audio/CC0/LICENSES.md |
| 621 | "el disparo del revólver" viene del proyecto base | DIFIERE | El disparo audible es CC0: shotClips[0] = SFX_Pistola_Disparo.wav (GameSfx.cs:237). SFX_Revolver_Shoot_1 está asignado, pero nada lo reproduce: shotAudio vacío en las 4 escenas y S/Revolver_Controller.cs sin Play |
| 621 | Voces, ambiente, gemidos y muerte de base, origen por confirmar | CUMPLE | LICENSES.md, sección "Origen por confirmar"; asignaciones verificadas en escenas y prefabs |

## §23 Alcance (líneas 622-645)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 624-632 | MVP declarado "Implementado" | CUMPLE | Cubierto en §5, §12, §13, §16, §22 y §24; 6 corridas (smoke, full, n1, n2, d, f) con 0 errores |
| 633 | Build Windows compilado; falta ejecutarlo; macOS probado | CUMPLE | Builds/Windows/NightShift.exe; final12/win.status "win 0"; reportes OSXPlayer. Sin corrida en Windows |
| 635-637 | Dificultad, estadísticas, cinemática | CUMPLE | §19, §6, §13 |
| 638-640 | Sin gamepad, secretos ni ragdoll | CUMPLE | Sin referencias en S/ ni E/ |
| 642-643 | Accesibilidad y tutorial | CUMPLE | Options_Panel.cs; Nivel_Start |
| 644 | Sin logros, horda, localización ni disolución | CUMPLE | Sin referencias en S/ ni E/ |
| 645 | Regla del equipo de priorizar MVP | NO VERIFICABLE AQUÍ | Proceso; requeriría revisar el historial de git |

## §24 Guardado (líneas 646-652)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 647 | Nivel, dificultad, armas, munición, totales; opciones aparte | CUMPLE | SaveSystem.cs:12-28; GameSettings.cs:7-14 |
| 648 | Al iniciar, entrar, completar y cambiar opción | CUMPLE | SaveSystem.cs:68-75,78-102,105-111; GameSettings.cs. Al entrar solo escribe si es un nivel nuevo (:71) |
| 649 | PlayerPrefs y nightshift_save.json | CUMPLE | Difficulty.cs:17-23; SaveSystem.cs:39 |
| 650 | Checkpoints 2 por nivel, automático y por paso | CUMPLE | LevelDirector.cs:84,116; Checkpoint.cs |
| 650 | En memoria: posición, orientación, armadura, armas, oleadas, paso, barricada | CUMPLE | CheckpointSystem.cs:14-27,44-57 |
| 650 | Vida 100 y conserva lo recogido | CUMPLE | CheckpointSystem.cs:83,92-99 |
| 651 | Autoguardado al terminar | CUMPLE | LevelDirector.cs:353 |
| 652 | Una ranura; confirmación; Continuar carga nivel | CUMPLE | SaveSystem.cs:55-56; NewGameDialog.cs:37-39; Menu_Title.cs:70-76 |

## §25 Planeación (líneas 653-705)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 654 | 16 semanas; desarrollo asistido por IA; responsabilidad por área | NO VERIFICABLE AQUÍ | Proceso, no comprobable en el juego |
| 658-705 | Cronograma y responsables por semana | NO VERIFICABLE AQUÍ | Los entregables existen; fechas y responsables requerirían el historial de git |

## §26 Riesgos (líneas 706-742)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 714 | Synty y CC0; créditos y LICENSES.md | CUMPLE | Panel_Creditos; Audio/CC0/LICENSES.md |
| 718 | Comentados en español; docs/ARQUITECTURA.md | CUMPLE | Comentarios en S/; ../docs/ARQUITECTURA.md existe |
| 718 | "scripts pequeños" y responsabilidad individual | NO VERIFICABLE AQUÍ | Subjetivo. BossController.cs 852 líneas, Zombie_Controller.cs 750; la responsabilidad es de proceso |
| 722 | Máquina propia; cada fase probada con prueba automática | CUMPLE | final12/full 25-27 |
| 726 | Límite 20, pool de zombies y partículas, IA 1 s, Animator apagado | CUMPLE | Zombies_Manager.cs; S/Weapons/ImpactEffects.cs:13-36; Zombie_Controller.cs:536-541 |
| 730 | Herramienta de editor para adaptar escenarios | CUMPLE | E/NightShiftLevelBuilder.cs; E/Setup/LevelPolishSetup.cs |
| 734 | Tipos configurados por datos | CUMPLE | Zombie_Controller.cs:37-39 |
| 738 | Pruebas automáticas y verificación de escenas | CUMPLE | S/Dev/*; E/NightShiftVerify.cs |
| 738 | Antes de cada build; última build estable conservada | NO VERIFICABLE AQUÍ | Proceso; en Builds/ solo hay la más reciente |
| 742 | Ramas mejoras/* integradas en dev-mejoras | NO VERIFICABLE AQUÍ | Se indicó no tocar git |
| 742 | Escenas generadas con herramientas | CUMPLE | E/ con NightShiftLevelBuilder y Setup |

## §27 Testing (líneas 743-769)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 744 | Prueba corta tutorial y N1 | CUMPLE | final12/smoke/smoke_report.txt, 0 errores |
| 744 | Prueba completa con derrota y reintento desde checkpoint | CUMPLE | final12/full/full_report.txt:10-11, 0 errores |
| 744 | Prueba completa incluye "reintento contra el jefe" | DIFIERE | final12/full no lo ejecuta: entre :72 y :78 no hay retry. TestBossRetry solo corre si el jefe ya está activo al entrar (NightShift_FullRunTest.cs:370), y el código aclara que "los cubre el bot" (:381). Sí lo cubre el bot: final12/d 34-36 |
| 744 | Camina con colisiones hasta cada objetivo, cada arma, capturas | CUMPLE | full_report "Ruta a ..."; 31 capturas |
| 744 | Revisión de alcance del NavMesh | CUMPLE | E/NightShiftVerify.cs:69; scratchpad/u_reach.log (log de una corrida anterior) |
| 744 | Reja cerrada bloquea | CUMPLE | full_report "Reja cerrada: PathPartial" |
| 744 | Pruebas manuales en macOS | NO VERIFICABLE AQUÍ | Sin registro de corrida en las evidencias |
| 744 | Bot en las 3 dificultades con muertes, munición y armas | CUMPLE | final12/n1, n2, d, f. Reportan fallas de atasco, ver notas |
| 744 | Pendientes: Windows y 6-8 jugadores | CUMPLE | Siguen pendientes; ../docs/PRUEBA_JUGADORES.md existe |
| 749-750 | 0 errores en macOS; falta Windows | CUMPLE | smoke, full y bot: 0 errores |
| 752-753 | Controles ≥ 80 % positivo | NO VERIFICABLE AQUÍ | Requiere jugadores |
| 755-756 | 2-4 muertes por nivel en Normal; 10-30 % de munición | NO VERIFICABLE AQUÍ | Requiere jugadores. El bot en N1: 0 muertes y 73 % o más |
| 758-759 | < 1 min perdido por nivel | NO VERIFICABLE AQUÍ | Requiere jugadores |
| 761 | FPS con prueba propia, sin Profiler | CUMPLE | S/Dev/NightShift_PerfTest.cs; final12/media/perf_report.txt |
| 762 | Media N2: 170-268 promedio, 55-80 en 1 % bajo | CUMPLE | final12/media 170/55; final11/media 242/69; final10/media 268/80 |
| 762 | Alta N2: 108-159 y 33-43 | CUMPLE | final9/ultra 108/33; final11/alta 159/43 (sobre builds anteriores) |
| 762 | ≥ 60 FPS en PC de gama media | NO VERIFICABLE AQUÍ | Falta PC Windows. En Mac el 1 % bajo fue 55; el bot reporta 55-59 FPS de promedio en N2 a 1280×720 |
| 764-765 | 3 armas ≥ 20 %; el bot no lo cumple | CUMPLE | n1: N1 pistola 100 %; N2 rifle 82 %; N3 rifle 90 % |
| 767-768 | Emociones coinciden con §3 | NO VERIFICABLE AQUÍ | Requiere jugadores |
| 769 | docs/TESTING.md | CUMPLE | ../docs/TESTING.md existe |

## §28 Cambios (líneas 770-809)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 775-776 | Niveles adaptados | CUMPLE | levelSubtitle de las 3 escenas |
| 778 | Tutorial previo | CUMPLE | Menu_Title.cs:9 |
| 781 | +25 y reservas 105/42/210 | CUMPLE | Pickup.cs:54; Weapon data serializada |
| 784 | Interacción sin layer dedicada | CUMPLE | PlayerInteractor.cs:11 mask ~0 |
| 787 | Script propio en vez de Cinemachine Impulse | CUMPLE | CameraRecoil.cs. El paquete sigue en manifest.json, sin uso en S/ |
| 790 | Fuera gamepad, secretos, ragdoll; opciones y retícula | CUMPLE | §23; Options_Panel.cs; CrosshairSpread.cs |
| 793 | Jefe v1.2 | CUMPLE | §13; Pilar_Visual ×4 |
| 796 | Reintento conserva armas y restaura mira, música, HUD | CUMPLE | CheckpointSystem.cs:95; CrosshairSpread.cs:69; MusicManager.cs:159; GameHUD.cs:101 |
| 799 | N1: barricada abre paso; escopeta en objetivo | CUMPLE | LevelDirector.cs:173; Nivel_Game:12806 |
| 799 | Golpe siempre cuenta (2 de daño) | CUMPLE | zombieHitDamage 2 (Nivel_Game:3922); Zombie_Controller.cs:301-305. Se multiplica por dificultad (1.5 / 3) |
| 799 | Auto de escape y tarima; no se cruza de un salto | CUMPLE | SM_Veh_Car_Medium_01 en (−2.6, −4.2); Tarima_Tiro; Object_Hitbox.cs:59-86 |
| 802 | N2: rifle primero, reja ancha, cerca, salida sobre el puente, radio .45 | CUMPLE | Nivel_2:446297; Marker_Door_Roja escala 15; exit 6×16×30 |
| 802 | v1.3: generadores piden rifle; reja, los 3 generadores | CUMPLE | Generator.cs:19; Door.cs:48 |
| 805 | IA v1.2 y v1.3 | CUMPLE | Zombie_Controller.cs:340-346,241-255; Zombies_Manager.cs:320-323 |
| 808 | Built-in sin post, cámara de arma | CUMPLE | §15, §21 |
| 808 | Checkpoint por paso, emergencia, 20 % de botín | CUMPLE | LevelDirector.cs:116; Zombies_Manager.cs:140; Zombie_Controller.cs:66 |

## §29 Rúbrica (líneas 810-845)

| GDD line | Requirement | Status | Evidence |
|---|---|---|---|
| 815 | Gameplay principal | CUMPLE | §4, §5, §6 |
| 818 | Controles con Input System, sensibilidad y deltaTime | CUMPLE | §14 |
| 821 | Vida, armadura, munición, oleadas, temporizador, objetivos | CUMPLE | §5, §6 |
| 824 | Tres niveles, dificultad creciente | CUMPLE | §7, §10, §19 |
| 827 | HUD completo | CUMPLE | §16 |
| 830 | Menús y flujo | CUMPLE | §16 |
| 833 | Tres tipos, FSM de jefe y 3 fases | CUMPLE | §12, §13, §20 |
| 836 | Audio y feedback | CUMPLE | §3, §22 (salvo DIFIERE de líneas 371, 619 y 621) |
| 839 | Build Windows y macOS; recorrido sin errores en macOS | CUMPLE | §23, §27 |
| 842 | Específicos 3D | CUMPLE | §15, §20, §21 |
| 845 | Sobresalientes: controles sin reasignación, opciones, jefe, cinemática, tutorial, accesibilidad, 3 modos | CUMPLE | §13, §14, §16, §19. Sin reasignación de teclas, como declara |
