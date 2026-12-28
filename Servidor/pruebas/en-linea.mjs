// Prueba contra el servidor publicado: dos teléfonos crean y entran a una sala, juegan unos segundos y hablan.
const url = process.argv[2], espera = ms => new Promise(r => setTimeout(r, ms));
function telefono(sala, name) {
  const w = new WebSocket(url + '?sala=' + sala), t = { w, sale: [], voz: 0, fotos: [] }; w.binaryType = 'arraybuffer';
  w.onopen = () => t.manda({ t: 'hola', v: 1, name, token: name + Math.random() });
  w.onmessage = m => { if (typeof m.data !== 'string') { t.voz++; return; } const o = JSON.parse(m.data); if (o.t === 's') { t.foto = o; t.fotos.push(performance.now()); if (t.eco && o.ack >= t.eco[0]) { t.rtt = performance.now() - t.eco[1]; t.eco = null; } } else t.sale.push(o); };
  w.onerror = e => console.log(name, 'error', e.message || e.error?.message || ''); w.onclose = e => console.log(name, 'cerró', e.code, e.reason);
  t.manda = o => w.send(o instanceof Uint8Array ? o : JSON.stringify(o));
  t.pide = async (tipo, ms = 15000) => { for (let k = 0; k < ms; k += 50) { const m = t.sale.findLast(o => o.t === tipo); if (m) return m; await espera(50); } throw new Error('no llegó ' + tipo + ' a ' + name + ': ' + JSON.stringify(t.sale)); };
  return t;
}
// Un servidor recién creado tarda en aparecer en internet.
for (let k = 0; k < 20; k++) { try { const r = await fetch(url.replace('wss', 'https').replace('/ws', '/')); const q = await r.text(); if (r.ok) { console.log(q.trim()); break; } console.log('responde', r.status); } catch (e) { console.log('aún no responde:', e.cause?.code || e.message); } await espera(5000); }
const a = telefono('nueva', 'PruebaA'), s = await a.pide('sala'); const b = telefono(s.code, 'PruebaB'); await b.pide('sala'); await espera(300);
a.manda({ t: 'inicia', minutes: 3 }); const ini = await b.pide('inicio'); console.log('sala creada; jugadores', ini.names.join(', '));
b.manda(new Uint8Array(800)); let sec = 0; const z = [], retardos = [];
for (let k = 0; k < 180; k++) { await espera(60); sec++; if (!a.eco) a.eco = [sec, performance.now()]; a.manda({ t: 'c', sec, n: 3, x: 0, y: 1, l: sec % 60 * 6, b: 0 }); if (a.rtt) { retardos.push(a.rtt); a.rtt = 0; } if (a.foto) { if (z.length) z.push(z.at(-1) + Math.hypot(a.foto.me[0] - a.x, a.foto.me[2] - a.z)); else z.push(0); a.x = a.foto.me[0]; a.z = a.foto.me[2]; } }
retardos.sort((x, y) => x - y); const saltos = a.fotos.slice(1).map((v, i) => v - a.fotos[i]).sort((x, y) => x - y);
console.log('caminó', (z.at(-1) - z[0]).toFixed(1), 'm; ida y vuelta mediana', retardos[retardos.length >> 1]?.toFixed(0), 'ms; fotos', a.fotos.length, 'cada', saltos[saltos.length >> 1].toFixed(0), 'ms (95%:', saltos[Math.floor(saltos.length * .95)].toFixed(0) + '); voz', a.voz);
if (!(z.at(-1) - z[0] > 1) || a.voz !== 1 || a.fotos.length < 120) throw new Error('falló la prueba en línea');
a.manda({ t: 'salir' }); b.manda({ t: 'salir' }); const n = telefono('100000', 'x'); console.log((await n.pide('error')).text); process.exit(0);
