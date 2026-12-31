"""Prepara el servidor a partir del juego: traduce las reglas de Scripts/Core a JavaScript y extrae del mapa lo que hace falta.
Así hay una sola versión de las reglas. Uso: python3 Servidor/generar.py"""
import json, os, re
AQUI = os.path.dirname(os.path.abspath(__file__)); A = os.path.join(AQUI, '../Assets/MysteryHunt/'); C = A + 'Scripts/Core/'
SAL = os.path.join(AQUI, 'src/generado'); os.makedirs(SAL, exist_ok=True)
T = r'(?:float|int|bool|string|uint|double|int\[\]\[\]|int\[\]|float\[\]|bool\[\]|string\[\]|List<\w+>|[A-Z]\w+(?:\[\])?)'
D = {'float': '0', 'int': '0', 'uint': '0', 'bool': 'false'}
CLASES = []
out = ['''// Generado por Servidor/generar.py. No editar.
export class List extends Array{get Count(){return this.length}Add(v){this.push(v)}Clear(){this.length=0}RemoveAt(i){this.splice(i,1)}Reverse(){this.reverse()}}
export class Rng{constructor(s){this.s=(s>>>0)||1}Next(){let x=this.s;x=(x^(x<<13))>>>0;x=(x^(x>>>17))>>>0;x=(x^(x<<5))>>>0;this.s=x;return (x>>>8)/16777216}Range(a,b){return a+(b-a)*this.Next()}Index(n){return Math.trunc(this.Next()*n)}Chance(p){return this.Next()<p}}''']
for n in ['Mathx', 'PlayerCommand', 'Locomotion', 'ZoneRules', 'InteractionRules', 'HidingRules', 'Potion', 'Round', 'NavGraph', 'BotBrain']:
    s = open(C + n + '.cs', encoding='utf-8').read()
    s = re.sub(r'//.*', '', s); s = re.sub(r'^\s*\[.*\]\s*$', '', s, flags=re.M); s = re.sub(r'^using.*$', '', s, flags=re.M)
    s = s.replace('namespace MysteryHunt.Core', '').strip(); assert s[0] == '{' and s[-1] == '}'; s = s[1:-1]
    s = re.sub(r'public interface \w+\s*\{.*?\n    \}', '', s, flags=re.S); s = re.sub(r'public delegate.*', '', s)
    s = re.sub(r'(\d)f\b', r'\1', s); s = s.replace('0u', '0')
    s = re.sub(r'\(int\)\(', 'Math.trunc(', s); s = re.sub(r'\((?:float|int|uint)\)', '', s)
    s = re.sub(r'\bref (?:PlayerCommand )?', '', s)
    s = re.sub(r'new (int|float|bool)\[(.+?)\](\[\])?(?=;)', lambda m: 'new Array(%s).fill(%s)' % (m[2], 'null' if m[3] else D[m[1]]), s)
    s = re.sub(r'new List<\w+>', 'new List', s)
    CLASES += re.findall(r'(?:public|private) (?:static |sealed )*(?:class|struct) (\w+)', s)
    s = re.sub(r'(?:public|private) (?:static |sealed )*(?:class|struct) (\w+)', r'export class \1', s)
    s = re.sub(r'(?:public|private) const \w+ (\w+)', r'static \1', s)
    s = re.sub(rf'(?:public|private) {T} (\w+) \{{ get (\{{.*?\}}) \}}', r'get \1() \2', s)
    def metodo(m):
        a = ', '.join(x.strip().split()[-1] for x in m[4].split(',')) if m[4].strip() else ''
        return ('static ' if m[1] else '') + m[3] + '(' + a + ')'
    s = re.sub(r'(?:public|private) (static )?(?!static|const)([\w<>\[\]]+) (\w+)\(([^)]*)\)', metodo, s)
    s = re.sub(r'public (\w+)\(([^)]*)\)', lambda m: 'constructor(' + ', '.join(x.strip().split()[-1] for x in m[2].split(',')) + ')', s)
    s = re.sub(rf'(?:public|private) ({T}) (\w+)( = [^;]+)?;', lambda m: m[2] + (m[3] or ' = ' + D.get(m[1], 'null')) + ';', s)
    s = re.sub(r'\bfor \(int ', 'for (let ', s)
    s = re.sub(rf'^(\s*){T} (\w+)( =|;)', lambda m: m[0] if m[0].strip().startswith(('return', 'throw')) else m[1] + 'let ' + m[2] + m[3], s, flags=re.M)
    s = s.replace('.Length', '.length').replace('string.IsNullOrEmpty(itemZone)', '!itemZone').replace(' == ', ' === ').replace(' != ', ' !== ')
    s = re.sub(r'System\.Math\.(\w)(\w*)', lambda m: 'Math.' + m[1].lower() + m[2], s)
    out.append(re.sub(r'\n\s*\n+', '\n', s))
open(os.path.join(SAL, 'reglas.js'), 'w', encoding='utf-8').write('\n'.join(out) + '\n')

m = json.load(open(A + 'Resources/Mapas/mansion.json', encoding='utf-8')); rutas = json.load(open(A + 'Resources/Rutas/mansion.json', encoding='utf-8'))
sol = []
for q in m['blocks']:
    if not q['solid']: continue
    x, y, z = q['pos']; w, h, l = q['size']
    if q['shape'] == 'cyl': w = l = w * 2
    sol.append([round(v, 3) for v in (x - w / 2, x + w / 2, y - h / 2, y + h / 2, z - l / 2, z + l / 2)])
luces = {l['id']: l['on'] for l in m['lights']}
cosas = [{**{k: i[k] for k in ('id', 'type', 'pos', 'size', 'zone', 'yaw', 'inside', 'seconds')}, 'on': luces.get(i['light'], False)} for i in m['interactables']]
mapa = dict(solidos=sol, cosas=cosas, zonas=[{k: z[k] for k in ('id', 'nombre', 'pos', 'size')} for z in m['zones']], apariciones=m['spawns'], rutas=rutas)
open(os.path.join(SAL, 'mapa.js'), 'w', encoding='utf-8').write('// Generado por Servidor/generar.py. No editar.\nexport default ' + json.dumps(mapa, ensure_ascii=False, separators=(',', ':')) + ';\n')
print('clases:', ' '.join(CLASES)); print({f: os.path.getsize(os.path.join(SAL, f)) // 1024 for f in os.listdir(SAL)}, 'KB')
