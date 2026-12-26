// Recorre el caso 2 completo. Requiere Playwright.
// Uso: node pruebas/caso2.js maquinista|taquillera|violinista|viajera
const {chromium}=require('playwright'),path=require('path'),fs=require('fs'),assert=require('assert');
const D=path.join(__dirname,'capturas/');fs.mkdirSync(D,{recursive:true});
const malo=process.argv[2]||'maquinista',IDS=['maquinista','taquillera','violinista','viajera'];
const U=require('url').pathToFileURL(path.join(__dirname,'..','index.html')).href+'#test';
(async()=>{
const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-unsafe-swiftshader']});
const p=await b.newPage({viewport:{width:844,height:390}});p.setDefaultTimeout(5000);
const errs=[];p.on('pageerror',e=>errs.push(''+e));p.on('console',m=>m.type()=='error'&&errs.push(m.text()));
const btn=t=>p.click(`#db button:text-is("${t}")`),txt=s=>p.textContent(s);
await p.goto(U);await p.click('#skip2');await btn('Empezar el caso');
// 1. Sorteo: siempre hay un solo culpable posible y nunca basta una evidencia
const sorteo=await p.evaluate(()=>{const v=new Set();for(let n=0;n<300;n++){T.start();const K=T.K,m=K.datos[K.malo];
 const ig=k=>K.datos[k].filter((x,i)=>x==m[i]).length;for(const k in K.datos)if(k!=K.malo&&ig(k)!=1)return 'mal '+JSON.stringify(K.datos);
 if(new Set(K.lugares).size!=3)return 'lugares';v.add(K.malo+JSON.stringify(K.datos)+K.lugares)}return v.size});
assert(sorteo>250,sorteo);console.log('partidas distintas en 300 sorteos:',sorteo);
// 2. Todo se alcanza caminando y saltando, y de las vías se puede salir
const reach=await p.evaluate(()=>{const G=T.G;G.open.puertaSala||G.use(G.map.interactables[0]);const S=.25;
 const bfs=s=>{const key=a=>Math.round(a[0]/S)+','+Math.round(a[2]/S)+','+Math.round(a[1]/.3),seen=new Set([key(s)]),q=[s];
  for(let h=0;h<q.length;h++){const c=q[h];for(const[dx,dz]of[[S,0],[-S,0],[0,S],[0,-S]])for(const up of[0,.12,.34,1.1]){if(up&&G.hit([c[0],c[1]+up,c[2]]))break;const n=[c[0]+dx,c[1]+up,c[2]+dz];if(G.hit(n))continue;
   while(n[1]>-3&&!G.hit([n[0],n[1]-.05,n[2]]))n[1]-=.05;if(n[1]<-2)return 'cae fuera del mapa en '+n;const k=key(n);if(!seen.has(k)){seen.add(k);q.push(n)}break}}return q};
 const a=bfs([6,.05,3.5]);if(typeof a=='string')return a;const near=(e,r)=>a.filter(c=>Math.hypot(c[0]-e[0],c[2]-e[2])<r&&Math.abs(e[1]+.3-c[1]-.9)<1.8).length;
 const o={};T.LUGAR.forEach((e,i)=>o['lugar'+i]=near(e,1.6));o.tablero=near(T.EVI.tablero.pos,1.6);for(const k in T.SUS)o[k]=near(T.SUS[k].pos,1.4);
 const L=T.LUGAR[0],c=[L[0],L[1]+.3,L[2]],ve=q=>{const g=G.pos;G.pos=q;const r=G.ve(c);G.pos=g;return r};
 o.dentroVagon=a.filter(q=>q[1]>.05&&q[2]>-6&&q[2]<-3.9&&q[0]<-3.2&&q[0]>-13.8&&Math.hypot(q[0]-c[0],q[2]-c[2])<1.6&&ve(q)).length;
 o.vagonDesdeAfuera=a.filter(q=>(q[2]<-6.2||q[2]>-3.7)&&q[1]<2&&Math.hypot(q[0]-c[0],q[2]-c[2])<1.9&&ve(q)).length;
 const via=bfs([2,-.95,-7.3]);o.salidaVias=typeof via=='string'?0:via.filter(c=>c[1]>-.1&&c[2]>0).length;return o});
console.log(reach);assert.equal(reach.vagonDesdeAfuera,0);delete reach.vagonDesdeAfuera;for(const k in reach)assert(reach[k]>5,k+' '+reach[k]);
// Entrar al vagón caminando, con el mismo control que usa el jugador, y salir
const anda=await p.evaluate(()=>{const G=T.G,r=[],go=(y,n)=>{T.O.Yaw=y;T.stick.X=0;T.stick.Y=1;T.step(n);T.stick.Y=0;T.step(5);r.push(G.pos.map(v=>+v.toFixed(2)))};
 G.pos=[-8.5,.05,-1.5];G.prev=[...G.pos];go(180,40);go(-90,55);go(90,55);go(0,60);return r});
console.log('caminata vagón:',JSON.stringify(anda));assert(anda[0][2]<-4.2&&anda[0][1]>.05,'no entra');assert(anda[1][0]<-11.3,'no avanza');assert(anda[3][2]>-3,'no sale');
// 3. Partida completa con el botón de uso
await p.evaluate(m=>{do T.start();while(T.K.malo!=m)},malo);
for(const id of await p.evaluate(()=>T.G.extra.map(i=>i.id))){
 const ok=await p.evaluate(id=>{const G=T.G,i=G.extra.find(x=>x.id==id),y0=i.type=='npc'?0:i.pos[1]-.3;
  for(const dy of [.08,-.42,-.75,-1,-1.02+.08])for(const r of [.9,1.2,1.5])for(let a=0;a<6.28;a+=.2){const q=[i.pos[0]+Math.sin(a)*r,y0+dy,i.pos[2]+Math.cos(a)*r];if(q[1]<-1||G.hit(q))continue;
   G.pos=[...q];G.prev=[...q];G.s.VelY=0;G.s.FacingYaw=T.O.Yaw=Math.atan2(-Math.sin(a),-Math.cos(a))*57.2958;T.step(12);if(G.near&&G.near.id==id)return true}return false},id);
 assert(ok,'sin alcance: '+id);if(malo=='maquinista')await p.screenshot({path:D+'c2-'+id+'.png'});
 await p.evaluate(()=>{T.on.use=true;T.step(1)});if(id==malo)await p.screenshot({path:D+'c2-habla-'+id+'.png'});await btn('Anotado')}
await p.reload();assert.deepEqual(await p.evaluate(()=>[T.K.n,T.K.vistas.length,T.K.dichos.length,T.G.map.id]),[2,4,4,'estacion']);
// 4. Cambiar de caso conserva el avance
await p.click('#book');await btn('Ir al caso 1');await btn('Empezar el caso');assert.equal(await p.evaluate(()=>T.G.map.id),'patio');
await p.evaluate(()=>T.step(2));await p.click('#book');await btn('Ir al caso 2');assert.deepEqual(await p.evaluate(()=>[T.G.map.id,T.K.vistas.length,T.K.malo]),['estacion',4,malo]);
await p.setViewportSize({width:390,height:844});await p.evaluate(()=>T.step(2));await p.click('#book');await p.screenshot({path:D+'c2-libreta-'+malo+'.png'});await btn('Cerrar');await p.setViewportSize({width:844,height:390});
// 5. Acusaciones
const acusa=async id=>{await p.evaluate(id=>T.meet(T.G.extra.find(x=>x.id==id)),id);await btn('Acusar');await btn('Acusar');return txt('#dt')};
for(const x of IDS.filter(x=>x!=malo)){assert.equal(await acusa(x),'Acusación equivocada');console.log(await txt('#dx p'));await btn('Seguir investigando')}
assert.equal(await acusa(malo),'Caso resuelto');console.log(await txt('#dx'));await p.screenshot({path:D+'c2-fin-'+malo+'.png'});await btn('Explorar la estación');
// 6. Volver a entrenar y partida guardada antes de existir el caso 2
await p.evaluate(()=>T.step(2));await p.click('#book');await btn('Entrenar');await btn('Entrenar');await p.evaluate(()=>T.step(2));assert.equal(await txt('#goalh'),'Entrenamiento');
await p.reload();assert.equal(await txt('#goalh'),'Entrenamiento');
await p.evaluate(()=>{localStorage.clear();localStorage.setItem('mystery-caso1',JSON.stringify({on:true,malo:'botanico',vistas:['escena'],dichos:[],fallos:0,fin:false}))});await p.reload();
assert.deepEqual(await p.evaluate(()=>[T.K.n,T.K.on,T.K.malo,T.K.vistas.length]),[1,true,'botanico',1]);
assert.deepEqual(errs,[]);console.log('OK',malo);await b.close()})().catch(e=>{console.log('FALLA',e.message);process.exit(1)});
