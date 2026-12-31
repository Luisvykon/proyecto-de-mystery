#!/usr/bin/env python3
"""Artículos de la tienda: personajes y accesorios originales. Se corre después de familia.py; no toca a los demás.

Los personajes van al final de la lista: el servidor y los APK anteriores los identifican por su lugar.
Los precios son monedas que se ganan jugando. Nada de aquí cambia velocidad, alcance ni choques."""
import json, os

RUTA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/MysteryHunt/Resources/Personajes/cazador.json')
c = json.load(open(RUTA, encoding='utf-8'))
TORSO, CABEZA = 1, 2


def caja(j, slot, pos, size, rot=(0, 0, 0), radius=0.02):
    return dict(joint=j, shape='box', slot=slot, pos=list(pos), size=list(size), rot=list(rot), radius=radius)


def cil(j, slot, pos, abajo, alto, arriba, rot=(0, 0, 0)):
    return dict(joint=j, shape='cyl', slot=slot, pos=list(pos), size=[abajo, alto, arriba], rot=list(rot), radius=0.01)


def lados(f):
    """La misma pieza a la izquierda y a la derecha."""
    return [p for s in (-1, 1) for p in f(s)]


def estrella(j, slot, x, y, z, t, giro=0):
    return [caja(j, slot, (x, y, z), (t, t, 0.022), (0, 0, giro), 0.006), caja(j, slot, (x, y, z), (t, t, 0.024), (0, 0, giro + 45), 0.006)]


corona = [caja(CABEZA, 'oro', (0, 0.52, 0.19), (0.55, 0.13, 0.035), radius=0.012), caja(CABEZA, 'oro', (0, 0.52, -0.27), (0.55, 0.13, 0.035), radius=0.012)]
corona += lados(lambda s: [caja(CABEZA, 'oro', (s * 0.262, 0.52, -0.04), (0.035, 0.13, 0.46), radius=0.012)])
for x in (-0.19, 0, 0.19):
    alto = 0.6 if x else 0.625
    corona += [caja(CABEZA, 'oro', (x, alto, 0.19), (0.115, 0.115, 0.033), (0, 0, 45), 0.01), caja(CABEZA, 'oro', (x, alto, -0.27), (0.115, 0.115, 0.033), (0, 0, 45), 0.01),
               caja(CABEZA, 'gema', (x, 0.53, 0.208), (0.05, 0.05, 0.02), (0, 0, 45), 0.006)]
corona += lados(lambda s: [caja(CABEZA, 'oro', (s * 0.262, 0.6, -0.04), (0.033, 0.115, 0.115), (45, 0, 0), 0.01)])

zorro = [caja(CABEZA, 'pelaje', (0, 0.52, -0.02), (0.53, 0.05, 0.09))]
zorro += lados(lambda s: [caja(CABEZA, 'pelaje', (s * 0.17, 0.585, -0.02), (0.19, 0.19, 0.08), (0, 0, 45 + s * 10), 0.03),
                          caja(CABEZA, 'crema', (s * 0.17, 0.585, 0.018), (0.115, 0.115, 0.03), (0, 0, 45 + s * 10), 0.018),
                          caja(CABEZA, 'punta', (s * 0.182, 0.68, -0.02), (0.06, 0.06, 0.075), (0, 0, 45 + s * 10), 0.015)])

minero = [caja(CABEZA, 'casco', (0, 0.47, -0.03), (0.6, 0.34, 0.58), radius=0.165),
          caja(CABEZA, 'casco', (0, 0.395, 0.0), (0.66, 0.05, 0.7), radius=0.024),
          caja(CABEZA, 'casco', (0, 0.635, -0.03), (0.09, 0.05, 0.42), radius=0.02),
          cil(CABEZA, 'metal', (0, 0.5, 0.275), 0.085, 0.08, 0.095, (90, 0, 0)), cil(CABEZA, 'luz', (0, 0.5, 0.322), 0.07, 0.02, 0.07, (90, 0, 0))]

dormir = [caja(CABEZA, 'crema', (0, 0.43, -0.04), (0.58, 0.12, 0.53), radius=0.05), caja(CABEZA, 'tela', (0, 0.53, -0.04), (0.52, 0.2, 0.47), radius=0.09),
          caja(CABEZA, 'tela', (0.07, 0.65, -0.05), (0.36, 0.17, 0.34), (0, 0, -20), 0.08), caja(CABEZA, 'tela', (0.2, 0.68, -0.06), (0.26, 0.13, 0.2), (0, 0, -48), 0.06),
          caja(CABEZA, 'tela', (0.31, 0.57, -0.06), (0.11, 0.2, 0.13), (0, 0, 12), 0.05), caja(CABEZA, 'crema', (0.335, 0.45, -0.06), (0.13, 0.13, 0.13), radius=0.064)]
dormir += estrella(CABEZA, 'crema', -0.09, 0.545, 0.2, 0.05)

ilusion = [cil(CABEZA, 'tela', (0, 0.475, -0.03), 0.4, 0.035, 0.385), cil(CABEZA, 'tela', (0, 0.6, -0.03), 0.265, 0.23, 0.18), cil(CABEZA, 'cinta', (0, 0.525, -0.03), 0.272, 0.06, 0.252),
           cil(CABEZA, 'tela', (0.015, 0.79, -0.05), 0.18, 0.2, 0.095, (-8, 0, -6)), cil(CABEZA, 'tela', (0.055, 0.94, -0.08), 0.095, 0.16, 0.02, (-16, 0, -20))]
ilusion += estrella(CABEZA, 'cinta', 0.0, 0.655, 0.175, 0.062) + estrella(CABEZA, 'cinta', -0.075, 0.76, 0.095, 0.036, 15) + estrella(CABEZA, 'cinta', 0.08, 0.77, 0.09, 0.03, 30)

capa = [caja(TORSO, 'tela', (0, 0.27, -0.19), (0.5, 0.5, 0.05), (4, 0, 0), 0.02), caja(TORSO, 'tela', (0, -0.06, -0.225), (0.56, 0.34, 0.05), (7, 0, 0), 0.02),
        caja(TORSO, 'borde', (0, -0.225, -0.245), (0.57, 0.05, 0.056), (7, 0, 0), 0.02), caja(TORSO, 'borde', (0, 0.535, -0.05), (0.46, 0.09, 0.3), (6, 0, 0), 0.035),
        caja(TORSO, 'broche', (0, 0.49, 0.165), (0.07, 0.07, 0.035), (0, 0, 45), 0.012)]
capa += lados(lambda s: [caja(TORSO, 'tela', (s * 0.2, 0.5, -0.04), (0.17, 0.07, 0.33), (0, 0, -s * 12), 0.03), caja(TORSO, 'borde', (s * 0.09, 0.495, 0.16), (0.14, 0.035, 0.02), (0, 0, s * 8), 0.008)])

alas = [caja(TORSO, 'cuerpo', (0, 0.3, -0.18), (0.1, 0.36, 0.06))]
alas += lados(lambda s: [caja(TORSO, 'ala', (s * 0.29, 0.43, -0.22), (0.46, 0.3, 0.03), (0, s * 14, s * 28), 0.014), caja(TORSO, 'ala', (s * 0.24, 0.13, -0.215), (0.34, 0.24, 0.03), (0, s * 12, -s * 26), 0.014),
                         caja(TORSO, 'filo', (s * 0.46, 0.55, -0.26), (0.1, 0.27, 0.034), (0, s * 14, s * 22), 0.014), caja(TORSO, 'filo', (s * 0.37, 0.06, -0.245), (0.08, 0.2, 0.034), (0, s * 12, -s * 30), 0.014),
                         caja(TORSO, 'mancha', (s * 0.3, 0.44, -0.225), (0.12, 0.12, 0.042), (0, s * 14, s * 28), 0.018), caja(TORSO, 'cuerpo', (s * 0.3, 0.44, -0.225), (0.055, 0.055, 0.05), (0, s * 14, s * 28), 0.018),
                         caja(TORSO, 'mancha', (s * 0.24, 0.13, -0.22), (0.08, 0.08, 0.042), (0, s * 12, -s * 26), 0.016)])

farol = [caja(TORSO, 'cuero', (0, 0.22, -0.23), (0.32, 0.32, 0.15), radius=0.04), caja(TORSO, 'cuero', (0, 0.37, -0.235), (0.34, 0.08, 0.17), radius=0.03), caja(TORSO, 'metal', (0, 0.28, -0.31), (0.06, 0.07, 0.02), radius=0.006),
         caja(TORSO, 'madera', (0.21, 0.52, -0.25), (0.035, 0.9, 0.035), radius=0.01), caja(TORSO, 'madera', (0.27, 0.95, -0.25), (0.16, 0.035, 0.035), radius=0.01),
         caja(TORSO, 'metal', (0.33, 0.9, -0.25), (0.02, 0.09, 0.02), radius=0.004), cil(TORSO, 'metal', (0.33, 0.845, -0.25), 0.085, 0.05, 0.03), cil(TORSO, 'luz', (0.33, 0.755, -0.25), 0.065, 0.13, 0.075), cil(TORSO, 'metal', (0.33, 0.68, -0.25), 0.08, 0.025, 0.08)]

reloj = [cil(TORSO, 'bronce', (0, 0.3, -0.2), 0.225, 0.09, 0.225, (90, 0, 0)), cil(TORSO, 'caratula', (0, 0.3, -0.25), 0.19, 0.015, 0.19, (90, 0, 0)),
         caja(TORSO, 'manecilla', (0, 0.35, -0.262), (0.022, 0.12, 0.012), radius=0.004), caja(TORSO, 'manecilla', (-0.045, 0.3, -0.262), (0.1, 0.022, 0.012), radius=0.004), cil(TORSO, 'bronce', (0, 0.3, -0.27), 0.022, 0.02, 0.022, (90, 0, 0)),
         caja(TORSO, 'bronce', (0, 0.545, -0.2), (0.045, 0.06, 0.045), radius=0.01)]
reloj += [caja(TORSO, 'manecilla', (x * 0.155, 0.3 + y * 0.155, -0.26), (0.02, 0.035, 0.01) if x == 0 else (0.035, 0.02, 0.01), radius=0.003) for x, y in ((0, 1), (0, -1), (1, 0), (-1, 0))]
reloj += lados(lambda s: [cil(TORSO, 'bronce', (s * 0.11, 0.555, -0.2), 0.065, 0.06, 0.045, (0, 0, -s * 35)), caja(TORSO, 'bronce', (s * 0.1, 0.08, -0.2), (0.04, 0.07, 0.05), (0, 0, s * 25), 0.01)])

ARTICULOS = [
    ('corona_papel', 'Corona de papel', 'cabeza', 120, corona, dict(oro='F2C14E', gema='D9583F')),
    ('orejas_zorro', 'Orejas de zorro', 'cabeza', 160, zorro, dict(pelaje='DB7434', crema='F7E6CF', punta='3B2A25')),
    ('gorro_dormir', 'Gorro de dormir', 'cabeza', 180, dormir, dict(tela='4C6FB5', crema='F6EFE0')),
    ('casco_minero', 'Casco de minero', 'cabeza', 220, minero, dict(casco='EFA92E', metal='5B6270', luz='FFF6C8')),
    ('sombrero_ilusion', 'Gorro de estrellas', 'cabeza', 300, ilusion, dict(tela='4B3A86', cinta='F2C14E')),
    ('farol_viajero', 'Farol de viajero', 'espalda', 220, farol, dict(cuero='7A4E32', madera='9A6B43', metal='3A3F4C', luz='FFE08A')),
    ('capa', 'Capa de gala', 'espalda', 260, capa, dict(tela='7D2F45', borde='F2C14E', broche='5FD3C6')),
    ('reloj_cuerda', 'Reloj de cuerda', 'espalda', 300, reloj, dict(bronce='C08A3E', caratula='F6EFE0', manecilla='2A2A32')),
    ('alas_polilla', 'Alas de polilla', 'espalda', 380, alas, dict(ala='B7A5D8', filo='6A5596', mancha='F2C14E', cuerpo='3D3158')),
]
c['accessories'] = [a for a in c['accessories'] if not a.get('precio')]
for a in c['accessories']:
    if a['id'] in ('sombrero', 'boina', 'gorra', 'audifonos'): a['lugar'] = 'cabeza'
    if a['id'] == 'mochila': a['lugar'] = 'espalda'
c['accessories'] += [dict(id=i, nombre=n, lugar=l, precio=p, pieces=q, colors=[dict(slot=k, color=v) for k, v in col.items()]) for i, n, l, p, q, col in ARTICULOS]


def personaje(id, nombre, precio, accesorios, **col):
    for n, v in dict(manga='ropa', puno='acento', solapa='acento', cinto='acento', boton='ojos', hebilla='ojos', boca='ojos').items(): col.setdefault(n, col[v])
    col.setdefault('blanco', 'FFFFFF'); col.setdefault('labios', 'B5605A')
    return dict(id=id, nombre=nombre, precio=precio, accessories=accesorios, colors=[dict(slot=k, color=v) for k, v in col.items()])


PERSONAJES = [
    personaje('farolero', 'Farolero', 200, ['bufanda', 'copete'], piel='C98F6A', ropa='3B4A5E', acento='F2A65A', pantalon='23293A', zapatos='4A3226', pelo='7B4B2A', ojos='1B1A22', hebilla='F2C14E', boton='F2A65A'),
    personaje('apicultora', 'Apicultora', 250, ['sombrero', 'lacio', 'pestanas'], piel='E8B48E', ropa='F4E7B8', acento='E0A020', pantalon='6B5236', zapatos='3E2C20', pelo='5A2F1C', ojos='1B1A22', cinto='3E2C20', hebilla='F2C14E', solapa='', boton='3E2C20'),
    personaje('relojero', 'Relojero', 250, ['lentes', 'barba'], piel='F0C8A8', ropa='7A2E3A', acento='D9A441', pantalon='3A2E33', zapatos='241C1E', pelo='D8D2C8', barba='D8D2C8', ojos='26222A', manga='F4EBDD', puno='D9A441', solapa='5E2029'),
    personaje('astronoma', 'Astrónoma', 300, ['melena', 'brillo', 'pestanas', 'cuello_tejido'], piel='7C4D34', ropa='28356E', acento='F2C14E', pantalon='1B2247', zapatos='E8E6F0', pelo='171018', ojos='120F16', solapa='', boton='F2C14E', cinto='5A6BC0', hebilla='F2C14E'),
    personaje('guardabosques', 'Guardabosque', 350, ['gorra', 'mochila', 'brillo'], piel='A86C48', ropa='5E7F3C', acento='C96A2B', pantalon='5A4A32', zapatos='33261C', pelo='1D1512', ojos='1B1A22', gorra='3F5A2A', visera='2F4420', solapa='', cinto='33261C', hebilla='D9A441', boton='33261C'),
    personaje('buzo', 'Buzo', 400, ['audifonos', 'lentes', 'copete'], piel='D8A27E', ropa='E07A2E', acento='1E8C93', pantalon='1E5F74', zapatos='15303F', pelo='2A6F86', ojos='14202A', solapa='', boton='', cinto='15303F', hebilla='F2C14E', manga='1E5F74'),
]
c['outfits'] = [o for o in c['outfits'] if not o.get('precio')] + PERSONAJES
json.dump(c, open(RUTA, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(c['outfits']), 'personajes;', len(ARTICULOS), 'accesorios; todo cuesta', sum(o['precio'] for o in PERSONAJES) + sum(a[3] for a in ARTICULOS), 'monedas')
