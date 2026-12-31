// Una ronda completa en la mansión: cuerpos, choques, objetos, reglas y bots. No sabe nada de la red.
import { Rng, Round, RoundConfig, RoundPhase, RoundEventType, Role, NavGraph, BotBrain, BotBody, PlayerCommand, LocomotionConfig, LocomotionSimulator, HidingState, HidingRules, InteractionRules, ZoneRules } from './generado/reglas.js';
import MAPA from './generado/mapa.js';

export const DT = 0.02;
// El teléfono calcula con números de 32 bits. Redondear igual evita que un tick de diferencia al cansarse separe las posiciones.
const DT32 = Math.fround(DT), NUMEROS = ['VelX', 'VelY', 'VelZ', 'FacingYaw', 'Stamina', 'StaminaDelay', 'CoyoteLeft', 'JumpBufferLeft', 'CelebrateLeft', 'InteractLeft'];
export function caminar(estado, config, cmd, piso, techo) {
  LocomotionSimulator.Step(estado, config, cmd, piso, techo, DT32);
  for (const k of NUMEROS) estado[k] = Math.fround(estado[k]);
}
const RADIO = 0.36, ALTO = 1.8, ESCALON = 0.35, ATURDIDO = 2.5, CREDITO_MAX = 18;
const NOMBRES = ['Ramona', 'Nacho', 'Inés', 'Beto', 'Olga', 'Chuy', 'Tere', 'Paco', 'Lola', 'Memo', 'Nora'];

// Los sólidos se reparten en una cuadrícula de 1 m para no revisar toda la casa en cada paso.
const CUADROS = new Map();
for (const q of MAPA.solidos)
  for (let a = Math.floor(q[0] - 1); a <= Math.floor(q[1] + 1); a++)
    for (let c = Math.floor(q[4] - 1); c <= Math.floor(q[5] + 1); c++) {
      const k = a * 1000 + c;
      if (!CUADROS.has(k)) CUADROS.set(k, []);
      CUADROS.get(k).push(q);
    }
const cerca = (x, z) => CUADROS.get(Math.floor(x) * 1000 + Math.floor(z)) || [];
const TAPAN = MAPA.solidos.filter(q => q[1] - q[0] + q[5] - q[4] > 0.25);

function cruza(a, b, q) {
  let t0 = 0, t1 = 1;
  for (let i = 0; i < 3; i++) {
    const d = b[i] - a[i], lo = q[i * 2], hi = q[i * 2 + 1];
    if (Math.abs(d) < 1e-9) { if (a[i] < lo || a[i] > hi) return false; continue; }
    let u = (lo - a[i]) / d, v = (hi - a[i]) / d;
    if (u > v) [u, v] = [v, u];
    t0 = Math.max(t0, u); t1 = Math.min(t1, v);
    if (t0 > t1) return false;
  }
  return true;
}

export class Partida {
  /** humanos: nombres de las personas; ocupan los primeros lugares y los bots completan hasta total. */
  constructor({ semilla, humanos, total, minutos, nivel = RoundConfig.Hard, config = {} }) {
    const azar = new Rng(semilla);
    this.cfg = Object.assign(RoundConfig.ForLevel(nivel), { PlaySeconds: RoundConfig.ClampMinutes(minutos) * 60 }, config);
    const usados = new Set(humanos), nombres = [...humanos], libre = azar.Index(NOMBRES.length);
    for (let i = 0; nombres.length < total; i++) {
      const n = NOMBRES[(libre + i) % NOMBRES.length];
      if (!usados.has(n) || i >= NOMBRES.length) nombres.push(n);
    }
    this.nombres = nombres;
    this.loc = new LocomotionConfig();
    this.nav = new NavGraph(MAPA.rutas);
    this.cosas = MAPA.cosas.map((d, n) => {
      const o = { n, d, c: [...d.pos], abierta: false, on: d.on, hecho: false, dentro: -1 };
      if (d.type === 'door') {
        const g = d.yaw * Math.PI / 180, ux = Math.cos(g), uz = -Math.sin(g), w = d.size[0];
        o.c[0] += ux * w / 2; o.c[2] += uz * w / 2;
        const hx = Math.abs(ux) * w / 2 + 0.05, hz = Math.abs(uz) * w / 2 + 0.05;
        o.caja = [o.c[0] - hx, o.c[0] + hx, d.pos[1] - 1.12, d.pos[1] + 1.12, o.c[2] - hz, o.c[2] + hz];
      }
      return o;
    });
    const porId = Object.fromEntries(this.cosas.map(o => [o.d.id, o]));
    this.puertas = MAPA.rutas.doors.map(d => porId[d]);
    this.metas = MAPA.rutas.targets.map(t => porId[t.id]);
    this.ronda = new Round(this.cfg, nombres, this.cosas.filter(o => o.d.type === 'inspect').length, Role.None, azar);
    const primero = azar.Index(MAPA.apariciones.length);
    this.cuerpos = nombres.map((_, i) => {
      const s = MAPA.apariciones[(primero + i) % MAPA.apariciones.length];
      return { i, x: s.pos[0], y: s.pos[1], z: s.pos[2], piso: true, techo: false, s: LocomotionSimulator.Create(this.loc, s.yaw), esc: new HidingState(), lugar: null, entrada: null, inv: null, invT: 0, mano: null, aturdido: 0,
        humano: i < humanos.length, bot: i >= humanos.length, cola: [], credito: 6, sec: 0 };
    });
    this.sincronizar();
    this.ver = (a, b) => this.seVen(a, b);
    const mundo = {
      CanSee: this.ver,
      DoorIsOpen: d => this.puertas[d].abierta,
      TargetUsed: t => this.metas[t].d.type === 'hide' ? this.metas[t].dentro >= 0 : this.metas[t].hecho,
      ZoneOf: i => this.zona(i),
    };
    this.cerebros = nombres.map((_, i) => new BotBrain(i, this.nav, this.ronda, mundo, new Rng(azar.Index(1e6) + 7)));
    this.ronda.PlacePotions(this.nav, new Rng(azar.Index(1e6) + 7));
    this.pociones = this.ronda.PotionVersion;
    this.cuerpoBot = new BotBody();
    this.avisos = [];   // sucesos para la red, ya aplicados
    this.cambio = true; // alguna puerta, luz o rastro cambió
    this.tick = 0;
  }

  zona(i) { const b = this.cuerpos[i]; return ZoneRules.Find(MAPA.zonas, b.x, b.y, b.z); }
  terminada() { return this.ronda.Phase === RoundPhase.Ended; }

  seVen(a, b) {
    const p = this.cuerpos[a], q = this.cuerpos[b], s = [p.x, p.y + 1.35, p.z], e = [q.x, q.y + 1.2, q.z];
    for (const k of TAPAN) if (cruza(s, e, k)) return false;
    for (const d of this.puertas) if (!d.abierta && cruza(s, e, d.caja)) return false;
    return true;
  }

  sincronizar() {
    for (const b of this.cuerpos) {
      const p = this.ronda.Players[b.i];
      p.X = b.x; p.Y = b.y; p.Z = b.z; p.Facing = b.s.FacingYaw; p.Hidden = b.esc.Hidden;
    }
  }

  /** Un teléfono pide moverse n ticks. Se ejecuta cuando le alcanza el tiempo real: nadie puede ir más rápido. */
  comando(i, { sec, n, x, y, l, b }) {
    const c = this.cuerpos[i], num = v => Number.isFinite(v) ? v : 0;
    if (c.cola.length >= 12) c.cola.shift();
    const cmd = new PlayerCommand();
    cmd.MoveX = num(x); cmd.MoveY = num(y); cmd.LookYaw = num(l) % 360;
    cmd.Run = !!(b & 1); cmd.Jump = !!(b & 2); cmd.Interact = !!(b & 4); cmd.Celebrate = !!(b & 8); cmd.Act = !!(b & 16); cmd.Drink = !!(b & 32);
    c.cola.push({ sec: num(sec), n: Math.max(1, Math.min(3, num(n) | 0)), cmd });
  }

  avanzar() {
    if (this.terminada()) return;
    this.tick++;
    for (const b of this.cuerpos) {
      if (!this.ronda.Players[b.i].Alive) { b.cola.length = 0; continue; }
      b.aturdido = Math.max(0, b.aturdido - DT);
      if (b.bot) {
        this.cuerpoBot.Reachable = b.mano ? b.mano.d.id : '';
        this.cuerpoBot.Investigating = !!b.inv;
        this.cuerpoBot.Speed = Math.hypot(b.s.VelX, b.s.VelZ);
        this.paso(b, this.cerebros[b.i].Next(this.tick, this.cuerpoBot, DT));
        continue;
      }
      b.credito = Math.min(CREDITO_MAX, b.credito + 1);
      while (b.cola.length && b.credito >= b.cola[0].n && this.ronda.Players[b.i].Alive) {
        const { sec, n, cmd } = b.cola.shift();
        b.credito -= n;
        for (let k = 0; k < n; k++) {
          this.paso(b, cmd);
          cmd.Jump = cmd.Interact = cmd.Celebrate = cmd.Act = cmd.Drink = false;
        }
        b.sec = sec;
      }
    }
    this.sincronizar();
    this.ronda.Tick(DT);
    if (this.pociones !== this.ronda.PotionVersion) { this.pociones = this.ronda.PotionVersion; this.cambio = true; }
    for (let i = 0; i < this.ronda.Events.length; i++) this.aplicar(this.ronda.Events[i]);
    this.ronda.Events.Clear();
  }

  aplicar(e) {
    for (const c of this.cerebros) c.Notify(e);
    if (e.Type === RoundEventType.WrongTarget) this.cuerpos[e.Target].aturdido = ATURDIDO;
    if (e.Type === RoundEventType.Eliminated) { this.salir(this.cuerpos[e.Target]); this.cuerpos[e.Target].inv = null; }
    // Quién puede saber quién fue: solo la víctima, el autor y los testigos.
    const testigos = e.Actor >= 0 ? this.cuerpos.map(b => b.i === e.Actor || b.i === e.Target || this.seVen(b.i, e.Actor)) : null;
    this.avisos.push({ e, testigos });
  }

  paso(b, orden) {
    const p = this.ronda.Players[b.i];
    let cmd = orden;
    b.s.Boost = this.ronda.BoostOf(b.i);
    if (this.ronda.Phase !== RoundPhase.Playing || b.aturdido > 0) cmd = HidingRules.Restrict(orden);
    if (b.esc.Hidden) {
      caminar(b.s, this.loc, HidingRules.Restrict(cmd), true, false);
      if (HidingRules.Tick(b.esc, cmd.Interact, DT)) this.salir(b);
      this.sincronizar();
      return;
    }
    caminar(b.s, this.loc, cmd, b.piso, b.techo);
    this.mover(b);
    b.mano = this.alcanza(b, p);
    if (cmd.Interact && b.mano) this.usar(b, p, b.mano);
    this.investigar(b, p);
    this.sincronizar();
    if (cmd.Act && this.ronda.Act(b.i, cmd.LookYaw, this.ver)) b.s.InteractLeft = 0.5;
    if (cmd.Drink) this.ronda.Drink(b.i);
  }

  mover(b) {
    const ox = b.x, oz = b.z;
    b.x += b.s.VelX * DT; b.z += b.s.VelZ * DT;
    for (let k = 0; k < 3; k++) {
      for (const q of cerca(b.x, b.z)) this.empujar(b, q, ox, oz);
      for (const d of this.puertas) if (!d.abierta) this.empujar(b, d.caja, ox, oz);
    }
    let suelo = -5; b.techo = false;
    const sube = b.s.VelY * DT;
    for (const q of cerca(b.x, b.z)) {
      const dx = Math.max(q[0] - b.x, 0, b.x - q[1]), dz = Math.max(q[4] - b.z, 0, b.z - q[5]);
      if (dx * dx + dz * dz > 0.09) continue;
      if (q[3] <= b.y + ESCALON + 0.01 && q[3] > suelo) suelo = q[3];
      if (q[2] >= b.y + 1 && q[2] < b.y + ALTO + sube) b.techo = true;
    }
    if (b.s.VelY > 0) { if (!b.techo) b.y += sube; b.piso = false; return; }
    // Al bajar escalones el cuerpo se pega al suelo, igual que en el teléfono.
    const baja = b.y + sube;
    if (baja <= suelo + (b.piso ? 0.5 : 0)) { b.y = suelo; b.piso = true; }
    else { b.y = baja; b.piso = false; }
  }

  empujar(b, q, ox, oz) {
    if (q[3] <= b.y + ESCALON || q[2] >= b.y + ALTO) return;
    const cx = Math.max(q[0], Math.min(b.x, q[1])), cz = Math.max(q[4], Math.min(b.z, q[5]));
    const dx = b.x - cx, dz = b.z - cz, l = Math.hypot(dx, dz);
    if (l >= RADIO) return;
    if (l < 1e-6) { b.x = ox; b.z = oz; return; }
    b.x = cx + dx / l * RADIO; b.z = cz + dz / l * RADIO;
  }

  alcanza(b, p) {
    const z = this.zona(b.i), id = z < 0 ? null : MAPA.zonas[z].id;
    let mejor = null, menos = 1e9;
    for (const o of this.cosas) {
      if (o.d.type === 'hide' && o.dentro >= 0 && b.bot && p.Role !== Role.Killer) continue;
      if (!ZoneRules.Allows(o.d.zone, id)) continue;
      const s = InteractionRules.Score(o.c[0] - b.x, o.c[1] - b.y - 0.9, o.c[2] - b.z, b.s.FacingYaw);
      if (s < 0 || s >= menos) continue;
      mejor = o; menos = s;
    }
    return mejor;
  }

  usar(b, p, o) {
    if (o.d.type === 'door') {
      if (!o.abierta) o.abierta = true;
      else if (InteractionRules.DoorCanClose(b.x - o.c[0], b.z - o.c[2])) o.abierta = false;
      this.cambio = true;
    } else if (o.d.type === 'lamp') { o.on = !o.on; this.cambio = true; }
    else if (o.d.type === 'hide') {
      if (p.Role === Role.Killer) return this.revisar(b, o);
      if (o.dentro >= 0) { this.avisos.push({ ocupado: b.i }); return; }
      b.inv = null; b.entrada = [b.x, b.y, b.z]; b.lugar = o; o.dentro = b.i;
      HidingRules.Enter(b.esc);
      [b.x, b.y, b.z] = o.d.inside; b.s.VelX = b.s.VelY = b.s.VelZ = 0;
    } else if (o.d.type === 'inspect' && b.inv !== o) { b.inv = o; b.invT = 0; b.quieto = 0; }
  }

  revisar(b, o) {
    if (!this.ronda.TrySearch(b.i)) return;
    b.s.InteractLeft = 0.5;
    if (o.dentro < 0) return;
    const v = this.cuerpos[o.dentro];
    this.salir(v); this.sincronizar();
    this.cerebros[v.i].ForcedOut(b.i);
    this.avisos.push({ descubierto: v.i });
  }

  salir(b) {
    if (!b.lugar) return;
    [b.x, b.y, b.z] = b.entrada; b.esc.Hidden = false; b.lugar.dentro = -1; b.lugar = null; b.piso = true;
  }

  duracion(o) { return o.hecho ? 0 : o.d.seconds * this.cfg.ClueTimeScale; }

  investigar(b, p) {
    if (!b.inv) return;
    const v = Math.hypot(b.s.VelX, b.s.VelZ);
    b.invT += DT; b.quieto = v < 0.2 && b.piso ? 0 : b.quieto + DT;
    if (b.quieto > 0.3 || b.mano !== b.inv) { b.inv = null; return; }
    if (b.invT < this.duracion(b.inv)) return;
    const nuevo = !b.inv.hecho;
    this.avisos.push({ leido: b.i, cosa: b.inv.n, nuevo });
    if (nuevo && p.Role !== Role.Killer) { b.inv.hecho = true; this.cambio = true; this.ronda.AddClue(b.i); }
    b.inv = null;
  }
}
export { MAPA, Role, RoundPhase, RoundEventType, Round };
