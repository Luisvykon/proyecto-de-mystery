import { Sala } from './sala.js';
export { Sala };

const codigoNuevo = () => String(crypto.getRandomValues(new Uint32Array(1))[0] % 900000 + 100000);

export default {
  async fetch(peticion, env) {
    const url = new URL(peticion.url);
    if (url.pathname !== '/ws') return new Response('Mystery Hunt: servidor en línea\n');
    if (peticion.headers.get('Upgrade') !== 'websocket') return new Response('Se necesita WebSocket', { status: 426 });

    let codigo = url.searchParams.get('sala') || '';
    const nueva = codigo === 'nueva';
    if (nueva) {
      for (let i = 0; i < 6; i++) {
        codigo = codigoNuevo();
        const r = await env.SALAS.get(env.SALAS.idFromName(codigo)).fetch('https://sala/libre');
        if ((await r.text()) === 'si') break;
      }
    } else if (!/^\d{6}$/.test(codigo)) return new Response('Código inválido', { status: 400 });

    const destino = new Request('https://sala/ws?codigo=' + codigo + (nueva ? '&nueva=1' : ''), peticion);
    return env.SALAS.get(env.SALAS.idFromName(codigo)).fetch(destino);
  },
};
