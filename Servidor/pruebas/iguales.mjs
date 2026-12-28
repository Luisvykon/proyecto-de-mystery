// El servidor traduce las reglas de C# a JavaScript. Esta prueba y OnlineTests.PhoneAndServerAgree deben dar lo mismo.
import { caminar } from '../src/partida.js'; import assert from 'node:assert/strict'; import fs from 'node:fs';
import { Rng, Round, RoundConfig, Role, LocomotionConfig, LocomotionSimulator, PlayerCommand } from '../src/generado/reglas.js';
const c = new LocomotionConfig(), s = LocomotionSimulator.Create(c, 0), g = new Rng(2026), m = new PlayerCommand(); let x = 0, z = 0;
for (let i = 0; i < 1500; i++) { if (i % 25 === 0) { m.MoveX = g.Range(-1, 1); m.MoveY = g.Range(-1, 1); m.LookYaw = g.Range(-180, 180); m.Run = g.Chance(0.6); } caminar(s, c, m, true, false); x += s.VelX * 0.02; z += s.VelZ * 0.02; }
let roles = ''; for (let k = 1; k <= 24; k++) for (const p of new Round(new RoundConfig(), [...'abcdefgh'], 11, Role.None, new Rng(k * 7919)).Players) if (p.Role !== Role.Innocent) roles += p.Role + p.Name;
const f = new URL('../../Assets/MysteryHunt/Tests/EditMode/OnlineTests.cs', import.meta.url), n = { '@X@': x.toFixed(4), '@Z@': z.toFixed(4), '@S@': s.Stamina.toFixed(4), '@R@': roles };
let t = fs.readFileSync(f, 'utf8');
if (process.argv[2] === 'escribir') { for (const k in n) t = t.replace(k, n[k]); fs.writeFileSync(f, t); }
const lee = k => t.match(new RegExp('Server' + k + ' = "?([^";]+?)f?"?;'))[1];
assert.equal(lee('X'), n['@X@']); assert.equal(lee('Z'), n['@Z@']); assert.equal(lee('Stamina'), n['@S@']); assert.ok(t.includes('"' + roles + '"')); console.log('reglas iguales', n['@X@'], n['@Z@'], roles.length);
