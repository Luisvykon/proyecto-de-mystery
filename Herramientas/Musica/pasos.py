"""Sonidos de pasos originales, calculados aquí mismo. Uso: python3 pasos.py. Escribe Resources/Pasos/*.wav.

alfombra: roce suave de talón y punta. madera: toque hueco y corto, como duela vieja.
"""
import os, wave
import numpy as np
from scipy.signal import butter, sosfiltfilt
SR = 44100
SALIDA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/MysteryHunt/Resources/Pasos')


def banda(x, a, b): return sosfiltfilt(butter(2, (a, b), 'band', fs=SR, output='sos'), x)


def loma(n, centro, sube, baja):
    """Entra y sale en curva suave: sin ataque seco no hay golpe."""
    t = np.arange(n) / SR - centro
    return np.where(t < 0, np.exp(-(t / sube) ** 2), np.exp(-(t / baja) ** 2))


def alfombra(k, largo=.3, peso=1.):
    r = np.random.default_rng(100 + k); n = int(SR * largo)
    talon = banda(r.standard_normal(n), 260, 620 + 40 * k) * loma(n, .05, .02, .045 * peso)
    punta = banda(r.standard_normal(n), 420, 1150 + 60 * k) * loma(n, .125 + .006 * k, .03, .05) * .4
    return talon / np.abs(talon).max() + punta / np.abs(punta).max() * .45


def madera(k, largo=.3, peso=1.):
    r = np.random.default_rng(200 + k); n = int(SR * largo); t = np.arange(n) / SR
    tono = 1 + (-.06, .03, -.02, .07)[k % 4]; x = np.zeros(n)
    for inicio, fuerza, agudo in ((.012, 1, 1), (.085 + .005 * k, .38, 1.22)):
        u = np.maximum(0, t - inicio); entra = 1 - np.exp(-u / .004)
        for f, a, d in ((235, .7, .045 * peso), (372, 1, .034), (561, .55, .024), (884, .22, .014)):
            x += fuerza * a * entra * np.exp(-u / d) * np.sin(2 * np.pi * f * tono * agudo * u)
    return x + banda(r.standard_normal(n), 500, 1600) * loma(n, .02, .008, .02) * .25


def guarda(nombre, x, nivel):
    n = len(x); f = int(.04 * SR); x = x.copy(); x[-f:] *= .5 + .5 * np.cos(np.pi * np.arange(f) / f); x[:88] *= np.arange(88) / 88
    # Mismo nivel percibido para todos: se mide donde una bocina de teléfono sí suena.
    voz = banda(x, 300, 4000); x = x * nivel / np.sqrt(np.sort(voz ** 2)[-int(.06 * SR):].mean())
    assert np.abs(x).max() < .95, (nombre, np.abs(x).max())
    os.makedirs(SALIDA, exist_ok=True)
    with wave.open(os.path.join(SALIDA, nombre + '.wav'), 'wb') as w:
        w.setparams((1, 2, SR, 0, 'NONE', '')); w.writeframes((x * 32767).astype('<i2').tobytes())


if __name__ == '__main__':
    for nombre, hacer in (('alfombra', alfombra), ('madera', madera)):
        for k in range(4): guarda(f'{nombre}{k}', hacer(k), .17)
        guarda(nombre + '_caida', hacer(1, .4, 1.6), .17)
