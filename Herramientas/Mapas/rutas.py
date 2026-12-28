"""Calcula los caminos que usan los bots y los guarda en Resources/Rutas/<mapa>.json.
Uso: python3 Herramientas/Mapas/rutas.py mansion   (correr después de cambiar el mapa)"""
import json, math, os
import recorrer as rec
from recorrer import m, P, cerca, zona, ALTO, ESC
from collections import defaultdict, deque

ANCHO = .42  # radio con holgura: los bots pasan lejos de las esquinas
def camina(a, b, r=ANCHO):
    """El personaje puede ir en línea recta de a hasta b sin chocar ni caer."""
    n = max(1, int(math.dist((a[0], a[2]), (b[0], b[2])) / .08)); y = a[1]
    for i in range(n + 1):
        x, z = a[0] + (b[0] - a[0]) * i / n, a[2] + (b[2] - a[2]) * i / n
        t = max((q[3] for q in cerca(x, z, .3) if q[3] <= y + ESC), default=None)
        if t is None or t < y - ESC: return False
        y = t
        # al subir un escalón el cuerpo apoya en el más alto que toca
        if any(q[2] < y + ALTO and q[3] > y + ESC for q in cerca(x, z, r)): return False
    return abs(y - b[1]) < .06

puertas = []
for i in m['interactables']:
    if i['type'] != 'door': continue
    g = math.radians(i['yaw']); u = (math.cos(g), -math.sin(g)); w = i['size'][0]
    puertas.append(dict(id=i['id'], x=i['pos'][0] + u[0] * w / 2, z=i['pos'][2] + u[1] * w / 2, y=i['pos'][1] - 1.18, u=u, n=(-u[1], u[0]), w=w))
def cruza(a, b):
    """Índice de la puerta que atraviesa el tramo a-b, o -1."""
    for k, d in enumerate(puertas):
        if abs(d['y'] - (a[1] + b[1]) / 2) > 1.5: continue
        s = (a[0] - d['x']) * d['n'][0] + (a[2] - d['z']) * d['n'][1]; t = (b[0] - d['x']) * d['n'][0] + (b[2] - d['z']) * d['n'][1]
        if s * t > 0 or s == t: continue
        f = s / (s - t); x, z = a[0] + (b[0] - a[0]) * f, a[2] + (b[2] - a[2]) * f
        if abs((x - d['x']) * d['u'][0] + (z - d['z']) * d['u'][1]) < d['w'] / 2 + .3: return k
    return -1

nodos, tramos = [], {}
for k, d in enumerate(puertas):  # un punto a cada lado de cada puerta, centrado
    par = []
    for s in (1, -1):
        for lejos in (.85, .75, .65, .58):  # más cerca si hay un mueble enfrente
            x, z = d['x'] + s * lejos * d['n'][0], d['z'] + s * lejos * d['n'][1]
            if not any(q[2] < d['y'] + ALTO and q[3] > d['y'] + ESC for q in cerca(x, z, ANCHO)): break
        nodos.append((x, max(q[3] for q in cerca(x, z, .3) if q[3] <= d['y'] + ESC), z)); par.append(len(nodos) - 1)
    ok = camina(nodos[par[0]], nodos[par[1]], .36); assert ok, d['id']
    tramos[tuple(par)] = k
def holgura(p): return min((math.hypot(max(q[0] - p[0], 0, p[0] - q[1]), max(q[4] - p[2], 0, p[2] - q[5])) for q in cerca(p[0], p[2], 1.2) if q[2] < p[1] + ALTO and q[3] > p[1] + ESC), default=1.2)
vecinos = defaultdict(list)
celda = lambda p: (math.floor(p[0] / 2), math.floor(p[1] / 1.75), math.floor(p[2] / 2))
def cercanos(p, r):
    c = celda(p); k = math.ceil(r / 2)
    for a in range(-k, k + 1):
        for e in range(-1, 2):
            for b in range(-k, k + 1):
                for i in vecinos[c[0] + a, c[1] + e, c[2] + b]:
                    if math.dist(nodos[i], p) < r: yield i
for i, p in enumerate(nodos): vecinos[celda(p)].append(i)
for p in sorted(P, key=lambda p: (-round(holgura(p), 1), p)):
    if any(abs(d['y'] - p[1]) < .5 and math.hypot(d['x'] - p[0], d['z'] - p[2]) < .5 for d in puertas): continue  # el marco no es lugar para detenerse
    dentro = zona(*p) != 'jardin'; r = 1.5 if dentro else 2.6
    if holgura(p) < ANCHO or any(camina(p, nodos[i]) and cruza(p, nodos[i]) < 0 for i in cercanos(p, r)): continue
    nodos.append(p); vecinos[celda(p)].append(len(nodos) - 1)
for i, p in enumerate(nodos):
    for j in cercanos(p, 3.2 if zona(*p) != 'jardin' else 5.5):
        if j <= i or (i, j) in tramos: continue
        if cruza(p, nodos[j]) < 0 and camina(p, nodos[j]) and camina(nodos[j], p): tramos[i, j] = -1
ady = defaultdict(set)
for a, b in tramos: ady[a].add(b); ady[b].add(a)
def alcanza(ini):
    v = {ini}; c = deque([ini])
    while c:
        for j in ady[c.popleft()]:
            if j not in v: v.add(j); c.append(j)
    return v
ini = min(range(len(nodos)), key=lambda i: math.dist(nodos[i], m['spawns'][0]['pos'])); ok = alcanza(ini)
sueltos = [nodos[i] for i in range(len(nodos)) if i not in ok]; print('puntos', len(nodos), 'tramos', len(tramos), 'sueltos', len(sueltos), [tuple(round(v, 1) for v in s) + (zona(*s),) for s in sueltos[:8]])
assert len(ok) > .97 * len(nodos)
orden = sorted(ok); nuevo = {v: k for k, v in enumerate(orden)}

def centro(i):
    if i['type'] == 'door': d = next(d for d in puertas if d['id'] == i['id']); return (d['x'], i['pos'][1], d['z'])
    return i['pos']
def puntaje(i, p, yaw):
    c = centro(i); dx, dz = c[0] - p[0], c[2] - p[2]
    if i['zone'] and i['zone'] != zona(*p) or abs(c[1] - p[1] - .9) > 1.9: return 99
    d = math.hypot(dx, dz); a = abs((math.degrees(math.atan2(dx, dz)) - yaw + 180) % 360 - 180)
    return 99 if d > 1.9 else d if d < .6 else 99 if a > 110 else d + a * .01
metas = []
for i in m['interactables']:
    if i['type'] not in ('hide', 'inspect'): continue
    mejor = None
    for p in P:
        d = math.hypot(p[0] - i['pos'][0], p[2] - i['pos'][2])
        if d > 1.6 or zona(*p) != i['zone'] or holgura(p) < .4: continue
        yaw = math.degrees(math.atan2(i['pos'][0] - p[0], i['pos'][2] - p[2])); mio = puntaje(i, p, yaw)
        margen = min(puntaje(o, p, yaw) for o in m['interactables'] if o is not i) - mio
        if margen < .25: continue
        n = [j for j in cercanos(p, 3) if j in ok and cruza(p, nodos[j]) < 0 and camina(nodos[j], p, .37)]
        if n and (mejor is None or mio < mejor[0]): mejor = (mio, p, min(n, key=lambda j: math.dist(nodos[j], p)))
    assert mejor, ('sin punto de uso', i['id'])
    metas.append(dict(id=i['id'], type=i['type'], zone=i['zone'], node=nuevo[mejor[2]], pos=[round(v, 2) for v in mejor[1]]))
zonas = [z['id'] for z in m['zones']]
salida = dict(map=m['id'], nodes=[round(v, 2) for k in orden for v in nodos[k]], zones=[zonas.index(zona(*nodos[k])) for k in orden],
              links=[v for (a, b), d in sorted(tramos.items()) if a in ok and b in ok for v in (nuevo[a], nuevo[b], d)], doors=[d['id'] for d in puertas], targets=metas)
ruta = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/MysteryHunt/Resources/Rutas'); os.makedirs(ruta, exist_ok=True)
with open(os.path.join(ruta, m['id'] + '.json'), 'w', encoding='utf-8') as f: json.dump(salida, f, ensure_ascii=False, separators=(',', ':')); f.write('\n')
print(len(metas), 'metas;', os.path.getsize(os.path.join(ruta, m['id'] + '.json')) // 1024, 'KB')
