"""Genera Assets/MysteryHunt/Resources/Mapas/mansion.json. Uso: python3 Herramientas/Mapas/mansion.py
Medidas en metros. x: este, y: arriba, z: norte. La entrada está al sur."""
import json, os, random
random.seed(11)
ALTO, LOSA, PISO2 = 3.2, .3, 3.5
M = {}; B = []; L = []; I = []; Z = []

def mat(id, color, pattern='liso', emission=0): M[id] = dict(id=id, color=color, pattern=pattern, emission=emission)
for a in [('cesped', '34463C'), ('losa', '5E6672', 'losa'), ('fachada', '5D545E', 'ladrillo'), ('remate', '77717A'), ('techo', '343A4A'),
          ('duela', '7A5840', 'tabla'), ('duela2', '6A4C3C', 'tabla'), ('mosaico', '8B8F8C', 'losa'), ('yeso', '8E8A86'), ('madera', '553A2B', 'tabla'),
          ('madera2', '855F3F', 'tabla'), ('tapiz_verde', '4F6B5C'), ('tapiz_vino', '74424A'), ('tapiz_azul', '4A5F7D'), ('tapiz_ocre', '94794E'),
          ('tapiz_lila', '6A5A7E'), ('tapiz_gris', '7C7F88'), ('zoclo', '3F2C24'), ('ventana', '7FA3C0', 'liso', .3), ('foco', 'FFD9A0', 'liso', 2.2),
          ('foco_apagable', 'FFE3B0', 'liso', .35), ('foco_calle', 'BFD6FF', 'liso', 1.6), ('brasa', 'E0703A', 'liso', 1.1), ('laton', 'C99A3F'), ('acero', '3B4350'), ('metal', '8A939C'),
          ('sabana', 'C9C4B8'), ('cortina', '7A2F3B'), ('alfombra', '7E3440'), ('alfombra2', '3C5570'), ('rojo', 'A9483E'), ('verde', '4C7F60'),
          ('mostaza', 'C99840'), ('azul', '3F5F8F'), ('hueso', 'E2D9C4'), ('hoja', '35614A'), ('hoja2', '2C4F42'), ('corteza', '3D3230'), ('piedra', '6E737C'),
          ('agua', '3E6C7C', 'liso', .15), ('negro', '20222B'), ('pista', '5FE0D0', 'liso', 1.6), ('interruptor', 'F1ECDD', 'liso', .4)]: mat(*a)

r3 = lambda v: [round(float(q), 3) for q in v]
F = 0.0  # altura del piso en el que se está colocando
def b(m, x, y, z, w, h, d, r=0, rot=(0, 0, 0), solid=True):
    """Caja apoyada a y metros sobre el piso actual."""
    B.append(dict(mat=m, shape='box', pos=r3((x, F + y + h / 2, z)), size=r3((w, h, d)), rot=r3(rot), radius=r, solid=solid))
def d(*a, **k): b(*a, **{**k, 'solid': False})  # decoración sin colisión
def cyl(m, x, y, z, r0, h, r1=None, rot=(0, 0, 0), solid=False):
    B.append(dict(mat=m, shape='cyl', pos=r3((x, F + y + h / 2, z)), size=r3((r0, h, r0 if r1 is None else r1)), rot=r3(rot), radius=0, solid=solid))

# ---------- estructura ----------
def tramos(a, c, ops):
    """Divide un muro en rectángulos (desde, hasta, abajo, arriba) dejando libres las aberturas."""
    out = []; p = a
    for o in sorted(ops):
        i, j = o[0] - o[1] / 2, o[0] + o[1] / 2
        if j <= a or i >= c: continue
        i, j = max(i, a), min(j, c)
        if i > p: out.append((p, i, 0, ALTO))
        if o[2] > 0: out.append((i, j, 0, o[2]))
        if o[3] < ALTO: out.append((i, j, o[3], ALTO))
        p = j
    if c > p: out.append((p, c, 0, ALTO))
    return out
def lado(m, eje, c, t, i, j, y0, y1, solid=True):
    w, x = j - i, (i + j) / 2
    if eje == 'x': b(m, x, y0, c, w, y1 - y0, t, solid=solid)
    else: b(m, c, y0, x, t, y1 - y0, w, solid=solid)
MUROS = {}
def muro(piso, eje, c, a, z, ops):
    global F; F = PISO2 * piso; MUROS[(piso, eje, c)] = ops
    for i, j, y0, y1 in tramos(a, z, ops): lado('fachada', eje, c, .3, i, j, y0, y1)
    for o in ops:
        p, w, y0, y1 = o[:4]
        for q in (p - w / 2 + .04, p + w / 2 - .04): lado('madera', eje, c, .44, q - .05, q + .05, y0, y1, False)
        lado('madera', eje, c, .46, p - w / 2 - .06, p + w / 2 + .06, y1 - .06, y1 + .08, False)
        if y0 > 0:  # ventana con cruceta; algunas, tapiadas
            lado('ventana', eje, c, .06, p - w / 2, p + w / 2, y0, y1)
            lado('madera', eje, c, .12, p - .04, p + .04, y0, y1, False)
            lado('madera', eje, c, .13, p - w / 2, p + w / 2, (y0 + y1) / 2 - .04, (y0 + y1) / 2 + .04, False)
            lado('remate', eje, c, .5, p - w / 2 - .1, p + w / 2 + .1, y0 - .08, y0, False)
            if len(o) > 4:
                s = 1 if c > 0 else -1
                for k, g in ((.3, 7), (.75, -9), (1.15, 4)):
                    if eje == 'x': d('madera2', p, y0 + k, c + s * .2, w + .35, .17, .04, rot=(0, 0, g))
                    else: d('madera2', c + s * .2, y0 + k, p, .04, .17, w + .35, rot=(g, 0, 0))
P = lambda c, w=1.4: (c, w, 0, 2.4)
V = lambda c, w=1.4, y=.95: (c, w, y, 2.45)
T = lambda c, w=1.4, y=.95: (c, w, y, 2.45, 1)
muro(0, 'x', -10, -13.15, 13.15, [T(-10.5), V(-6.5), P(0, 1.6), V(6.5), T(10.5)])
muro(0, 'x', 10, -13.15, 13.15, [V(-10.5), T(-6.5), P(8.5)])
muro(0, 'z', -13, -9.85, 9.85, [V(-5.5), V(.25, 1), V(5.75)])
muro(0, 'z', 13, -9.85, 9.85, [V(.25, 1), V(5.75, 1.6, 1.15)])
muro(0, 'z', -4, -9.85, -1.15, [P(-7, 1.2)]); muro(0, 'z', 4, -9.85, -1.15, [P(-5)])
muro(0, 'x', -1, -12.85, 12.85, [P(-10), P(0, 2.6), P(8.5)])
muro(0, 'x', 1.5, -12.85, 12.85, [P(-6.5), P(-1.7, 3), P(7)])
MUROS[(0, 'z', -4, 'n')] = 1
muro(0, 'z', -4.0001, 1.65, 9.85, [P(7.5)]); muro(0, 'z', 4.0001, 1.65, 9.85, [P(8.9, 1.2)])
muro(1, 'x', -10, -13.15, 13.15, [V(-10.5), T(-6.5), V(-2.2), V(2.2), T(6.5), V(10.5)])
muro(1, 'x', 10, -13.15, 13.15, [V(-10.5), V(-6.5), V(-1.3, 2), V(6.5), T(10.5)])
muro(1, 'z', -13, -9.85, 9.85, [T(-8.2), V(.25, 1), V(5.75)])
muro(1, 'z', 13, -9.85, 9.85, [V(-5.5), V(.25, 1), V(5.75)])
muro(1, 'z', -4, -9.85, -1.15, [P(-5.5)]); muro(1, 'z', 4, -9.85, -1.15, [P(-5.5)])
muro(1, 'x', -1, -12.85, 12.85, [P(-7), P(1.5), P(7.5)])
muro(1, 'x', 1.5, -12.85, 12.85, [P(-8.5), P(-1.6, 3.2), P(2.7, 2.3), P(9)])
muro(1, 'z', -4.0001, 1.65, 9.85, [P(6)]); muro(1, 'z', 4.0001, 1.65, 9.85, [P(9.15, 1.2)])

def forro(m, x0, x1, z0, z1, claves):
    """Tapiz y zoclo por dentro de una habitación, con las mismas aberturas que su muro."""
    for eje, c, a, z, s in (('x', z0, x0, x1, 1), ('x', z1, x0, x1, -1), ('z', x0, z0, z1, 1), ('z', x1, z0, z1, -1)):
        ops = claves[(eje, c)]
        for i, j, y0, y1 in tramos(a + .15, z - .15, ops):
            lado(m, eje, c + s * .165, .03, i, j, y0, y1, False)
            if y0 == 0: lado('zoclo', eje, c + s * .195, .04, i, j, 0, min(.16, y1), False)
def cuarto(id, nombre, piso, x0, x1, z0, z1, tapiz, piso_mat, losa=True):
    global F; F = PISO2 * piso
    cl = {}
    for e, c in (('x', z0), ('x', z1), ('z', x0), ('z', x1)):
        k = (piso, e, c)
        if e == 'z' and z0 > 1 and abs(c) == 4: k = (piso, e, c * 1.000025)
        cl[(e, c)] = next(v for q, v in MUROS.items() if len(q) == 3 and q[:2] == k[:2] and abs(q[2] - k[2]) < 2e-5)
    forro(tapiz, x0, x1, z0, z1, cl)
    if losa: b(piso_mat, (x0 + x1) / 2, -LOSA, (z0 + z1) / 2, x1 - x0, LOSA, z1 - z0)
    if losa or piso == 0: d('yeso', (x0 + x1) / 2, ALTO - .02, (z0 + z1) / 2, x1 - x0 - .3, .02, z1 - z0 - .3) if id != 'escalera' else None
    zona(id, nombre, piso, x0, x1, z0, z1)
def zona(id, nombre, piso, x0, x1, z0, z1, outside=False):
    y0, y1 = ((-1, 12) if outside else ((-.3, 3.35), (3.35, 6.8))[piso])
    Z.append(dict(id=id, nombre=nombre, pos=r3(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)), size=r3((x1 - x0, y1 - y0, z1 - z0)), outside=outside))
cuarto('vestibulo', 'Vestíbulo', 0, -4, 4, -10, -1, 'tapiz_vino', 'mosaico')
cuarto('biblioteca', 'Biblioteca', 0, -13, -4, -10, -1, 'tapiz_verde', 'duela')
cuarto('comedor', 'Comedor', 0, 4, 13, -10, -1, 'tapiz_ocre', 'duela')
cuarto('pasillo', 'Pasillo principal', 0, -13, 13, -1, 1.5, 'tapiz_vino', 'duela2')
cuarto('musica', 'Salón de música', 0, -13, -4, 1.5, 10, 'tapiz_azul', 'duela')
cuarto('escalera', 'Escalera', 0, -4, 4, 1.5, 10, 'tapiz_vino', 'mosaico')
cuarto('cocina', 'Cocina', 0, 4, 13, 1.5, 10, 'tapiz_gris', 'mosaico')
cuarto('dormitorio', 'Dormitorio principal', 1, -13, -4, -10, -1, 'tapiz_lila', 'duela')
cuarto('despacho', 'Despacho', 1, -4, 4, -10, -1, 'tapiz_verde', 'duela2')
cuarto('juegos', 'Cuarto de juegos', 1, 4, 13, -10, -1, 'tapiz_ocre', 'duela')
cuarto('pasillo_alto', 'Pasillo superior', 1, -13, 13, -1, 1.5, 'tapiz_vino', 'duela2')
cuarto('huespedes', 'Cuarto de huéspedes', 1, -13, -4, 1.5, 10, 'tapiz_azul', 'duela')
cuarto('galeria', 'Galería', 1, -4, 4, 1.5, 10, 'tapiz_vino', 'duela2', losa=False)
cuarto('taller', 'Taller de relojes', 1, 4, 13, 1.5, 10, 'tapiz_gris', 'duela')
zona('jardin', 'Jardín', 0, -20, 20, -25, 15, True)

# galería: piso con el hueco de la escalera, y techo
F = PISO2
for x0, x1, z0, z1 in ((-4, 1.45, 1.5, 10), (1.45, 4, 1.5, 1.94), (1.45, 4, 8.5, 10)):
    b('duela2', (x0 + x1) / 2, -LOSA, (z0 + z1) / 2, x1 - x0, LOSA, z1 - z0)
    d('yeso', (x0 + x1) / 2, -LOSA - .02, (z0 + z1) / 2, x1 - x0, .02, z1 - z0)
d('yeso', 0, ALTO - .02, 5.75, 7.7, .02, 8.2)
def baranda(x0, z0, x1, z1):
    w, l = abs(x1 - x0), abs(z1 - z0); cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
    B.append(dict(mat='madera', shape='box', pos=r3((cx, F + .98, cz)), size=r3((max(w, .12), .1, max(l, .12))), rot=[0, 0, 0], radius=.03, solid=False))
    n = max(2, round(max(w, l) / .38))
    for i in range(n + 1): d('madera2', x0 + (x1 - x0) * i / n, 0, z0 + (z1 - z0) * i / n, .06, .94, .06)
    # cuerpo de la colisión: un tablero bajo visible y la baranda completa
    b('madera', cx, 0, cz, max(w, .07), .12, max(l, .07)); BARRERAS.append((cx, cz, max(w, .1), max(l, .1)))
BARRERAS = []
baranda(1.4, 1.94, 1.4, 8.45); baranda(1.4, 8.45, 3.8, 8.45)
F = 0
for i in range(1, 14):  # escalera: 14 subidas de 25 cm
    z = 7.4 - .42 * (i - .5)
    b('madera', 2.65, 0, z, 2.4, .25 * i - .05, .42); b('duela', 2.65, .25 * i - .05, z, 2.44, .05, .46)
    d('madera2', 1.5, .25 * i, z, .06, .9, .06)
import math
ang = math.degrees(math.atan2(.25, .42)); d('madera', 1.5, 2.6, 4.67, .1, .1, 6.4, r=.03, rot=(ang, 0, 0))
d('alfombra', 2.65, 0, 8.4, 1.8, .02, 1.6)

# techo de la casa
F = 7.0
b('techo', -6.6, -LOSA, 0, 13.4, LOSA, 20.6); b('techo', 6.6, -LOSA, 0, 13.4, LOSA, 20.6)
for w, h, l, y in ((27.4, .35, 21.6, 0), (23.5, 1.1, 17.5, .35), (18.5, 1.1, 12.5, 1.45), (12.5, 1, 7, 2.55)):
    d('techo', 0, y, 0, w, h, l, r=.06); d('remate', 0, y + h - .06, 0, w + .2, .12, l + .2, r=.04)
for x in (-8.5, 9): d('fachada', x, 1, 3, 1.3, 4, 1.1); d('remate', x, 5, 3, 1.6, .2, 1.4)
for x in (-6, 0, 6):  # buhardillas
    d('fachada', x, .35, -8.6, 2, 1.7, 1.6); d('ventana', x, .75, -9.43, 1, .9, .06); d('techo', x, 2.05, -8.6, 2.5, .2, 2)

# ---------- objetos ----------
def item(**k):
    base = dict(id='', type='', prompt='', promptAlt='', pos=[0, 0, 0], size=[.1, .1, .1], mat='laton', openYaw=0, light='', yaw=0, zone='', inside=[0, 0, 0], text='', seconds=0)
    base.update(k); base['pos'] = r3(base['pos']); base['inside'] = r3(base['inside']); I.append(base)
def puerta(id, piso, eje, c, p, w, gira, m='madera', abre='Abrir puerta', cierra='Cerrar puerta'):
    y = PISO2 * piso + 1.18
    pos = (p - w / 2 + .06, y, c) if eje == 'x' else (c, y, p - w / 2 + .06)
    item(id=id, type='door', prompt=abre, promptAlt=cierra, pos=pos, size=[round(w - .12, 3), 2.24, .1], mat=m, openYaw=gira, yaw=0 if eje == 'x' else -90)
puerta('entrada', 0, 'x', -10, 0, 1.6, -105)
puerta('p_librero', 0, 'z', -4, -7, 1.2, -100, 'madera2', 'Mover librero', 'Cerrar librero')
puerta('p_biblioteca', 0, 'x', -1, -10, 1.4, 105); puerta('p_comedor', 0, 'z', 4, -5, 1.4, 105); puerta('p_comedor2', 0, 'x', -1, 8.5, 1.4, 105)
puerta('p_musica', 0, 'x', 1.5, -6.5, 1.4, -105); puerta('p_musica2', 0, 'z', -4, 7.5, 1.4, -105)
puerta('p_cocina', 0, 'x', 1.5, 7, 1.4, -105); puerta('p_cocina2', 0, 'z', 4, 8.9, 1.2, 105); puerta('p_trasera', 0, 'x', 10, 8.5, 1.4, -105)
puerta('p_dormitorio', 1, 'x', -1, -7, 1.4, 105); puerta('p_dormitorio2', 1, 'z', -4, -5.5, 1.4, -105)
puerta('p_despacho', 1, 'x', -1, 1.5, 1.4, 105); puerta('p_juegos', 1, 'x', -1, 7.5, 1.4, 105); puerta('p_juegos2', 1, 'z', 4, -5.5, 1.4, 105)
puerta('p_huespedes', 1, 'x', 1.5, -8.5, 1.4, -105); puerta('p_huespedes2', 1, 'z', -4, 6, 1.4, -105)
puerta('p_taller', 1, 'x', 1.5, 9, 1.4, -105); puerta('p_taller2', 1, 'z', 4, 9.15, 1.2, 105)

def luz(id, x, y, z, on=True, r=8.5, i=6, color='FFC98A', flicker=False):
    L.append(dict(id=id, pos=r3((x, F + y, z)), color=color, range=r, intensity=i, on=on, flicker=flicker))
def lampara(zona_, x, z, sw, on=True, flicker=False, i=6, r=8.5):
    """Lámpara de techo y su interruptor: sw = (x, z, giro)."""
    luz(zona_, x, 2.45, z, on, r, i, flicker=flicker)
    cyl('laton', x, 2.95, z, .03, .25); cyl('laton', x, 2.86, z, .3, .08, .12); d('foco_apagable' if sw else 'foco', x, 2.66, z, .2, .2, .2, r=.09)
    if sw: item(id='luz_' + zona_, type='lamp', prompt='Encender luz', promptAlt='Apagar luz', pos=(sw[0], F + 1.35, sw[1]), size=[.16, .24, .06], mat='interruptor', light=zona_, yaw=sw[2], zone=zona_)
def esconder(id, zona_, texto, pos, inside, yaw, size=(.06, .3, .06)):
    item(id='esc_' + id, type='hide', prompt='Ocultarse', text=texto, promptAlt='Salir', pos=(pos[0], F + pos[1], pos[2]), size=list(size), inside=(inside[0], F + .05, inside[1]), yaw=yaw, zone=zona_)
def investigar(id, zona_, pos, texto, size=(.3, .04, .22), m='hueso', seconds=2.2, yaw=0):
    item(id='inv_' + id, type='inspect', prompt='Investigar', promptAlt='Leer de nuevo', pos=(pos[0], F + pos[1], pos[2]), size=list(size), mat=m, text=texto, seconds=seconds, zone=zona_, yaw=yaw)

def mesa(x, z, w, l, h=.78, m='madera2', pata='madera', solid=True):
    b(m, x, h - .08, z, w, .08, l, r=.02, solid=solid)
    for i in (-1, 1):
        for j in (-1, 1): d(pata, x + i * (w / 2 - .1), 0, z + j * (l / 2 - .1), .09, h - .08, .09)
    if solid: BAJO.append((x, z, w - .1, l - .1, h - .1))
BAJO = []
def silla(x, z, g=0, m='madera', cojin='alfombra', caida=False):
    s, c = math.sin(math.radians(g)), math.cos(math.radians(g))
    if caida: d(m, x, .02, z, .45, .06, .5, rot=(0, g, 0)); d(m, x + .3 * s, .02, z + .3 * c, .45, .5, .06, rot=(0, g, 0)); return
    d(cojin, x, .42, z, .46, .08, .46, r=.02, rot=(0, g, 0)); d(m, x - .21 * s, .5, z - .21 * c, .46, .6, .06, r=.02, rot=(0, g, 0))
    for i in (-.18, .18):
        for j in (-.18, .18): d(m, x + i * c + j * s, 0, z - i * s + j * c, .05, .42, .05)
def armario(x, z, g, w=1.3, p=.85, h=2.15, m='madera2'):
    """Mueble hueco a la vista; g es hacia dónde miran sus puertas (0 norte, 90 este, 180 sur, -90 oeste)."""
    wx, wz = (w, p) if g in (0, 180) else (p, w); s, c = round(math.sin(math.radians(g))), round(math.cos(math.radians(g)))
    b(m, x, 0, z, wx, h, wz, r=.03); d('madera', x, h, z, wx + .12, .1, wz + .12, r=.03); d('madera', x, 0, z, wx + .08, .12, wz + .08)
    fx, fz = x + s * (p / 2 + .012), z + c * (p / 2 + .012)
    for k in (-1, 1): d('madera', fx + c * k * w / 4, .25, fz + s * k * w / 4, *( (w / 2 - .12, h - .45, .03) if c else (.03, h - .45, w / 2 - .12) ), r=.0)
    return (x + s * (p / 2 + .06), 1.1, z + c * (p / 2 + .06))
LIBROS = ['rojo', 'verde', 'mostaza', 'azul', 'hueso', 'cortina']
def librero(x, z, g, w=2, h=2.3, p=.42, doble=False):
    wx, wz = (w, p) if g in (0, 180) else (p, w); s, c = round(math.sin(math.radians(g))), round(math.cos(math.radians(g)))
    b('madera', x, 0, z, wx, h, wz, r=.02)
    for lado_ in ((1, -1) if doble else (1,)):
        for y in (.18, .68, 1.18, 1.68):
            t = -w / 2 + .12
            while t < w / 2 - .25:
                q = random.uniform(.14, .34)
                if random.random() < .82:
                    hh = random.uniform(.26, .38); o = p / 2 + .015
                    d(random.choice(LIBROS), x + s * o * lado_ + c * (t + q / 2), y, z + c * o * lado_ + s * (t + q / 2), *((q - .02, hh, .06) if c else (.06, hh, q - .02)))
                t += q
            d('madera2', x + s * (p / 2 + .02) * lado_, y - .05, z + c * (p / 2 + .02) * lado_, *((w - .06, .05, .1) if c else (.1, .05, w - .06)))
def cuadro(x, y, z, g, w=.9, h=1.1, m='azul'):
    s = g in (0, 180); d('laton', x, y, z, *((w, h, .05) if s else (.05, h, w)), r=0)
    o = {0: (0, .02), 180: (0, -.02), 90: (.02, 0), -90: (-.02, 0)}[g]
    d(m, x + o[0], y + .08, z + o[1], *((w - .16, h - .16, .05) if s else (.05, h - .16, w - .16)))
def cortina(x, z, w=.35, eje='x', h=2.75):
    for k in range(3): d('cortina', x + (k - 1) * w / 3 if eje == 'x' else x, .12, z if eje == 'x' else z + (k - 1) * w / 3, *((w / 3 + .02, h, .12 + .05 * (k % 2)) if eje == 'x' else (.12 + .05 * (k % 2), h, w / 3 + .02)), r=.03)
def cama(x, z, g, w=1.7, l=2.2, colcha='alfombra2'):
    """g: hacia dónde apuntan los pies de la cama (90 este, 180 sur)."""
    e = g == 90; wx, wz = (l, w) if e else (w, l); s = 1 if e else 0; c = 0 if e else -1
    b('madera', x, .28, z, wx, .16, wz, r=.02); b('sabana', x, .44, z, wx - .08, .2, wz - .08, r=.06)
    d(colcha, x + s * .3, .47, z + c * .3, *((l - .7, .2, w + .02) if e else (w + .02, .2, l - .7)), r=.05)
    b('madera', x - s * (l / 2 + .05), 0, z - c * (l / 2 + .05), *((.1, 1.2, w + .1) if e else (w + .1, 1.2, .1)), r=.03)
    for k in (-1, 1):
        d('sabana', x - s * (l / 2 - .35) + (0 if e else k * w / 4), .6, z - c * (l / 2 - .35) + (k * w / 4 if e else 0), *((.42, .14, .65) if e else (.65, .14, .42)), r=.06)
        d('madera', x + s * (l / 2 - .08) + (0 if e else k * (w / 2 - .08)), 0, z + c * (l / 2 - .08) + (k * (w / 2 - .08) if e else 0), .1, .3, .1)
def alfombra(x, z, w, l, m='alfombra', orilla='mostaza'): d(orilla, x, 0, z, w, .012, l); d(m, x, .004, z, w - .24, .016, l - .24)

# --- planta baja ---
F = 0
alfombra(0, -5.6, 2.4, 6.4); lampara('vestibulo', 0, -5.5, (1.3, -9.79, 0))
for k in range(6):  # candil
    a = k * math.pi / 3; d('laton', .28 * math.sin(a) * 1.6, 2.72, -5.5 + .28 * math.cos(a) * 1.6, .05, .05, .05); d('foco', .45 * math.sin(a), 2.77, -5.5 + .45 * math.cos(a), .07, .12, .07, r=.03)
esconder('vestibulo', 'vestibulo', 'Ropero', armario(-3.38, -3.4, 90), (-3.38, -3.4), 90)
b('madera', 3.5, 0, -2, .6, 2.35, .7, r=.03); d('hueso', 3.18, 1.7, -2, .04, .42, .42, r=.0); d('laton', 3.18, .5, -2, .03, .8, .3)
mesa(3.4, -7.8, .6, 1.5, .85); cyl('azul', 3.4, .85, -7.8, .12, .4, .07); d('hoja2', 3.4, 1.2, -7.8, .3, .3, .3, r=.12)
cuadro(-3.79, 1.3, -5.1, 90, m='verde'); cuadro(3.79, 1.3, -7.8, -90, m='alfombra2'); d('madera', -3.4, 0, -9.3, .35, .7, .35, r=.02); d('acero', -3.35, .4, -9.3, .05, .8, .05, rot=(8, 0, 6))
# disfraz del librero secreto, del lado del vestíbulo solo se nota una moldura
cuadro(-3.79, 1.35, -8.6, 90, .7, .9, 'rojo')

lampara('biblioteca', -8.5, -6, (-8.95, -1.21, 180)); alfombra(-8.5, -6.6, 4.4, 3.4, 'tapiz_verde')
for x in (-7.9, -5.7): librero(x, -1.42, 180)
librero(-8.2, -3.7, 0, 3, 2.2, .5, True); librero(-4.42, -4.4, -90, 2.6)
mesa(-8.5, -6.8, 2.2, 1.1); silla(-9, -7.7, 0); silla(-7.8, -5.95, 180); cyl('laton', -7.7, .78, -6.8, .09, .3, .03); d('foco', -7.7, 1.05, -6.8, .16, .14, .16, r=.06)
for y, m, g in ((.78, 'rojo', 10), (.84, 'azul', -8), (.9, 'hueso', 22)): d(m, -9.3, y, -7, .34, .06, .24, rot=(0, g, 0))
investigar('diario', 'biblioteca', (-8.5, .82, -6.5), 'Un diario abierto. La última línea dice: "Alguien movió el librero anoche. Yo no fui".')
esconder('biblioteca', 'biblioteca', 'Armario', armario(-12.38, -8.4, 90), (-12.38, -8.4), 90)
b('madera2', -12.3, 0, -2.6, .5, 1.05, .6, r=.02); d('madera', -12.25, 1.02, -2.6, .55, .05, .7, rot=(0, 0, -18))
investigar('atril', 'biblioteca', (-12.2, 1.12, -2.6), 'Un plano de la casa. Alguien marcó con lápiz el hueco debajo de la escalera.', (.4, .03, .3))
for x in (-7.35, -5.65): cortina(x, -9.72)
b('cortina', -5, 0, -8.9, .9, .5, .9, r=.12); b('cortina', -4.75, .3, -9.0, .3, .75, .95, r=.1)  # sillón
for x, z, g in ((-10.6, -4.7, 30), (-6.3, -8.7, -20), (-10.9, -9.2, 70)): d(random.choice(LIBROS), x, 0, z, .3, .05, .22, rot=(0, g, 0))

lampara('comedor', 8.5, -5.5, (4.21, -6.15, 90)); alfombra(8.4, -5.5, 6, 3.4)
mesa(8.4, -5.5, 4.4, 1.4)
for x in (7, 8.4, 9.8): silla(x, -4.45, 180); silla(x, -6.55, 0) if x != 9.8 else silla(9.9, -7.6, 60, caida=True)
for x in (7.2, 8.5, 9.8):
    for z in (-5.95, -5.05): cyl('hueso', x, .78, z, .14, .02)
for x in (7.8, 9.1): cyl('laton', x, .78, -5.5, .05, .22, .03); d('hueso', x, 1, -5.5, .05, .16, .05)
investigar('invitacion', 'comedor', (6.55, .82, -5.5), 'Una invitación sin firma: "Cena a las nueve. Vengan todos, menos el relojero".')
esconder('comedor', 'comedor', 'Bajo la mesa', (8.4, .62, -4.86), (8.4, -5.5), 0, (.3, .05, .05))
b('piedra', 12.45, 0, -6.6, .8, 1.5, .5, r=.03); b('piedra', 12.45, 0, -4.4, .8, 1.5, .5, r=.03); b('piedra', 12.4, 1.5, -5.5, .95, .3, 2.9, r=.03); b('fachada', 12.6, 1.8, -5.5, .5, 1.4, 1.9); b('negro', 12.75, 0, -5.5, .2, 1.5, 1.7)
for z, g in ((-5.75, 12), (-5.3, -14)): d('corteza', 12.35, .02, z, .55, .13, .13, rot=(0, g, 0))
d('brasa', 12.45, .02, -5.5, .3, .05, .5); luz('chimenea', 12, .7, -5.5, True, 5, 3, 'FF8A4A', True)
investigar('cenizas', 'comedor', (12.05, .05, -5.5), 'Entre las cenizas hay un trozo de carta: "...nos vemos en el taller a medianoche".', (.26, .02, .2))
b('madera', 8.5, 0, -9.52, 2, .95, .55, r=.02); d('laton', 8.1, .95, -9.55, .3, .22, .2, r=.05); cyl('metal', 8.9, .95, -9.55, .16, .1, .2)
b('madera2', 5, 0, -9.3, .8, 1.9, .7, r=.02); d('ventana', 5, .8, -8.94, .64, .95, .03)
cuadro(6.6, 1.3, -1.21, 180, 1.2, .9, 'verde'); cuadro(11, 1.3, -1.21, 180, 1, 1.2, 'azul')
for x in (5.65, 7.35): cortina(x, -9.72)

lampara('pasillo', -7.5, .25, None, r=9, flicker=True); luz('pasillo2', 7.5, 2.45, .25, True, 9, 6); cyl('laton', 7.5, 2.86, .25, .3, .08, .12); cyl('laton', 7.5, 2.95, .25, .03, .25); d('foco', 7.5, 2.66, .25, .2, .2, .2, r=.09)
for x in (-8.6, 0, 8.6): alfombra(x, .25, 8.3, 1.2)
for x, m in ((-4.6, 'rojo'), (-2.6, 'azul'), (3.4, 'verde'), (5.6, 'mostaza'), (11.2, 'alfombra2')): cuadro(x, 1.35, -.79, 0, .7, .9, m)
for x, m in ((-10.6, 'mostaza'), (-9, 'verde'), (2.4, 'rojo'), (9.6, 'azul')): cuadro(x, 1.35, 1.29, 180, .7, .9, m)
b('madera', -12.5, 0, .25, .45, .8, 1.1, r=.02); cyl('rojo', -12.5, .8, .25, .1, .35, .06); b('madera', 12.5, 0, .25, .45, .8, 1.1, r=.02); cyl('verde', 12.5, .8, .25, .12, .3, .08)

lampara('musica', -8.5, 5.8, (-7.55, 1.71, 0), on=False); alfombra(-9.2, 6, 4.6, 3.8, 'alfombra2')
b('negro', -9.8, .62, 6.2, 1.5, .38, 2.1, r=.05); d('negro', -10.1, 1, 6.5, 1.1, .05, 1.5, rot=(0, 0, 0)); b('negro', -8.95, .6, 6.0, .4, .12, 1.4); d('hueso', -8.93, .72, 6.0, .26, .03, 1.3)
for i in range(9): d('negro', -9.0, .75, 5.44 + i * .14, .14, .02, .05)
for x, z in ((-9.2, 5.3), (-9.2, 7.1), (-10.4, 6.2)): cyl('negro', x, 0, z, .07, .62, .09)
b('cortina', -8.15, 0, 6.0, .45, .48, .9, r=.04)
investigar('partitura', 'musica', (-9.35, 1.03, 6.0), 'La partitura está al revés. En el margen hay una hora escrita: 11:55.', (.04, .3, .4))
esconder('musica', 'musica', 'Estuche', armario(-12.4, 9.0, 90, 1.1, .8, 2.1, 'negro'), (-12.4, 9.0), 90)
for x, z, g in ((-6.2, 4.2, 200), (-5.3, 5, 230), (-5.2, 3.3, 215)): silla(x, z, g, cojin='azul')
b('sabana', -11.9, 0, 3, 1.4, 1, 1.2, r=.12); cyl('madera2', -6.2, 0, 8.9, .3, 1.15, .22); cyl('laton', -5.6, .02, 9.2, .32, .06, .02); cuadro(-12.79, 1.3, 7.6, 90, m='mostaza'); cortina(-9.65, 9.72); cortina(-11.35, 9.72)

lampara('escalera', -1.6, 5.6, (.35, 1.71, 0)); d('madera', 1.42, .1, 2.85, .05, 1.75, 1); d('laton', 1.38, .95, 3.2, .05, .08, .08)
esconder('escalera', 'escalera', 'Hueco bajo la escalera', (1.36, .95, 2.85), (2.65, 2.7), -90)
b('piedra', -3.3, 0, 9.2, .6, 1.1, .6, r=.03); d('hueso', -3.3, 1.1, 9.2, .3, .25, .3, r=.05); d('hueso', -3.3, 1.35, 9.2, .28, .34, .3, r=.13)
b('madera', -3.55, 0, 4, .5, .45, 1.8, r=.03); d('alfombra', -3.55, .45, 4, .5, .08, 1.8, r=.03); cuadro(-3.79, 1.4, 4, 90, 1.3, 1, 'alfombra2')
cyl('piedra', .9, 0, 9.4, .22, .45, .28); d('hoja2', .9, .42, 9.4, .6, .75, .6, r=.2)

lampara('cocina', 8.5, 5.6, (5.95, 1.71, 0)); mesa(8.3, 5.6, 2.3, 1.2, .92, 'metal'); d('madera2', 8.3, .2, 5.6, 2.1, .05, 1)
b('madera2', 12.45, 0, 5, .75, .9, 6.4, r=.02); b('piedra', 12.43, .9, 5, .82, .06, 6.5); d('metal', 12.45, .97, 5.75, .5, .02, .9); cyl('metal', 12.7, .96, 5.75, .03, .35)
for z in (2.4, 3.2, 4, 4.8, 6.6, 7.4): d('madera', 12.06, .15, z, .03, .6, .66)
b('acero', 12.4, 0, 9.05, .85, 1, .95, r=.03); cyl('negro', 12.3, 1, 8.85, .13, .02); cyl('negro', 12.3, 1, 9.25, .13, .02); cyl('metal', 12.3, 1.02, 9.25, .17, .2); b('acero', 12.6, 1.95, 9.05, .55, .5, .95, r=.03)
b('madera', 12.68, 1.7, 3, .32, .7, 2, r=.02, solid=False)
for x, m in ((7.6, 'hueso'), (7.95, 'hueso'), (8.6, 'azul'), (9, 'hueso')): cyl(m, x, .92, 5.35, .06, .1, .07)
investigar('tazas', 'cocina', (8.3, .96, 5.95), 'Cuatro tazas servidas y una limpia. Uno de los invitados no quiso beber el té.')
esconder('cocina', 'cocina', 'Alacena', armario(4.62, 4.6, 90, 1.3, .85, 2.15, 'madera'), (4.62, 4.6), 90)
b('madera2', 4.9, 0, 6.7, .7, .7, .7, r=.02); cyl('corteza', 5, 0, 2.5, .35, .85, .3, solid=True)
for i in range(5): cyl('metal', 7.5 + i * .4, 1.95 - .05 * (i % 2), 5.6, .11 + .02 * (i % 3), .12); d('acero', 7.5 + i * .4, 2.05, 5.6, .02, .3, .02)
d('acero', 8.3, 2.32, 5.6, 2, .04, .04)

# --- planta alta ---
F = PISO2
lampara('dormitorio', -8.5, -5.5, (-6.0, -1.21, 180), flicker=True); alfombra(-9.6, -5.4, 4.6, 3.6, 'tapiz_lila')
cama(-11.55, -5.3, 90, 1.9, 2.3, 'cortina')
for z in (-3.7, -6.9): b('madera', -12.5, 0, z, .55, .6, .55, r=.02)
cyl('laton', -12.5, .6, -3.7, .07, .25, .03); d('sabana', -12.5, .82, -3.7, .26, .22, .26, r=.05)
esconder('cama', 'dormitorio', 'Bajo la cama', (-11.2, .36, -4.32), (-11.5, -5.3), 90, (.3, .05, .05))
esconder('ropero', 'dormitorio', 'Ropero', armario(-9.6, -1.65, 180, 1.6), (-9.6, -1.65), 180)
b('madera2', -8.5, 0, -9.5, 1.5, .8, .55, r=.02); d('laton', -8.5, .85, -9.74, .9, 1.1, .05, r=.0); d('ventana', -8.5, .92, -9.72, .76, .96, .05); silla(-8.5, -8.6, 180)
investigar('joyero', 'dormitorio', (-8.2, .86, -9.45), 'El joyero está intacto. Quien entró no buscaba dinero.', (.32, .12, .22), 'rojo')
b('sabana', -5.2, 0, -8.8, 1.3, .9, 1, r=.12); cuadro(-4.21, 1.3, -2.9, -90, m='verde'); cortina(-11.35, -9.72); cortina(-9.65, -9.72)

lampara('despacho', 0, -5.8, (2.55, -1.21, 180)); alfombra(0, -6.6, 4, 3.2)
b('madera', 0, .7, -7.2, 2.2, .08, 1.1, r=.02); b('madera', -.8, 0, -7.2, .5, .7, 1, r=.02); b('madera', .8, 0, -7.2, .5, .7, 1, r=.02); d('madera2', 0, .1, -6.72, 1.1, .6, .04)
d('verde', 0, .78, -7.2, .9, .012, .6); cyl('laton', .85, .78, -7.4, .09, .28, .03); d('foco', .85, 1.04, -7.4, .24, .12, .14, r=.04); b('cortina', 0, 0, -8.3, .6, .5, .6, r=.05); b('cortina', 0, .5, -8.55, .6, .7, .14, r=.05)
investigar('contrato', 'despacho', (-.1, .82, -6.95), 'Un contrato de venta de la mansión. La firma no coincide con la del dueño.')
b('acero', -3.4, 0, -9.3, .8, 1, .8, r=.04); cyl('laton', -3.4, .42, -8.86, .12, .06, rot=(90, 0, 0)); d('metal', -3.4, .1, -8.89, .64, .8, .02)
investigar('caja', 'despacho', (-3.4, 1.04, -9.2), 'La caja fuerte sigue cerrada, pero hay grasa de reloj en la perilla.', (.3, .03, .2))
librero(-3.75, -2.6, 90, 2.2); librero(3.75, -2.6, -90, 2.2)
for k in range(3): b('metal', 3.5, k * .42, -9.3, .65, .41, .6, r=.01); d('laton', 3.5, k * .42 + .2, -8.99, .18, .04, .03)
for x in (1.3, 1.68, 2.06, 2.44): d('cortina', x, .05, -9.42, .4, 2.75, .14, r=.05)
BARRERAS2 = [(1.87, -9.42)]
esconder('cortina', 'despacho', 'Tras la cortina', (1.87, 1.0, -9.3), (1.87, -9.5), 0, (.05, .3, .05))
d('hueso', -1.2, 1.2, -1.21, 1.5, 1, .03); d('rojo', -1.5, 1.7, -1.24, .08, .08, .03); d('azul', -.8, 1.5, -1.24, .08, .08, .03)

lampara('juegos', 8.5, -5.5, (8.5, -1.21, 180), on=False); alfombra(8.5, -5.6, 4, 4, 'alfombra2', 'rojo')
esconder('baul', 'juegos', 'Baúl', (11.55, .55, -8.9), (12.2, -8.9), -90)
b('rojo', 12.2, 0, -8.9, 1.1, .75, 1.6, r=.04); d('mostaza', 12.2, .75, -8.9, 1.16, .18, 1.66, r=.07)
for z in (-9.4, -8.4): d('laton', 12.2, 0, z, 1.18, .94, .07)
d('madera2', 7, .45, -7.6, .35, .4, .9, r=.12); d('madera2', 7, .75, -7.05, .22, .5, .28, r=.08); d('madera2', 7, 1.1, -6.92, .2, .22, .42, r=.07)
for x in (6.83, 7.17):
    d('rojo', x, .02, -7.6, .06, .07, 1.3)
    for z in (-7.95, -7.25): d('madera2', x, .05, z, .07, .45, .07)
for x, y, z, m, g in ((9.2, 0, -4.5, 'rojo', 12), (9.55, 0, -4.4, 'azul', 40), (9.35, .3, -4.45, 'mostaza', 25), (10, 0, -5.2, 'verde', 5), (6.2, 0, -3.3, 'azul', 60)): d(m, x, y, z, .3, .3, .3, r=.02, rot=(0, g, 0))
b('hueso', 5, 0, -8.8, 1.1, 1.1, .7, r=.02); d('rojo', 5, 1.1, -8.8, 1.2, .14, .8); d('rojo', 5, 1.24, -8.8, .8, .2, .6)
for x in (4.7, 5.3):
    for y in (.2, .68): d('ventana', x, y, -8.44, .26, .28, .03)
b('madera', 12.4, 0, -2.6, .7, .9, 1.6, r=.02); d('verde', 12.4, .9, -2.9, .3, .3, .3, r=.13); d('mostaza', 12.4, .9, -2.2, .25, .35, .25, r=.1)
for k, m in enumerate(('rojo', 'mostaza', 'verde', 'azul')): cyl(m, 11.2, k * .14, -4.6, .28 - k * .05, .14)

luz('pasillo_alto', -7.5, 2.45, .25, True, 9, 5.5); luz('pasillo_alto2', 7.5, 2.45, .25, True, 9, 5.5, flicker=True)
for x in (-7.5, 7.5): cyl('laton', x, 2.86, .25, .3, .08, .12); cyl('laton', x, 2.95, .25, .03, .25); d('foco', x, 2.66, .25, .2, .2, .2, r=.09)
for x in (-8.6, 0, 8.6): alfombra(x, .25, 8.3, 1.2, 'tapiz_lila')
for x, m in ((-10.6, 'azul'), (-3, 'mostaza'), (4.6, 'rojo'), (10.4, 'verde')): cuadro(x, 1.35, -.79, 0, .7, .9, m)
b('sabana', -12.45, 0, .25, .7, 1.1, .9, r=.12); b('madera', 12.5, 0, .25, .45, .8, 1.1, r=.02); cyl('azul', 12.5, .8, .25, .12, .3, .08)

lampara('huespedes', -8.5, 5.8, (-7.55, 1.71, 0)); cama(-11.2, 8.5, 180, 1.3, 2.1, 'verde'); cama(-8.6, 8.5, 180, 1.3, 2.1, 'mostaza'); b('madera', -9.9, 0, 9.4, .6, .6, .5, r=.02)
esconder('huespedes', 'huespedes', 'Ropero', armario(-12.38, 3, 90), (-12.38, 3), 90); alfombra(-8.4, 5, 3.4, 2, 'alfombra2')
b('madera2', -5, 0, 9, .9, .75, .9, r=.03); d('corteza', -5, .75, 9, .7, .22, .45, r=.03); b('sabana', -5.1, 0, 2.9, 1.2, .8, 1, r=.12); cuadro(-4.21, 1.3, 3.9, -90, m='rojo')

cuadro(-3.79, 1.2, 3.4, 90, 1.2, 1.4, 'verde'); cuadro(-3.79, 1.2, 8.4, 90, 1.2, 1.4, 'azul'); b('madera', -1.2, 0, 5.6, .6, .45, 2.2, r=.03); d('alfombra', -1.2, .45, 5.6, .6, .08, 2.2, r=.03)
b('piedra', -3.4, 0, 9.35, .55, 1, .55, r=.03); d('laton', -3.4, 1, 9.35, .25, .5, .25, r=.08); luz('galeria', -1.3, 2.45, 5.6, True, 8.5, 5.5); cyl('laton', -1.3, 2.86, 5.6, .3, .08, .12); d('foco', -1.3, 2.66, 5.6, .2, .2, .2, r=.09)

lampara('taller', 8.5, 5.6, (10.05, 1.71, 0)); b('madera2', 12.35, .82, 6, .95, .1, 4, r=.02); b('madera', 12.35, 0, 4.3, .8, .82, .4); b('madera', 12.35, 0, 7.7, .8, .82, .4); d('madera', 12.7, .1, 6, .1, .6, 3)
def engrane(x, y, z, r, m='laton', eje='x'):
    rot = (0, 0, 90) if eje == 'x' else (90, 0, 0); cyl(m, x, y - .04, z, r, .08, rot=rot); cyl('acero', x, y - .06, z, r * .25, .12, rot=rot)
    for k in range(10):
        a = k * math.pi / 5; u, v = math.cos(a) * r, math.sin(a) * r
        if eje == 'x': d(m, x, y + v - .05, z + u, .07, .1, .1, rot=(-k * 36, 0, 0))
        else: d(m, x + u, y + v - .05, z, .1, .1, .07, rot=(0, 0, k * 36))
engrane(4.27, 1.7, 4, .55); engrane(4.27, 2.2, 4.78, .32, 'metal'); engrane(4.27, 1.3, 4.85, .28, 'rojo')
for z, r in ((4.9, .16), (6.7, .22), (7.3, .12)): cyl('laton', 12.35, .92, z, r, .04); cyl('acero', 12.35, .96, z, r * .3, .05)
investigar('engrane', 'taller', (12.1, .96, 5.8), 'Falta un engrane. Su forma coincide con la marca que hay en la caja fuerte.', (.28, .04, .28), 'laton')
b('madera', 6.2, 0, 9.4, 2.2, 2, .6, r=.02)
for i in range(4):
    for y in (.5, 1.15): d('hueso', 5.4 + i * .53, y, 9.08, .34, .34, .05, r=.0); d('negro', 5.4 + i * .53, y + .16, 9.05, .03, .14, .02); d('negro', 5.45 + i * .53, y + .16, 9.05, .11, .03, .02)
esconder('reloj', 'taller', 'Reloj', armario(12.35, 2.35, -90, 1.2, .9, 2.6, 'madera'), (12.35, 2.35), -90); cyl('hueso', 11.86, 1.83, 2.35, .4, .05, rot=(0, 0, 90)); d('negro', 11.82, 1.85, 2.35, .03, .3, .04); d('negro', 11.82, 1.84, 2.25, .03, .04, .22)
mesa(8.3, 5.6, 1.6, 1); cyl('laton', 8.6, .78, 5.6, .2, .05); silla(8.3, 6.5, 180)
investigar('nota', 'taller', (8.0, .82, 5.4), 'Una nota del relojero: "Todos los relojes de la casa mienten. Solo el del vestíbulo dice la verdad".')

# --- exterior ---
F = 0
for x in (-9.5, 9.5):
    for z in (-20.5, -13.5): b('cesped', x, -.5, z, 19, .5, 7)
    b('cesped', x, -.5, 12, 19, .5, 4)
for x in (-16, 16):
    for z in (-5, 5): b('cesped', x, -.5, z, 6, .5, 10)
for i in range(5): d('losa', 0, 0, -11.2 - i * 2.75, 2.2, .02, 2.6)
b('losa', 0, 0, -11, 4.4, .12, 1.7)
for x in (-1.9, 1.9): b('remate', x, .12, -11.6, .35, 2.9, .35, r=.04)
b('remate', 0, 3.02, -10.95, 4.8, .22, 1.9, r=.04); d('foco', 0, 2.8, -11, .24, .2, .24, r=.08); luz('porche', 0, 2.55, -11.2, True, 8, 6, flicker=True)
def barda(x, z, w, l): b('fachada', x, 0, z, w, 2.6, l); d('remate', x, 2.6, z, w + .16, .16, l + .16)
for x in (-9.5, 9.5): barda(x, 14.1, 19.4, .3)
for x in (-19.1, 19.1):
    for z in (-19, -9, 1, 9.5): barda(x, z, .3, 10 if z < 9 else 9)
for x in (-10.7, 10.7): barda(x, -24.1, 17, .3)
for x in (-2, 2): b('remate', x, 0, -24.1, .7, 3.2, .7, r=.05); d('piedra', x, 3.2, -24.1, .5, .5, .5, r=.2)
b('acero', 0, 0, -24.1, 3.4, .12, .12); b('acero', 0, 2.3, -24.1, 3.4, .1, .1)
for i in range(11): b('acero', -1.5 + i * .3, 0, -24.1, .05, 2.7, .05)
b('negro', 0, 0, -24.45, 3.6, 2.8, .1)
for x, z in ((-6, -17.5), (6, -17.5)):
    cyl('acero', x, 0, z, .09, 2.7, .06, solid=True); cyl('acero', x, 2.95, z, .22, .1, .05); d('foco_calle', x, 2.7, z, .24, .26, .24, r=.06); luz('farol%d' % (x > 0), x, 2.6, z, True, 10, 6, 'BFD6FF')
cyl('piedra', 0, 0, -17.6, 1.7, .5, solid=False); b('piedra', 0, 0, -17.6, 2.5, .5, 2.5, r=.05); cyl('agua', 0, .5, -17.6, 1.45, .02); cyl('piedra', 0, .5, -17.6, .25, .9, .18); cyl('piedra', 0, 1.4, -17.6, .2, .18, .7)
def arbol(x, z, h=4.2, g=0):
    cyl('corteza', x, 0, z, .24, h, .1, solid=True)
    for k, (y, a) in enumerate(((.55, 40), (.7, 165), (.82, 285))):
        q = math.radians(a + g); l = 1.5 - k * .25
        d('corteza', x + math.sin(q) * l * .38, h * y, z + math.cos(q) * l * .38, .1, l, .1, rot=(48, a + g, 0))
for q in ((-13, -19.5, 4.6, 0), (12.5, -20.5, 4.2, 70), (-15.8, -8, 4, 30), (16.2, -2, 4.4, 120), (-15.5, 11.8, 3.9, 200), (13.5, -13.6, 3.8, 15)): arbol(*q)
for x, z, w, l in ((-4.6, -11, 3.4, .8), (4.9, -11, 3.8, .8), (-10.5, -11, 4, .8), (10.8, -11, 4, .8), (-8.5, -15, .9, 4), (8.5, -15, .9, 4)): b('hoja', x, 0, z, w, .85, l, r=.12)
b('hoja2', -11.5, 0, -14.2, 2, 1.5, 1.6, r=.4); d('hoja', -12, .8, -14, 1.1, 1, 1, r=.35)
esconder('seto', 'jardin', 'Seto', (-10.44, .8, -14.2), (-11.5, -14.2), 90)
b('piedra', 10.5, 0, -17.5, 1.8, .45, .5, r=.03)
for x, z in ((-14.5, -14.5), (-16.5, -16), (15.5, -17)): b('piedra', x, 0, z, .7, 1, .25, r=.1)
b('madera', -9, 0, 12.9, 2, 2.1, 1.4, r=.02); d('techo', -9, 2.1, 12.8, 2.4, .14, 1.9, rot=(-8, 0, 0)); d('madera2', -9, .1, 12.17, .9, 1.8, .05)
esconder('lenera', 'jardin', 'Leñera', (-8.75, 1.0, 12.1), (-9, 12.9), 180)
for i in range(4):
    for k in range(4 - i): cyl('corteza', 3.4 + k * .3 + i * .15, i * .26 - .3, 12.9, .15, 1.0, rot=(90, 0, 0))
b('corteza', 3.85, 0, 12.9, 1.2, .5, 1, r=.1); b('piedra', 14.5, 0, 6, 1.3, .8, 1.3, r=.05); d('negro', 14.5, .79, 6, .9, .02, .9)

# Colisiones que no se dibujan: barandas, espacio bajo las mesas y la cortina.
def guardar():
    for q in B: q.setdefault('hidden', False)
    ocultos = [dict(mat='madera', shape='box', pos=r3((x, PISO2 + .5, z)), size=r3((w, 1.0, l)), rot=[0, 0, 0], radius=0, solid=True, hidden=True) for x, z, w, l in BARRERAS]
    for x, z, w, l in ((0, 14.1, 38.6, .3), (0, -24.1, 38.6, .3), (-19.1, -5, .3, 38.6), (19.1, -5, .3, 38.6)):  # nadie sale por arriba de la barda
        ocultos.append(dict(mat='fachada', shape='box', pos=r3((x, 5, z)), size=r3((w, 10, l)), rot=[0, 0, 0], radius=0, solid=True, hidden=True))
    for x, z, w, l, h in BAJO:
        y = min((0, PISO2), key=lambda f: min(abs(q['pos'][1] - f - h - .06) + abs(q['pos'][0] - x) + abs(q['pos'][2] - z) for q in B))
        ocultos.append(dict(mat='madera', shape='box', pos=r3((x, y + h / 2, z)), size=r3((w, h, l)), rot=[0, 0, 0], radius=0, solid=True, hidden=True))
    sp = [(-1.6, -21.5, 8), (1.6, -21.5, -8), (-3.4, -20.5, 15), (3.4, -20.5, -15), (0, -20.6, 0), (-5, -21.8, 20), (5, -21.8, -20), (-4.4, -14.2, 10), (4.4, -14.2, -10), (-2.6, -13.6, 5), (2.6, -13.6, -5), (0, -14.6, 0)]
    m = dict(id='mansion', nombre='Mansión abandonada', sky='141C30', ambient='4C5877', fogDensity=.017, moonColor='A9BEEA', moonIntensity=.55, moonAngles=[42, 28, 0],
             chunkSize=13, floorHeight=PISO2, metas='exploracion', materials=list(M.values()), blocks=B + ocultos, lights=L,
             spawns=[dict(pos=r3((x, .05, z)), yaw=y, outfit='') for x, z, y in sp], mannequins=[], interactables=I, zones=Z)
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/MysteryHunt/Resources/Mapas/mansion.json')
    j = lambda o: json.dumps(o, ensure_ascii=False, separators=(',', ':'))
    with open(out, 'w', encoding='utf-8') as f:
        f.write('{\n' + ',\n'.join(j(k) + ':' + ('[\n' + ',\n'.join(map(j, v)) + '\n]' if isinstance(v, list) and v and isinstance(v[0], dict) else j(v)) for k, v in m.items()) + '\n}\n')
    print(len(m['blocks']), 'bloques,', len(L), 'luces,', len(Z), 'zonas,', sum(i['type'] == 'hide' for i in I), 'escondites,', sum(i['type'] == 'inspect' for i in I), 'rastros,', sum(i['type'] == 'door' for i in I), 'puertas,', os.path.getsize(out) // 1024, 'KB')
guardar()
