# Genera (sintetiza) la música y algunos efectos de ambiente de NightShift.
# Todo es original, hecho con osciladores y ruido filtrado: se publica como CC0.
# Uso: python3 -I gen_music.py <carpeta_destino_CC0>
import os, sys
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt, fftconvolve

SR = 44100
OUT = sys.argv[1]
rng = np.random.default_rng(1234)  # semilla fija: el resultado es reproducible


# ---------------------------------------------------------------- utilidades
def t_axis(sec):
    return np.arange(int(sec * SR)) / SR


def note(n):
    """Frecuencia de una nota MIDI (69 = La 440)."""
    return 440.0 * 2 ** ((n - 69) / 12)


def lp(x, fc, order=2):
    return sosfilt(butter(order, fc, "low", fs=SR, output="sos"), x)


def hp(x, fc, order=2):
    return sosfilt(butter(order, fc, "high", fs=SR, output="sos"), x)


def bp(x, lo, hi, order=2):
    return sosfilt(butter(order, [lo, hi], "band", fs=SR, output="sos"), x)


def saw(f, t, detune=0.0):
    ph = (f * (1 + detune)) * t
    return 2 * (ph - np.floor(ph + 0.5))


def env_adsr(n, a, d, s, r, sus_len):
    """Envolvente ADSR en muestras: a, d, r en segundos; s nivel de sostenido."""
    A, D, R = int(a * SR), int(d * SR), int(r * SR)
    S = max(0, int(sus_len * SR) - A - D)
    e = np.concatenate([np.linspace(0, 1, A, False), np.linspace(1, s, D, False),
                        np.full(S, s), np.linspace(s, 0, R)])
    return np.pad(e, (0, max(0, n - len(e))))[:n]


def reverb(x, seconds=2.5, wet=0.35, tone=4000):
    """Reverb sencilla: convolución con ruido que decae exponencialmente."""
    n = int(seconds * SR)
    ir = rng.standard_normal(n) * np.exp(-np.arange(n) / (SR * seconds / 6))
    ir = lp(ir, tone)
    ir /= np.sqrt(np.sum(ir ** 2))
    y = fftconvolve(x, ir)[: len(x)]
    return (1 - wet) * x + wet * y


def make_loop(x, loop_sec, xfade=2.0):
    """Hace un loop sin corte: la cola que sobra después de loop_sec se mezcla al inicio."""
    L, X = int(loop_sec * SR), int(xfade * SR)
    y = x[:L].copy()
    tail = x[L: L + X]
    ramp = np.linspace(0, 1, len(tail))
    y[: len(tail)] = y[: len(tail)] * ramp + tail * (1 - ramp)
    return y


def stereo(l, r):
    return np.stack([l, r], axis=1)


def save(rel, x, peak=0.85):
    x = x / (np.abs(x).max() + 1e-9) * peak
    p = os.path.join(OUT, rel)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    wavfile.write(p, SR, (x * 32767).astype(np.int16))
    print(rel, f"{len(x) / SR:.1f}s")


def place(buf, sound, start_sec):
    i = int(start_sec * SR)
    if i >= len(buf):
        return
    j = min(len(buf), i + len(sound))
    buf[i:j] += sound[: j - i]


# ---------------------------------------------------------------- instrumentos
def pad(freq, dur, bright=900, detune=0.004):
    t = t_axis(dur)
    x = saw(freq, t) + saw(freq, t, detune) + saw(freq, t, -detune) + 0.6 * np.sin(2 * np.pi * freq / 2 * t)
    return lp(x, bright, 2) * env_adsr(len(t), dur * 0.3, 0.5, 0.8, dur * 0.3, dur * 0.7)


def bell(freq, dur=4.0):
    t = t_axis(dur)
    parts = [(1, 1.0), (2.76, 0.5), (5.4, 0.25), (8.93, 0.12)]  # parciales inarmónicos
    x = sum(a * np.sin(2 * np.pi * freq * m * t) * np.exp(-t * (1.5 + m)) for m, a in parts)
    return x


def kick(dur=0.45, f0=150, f1=42):
    t = t_axis(dur)
    f = f1 + (f0 - f1) * np.exp(-t * 28)
    ph = 2 * np.pi * np.cumsum(f) / SR
    return np.tanh(2.5 * np.sin(ph) * np.exp(-t * 7))


def snare(dur=0.3):
    t = t_axis(dur)
    noise = bp(rng.standard_normal(len(t)), 1200, 7000) * np.exp(-t * 14)
    body = np.sin(2 * np.pi * 185 * t) * np.exp(-t * 25)
    return np.tanh(1.8 * (noise * 1.2 + body * 0.8))


def metal_hit(dur=0.5):
    """Golpe 'industrial' (lámina de metal): ruido + parciales inarmónicos."""
    t = t_axis(dur)
    x = sum(np.sin(2 * np.pi * f * t) for f in (317, 452, 709, 1130)) * 0.2
    x += bp(rng.standard_normal(len(t)), 2000, 9000) * 0.6
    return x * np.exp(-t * 9)


def hat(dur=0.06):
    t = t_axis(dur)
    return hp(rng.standard_normal(len(t)), 7000) * np.exp(-t * 60)


def tom(freq, dur=0.5):
    t = t_axis(dur)
    f = freq * (1 + 0.6 * np.exp(-t * 20))
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 8)


def dist_guitar(freq, dur, mute=True):
    """'Guitarra' distorsionada: dos saw desafinadas + quinta, saturación tanh y filtro."""
    t = t_axis(dur)
    x = saw(freq, t) + saw(freq, t, 0.003) + 0.7 * saw(freq * 1.4983, t)
    x = np.tanh(6 * x)
    x = lp(x, 1800 if mute else 3200, 2)
    decay = 14 if mute else 2.5
    return x * np.exp(-t * decay) * env_adsr(len(t), 0.003, 0.05, 1.0, 0.02, dur)


# ---------------------------------------------------------------- pistas
def music_menu():
    """Menú: sintetizadores graves, tempo lento, atmósfera inquietante (GDD §22). Loop de 32 s."""
    total, loop = 36.0, 32.0
    n = int(total * SR)
    L, R = np.zeros(n), np.zeros(n)
    # Progresión lenta en La menor con un Fa (sexta menor) y Mi bemol (tritono): inquieta
    prog = [(33, 45, 52), (29, 41, 48), (26, 38, 45), (27, 39, 46)]  # notas MIDI
    for i, chord in enumerate(prog):
        for k, m in enumerate(chord):
            s = pad(note(m), 10.0, bright=500 + 150 * k)
            place(L, s * (1.0 if k != 2 else 0.6), i * 8.0)
            place(R, pad(note(m) * 1.002, 10.0, bright=520 + 150 * k) * (1.0 if k != 2 else 0.6), i * 8.0)
    # Campanas lejanas (semitono: Mi y Fa) cada 8 s
    for i, (m, side) in enumerate([(76, 0), (77, 1), (76, 1), (75, 0)]):
        b = bell(note(m), 5.0) * 0.18
        place(L if side == 0 else R, b, i * 8.0 + 4.0)
        place(R if side == 0 else L, b * 0.5, i * 8.0 + 4.03)
    # Pulso grave tipo latido, muy suave, cada 2 s
    for k in range(int(total / 2)):
        place(L, kick(0.6, 70, 35) * 0.35, k * 2.0)
        place(R, kick(0.6, 70, 35) * 0.35, k * 2.0)
    L, R = reverb(L, 3.5, 0.45, 2500), reverb(R, 3.7, 0.45, 2500)
    save("Musica/MUS_Menu.wav", stereo(make_loop(L, loop), make_loop(R, loop)))


def music_explore():
    """Exploración: drones ambientales, sin percusión (GDD §22). Loop de 40 s."""
    total, loop = 44.0, 40.0
    t = t_axis(total)
    # LFOs con número entero de ciclos en el loop para que no se note el corte
    lfo1 = 0.5 + 0.5 * np.sin(2 * np.pi * (2 / loop) * t)
    lfo2 = 0.5 + 0.5 * np.sin(2 * np.pi * (3 / loop) * t + 1.0)
    base = note(28)  # Mi 1
    drone_l = sum(np.sin(2 * np.pi * base * m * t + p) / (j + 1) for j, (m, p) in enumerate([(1, 0), (1.5, 0.3), (2, 1.1), (2.997, 0.2)]))
    drone_r = sum(np.sin(2 * np.pi * base * m * 1.003 * t + p) / (j + 1) for j, (m, p) in enumerate([(1, 0.5), (1.5, 0.1), (2.003, 0.7), (3, 1.4)]))
    drone_l *= 0.6 + 0.4 * lfo1
    drone_r *= 0.6 + 0.4 * lfo2
    # Viento: ruido filtrado en dos bandas que "respiran"
    wind_l = bp(rng.standard_normal(len(t)), 250, 900) * (0.3 + 0.7 * lfo2)
    wind_r = bp(rng.standard_normal(len(t)), 300, 1100) * (0.3 + 0.7 * lfo1)
    # Tono metálico lejano (como tubería) cada 10 s
    L, R = drone_l + 0.5 * wind_l, drone_r + 0.5 * wind_r
    for k, m in enumerate([64, 63, 66, 63]):
        b = bell(note(m) / 2, 6.0) * 0.12
        place(L, b, k * 10.0 + 3.0)
        place(R, b * 0.7, k * 10.0 + 3.05)
    L, R = reverb(L, 4.0, 0.5, 2000), reverb(R, 4.2, 0.5, 2000)
    save("Musica/MUS_Exploracion.wav", stereo(make_loop(L, loop), make_loop(R, loop)))


def drum_track(bars, bpm, pattern_kick, pattern_snare, hats=True, metal=True):
    beat = 60.0 / bpm
    step = beat / 4  # semicorcheas
    n = int((bars * 4 * beat + 2) * SR)
    x = np.zeros(n)
    for b in range(bars):
        for s in range(16):
            tt = (b * 16 + s) * step
            if pattern_kick[s] == "x":
                place(x, kick() * 0.9, tt)
            if pattern_snare[s] == "x":
                place(x, snare() * 0.6, tt)
            if hats:
                place(x, hat() * (0.25 if s % 2 else 0.15), tt)
        if metal and b % 2 == 1:
            place(x, metal_hit() * 0.35, b * 16 * step + 12 * step)
    return x


def music_combat():
    """Combate: percusión industrial rápida + guitarra distorsionada estilo Doom (GDD §22).
    140 BPM, 16 compases (27.4 s)."""
    bpm, bars = 140, 16
    beat = 60.0 / bpm
    loop = bars * 4 * beat
    drums = drum_track(bars, bpm, "x..x..x.x..x..x.", "....x.......x.x.")
    # Riff en Mi grave: chugs en semicorcheas con acentos
    riff = "EE.EE.EGE.EE.EBb"  # E = Mi1, G = Sol1, B = Si bemol (tritono)
    notes = {"E": note(28), "G": note(31), "B": note(34), "b": note(33)}
    gtr = np.zeros_like(drums)
    step = beat / 4
    for b in range(bars):
        for s, ch in enumerate(riff):
            if ch in notes:
                accent = ch != "E"
                place(gtr, dist_guitar(notes[ch], step * (2 if accent else 1.05), mute=not accent) * (0.5 if accent else 0.38), (b * 16 + s) * step)
    # Toms al final de cada 4 compases
    for b in range(3, bars, 4):
        for k, f in enumerate([140, 120, 100, 80]):
            place(drums, tom(f) * 0.6, (b * 16 + 12 + k) * step)
    L = drums + gtr * 0.9
    R = drums + np.concatenate([np.zeros(int(0.012 * SR)), gtr[: -int(0.012 * SR)]]) * 0.9  # guitarra "doblada"
    L, R = reverb(L, 1.2, 0.15, 5000), reverb(R, 1.3, 0.15, 5000)
    save("Musica/MUS_Combate.wav", stereo(make_loop(L, loop, 0.05), make_loop(R, loop, 0.05)))


def music_boss():
    """Jefe: pista propia con 3 capas que se activan por fase (GDD §22). 120 BPM, 12 compases (24 s).
    Las tres capas tienen la misma duración y se reproducen sincronizadas."""
    bpm, bars = 120, 12
    beat = 60.0 / bpm
    loop = bars * 4 * beat
    step = beat / 4
    n = int((loop + 4) * SR)
    t = t_axis(n / SR)
    # Capa 1 (fase 1): drone grave + tambores lentos y pesados
    c1 = 0.6 * (np.sin(2 * np.pi * note(26) * t) + 0.5 * np.sin(2 * np.pi * note(27) * t))  # Re + Mi bemol: disonante
    c1 *= 0.7 + 0.3 * np.sin(2 * np.pi * (4 / loop) * t)
    for b in range(bars):
        place(c1, kick(0.8, 120, 35) * 1.0, b * 4 * beat)
        place(c1, kick(0.8, 120, 35) * 0.8, b * 4 * beat + 2.5 * beat)
        place(c1, metal_hit(0.8) * 0.4, b * 4 * beat + 2 * beat)
    # Capa 2 (fase 2): riff distorsionado en Re
    c2 = np.zeros(n)
    riff = "D.D.DD.F.D.D.Eb."
    notes = {"D": note(26), "F": note(29), "E": note(27)}
    for b in range(bars):
        for s, ch in enumerate(riff):
            if ch in notes:
                acc = ch != "D"
                place(c2, dist_guitar(notes[ch], step * (3 if acc else 1.1), mute=not acc) * 0.45, (b * 16 + s) * step)
    # Capa 3 (fase 3): percusión rápida + sirena/coro agudo
    drums = drum_track(bars, bpm, "x.x.x.x.x.x.x.x.", "....x.......x...", hats=True, metal=False)
    c3 = np.pad(drums, (0, max(0, n - len(drums))))[:n] * 0.7
    siren_f = note(74) * (1 + 0.03 * np.sin(2 * np.pi * (6 / loop) * t))
    siren = lp(saw(1, np.cumsum(siren_f) / SR), 2500) * 0.12
    c3 = c3 + siren
    for name, layer, wet in (("Capa1", c1, 0.4), ("Capa2", c2, 0.2), ("Capa3", c3, 0.25)):
        y = reverb(layer, 2.0, wet, 3500)
        save(f"Musica/MUS_Jefe_{name}.wav", make_loop(y, loop, 0.05), peak=0.7)


def sting_victory():
    """Victoria: fanfarria corta (10 s), metales sintetizados en Do mayor."""
    dur = 10.0
    x = np.zeros(int(dur * SR))
    seq = [((48, 55, 60, 64), 0.0, 0.9), ((50, 57, 62, 65), 0.9, 0.9), ((52, 59, 64, 67), 1.8, 0.9),
           ((53, 60, 65, 69), 2.7, 1.2), ((55, 62, 67, 71), 3.9, 0.6), ((48, 55, 60, 64, 67, 72), 4.5, 4.0)]
    for chord, start, length in seq:
        for m in chord:
            t = t_axis(length + 0.5)
            raw = saw(note(m), t) + saw(note(m), t, 0.003)
            bright = np.exp(-t * 2)  # el "metal" empieza brillante y se oscurece
            brass = lp(raw, 3000) * bright + lp(raw, 1200) * (1 - bright)
            brass *= env_adsr(len(t), 0.04, 0.2, 0.7, 0.5, length)
            place(x, brass * 0.25, start)
        place(x, kick(0.8, 100, 40) * 0.6, start)
    x = reverb(x, 3.0, 0.35, 4000)
    fade = int(1.0 * SR)
    x[-fade:] *= np.linspace(1, 0, fade)
    save("Musica/MUS_Victoria.wav", stereo(x, x))


def sting_defeat():
    """Derrota: sting grave (5 s): cluster que desciende + golpe."""
    dur = 5.0
    t = t_axis(dur)
    glide = np.exp(-t * 0.35)
    x = np.zeros(len(t))
    for m in (33, 34, 40):
        f = note(m) * (0.55 + 0.45 * glide)
        x += lp(saw(1, np.cumsum(f) / SR), 700) * 0.4
    x *= env_adsr(len(t), 0.02, 0.5, 0.7, 2.5, 2.5)
    place(x, kick(1.5, 90, 28) * 1.2, 0.0)
    place(x, metal_hit(1.5) * 0.3, 0.0)
    x = reverb(x, 3.0, 0.45, 2000)
    fade = int(0.8 * SR)
    x[-fade:] *= np.linspace(1, 0, fade)
    save("Musica/MUS_Derrota.wav", stereo(x, x))


# ---------------------------------------------------------------- efectos generados
def sfx_generated():
    # Golpe al aire (whoosh) para el ataque cuerpo a cuerpo
    t = t_axis(0.35)
    sweep = 400 + 2500 * np.sin(np.pi * t / 0.35)
    w = rng.standard_normal(len(t))
    y = np.zeros_like(w)
    for i in range(0, len(t), 256):  # filtro pasa-banda que se mueve en bloques
        f = sweep[i]
        y[i:i + 256] = bp(w[max(0, i - 2048):i + 256], f * 0.6, min(f * 1.6, 15000))[-len(y[i:i + 256]):]
    y *= np.sin(np.pi * t / 0.35) ** 2
    save("Armas/SFX_Melee_Aire.wav", y, 0.7)

    # Zumbido de lámparas fluorescentes (loop 4 s, 60 Hz + armónicos)
    t = t_axis(4.0)
    hum = sum(np.sin(2 * np.pi * 60 * k * t) / k for k in (1, 2, 3, 5)) + 0.15 * bp(rng.standard_normal(len(t)), 100, 400)
    hum *= 0.85 + 0.15 * np.sin(2 * np.pi * 0.5 * t)
    save("Ambiente/AMB_Zumbido_Luces.wav", hum, 0.5)

    # Goteo: dos gotas con resonancia que sube de tono
    for k, f0 in enumerate((900, 1300)):
        t = t_axis(0.5)
        f = f0 * (1 + 1.2 * (1 - np.exp(-t * 30)))
        d = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 25)
        d = reverb(np.pad(d, (0, SR)), 1.5, 0.5, 6000)  # 1 s extra para la cola de la reverb
        d[-SR // 4:] *= np.linspace(1, 0, SR // 4)
        save(f"Ambiente/AMB_Goteo_{k + 1}.wav", d, 0.5)

    # Alarma lejana: dos tonos alternos, muy filtrada y con mucha reverb
    t = t_axis(6.0)
    f = np.where((t * 1.5) % 1 < 0.5, 660, 520)
    a = lp(np.sign(np.sin(2 * np.pi * np.cumsum(f) / SR)), 900) * env_adsr(len(t), 0.5, 0.1, 1.0, 1.5, 4.5)
    save("Ambiente/AMB_Alarma_Lejana.wav", reverb(a, 3.5, 0.7, 1500), 0.4)


if __name__ == "__main__":
    music_menu()
    music_explore()
    music_combat()
    music_boss()
    sting_victory()
    sting_defeat()
    sfx_generated()
