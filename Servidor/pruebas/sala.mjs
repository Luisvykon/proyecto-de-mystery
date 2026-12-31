// La sala con teléfonos simulados: códigos, secretos, movimiento, voz, reconexión y final.
import assert from 'node:assert/strict';
import { Sala } from '../src/sala.js';
import { Role, DT } from '../src/partida.js';
let reloj = 1e6; Date.now = () => reloj; // reloj de mentira: la prueba corre más rápido que el tiempo real
class Falso { constructor() { this.oye = {}; this.sale = []; this.voz = []; } addEventListener(t, f) { this.oye[t] = f; } send(d) { typeof d === 'string' ? this.sale.push(JSON.parse(d)) : this.voz.push(new Uint8Array(d)); } close() { if (!this.fin) { this.fin = true; this.oye.close(); } } manda(o) { this.oye.message({ data: o instanceof ArrayBuffer ? o : JSON.stringify(o) }); } ult(t) { return this.sale.filter(m => m.t === t).at(-1); } }
const sala = new Sala(), entra = (name, token, nueva) => { const w = new Falso(); sala.conectar(w, '123456', nueva); w.manda({ t: 'hola', v: 1, name, token }); return w; };

let x = entra('Nadie', 'z', false); assert.match(x.ult('error').text, /No existe/);
const a = entra('Luis', 'ta', true), b = entra('Luis', 'tb'), c = entra('<b>Ana</b>', 'tc');
assert.deepEqual(a.ult('sala').names, ['Luis', 'Luis 2', 'bAnab']); assert.equal(c.ult('sala').you, 2); assert.equal(a.ult('sala').host, 0);
b.manda({ t: 'inicia', minutes: 3 }); assert.equal(sala.partida, null, 'solo inicia el anfitrión');
a.manda(new Uint8Array([9, 8]).buffer); assert.deepEqual([...b.voz[0]], [0, 9, 8]); assert.equal(a.voz.length, 0);
a.manda({ t: 'ropa', outfit: 5, gear: 'corona_papel,capa' }); b.manda({ t: 'ropa', outfit: 99, gear: '"<b>' }); c.manda({ t: 'ropa', outfit: 17 });
a.manda({ t: 'inicia', minutes: 3, level: 1 }); clearInterval(sala.reloj);
const p = sala.partida, corre = (s, cada) => { for (let t = 0; t < s; t += 0.06) { reloj += 60; cada && cada(); sala.latir(); if (!sala.partida) return; } };
assert.equal(p.nombres.length, 8); assert.equal(a.ult('inicio').names.length, 8); assert.equal(a.ult('inicio').cn, 6, 'nivel Fácil'); { const o = a.ult('inicio').outfits; assert.deepEqual(o.slice(0, 3), [5, 0, 17]); assert.deepEqual(a.ult('inicio').gear, ['corona_papel,capa', '', '', '', '', '', '', '']); assert.equal(o.length, 8); assert.ok(!o.slice(3).includes(5) && !o.slice(3).includes(0) && o.slice(3).every(i => i < 8), 'los bots no repiten ni usan los de la familia'); } assert.ok(!('roles' in a.ult('inicio')));

// En la presentación nadie se mueve; después camina a su velocidad y no más, aunque mande de más.
let sec = 0; const camina = veces => () => { for (let k = 0; k < veces; k++) a.manda({ t: 'c', sec: ++sec, n: 3, x: 0, y: 1, l: 0, b: 0 }); };
const z0 = p.cuerpos[0].z; corre(6.5, camina(1)); assert.ok(Math.abs(p.cuerpos[0].z - z0) < 0.01);
corre(1); const z1 = p.cuerpos[0].z; corre(1, camina(5)); assert.ok(p.cuerpos[0].z - z1 < 3.6 * 1.45, 'no se puede acelerar: ' + (p.cuerpos[0].z - z1)); assert.ok(a.ult('s').ack > 0);

// Pociones: están en el mundo, se toman con su botón y quien va invisible no delata su lugar.
assert.equal(a.ult('mundo').pots.length, 24); assert.ok(a.ult('mundo').pots[0] > 0);
corre(1); p.ronda.Players[0].Potion = 2; a.manda({ t: 'c', sec: ++sec, n: 3, x: 0, y: 0, l: 0, b: 32 }); corre(0.3);
{ const s = a.ult('s'), o = b.ult('s'); assert.equal(s.me[9], 2); assert.ok(s.me[10] > 29 && s.me[10] <= 30); assert.equal(o.p[6] & 64, 64); assert.deepEqual(o.p.slice(0, 6), [0, 0, 0, 0, 0, 0]); assert.ok(a.sale.some(m => m.t === 'e' && m.type === 11 && m.kind === 2)); }
p.ronda.Players[0].EffectLeft = 0.05; corre(0.2); assert.equal(b.ult('s').p[6] & 64, 0); assert.ok(b.ult('s').p[2] !== 0); assert.ok(!b.sale.some(m => m.t === 'e' && m.type === 12), 'el final de una poción es privado');
p.ronda.Players[0].Potion = 1; a.manda({ t: 'c', sec: ++sec, n: 3, x: 0, y: 0, l: 0, b: 32 }); corre(0.3); assert.equal(p.cuerpos[0].s.Boost, 1.25); p.ronda.Players[0].EffectLeft = 0.01; corre(0.1); a.manda({ t: 'c', sec: ++sec, n: 3, x: 0, y: 0, l: 0, b: 0 }); corre(0.3); assert.equal(p.cuerpos[0].s.Boost, 1);

// Nadie recibe el rol ajeno.
for (const w of [a, b, c]) for (const m of w.sale) assert.ok(!m.roles, 'roles antes de tiempo');
// Escondido: los que siguen en pie no reciben su lugar.
const yo = p.cuerpos[1]; const ropero = p.cosas.find(o => o.d.type === 'hide'); 
if (p.ronda.Players[1].Role !== Role.Killer) { p.usar(yo, p.ronda.Players[1], ropero); corre(0.12); const f = a.ult('s'); assert.equal(f.p[7 * 1 + 6] & 2, 2); assert.equal(f.p[7], 0); assert.equal(b.ult('s').hide, ropero.n); p.salir(yo); }
// Voz de los eliminados.
p.ronda.Players[0].Alive = true; p.ronda.Players[2].Alive = false; const antesA = a.voz.length, antesC = c.voz.length; c.manda(new Uint8Array([1]).buffer); assert.equal(a.voz.length, antesA, 'un eliminado no se oye con los vivos'); a.manda(new Uint8Array([1]).buffer); assert.equal(c.voz.length, antesC + 1);
p.ronda.Players[2].Alive = true;
// Reconexión: un bot lo releva y al volver recupera su lugar.
b.close(); sala.gente[1].fuera -= 5000; sala.vigilar(); assert.equal(p.cuerpos[1].bot, true); const b2 = entra('Otro', 'tb'); assert.equal(p.cuerpos[1].bot, false); assert.equal(b2.ult('inicio').you, 1);
// Llega hasta el final y regresa a la sala.
corre(400); assert.ok(a.ult('fin')); assert.equal(a.ult('fin').roles.filter(r => r === Role.Killer).length, 1); assert.equal(sala.partida, null); assert.equal(a.ult('sala').playing, false);
const bytes = JSON.stringify(a.ult('s')).length, eventos = a.sale.filter(m => m.t === 'e').map(m => m.type + ':' + m.actor);
a.manda({ t: 'inicia', minutes: 5 }); assert.ok(sala.partida); sala.cerrar(); assert.match(a.sale.at(-1).text, /cerró/);
console.log('sala OK; cada foto', bytes, 'bytes; sucesos vistos por A:', eventos.join(' '));
