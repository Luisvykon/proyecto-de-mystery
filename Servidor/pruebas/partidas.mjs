// Partidas completas entre bots: deben terminar, sin nadie atorado y con ambos bandos ganando.
import { Partida, DT, Role } from '../src/partida.js';
const n = +process.argv[2] || 40, gana = { asesino: 0, inocentes: 0 }; let seg = 0, atorados = 0, ms = Date.now();
for (let k = 1; k <= n; k++) {
  const p = new Partida({ semilla: k * 7919, humanos: [], total: 8, minutos: 4 });
  let t = 0; while (!p.terminada() && t < 400) { p.avanzar(); p.avisos.length = 0; t += DT; }
  if (!p.terminada()) throw new Error('no terminó ' + k);
  gana[p.ronda.Winner === Role.Killer ? 'asesino' : 'inocentes']++; seg += p.ronda.Elapsed; atorados += p.cerebros.reduce((s, c) => s + c.GaveUp, 0);
}
ms = Date.now() - ms;
console.log(gana, 'duración', (seg / n).toFixed(0), 's; rutas abandonadas', atorados, '; CPU por segundo de juego', (ms / seg).toFixed(2), 'ms');
if (!gana.asesino || !gana.inocentes || atorados > n) throw new Error('desequilibrio');
