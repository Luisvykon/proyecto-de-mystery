"""Recorre un mapa como lo haría el personaje (radio, altura y escalón reales) y dice qué no se alcanza.
Uso: python3 Herramientas/Mapas/recorrer.py mansion"""
import json, math, sys, os
from collections import deque, defaultdict
aqui = os.path.dirname(os.path.abspath(__file__))
m = json.load(open(os.path.join(aqui, '../../Assets/MysteryHunt/Resources/Mapas', sys.argv[1] + '.json'), encoding='utf-8'))
R, ALTO, ESC, S = .36, 1.8, .35, .2   # radio con margen, altura, escalón, cuadrícula
sol = []
for q in m['blocks']:
    if not q['solid']: continue
    assert not any(q['rot']), ('sólido girado', q)
    x, y, z = q['pos']; w, h, l = q['size']
    if q['shape'] == 'cyl': w, h, l = w * 2, h, w * 2
    sol.append((x - w / 2, x + w / 2, y - h / 2, y + h / 2, z - l / 2, z + l / 2))
hash_ = defaultdict(list)
for i, q in enumerate(sol):
    for a in range(math.floor(q[0] - 1), math.floor(q[1] + 1) + 1):
        for c in range(math.floor(q[4] - 1), math.floor(q[5] + 1) + 1): hash_[a, c].append(q)
def cerca(x, z, r):
    for q in hash_[math.floor(x), math.floor(z)]:
        dx = max(q[0] - x, 0, x - q[1]); dz = max(q[4] - z, 0, z - q[5])
        if dx * dx + dz * dz < r * r: yield q
def libre(x, y, z): return not any(q[2] < y + ALTO and q[3] > y + .03 for q in cerca(x, z, R))
def suelo(x, y, z, sube): return max((q[3] for q in cerca(x, z, .2) if q[3] <= y + sube + .001), default=None)
vis = {}; cola = deque(); K = lambda x, y, z: (round(x / S), round(y / .1), round(z / S))
for s in m['spawns']:
    x, y, z = s['pos']; assert libre(x, y, z), ('aparición bloqueada', s)
s = m['spawns'][0]['pos']; x, z = round(s[0] / S) * S, round(s[2] / S) * S
cola.append((x, 0., z)); vis[K(x, 0, z)] = (x, 0., z)
while cola:
    x, y, z = cola.popleft()
    for a, c in ((S, 0), (-S, 0), (0, S), (0, -S)):
        n, p = round((x + a) / S) * S, round((z + c) / S) * S
        alto = max((q[3] for q in cerca(n, p, R) if q[3] <= y + ESC), default=None)
        if alto is None: alto = suelo(n, y, p, ESC)
        if alto is None: continue
        t = max(alto, -5)
        if t < y - ESC and not libre(n, y, p): continue
        if not libre(n, t, p): continue
        k = K(n, t, p)
        if k not in vis: vis[k] = (n, t, p); cola.append((n, t, p))
P = list(vis.values()); fallas = 0
def zona(x, y, z):
    for q in m.get('zones', []):
        if all(abs(v - c) <= t / 2 for v, c, t in zip((x, y + .15, z), q['pos'], q['size'])): return q['id']
if __name__ == '__main__':
    cz = defaultdict(int)
    for p in P: cz[zona(*p)] += 1
    print('área caminable por zona (m2):', {k: round(v * S * S, 1) for k, v in cz.items()})
    for q in m.get('zones', []):
        if not cz[q['id']]: print('NO SE LLEGA A', q['id']); fallas += 1
    for i in m['interactables']:
        c = list(i['pos'])
        if i['type'] == 'door':
            g = math.radians(i.get('yaw', 0)); c[0] += math.cos(g) * i['size'][0] / 2; c[2] -= math.sin(g) * i['size'][0] / 2
        n = [p for p in P if math.hypot(p[0] - c[0], p[2] - c[2]) <= 1.7 and abs(c[1] - p[1] - .9) <= 1.8 and (not i.get('zone') or zona(*p) == i['zone'])]
        if len(n) < 4: print('NO SE ALCANZA', i['id'], len(n)); fallas += 1
        if i['type'] == 'door':
            lados = {zona(*p) for p in n}
            if m.get('zones') and len(lados) < 2: print('PUERTA DE UN SOLO LADO', i['id'], lados); fallas += 1
    top = max(p[1] for p in P); fuera = [p for p in P if zona(*p) is None]
    print('puntos', len(P), 'altura máxima', round(top, 2), 'fuera de zonas', len(fuera), fuera[:3])
    print('FALLAS:', fallas); sys.exit(1 if fallas else 0)
