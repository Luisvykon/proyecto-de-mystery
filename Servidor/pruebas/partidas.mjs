// Partidas completas entre bots en los tres niveles: deben terminar, sin nadie atorado y con ambos bandos ganando.
import { Partida, DT, Role } from '../src/partida.js';
const n = +process.argv[2] || 40, tabla = [];
for (const nivel of [1, 2, 3]) {
  const gana = { asesino: 0, inocentes: 0 }; let seg = 0, atorados = 0, vivos = 0, primera = 0, ms = Date.now();
  for (let k = 1; k <= n; k++) {
    const p = new Partida({ semilla: k * 7919, humanos: [], total: 8, minutos: 4, nivel });
    let t = 0, una = 240; while (!p.terminada() && t < 400) { p.avanzar(); if (una === 240 && p.ronda.AliveCount() < 8) una = p.ronda.Elapsed; p.avisos.length = 0; t += DT; }
    if (!p.terminada()) throw new Error('no terminó ' + k);
    gana[p.ronda.Winner === Role.Killer ? 'asesino' : 'inocentes']++; seg += p.ronda.Elapsed; atorados += p.cerebros.reduce((s, c) => s + c.GaveUp, 0);
    vivos += p.ronda.Players.filter(j => j.Alive && j.Role !== Role.Killer).length / 7; primera += una;
  }
  ms = Date.now() - ms;
  tabla.push({ nivel: ['Fácil', 'Normal', 'Difícil'][nivel - 1], ...gana, 'duración (s)': Math.round(seg / n), 'primera baja (s)': Math.round(primera / n), 'sobreviven %': Math.round(vivos / n * 100), 'rutas abandonadas': atorados, 'CPU ms/s': +(ms / seg).toFixed(2) });
  if ((nivel > 1 && !gana.asesino) || !gana.inocentes || atorados > n) { console.table(tabla); throw new Error('desequilibrio'); }
}
console.table(tabla);
