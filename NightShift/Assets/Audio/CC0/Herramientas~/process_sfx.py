# Prepara los efectos CC0 descargados: recorta, pasa a mono 16 bits 44.1 kHz y renombra.
# Uso: python3 -I process_sfx.py <carpeta_descargas> <carpeta_destino_CC0>
import os, shutil, subprocess, sys, tempfile, warnings
import numpy as np
from scipy.io import wavfile
from scipy.signal import resample_poly

warnings.filterwarnings("ignore")
SR = 44100
DL, OUT = sys.argv[1], sys.argv[2]
TMP = tempfile.mkdtemp()


def load(path):
    """Lee wav u ogg (ogg vía afconvert de macOS) y regresa mono float a 44.1 kHz."""
    if path.endswith(".ogg"):
        wav = os.path.join(TMP, os.path.basename(path) + ".wav")
        subprocess.run(["afconvert", "-f", "WAVE", "-d", "LEI16", path, wav], check=True)
        path = wav
    sr, d = wavfile.read(path)
    x = d.astype(np.float64)
    if d.dtype == np.int16:
        x /= 32768.0
    elif d.dtype == np.int32:
        x /= 2147483648.0
    if x.ndim > 1:
        x = x.mean(axis=1)
    if sr != SR:
        from math import gcd
        g = gcd(sr, SR)
        x = resample_poly(x, SR // g, sr // g)
    return x


def trim(x, t0, t1, fade_out=0.08):
    y = x[int(t0 * SR): int(t1 * SR)].copy()
    n = min(len(y), int(fade_out * SR))
    if n > 0:
        y[-n:] *= np.linspace(1, 0, n)
    n_in = min(len(y), int(0.003 * SR))
    y[:n_in] *= np.linspace(0, 1, n_in)
    return y


def norm(x, peak=0.9):
    m = np.abs(x).max()
    return x * (peak / m) if m > 0 else x


def save(rel, x):
    p = os.path.join(OUT, rel)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    wavfile.write(p, SR, (np.clip(x, -1, 1) * 32767).astype(np.int16))


def copy(src_rel, dst_rel):
    p = os.path.join(OUT, dst_rel)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    shutil.copyfile(os.path.join(DL, src_rel), p)


def first_shot(x, length):
    """Busca el primer transitorio fuerte y corta 'length' segundos desde ahí."""
    i = int(np.argmax(np.abs(x) > 0.5 * np.abs(x).max()))
    t0 = max(0, i / SR - 0.005)
    return trim(x, t0, t0 + length, fade_out=length * 0.4)


K_IMP = "impact-sounds/x/Audio/"
K_UI = "interface-sounds/x/Audio/"
K_RPG = "rpg-audio/x/Audio/"
K_SCI = "sci-fi-sounds/x/Audio/"
OGA = "oga/"

# ---------------- Armas (OpenGameArt "Gunshots" de Kurt, CC0; recargas CC0)
save("Armas/SFX_Pistola_Disparo.wav", norm(first_shot(load(DL + OGA + "kurt/22%20Pistol.wav"), 0.42)))
save("Armas/SFX_Escopeta_Disparo.wav", norm(first_shot(load(DL + OGA + "kurt/Black%20Powder.wav"), 0.6)))
save("Armas/SFX_Rifle_Disparo.wav", norm(first_shot(load(DL + OGA + "kurt/Unkown.wav"), 0.7)))
save("Armas/SFX_Pistola_Recarga.wav", norm(trim(load(DL + OGA + "reload.wav"), 0, 1.59), 0.8))
save("Armas/SFX_Rifle_Recarga.wav", norm(trim(load(DL + OGA + "assaultriflereload1_0.wav"), 0, 1.56), 0.8))
save("Armas/SFX_Escopeta_Recarga.wav", norm(trim(load(DL + OGA + "shotguncock_0.wav"), 0, 0.47), 0.8))
copy(K_RPG + "metalClick.ogg", "Armas/SFX_Cargador_Vacio.ogg")
copy(K_IMP + "impactPunch_heavy_000.ogg", "Armas/SFX_Melee_Golpe.ogg")

# ---------------- Impactos (Kenney Impact Sounds, CC0)
copy(K_IMP + "impactSoft_heavy_000.ogg", "Impactos/SFX_Impacto_Carne_1.ogg")
copy(K_IMP + "impactSoft_heavy_001.ogg", "Impactos/SFX_Impacto_Carne_2.ogg")
copy(K_IMP + "impactSoft_heavy_002.ogg", "Impactos/SFX_Impacto_Carne_3.ogg")
copy(K_IMP + "impactMining_000.ogg", "Impactos/SFX_Impacto_Pared_1.ogg")
copy(K_IMP + "impactMining_001.ogg", "Impactos/SFX_Impacto_Pared_2.ogg")
copy(K_IMP + "impactMining_002.ogg", "Impactos/SFX_Impacto_Pared_3.ogg")
copy(K_IMP + "impactBell_heavy_001.ogg", "Impactos/SFX_Headshot.ogg")
copy(K_IMP + "impactPunch_medium_000.ogg", "Impactos/SFX_Danio_Recibido_1.ogg")
copy(K_IMP + "impactPunch_medium_001.ogg", "Impactos/SFX_Danio_Recibido_2.ogg")

# ---------------- Pasos (Kenney Impact Sounds, CC0): concreto/azulejo y metal
for i in range(5):
    copy(K_IMP + f"footstep_concrete_00{i}.ogg", f"Pasos/SFX_Paso_Concreto_{i + 1}.ogg")
    copy(K_IMP + f"impactMetal_light_00{i}.ogg", f"Pasos/SFX_Paso_Metal_{i + 1}.ogg")

# ---------------- Objetos
copy(K_RPG + "metalLatch.ogg", "Objetos/SFX_Recoger_Municion.ogg")
copy(K_UI + "confirmation_001.ogg", "Objetos/SFX_Recoger_Botiquin.ogg")
copy(K_RPG + "clothBelt.ogg", "Objetos/SFX_Recoger_Chaleco.ogg")
copy(K_RPG + "handleCoins.ogg", "Objetos/SFX_Recoger_Llave.ogg")
copy(K_RPG + "beltHandle1.ogg", "Objetos/SFX_Recoger_Arma.ogg")
copy(K_RPG + "doorOpen_1.ogg", "Objetos/SFX_Puerta_Abrir.ogg")
copy(K_SCI + "doorOpen_000.ogg", "Objetos/SFX_Puerta_Metal_Abrir.ogg")
copy(K_SCI + "spaceEngineLarge_000.ogg", "Objetos/SFX_Generador_Arranque.ogg")
copy(K_SCI + "lowFrequency_explosion_000.ogg", "Objetos/SFX_Barril_Explosion.ogg")
copy(K_UI + "confirmation_003.ogg", "Objetos/SFX_Checkpoint.ogg")

# ---------------- UI (Kenney Interface Sounds, CC0)
copy(K_UI + "tick_001.ogg", "UI/SFX_UI_Hover.ogg")
copy(K_UI + "select_003.ogg", "UI/SFX_UI_Confirmar.ogg")
copy(K_UI + "back_001.ogg", "UI/SFX_UI_Cancelar.ogg")
copy(K_UI + "open_001.ogg", "UI/SFX_UI_Pausa.ogg")
copy(K_UI + "close_001.ogg", "UI/SFX_UI_Reanudar.ogg")

# ---------------- Zombies (OpenGameArt, CC0)
for i, n in enumerate([16, 17, 18, 21]):
    save(f"Zombies/SFX_Zombie_Grito_{i + 1}.wav", norm(trim(load(DL + OGA + f"x_zombies/zombies/zombie-{n}.wav"), 0, 2), 0.85))
for i, n in enumerate([3, 5, 6, 13]):
    save(f"Zombies/SFX_Zombie_Ataque_{i + 1}.wav", norm(trim(load(DL + OGA + f"x_zombies/zombies/zombie-{n}.wav"), 0, 1), 0.85))
for i in range(4):
    save(f"Zombies/SFX_Zombie_Gemido_{i + 1}.wav", norm(trim(load(DL + OGA + f"x_undead-moans/undead-{i + 1}.ogg"), 0, 3), 0.8))
for i, n in enumerate([11, 8, 7]):
    save(f"Zombies/SFX_Jefe_Rugido_{i + 1}.wav", norm(trim(load(DL + OGA + f"x_monster_-_starninjas/monster.{n}.ogg"), 0, 2), 0.9))

shutil.rmtree(TMP)
print("listo")
