// Una sala: quién está, la partida en curso y el relevo de voz. Todo vive en memoria; no se guarda ni se graba nada.
import { Partida, DT, Role, RoundPhase, RoundEventType, MAPA } from './partida.js';

const VERSION = 1, MAX_PERSONAS = 8, PERSONAJES = 8;
const TICKS_POR_FOTO = 3, PASO_MS = 60;
const CALLADO_MS = 20000, ESPERA_LOBBY_MS = 30000, RELEVO_BOT_MS = 4000, ABANDONO_MS = 90000, OCIO_MS = 25 * 60000;
// Del 8 al 11 son de la familia: solo los usan personas, nunca los bots.
// Después van los de la tienda.
const ATUENDOS = 18, DE_BOTS = 8, atuendo = v => Number.isInteger(v) && v >= 0 && v < ATUENDOS ? v : 0;
// Lo que se lleva puesto, como "corona,capa": solo se comprueba la forma y se pasa a los demás, que ignoran lo que no conocen.
const puesto = v => typeof v === 'string' && /^[a-z_]{0,24},[a-z_]{0,24}$/.test(v) ? v : '';
const r2 = v => Math.round(v * 100) / 100;

export class Sala {
  constructor() {
    this.gente = [];
    this.partida = null;
    this.codigo = '';
    this.reloj = null;
    this.guardia = null;
    this.actividad = Date.now();
  }

  async fetch(peticion) {
    const url = new URL(peticion.url);
    if (url.pathname === '/libre') return new Response(this.gente.length ? 'no' : 'si');
    const [cliente, servidor] = Object.values(new WebSocketPair());
    servidor.accept();
    this.conectar(servidor, url.searchParams.get('codigo'), url.searchParams.has('nueva'));
    return new Response(null, { status: 101, webSocket: cliente });
  }

  conectar(ws, codigo, nueva) {
    const c = { ws, quien: null, cuenta: 0, ventana: 0 };
    ws.addEventListener('message', m => { try { this.recibir(c, m.data, codigo, nueva); } catch (e) { console.log('mensaje inválido', e && e.message); } });
    const cierre = () => this.desconectar(c);
    ws.addEventListener('close', cierre); ws.addEventListener('error', cierre);
  }

  enviar(q, texto) { if (q.ws) { try { q.ws.send(texto); } catch { /* se detecta al cerrar */ } } }
  todos(obj) { const t = JSON.stringify(obj); for (const q of this.gente) this.enviar(q, t); }
  rechazar(c, text) { try { c.ws.send(JSON.stringify({ t: 'error', text })); c.ws.close(4000, 'rechazado'); } catch { /* ya cerrado */ } }
  anfitrion() { return this.gente.findIndex(q => q.ws); }

  avisarSala() {
    this.gente.forEach((q, you) => this.enviar(q, JSON.stringify({ t: 'sala', code: this.codigo, you, host: this.anfitrion(), names: this.gente.map(g => g.nombre), on: this.gente.map(g => !!g.ws), playing: !!this.partida })));
  }

  // ---------- entradas ----------

  recibir(c, datos, codigo, nueva) {
    const ahora = Date.now();
    if (ahora - c.ventana > 1000) { c.ventana = ahora; c.cuenta = 0; }
    if (++c.cuenta > 90) return;
    if (typeof datos !== 'string') {
      // Según la versión del motor, los bytes llegan como ArrayBuffer o como Blob.
      if (c.quien && datos.arrayBuffer) datos.arrayBuffer().then(b => this.voz(c.quien, b));
      else if (c.quien) this.voz(c.quien, datos);
      return;
    }
    if (datos.length > 600) return;
    const m = JSON.parse(datos);
    if (!c.quien) { if (m.t === 'hola') this.entrar(c, m, codigo, nueva); return; }
    const q = c.quien;
    q.visto = ahora;
    if (m.t === 'c') { if (this.partida && q.lugar >= 0) this.partida.comando(q.lugar, m); return; }
    this.actividad = ahora;
    if (m.t === 'inicia' && this.gente.indexOf(q) === this.anfitrion() && !this.partida) this.iniciar(m.minutes, m.level);
    else if (m.t === 'ropa') { q.ropa = atuendo(m.outfit); q.extra = puesto(m.gear); }
    else if (m.t === 'salir') { q.seFue = true; c.ws.close(1000, 'salió'); }
  }

  entrar(c, m, codigo, nueva) {
    if (m.v !== VERSION) return this.rechazar(c, 'Actualiza el juego: esta versión ya no entra a las salas nuevas.');
    if (!this.gente.length && !nueva) return this.rechazar(c, 'No existe una sala con ese código.');
    const token = String(m.token || '').slice(0, 40), conocido = this.gente.find(q => q.token === token);
    if (conocido) {
      if (conocido.ws && conocido.ws !== c.ws) { const viejo = conocido.ws; conocido.ws = null; try { viejo.close(4001, 'otra conexión'); } catch { /* ya cerrado */ } }
      conocido.ws = c.ws; conocido.visto = Date.now(); c.quien = conocido;
      this.avisarSala();
      if (this.partida && conocido.lugar >= 0) { this.partida.cuerpos[conocido.lugar].bot = false; this.partida.cuerpos[conocido.lugar].cola.length = 0; this.mandarInicio(conocido); }
      return;
    }
    if (this.gente.length >= MAX_PERSONAS) return this.rechazar(c, 'La sala está llena.');
    this.codigo = codigo;
    const base = String(m.name || '').replace(/[^\p{L}\p{N} _.-]/gu, '').trim().slice(0, 12) || 'Jugador';
    let nombre = base;
    for (let n = 2; this.gente.some(q => q.nombre === nombre); n++) nombre = base.slice(0, 10) + ' ' + n;
    c.quien = { token, nombre, ws: c.ws, visto: Date.now(), lugar: -1, fuera: 0, ropa: atuendo(m.outfit), extra: puesto(m.gear) };
    this.gente.push(c.quien);
    this.actividad = Date.now();
    if (!this.guardia) this.guardia = setInterval(() => this.vigilar(), 2000);
    this.avisarSala();
  }

  desconectar(c) {
    const q = c.quien;
    if (!q || q.ws !== c.ws) return;
    q.ws = null; q.fuera = Date.now();
    if (q.seFue && !this.partida) this.gente.splice(this.gente.indexOf(q), 1);
    this.avisarSala();
    if (!this.gente.length) this.cerrar();
  }

  /** Conexiones muertas, relevos por bots y salas vacías. */
  vigilar() {
    const ahora = Date.now();
    for (const q of [...this.gente]) {
      if (q.ws && ahora - q.visto > CALLADO_MS) { const ws = q.ws; q.ws = null; q.fuera = ahora; try { ws.close(4002, 'sin respuesta'); } catch { /* ya cerrado */ } this.avisarSala(); }
      if (q.ws) continue;
      if (this.partida) { if (q.lugar >= 0 && (q.seFue || ahora - q.fuera > RELEVO_BOT_MS)) this.partida.cuerpos[q.lugar].bot = true; }
      else if (ahora - q.fuera > ESPERA_LOBBY_MS) { this.gente.splice(this.gente.indexOf(q), 1); this.avisarSala(); }
    }
    const nadie = !this.gente.some(q => q.ws), ultima = Math.max(0, ...this.gente.map(q => q.fuera));
    if (!this.gente.length || (nadie && ahora - ultima > ABANDONO_MS) || (!this.partida && ahora - this.actividad > OCIO_MS)) this.cerrar();
  }

  cerrar() {
    clearInterval(this.reloj); clearInterval(this.guardia); this.reloj = this.guardia = null;
    for (const q of this.gente) if (q.ws) { try { q.ws.send(JSON.stringify({ t: 'error', text: 'La sala se cerró por falta de actividad.' })); q.ws.close(4003, 'sala cerrada'); } catch { /* ya cerrado */ } }
    this.gente = []; this.partida = null;
  }

  /** La voz solo pasa de largo. En la partida, los eliminados se oyen entre ellos y no con los que siguen en pie. */
  voz(q, datos) {
    const n = datos.byteLength;
    if (!n || n > 2000) return;
    q.visto = this.actividad = Date.now();
    const caido = g => !!this.partida && (g.lugar < 0 || !this.partida.ronda.Players[g.lugar].Alive);
    const sale = new Uint8Array(n + 1);
    sale[0] = this.gente.indexOf(q); sale.set(new Uint8Array(datos), 1);
    const habla = caido(q);
    for (const g of this.gente) if (g !== q && g.ws && (!habla || caido(g))) { try { g.ws.send(sale.buffer); } catch { /* se detecta al cerrar */ } }
  }

  // ---------- partida ----------

  /** Sin nivel, como mandan los APK anteriores, se juega en Difícil: así era antes. */
  iniciar(minutos, nivel) {
    const van = this.gente.filter(q => q.ws);
    this.gente.forEach(q => { q.lugar = van.indexOf(q); });
    this.partida = new Partida({ semilla: crypto.getRandomValues(new Uint32Array(1))[0], humanos: van.map(q => q.nombre), total: Math.max(PERSONAJES, van.length), minutos: Number(minutos) || 4, nivel: Number(nivel) || 3 });
    // Cada persona sale como eligió; los bots usan los personajes que quedaron libres.
    this.ropa = van.map(q => q.ropa);
    this.extra = this.partida.nombres.map((_, i) => van[i] ? van[i].extra : '');
    const libres = [...Array(DE_BOTS).keys()].filter(i => !this.ropa.includes(i));
    for (let i = 0; this.ropa.length < this.partida.nombres.length; i++) this.ropa.push(libres.length ? libres[i % libres.length] : i % DE_BOTS);
    for (const q of van) this.mandarInicio(q);
    this.antes = Date.now(); this.debe = 0;
    this.reloj = setInterval(() => this.latir(), PASO_MS);
  }

  mandarInicio(q) {
    const p = this.partida, r = p.ronda, yo = r.Players[q.lugar];
    this.enviar(q, JSON.stringify({ t: 'inicio', you: q.lugar, names: p.nombres, outfits: this.ropa, gear: this.extra, role: yo.Role, cn: r.CluesNeeded, p: this.posiciones(true), alives: r.Players.map(j => j.Alive), net: r.NetOnFloor ? [r.NetX, r.NetY, r.NetZ].map(r2) : [], sec: p.cuerpos[q.lugar].sec }));
    this.enviar(q, this.mundo());
  }

  posiciones(todo) {
    const s = [];
    for (const b of this.partida.cuerpos) {
      const j = this.partida.ronda.Players[b.i], e = b.esc.Hidden, ver = todo || (!e && !j.Invisible);
      s.push(ver ? r2(b.x) : 0, ver ? r2(b.y) : 0, ver ? r2(b.z) : 0, ver ? Math.round(b.s.FacingYaw) : 0, ver ? r2(b.s.VelX) : 0, ver ? r2(b.s.VelZ) : 0,
        (j.Alive ? 1 : 0) | (e ? 2 : 0) | (b.piso ? 4 : 0) | (b.s.Running ? 8 : 0) | (b.s.CelebrateLeft > 0 ? 16 : 0) | (b.s.InteractLeft > 0 ? 32 : 0) | (j.Invisible ? 64 : 0));
    }
    return s;
  }

  mundo() {
    const de = f => this.partida.cosas.filter(f).map(o => o.n);
    return JSON.stringify({ t: 'mundo', doors: de(o => o.abierta), lamps: de(o => o.on), done: de(o => o.hecho), pots: this.partida.ronda.Potions.flatMap(q => [q.Kind, r2(q.X), r2(q.Y), r2(q.Z)]) });
  }

  latir() {
    const p = this.partida, ahora = Date.now();
    if (!p) return;
    this.debe = Math.min(this.debe + (ahora - this.antes) / 1000, 0.5); this.antes = ahora;
    while (this.debe >= DT) {
      this.debe -= DT; p.avanzar();
      for (const a of p.avisos.splice(0)) this.avisar(a);
      if (p.terminada()) return this.terminar();
    }
    if (p.cambio) { p.cambio = false; const t = this.mundo(); for (const q of this.gente) if (q.lugar >= 0) this.enviar(q, t); }
    this.foto();
  }

  foto() {
    const p = this.partida, r = p.ronda;
    const comun = { t: 's', tick: p.tick, ph: r.Phase, tl: r2(r.TimeLeft), el: r2(r.Elapsed), cf: r.CluesFound, cs: r.CaseSolved };
    const vivos = this.posiciones(false), caidos = this.posiciones(true);
    for (const q of this.gente) {
      if (!q.ws || q.lugar < 0) continue;
      const b = p.cuerpos[q.lugar], j = r.Players[q.lugar];
      const total = b.inv ? p.duracion(b.inv) : 0;
      this.enviar(q, JSON.stringify({ ...comun, p: j.Alive ? vivos : caidos, ack: b.sec, role: j.Role, hasNet: j.HasNet, lost: j.LostNet, hide: b.lugar ? b.lugar.n : -1,
        me: [b.x, b.y, b.z, b.inv ? b.invT : 0, total, j.Cooldown, j.SearchCooldown, b.aturdido, j.Potion, j.Effect, j.EffectLeft].map(r2) }));
    }
  }

  avisar(a) {
    const q = i => this.gente.find(g => g.lugar === i);
    if (a.ocupado !== undefined) { const g = q(a.ocupado); if (g) this.enviar(g, JSON.stringify({ t: 'ocupado' })); return; }
    if (a.descubierto !== undefined) { const g = q(a.descubierto); if (g) this.enviar(g, JSON.stringify({ t: 'descubierto' })); return; }
    if (a.leido !== undefined) { const g = q(a.leido); if (g) this.enviar(g, JSON.stringify({ t: 'leido', item: a.cosa, fresh: a.nuevo })); return; }

    const e = a.e, r = this.partida.ronda;
    if (e.Type === RoundEventType.Ended) return;
    const m = { t: 'e', type: e.Type, target: e.Target, x: r2(e.X), y: r2(e.Y), z: r2(e.Z), yaw: r2(e.Yaw), usedNet: e.Net, kind: e.Kind };
    if (e.Type === RoundEventType.Hint) {
      // Se avisa el cuarto, no el lugar exacto ni quién es.
      const z = MAPA.zonas[this.partida.zona(e.Actor)];
      if (z) { m.x = z.pos[0]; m.y = z.pos[1]; m.z = z.pos[2]; }
    }
    const publico = e.Type === RoundEventType.Captured || e.Type === RoundEventType.CaseSolved;
    for (const g of this.gente) {
      if (g.lugar < 0) continue;
      const vio = !a.testigos || a.testigos[g.lugar], caido = !r.Players[g.lugar].Alive;
      const sabe = publico || e.Actor === g.lugar || (e.Type !== RoundEventType.Hint && e.Type !== RoundEventType.NetPicked && vio);
      // Las pociones ajenas no se anuncian: solo su dueño, y quien lo vio tomarla o vio romperse un escudo.
      if ((e.Type === RoundEventType.PotionPicked || e.Type === RoundEventType.PotionEnded) && e.Actor !== g.lugar) continue;
      if ((e.Type === RoundEventType.PotionDrunk || e.Type === RoundEventType.ShieldBroke) && !sabe && e.Target !== g.lugar) continue;
      // Un intento fallido que nadie vio no se anuncia. Quien ya cayó mira la partida completa.
      if (e.Type === RoundEventType.Missed && !sabe && !caido) continue;
      this.enviar(g, JSON.stringify({ ...m, actor: sabe ? e.Actor : -1 }));
    }
  }

  terminar() {
    const p = this.partida, r = p.ronda;
    clearInterval(this.reloj); this.reloj = null; this.partida = null; this.actividad = Date.now();
    this.todos({ t: 'fin', winner: r.Winner, text: r.Reason, roles: r.Players.map(j => j.Role), alives: r.Players.map(j => j.Alive), cf: r.CluesFound });
    this.gente = this.gente.filter(q => q.ws || !q.seFue);
    this.gente.forEach(q => { q.lugar = -1; });
    this.avisarSala();
  }
}
