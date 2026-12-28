"""Música original de Mystery Hunt: partitura e instrumentos hechos aquí mismo, sin grabaciones ni muestras de nadie.

Uso: python3 componer.py  (requiere numpy, scipy y ffmpeg). Escribe Resources/Musica/*.ogg.
Cada pieza es circular: lo que resuena al final se suma al inicio, así se repite sin cortes.
Los bajos entran suaves y llevan armónicos: en la bocina de un teléfono un bajo seco suena a golpe.
"""
import os, subprocess, sys
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve
SR = 44100
SALIDA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/MysteryHunt/Resources/Musica')
azar = np.random.default_rng(11)
NOTAS = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}


def midi(n):
    if not isinstance(n, str): return n
    v = NOTAS[n[0]] + (n.count('#') - n[1:].count('b'))
    return v + 12 * (int(n[-1]) + 1)


hz = lambda n: 440.0 * 2 ** ((midi(n) - 69) / 12)
filtro = lambda x, f, tipo='low', o=2: sosfilt(butter(o, f, tipo, fs=SR, output='sos'), x)


def rampa(n, sube, baja):
    e = np.ones(n); a, b = max(1, int(sube * SR)), max(1, int(baja * SR))
    a, b = min(a, n // 2), min(b, n // 2)
    e[:a] = 0.5 - 0.5 * np.cos(np.pi * np.arange(a) / a); e[n - b:] = 0.5 + 0.5 * np.cos(np.pi * np.arange(b) / b)
    return e


# ---------- instrumentos: (frecuencia, segundos) -> muestras ----------

def celesta(f, d):
    t = np.arange(int(SR * 2.4)) / SR
    x = sum(a * np.sin(2 * np.pi * f * m * t) * np.exp(-t * k) for m, a, k in [(1, 1, 2.6), (2, .22, 4), (3.99, .2, 7), (6.8, .05, 16)])
    return x * np.minimum(1, t / 0.004) * rampa(len(t), .001, .3)


def vibrafono(f, d):
    t = np.arange(int(SR * 3)) / SR
    x = np.sin(2 * np.pi * f * t) * np.exp(-t * 1.5) + .18 * np.sin(2 * np.pi * f * 4 * t) * np.exp(-t * 5)
    return x * (1 - .22 * np.sin(2 * np.pi * 4.6 * t)) * np.minimum(1, t / 0.006) * rampa(len(t), .001, .4)


def pizzicato(f, d):
    t = np.arange(int(SR * .9)) / SR
    x = sum(np.sin(2 * np.pi * f * m * t) * np.exp(-t * (5 + 2.4 * m)) / m ** 1.25 for m in range(1, 9) if f * m < 9000)
    return x * np.minimum(1, t / 0.005) * rampa(len(t), .001, .2)


def cuerdas(f, d, brillo=1900, sube=.5):
    n = int(SR * (d + .5)); t = np.arange(n) / SR; x = np.zeros(n)
    for c in (-7, -2.5, 3, 7.5):
        g = f * 2 ** (c / 1200); fase = 2 * np.pi * (g * t + azar.random()) + .012 * g / 5 * np.sin(2 * np.pi * (5 + c * .04) * t)
        x += sum(np.sin(fase * m) / m for m in range(1, 13) if g * m < 7000)
    return filtro(x, brillo) * .25 * rampa(n, min(sube, d * .5), .5)


def arco_corto(f, d):
    n = int(SR * .24); t = np.arange(n) / SR
    x = sum(np.sin(2 * np.pi * f * m * t + m) / m for m in range(1, 11) if f * m < 8000)
    return filtro(x, 2600) * .7 * rampa(n, .02, .16)


def bajo(f, d):
    n = int(SR * (d + .15)); t = np.arange(n) / SR
    x = sum(a * np.sin(2 * np.pi * f * m * t) for m, a in [(1, 1), (2, .6), (3, .32), (4, .16), (5, .08)])
    return x * rampa(n, .045, .22) * np.exp(-t * .5)


def clarinete(f, d):
    n = int(SR * (d + .1)); t = np.arange(n) / SR
    v = 1 + .004 * np.sin(2 * np.pi * 5 * t) * np.minimum(1, t / .5); fase = 2 * np.pi * f * np.cumsum(v) / SR
    x = sum(a * np.sin(fase * m) for m, a in [(1, 1), (2, .06), (3, .36), (5, .16), (7, .07)])
    return x * rampa(n, .05, .12)


def escobilla(f, d):
    n = int(SR * .13)
    return filtro(filtro(azar.standard_normal(n), 5200, 'high'), 11000) * rampa(n, .02, .1)


class Pieza:
    def __init__(self, ppm, compases, tiempos=4):
        self.negra = 60 / ppm; self.tiempos = tiempos
        self.n = int(round(SR * self.negra * tiempos * compases)); self.seca = np.zeros((2, self.n)); self.eco = np.zeros((2, self.n))

    def toca(self, inst, nota, compas, tiempo, dura, vol, lado=0., eco=.3, **k):
        x = inst(hz(nota) if nota else 0, dura * self.negra, **k) * vol
        i = (int(round((compas * self.tiempos + tiempo) * self.negra * SR)) + np.arange(len(x))) % self.n
        for c, g in enumerate((np.cos((lado + 1) * np.pi / 4), np.sin((lado + 1) * np.pi / 4))):
            np.add.at(self.seca[c], i, x * g); np.add.at(self.eco[c], i, x * g * eco)

    def melodia(self, inst, compas, texto, vol, **k):
        """Un texto por compás separado por |: 'nota:tiempos' o '-:tiempos' para silencio."""
        for j, comp in enumerate(texto.split('|')):
            t = 0.
            for p in comp.split():
                nota, d = p.split(':'); d = float(d)
                if nota != '-': self.toca(inst, nota, compas + j, t, d, vol * (1 if t == int(t) else .85), **k)
                t += d
            assert abs(t - self.tiempos) < 1e-6, (comp, t)

    def guarda(self, nombre, rms_db):
        n = int(SR * 2.4); t = np.arange(n) / SR; y = self.seca.copy()
        for c in (0, 1):
            ir = filtro(filtro(azar.standard_normal(n), 5000), 220, 'high') * np.exp(-t * 2.9) * np.minimum(1, t / .012)
            ir /= np.sqrt(np.sum(ir ** 2)); h = np.fft.rfft(np.concatenate([ir, np.zeros(self.n - n)]))
            y[c] += np.fft.irfft(np.fft.rfft(self.eco[c]) * h, self.n)          # eco circular
            F = np.fft.rfft(y[c]); fr = np.fft.rfftfreq(self.n, 1 / SR)
            y[c] = np.fft.irfft(F * (1 / np.sqrt(1 + (70 / np.maximum(fr, 1)) ** 4)), self.n)
        y *= 10 ** (rms_db / 20) / np.sqrt(np.mean(y ** 2)); y = np.tanh(y * 1.05) / 1.05
        os.makedirs(SALIDA, exist_ok=True); ruta = os.path.join(SALIDA, nombre + '.ogg')
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(SR), '-ac', '2', '-i', '-', '-c:a', 'libvorbis', '-q:a', '4', '-map_metadata', '-1', ruta],
                       input=y.T.astype('<f4').tobytes(), check=True)
        print(f'{nombre}: {self.n / SR:.1f} s, pico {np.abs(y).max():.2f}, {os.path.getsize(ruta) // 1024} KB')


# ---------- partituras ----------

def menu():
    """Vestíbulo: curiosa y cálida. Re menor, 4/4."""
    p = Pieza(88, 24)
    ac = {'Dm': ('D3', 'A3 D4 F4'), 'Gm': ('G2', 'Bb3 D4 G4'), 'A7': ('A2', 'A3 C#4 G4'), 'Bb': ('Bb2', 'Bb3 D4 F4'), 'F': ('F2', 'A3 C4 F4'),
          'C': ('C3', 'G3 C4 E4'), 'Em7b5': ('E3', 'Bb3 D4 G4'), 'Dm9': ('D3', 'A3 E4 F4')}
    orden = 'Dm9 Dm Gm A7 Dm9 Bb Em7b5 A7 F C Gm Dm Bb F Em7b5 A7 Dm9 Dm Gm A7 Bb Gm A7 Dm'.split()
    for i, a in enumerate(orden):
        b, v = ac[a]; v = v.split()
        p.toca(bajo, b, i, 0, 1.8, .2, eco=.1); p.toca(bajo, b, i, 2.5, 1.2, .13, eco=.1)
        for k, n in enumerate(v): p.toca(cuerdas, n, i, 0, 4, .085, lado=(k - 1) * .6, eco=.5, brillo=1500, sube=.8)
        for k, t in enumerate((.5, 1.5, 2, 3.5)): p.toca(pizzicato, midi(v[(k + i) % 3]) + (12 if k == 2 else 0), i, t, .5, .12, lado=-.45 + .3 * k)
        if i >= 8:
            for t in (1, 3): p.toca(escobilla, None, i, t, .2, .05, lado=.35, eco=.15)
    p.melodia(celesta, 0, 'A5:1.5 E5:.5 F5:1 D5:1|-:1 F5:.5 G5:.5 A5:2|Bb5:1 A5:.5 G5:.5 D5:2|E5:1 G5:.5 C#5:.5 A4:2|'
                          'D5:1.5 E5:.5 F5:1 A5:1|D6:1.5 C6:.5 Bb5:1 F5:1|G5:1 Bb5:.5 A5:.5 G5:1 E5:1|A5:2 -:2', .27, lado=.25, eco=.45)
    p.melodia(clarinete, 8, 'C5:2 A4:1 F4:1|E4:1.5 G4:.5 C5:2|Bb4:1 D5:1 G4:2|F4:1 E4:.5 F4:.5 A4:2|D5:2 Bb4:1 F4:1|C5:1.5 A4:.5 F4:2|G4:1 Bb4:1 D5:1 E5:1|C#5:3 -:1', .13, lado=-.2, eco=.4)
    p.melodia(celesta, 8, '-:3 A5:.5 C6:.5|-:3 G5:.5 E5:.5|-:3 D6:.5 Bb5:.5|-:3 A5:.5 F5:.5|-:3 F5:.5 Bb5:.5|-:3 C6:.5 A5:.5|-:2 E5:.5 G5:.5 Bb5:1|-:1 A5:.5 G5:.5 E5:.5 C#5:.5 A4:1', .17, lado=.4, eco=.5)
    p.melodia(celesta, 16, 'A5:1.5 E5:.5 F5:1 D5:1|-:1 F5:.5 G5:.5 A5:2|Bb5:1 D6:.5 C6:.5 Bb5:1 G5:1|A5:1.5 G5:.5 E5:2|F5:1 D5:.5 F5:.5 Bb5:2|G5:1 A5:.5 Bb5:.5 D6:2|C#6:1 A5:.5 G5:.5 E5:1 C#5:1|D5:3 -:1', .25, lado=.25, eco=.45)
    p.guarda('menu', -20)


def ronda():
    """Investigación: sigilosa, con mucho aire para oír los pasos. Do menor, 4/4."""
    p = Pieza(80, 24)
    ac = {'Cm': ('C3', 'Eb4 G4 Bb4'), 'Ab': ('Ab2', 'C4 Eb4 G4'), 'Fm': ('F2', 'C4 Eb4 Ab4'), 'G7': ('G2', 'B3 F4 Ab4'), 'Eb': ('Eb3', 'Bb3 D4 G4'), 'Db': ('Db3', 'C4 F4 Ab4'), 'Dm': ('D3', 'C4 F4 Ab4')}
    orden = 'Cm Cm Ab G7 Cm Cm Fm G7 Fm Cm Ab Eb Db Cm Dm G7 Cm Ab Fm G7 Ab Db G7 Cm'.split()
    for i, a in enumerate(orden):
        b, v = ac[a]; v = v.split()
        p.toca(bajo, b, i, 0, 3, .17, eco=.1); p.toca(bajo, midi(b) + 7, i, 3, .9, .09, eco=.1)
        for k, n in enumerate(v): p.toca(cuerdas, n, i, 0, 4, .075, lado=(k - 1) * .7, eco=.6, brillo=1200, sube=1.2)
        if i % 8 < 6:
            for t, k, o in ((1, 0, 0), (1.5, 1, 0), (2.5, 2, 0), (3, 1, 0)): p.toca(pizzicato, v[k], i, t, .5, .085, lado=-.4)
    p.melodia(vibrafono, 0, 'G4:1.5 Eb5:.5 D5:2|-:2 Bb4:1 C5:1|Eb5:1.5 C5:.5 Ab4:2|B4:2 -:2|G5:1.5 Eb5:.5 F5:2|-:2 D5:1 Eb5:1|C5:1.5 Ab4:.5 F4:2|G4:1 B4:1 D5:2|'
                            'Ab5:1 G5:1 F5:2|Eb5:1.5 D5:.5 C5:2|-:1 C5:1 Eb5:1 G5:1|F5:1.5 D5:.5 Bb4:2|Ab4:1 C5:1 F5:2|Eb5:3 -:1|D5:1 F5:1 Ab5:2|G5:1 F5:1 D5:1 B4:1|'
                            'C5:3 -:1|-:1 Eb5:1 C5:2|Ab4:1.5 C5:.5 F5:2|D5:2 B4:2|C5:1 Eb5:1 Ab5:2|G5:1 F5:1 Db5:2|D5:1 B4:1 G4:2|C5:3 -:1', .21, lado=.3, eco=.5)
    p.melodia(clarinete, 16, 'G4:4|C5:3 Bb4:1|Ab4:4|F4:2 D4:2|Eb4:4|F4:4|D4:2 F4:2|Eb4:3 -:1', .055, lado=-.3, eco=.5)
    p.guarda('ronda', -22)


def final():
    """Último minuto: el tiempo se acaba. Cuerdas cortas y rápidas, sin tambores. Do menor, 4/4."""
    p = Pieza(132, 16)
    ac = {'Cm': ('C3', 'C4 Eb4 G4'), 'Ab': ('Ab2', 'C4 Eb4 Ab4'), 'Fm': ('F2', 'C4 F4 Ab4'), 'G7': ('G2', 'B3 D4 F4'), 'Db': ('Db3', 'Db4 F4 Ab4')}
    orden = 'Cm Cm Ab Ab Fm Fm G7 G7 Cm Cm Db Db Fm Ab G7 G7'.split()
    for i, a in enumerate(orden):
        b, v = ac[a]; v = v.split()
        for t in (0, 1.5, 3): p.toca(bajo, b, i, t, .9, .15, eco=.08)
        for k, n in enumerate(v): p.toca(cuerdas, n, i, 0, 4, .05, lado=(k - 1) * .7, eco=.5, brillo=1700, sube=.4)
        for e, k in enumerate((0, 1, 2, 1, 0, 2, 1, 2)): p.toca(arco_corto, midi(v[k]) + (12 if i >= 8 and e % 4 == 2 else 0), i, e / 2, .4, .16 if e in (0, 3, 6) else .1, lado=.35 if e % 2 else -.35, eco=.2)
        for e in range(4): p.toca(escobilla, None, i, e + .5, .2, .045, lado=.2, eco=.1)
    p.melodia(celesta, 0, 'G5:1 Eb5:.5 C5:.5 D5:1 Eb5:1|G5:2 -:2|Ab5:1 G5:.5 Eb5:.5 C5:1 Eb5:1|Ab5:2 -:2|C6:1 Ab5:.5 F5:.5 G5:1 Ab5:1|C6:2 Ab5:2|B5:1 G5:.5 F5:.5 D5:1 F5:1|G5:1 F5:1 D5:1 B4:1|'
                          'C6:1 G5:.5 Eb5:.5 F5:1 G5:1|C6:2 Eb6:2|Db6:1 Ab5:.5 F5:.5 Ab5:1 Db6:1|F6:2 Db6:2|C6:1 Ab5:1 F5:1 Ab5:1|Eb6:1 C6:1 Ab5:1 C6:1|D6:1 B5:.5 G5:.5 F5:1 G5:1|B5:1 D6:1 F6:1 D6:1', .17, lado=.2, eco=.35)
    p.guarda('final', -20)


for f in (menu, ronda, final):
    if len(sys.argv) < 2 or f.__name__ in sys.argv[1:]: f()
