"""Agrega o actualiza los personajes de la familia en cazador.json. Se puede correr las veces que haga falta."""
import json, os
RUTA = os.path.join(os.path.dirname(__file__), '../../Assets/MysteryHunt/Resources/Personajes/cazador.json')
c = json.load(open(RUTA, encoding='utf-8'))
TORSO, CABEZA = 1, 2


def caja(joint, slot, pos, size, rot=(0, 0, 0), radius=0.03):
    return dict(joint=joint, shape='box', slot=slot, pos=list(pos), size=list(size), rot=list(rot), radius=radius)


# Partes que antes compartían color con la ropa o el acento y ahora se pueden pintar aparte.
BASE = {'manga': 'ropa', 'puno': 'acento', 'solapa': 'acento', 'cinto': 'acento', 'boton': 'ojos', 'hebilla': 'ojos', 'boca': 'ojos'}
for p in c['pieces']:
    j, s, y = p['joint'], p['slot'], p['pos'][1]
    if j in (4, 6) and s == 'ropa': p['slot'] = 'manga'
    elif j in (4, 6) and s == 'acento': p['slot'] = 'puno'
    elif j == 1 and s == 'acento' and p['pos'][0] != 0: p['slot'] = 'solapa'
    elif j == 0 and s == 'acento': p['slot'] = 'cinto'
    elif j == 1 and s == 'ojos': p['slot'] = 'boton'
    elif j == 0 and s == 'ojos': p['slot'] = 'hebilla'
    elif j == 2 and s == 'ojos' and y < 0.2: p['slot'] = 'boca'
for o in c['outfits']:
    col = {k['slot']: k['color'] for k in o['colors']}
    o['colors'] += [dict(slot=n, color=col[v]) for n, v in BASE.items() if n not in col]

def arco(slot, medio, y, curva, grueso, n=6):
    """Boca curva hecha de tramos cortos."""
    import math
    paso, tramos = 2 * medio / n, []
    for i in range(n):
        x = -medio + paso * (i + 0.5)
        tramos.append(caja(CABEZA, slot, (round(x, 4), round(y + curva * x * x, 4), 0.226), (round(paso * 1.35, 4), grueso, 0.028),
                           (0, 0, round(math.degrees(math.atan(2 * curva * x)), 1)), min(grueso, paso) * 0.45))
    return tramos


ACCESORIOS = {
    'brillo': [caja(CABEZA, 'blanco', (x, 0.295, 0.238), (0.02, 0.028, 0.012), radius=0.005) for x in (-0.09, 0.12)],
    'pestanas': [caja(CABEZA, 'ojos', (s * 0.148, 0.308, 0.226), (0.045, 0.018, 0.02), (0, 0, s * 28), 0.007) for s in (-1, 1)],
    'labios': arco('labios', 0.055, 0.128, 6, 0.03),
    'sonrisa': [caja(CABEZA, 'labios', (0, 0.13, 0.217), (0.15, 0.05, 0.03), radius=0.014),
                caja(CABEZA, 'blanco', (0, 0.139, 0.224), (0.142, 0.032, 0.024), radius=0.011)]
               + arco('labios', 0.085, 0.108, 6.5, 0.022) + arco('labios', 0.085, 0.157, 0.6, 0.016),
    # Cabello largo ondulado, con raya casi al centro y mechones al frente.
    'melena': [caja(CABEZA, 'pelo', (0, 0.2, -0.13), (0.6, 0.6, 0.28), radius=0.13),
               caja(CABEZA, 'pelo', (-0.13, -0.02, -0.15), (0.3, 0.6, 0.21), (0, 0, 4), 0.1),
               caja(CABEZA, 'pelo', (0.13, -0.02, -0.15), (0.3, 0.6, 0.21), (0, 0, -4), 0.1),
               caja(CABEZA, 'pelo', (0, -0.07, -0.18), (0.26, 0.6, 0.18), radius=0.085),
               caja(CABEZA, 'pelo', (-0.27, 0.22, 0.03), (0.13, 0.46, 0.34), radius=0.062),
               caja(CABEZA, 'pelo', (0.27, 0.22, 0.03), (0.13, 0.46, 0.34), radius=0.062),
               caja(CABEZA, 'pelo', (-0.255, -0.07, 0.1), (0.15, 0.42, 0.18), (0, 0, 5), 0.07),
               caja(CABEZA, 'pelo', (0.255, -0.07, 0.1), (0.15, 0.42, 0.18), (0, 0, -5), 0.07),
               caja(CABEZA, 'pelo', (-0.15, 0.445, 0.14), (0.28, 0.12, 0.2), (0, 0, 24), 0.055),
               caja(CABEZA, 'pelo', (0.14, 0.445, 0.14), (0.3, 0.12, 0.2), (0, 0, -22), 0.055)],
    # Cabello lacio y muy largo, con el flequillo cruzado hacia un lado.
    'lacio': [caja(CABEZA, 'pelo', (0, 0.2, -0.13), (0.57, 0.6, 0.26), radius=0.125),
              caja(CABEZA, 'pelo', (0, -0.08, -0.17), (0.5, 0.74, 0.17), radius=0.08),
              caja(CABEZA, 'pelo', (0, -0.16, -0.175), (0.36, 0.74, 0.15), radius=0.07),
              caja(CABEZA, 'pelo', (-0.262, 0.2, 0.03), (0.11, 0.5, 0.32), radius=0.052),
              caja(CABEZA, 'pelo', (0.262, 0.2, 0.03), (0.11, 0.5, 0.32), radius=0.052),
              caja(CABEZA, 'pelo', (-0.235, -0.12, 0.13), (0.12, 0.66, 0.13), (0, 0, 2), 0.055),
              caja(CABEZA, 'pelo', (0.235, -0.12, 0.13), (0.12, 0.66, 0.13), (0, 0, -2), 0.055),
              caja(CABEZA, 'pelo', (0.07, 0.43, 0.15), (0.43, 0.13, 0.18), (0, 0, -22), 0.055),
              caja(CABEZA, 'pelo', (-0.185, 0.43, 0.145), (0.17, 0.12, 0.18), (0, 0, 38), 0.055)],
    # Cabello corto con volumen, peinado hacia arriba y de lado.
    'copete': [caja(CABEZA, 'pelo', (0.02, 0.5, 0.02), (0.5, 0.14, 0.44), (0, 0, 5), 0.065),
               caja(CABEZA, 'pelo', (-0.13, 0.475, 0.17), (0.2, 0.13, 0.15), (0, 0, 18), 0.055),
               caja(CABEZA, 'pelo', (0.04, 0.5, 0.18), (0.22, 0.15, 0.15), (-8, 0, 10), 0.06),
               caja(CABEZA, 'pelo', (0.18, 0.485, 0.15), (0.17, 0.13, 0.16), (0, 0, -14), 0.055),
               caja(CABEZA, 'pelo', (0.08, 0.565, 0.0), (0.24, 0.1, 0.28), (0, 0, 12), 0.045)],
    # Gorra lisa, sin marcas.
    'gorra': [caja(CABEZA, 'gorra', (0, 0.45, -0.02), (0.56, 0.36, 0.54), radius=0.178),
              caja(CABEZA, 'gorra', (0, 0.42, -0.02), (0.57, 0.12, 0.54), radius=0.055),
              caja(CABEZA, 'visera', (0, 0.4, 0.33), (0.4, 0.035, 0.3), (12, 0, 0), 0.017),
              caja(CABEZA, 'visera', (-0.15, 0.392, 0.31), (0.18, 0.033, 0.26), (12, 0, 12), 0.016),
              caja(CABEZA, 'visera', (0.15, 0.392, 0.31), (0.18, 0.033, 0.26), (12, 0, -12), 0.016),
              caja(CABEZA, 'visera', (0, 0.63, -0.02), (0.06, 0.025, 0.06), radius=0.012)],
    'barba': [caja(CABEZA, 'barba', (0, 0.045, 0.15), (0.24, 0.1, 0.16), radius=0.045),
              caja(CABEZA, 'barba', (0, 0.082, 0.216), (0.075, 0.035, 0.03), radius=0.013),
              caja(CABEZA, 'barba', (0, 0.158, 0.222), (0.14, 0.018, 0.018), radius=0.008)],
    'cuello_tejido': [caja(TORSO, 'acento', (0, 0.475, 0.02), (0.47, 0.12, 0.4), (3, 0, 0), 0.055),
                      caja(TORSO, 'ropa', (0, 0.545, 0.015), (0.42, 0.1, 0.38), (-3, 0, 0), 0.048)],
}
c['accessories'] = [a for a in c['accessories'] if a['id'] not in ACCESORIOS] + [dict(id=k, pieces=v) for k, v in ACCESORIOS.items()]


def persona(id, nombre, escala, accesorios, **colores):
    for n, v in BASE.items(): colores.setdefault(n, colores[v])
    colores.setdefault('blanco', 'FFFFFF')
    return dict(id=id, nombre=nombre, familia=True, escala=escala, accessories=accesorios,
                colors=[dict(slot=k, color=v) for k, v in colores.items()])


FAMILIA = [
    persona('fam_sueter', 'Suéter rosa', 1.0, ['melena', 'brillo', 'pestanas', 'sonrisa', 'cuello_tejido'],
            piel='E2AC8C', ropa='E08AA0', acento='CF7089', solapa='', cinto='E08AA0', hebilla='', boton='', boca='',
            pantalon='34435F', zapatos='F1E9E4', pelo='1E1614', ojos='1D1514', labios='C25B5F'),
    persona('fam_gorra', 'Gorra azul', 1.04, ['gorra', 'brillo', 'barba'],
            piel='C68F6C', ropa='2A3A5C', acento='22304E', solapa='', boton='', manga='C68F6C', puno='', hebilla='8C8F98',
            cinto='2B2320', pantalon='3E4C66', zapatos='2A2A32', pelo='1B1413', ojos='1B1413', barba='2C201C', gorra='2C4478', visera='20345F'),
    persona('fam_verde', 'Playera verde', 0.88, ['copete', 'brillo'],
            piel='CB9170', ropa='7F9C8C', acento='6A8778', solapa='', boton='', manga='CB9170', puno='',
            cinto='7F9C8C', hebilla='', pantalon='3A4152', zapatos='E9E6DF', pelo='3A2620', ojos='1D1514'),
    persona('fam_lacio', 'Cabello lacio', 0.9, ['lacio', 'brillo', 'pestanas', 'labios'],
            piel='DDAA85', ropa='262B42', acento='343B5A', solapa='', boton='', cinto='262B42', hebilla='', boca='', pantalon='4A5A7C',
            zapatos='F0EDE8', pelo='15110F', ojos='17110F', labios='BE6E68'),
]
# Los de la tienda (tienda.py) siempre van después de la familia.
c['outfits'] = [o for o in c['outfits'] if not o.get('familia') and not o.get('precio')] + FAMILIA + [o for o in c['outfits'] if o.get('precio')]
json.dump(c, open(RUTA, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(c['outfits']), 'personajes')
