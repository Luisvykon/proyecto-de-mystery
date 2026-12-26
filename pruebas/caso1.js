// Recorre el caso 1 completo. Requiere Playwright.
// Uso: node pruebas/caso1.js mensajera|botanico|nocturna
const {chromium}=require('playwright');const path=require('path'),fs=require('fs');const D=path.join(__dirname,'capturas/');fs.mkdirSync(D,{recursive:true});(async()=>{const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-unsafe-swiftshader']});const p=await b.newPage({viewport:{width:844,height:390}});p.on('pageerror',e=>console.log('ERR',e));p.on('console',m=>m.type()=='error'&&console.log('CON',m.text()));
p.setDefaultTimeout(5000);const U=require('url').pathToFileURL(path.join(__dirname,'..','index.html')).href+'#test';await p.goto(U);
const btn=t=>p.click(`#db button:text-is("${t}")`);
await p.evaluate(()=>T.step(5));await p.click('#skip');await p.screenshot({path:D+process.argv[2]+'-1.png'});await btn('Empezar el caso');
await p.evaluate(()=>T.step(30));await p.screenshot({path:D+process.argv[2]+'-2.png'});
// reachability: walk with a grid BFS using the real collision
const reach=await p.evaluate(()=>{const out={};const G=T.G;G.open.puerta||G.use(G.map.interactables[0]);
 const S=.25,seen=new Map(),q=[[0,.05,-9]];const key=a=>Math.round(a[0]/S)+','+Math.round(a[2]/S)+','+Math.round(a[1]/.3);seen.set(key(q[0]),1);const all=[];
 while(q.length){const c=q.shift();all.push(c);for(const[dx,dz]of[[S,0],[-S,0],[0,S],[0,-S]]){for(const up of[0,.34,1.1]){let n=[c[0]+dx,c[1]+up,c[2]+dz];if(up&&G.hit([c[0],n[1],c[2]]))break;if(G.hit(n))continue;while(n[1]>0){const m=[n[0],n[1]-.05,n[2]];if(G.hit(m)||m[1]<0)break;n=m}
 const k=key(n);if(!seen.has(k)){seen.set(k,1);q.push(n)}break}}}
 for(const id in T.EVI){const e=T.EVI[id].pos;out[id]=all.filter(a=>Math.hypot(a[0]-e[0],a[2]-e[2])<1.5&&Math.abs(e[1]+.3-a[1]-.9)<1.9).length}
 for(const id in T.SUS){const e=T.SUS[id].pos;out[id]=all.filter(a=>Math.hypot(a[0]-e[0],a[2]-e[2])<1.2).length}return out});console.log(reach);
// each culprit, real "use" flow
for(const malo of [process.argv[2]]){await p.evaluate(m=>{T.start();T.K.malo=m;
  localStorage.setItem('mystery-caso1',JSON.stringify({on:true,malo:m,vistas:[],dichos:[],fallos:0}))},malo);await p.reload();
 const ids=await p.evaluate(()=>T.G.extra.map(i=>i.id));console.log(malo,ids.join());
 for(const id of ids){const r=await p.evaluate(id=>{const i=T.G.extra.find(x=>x.id==id),G=T.G;
   for(let a=0;a<48;a++)for(const rr of [.9,1.2,1.5]){const y=i.type=='npc'?.05:(id=='tarima'?1.6:id=='escena'?.1:.05);const q=[i.pos[0]+Math.sin(a*.131)*rr,y,i.pos[2]+Math.cos(a*.131)*rr];if(G.hit(q))continue;G.pos=[...q];G.prev=[...q];G.s.FacingYaw=T.O.Yaw=Math.atan2(i.pos[0]-q[0],i.pos[2]-q[2])*57.2958;T.O.Pitch=14;T.step(12);if(G.near&&G.near.id==id){return [G.near.prompt,document.getElementById('uset').textContent]}}return null},id);
  if(!r)console.log('NO NEAR',id);await p.screenshot({path:D+process.argv[2]+`-${id}.png`});await p.evaluate(()=>{T.on.use=true;T.step(1)});
  if(malo=='mensajera'&&(id=='nocturna'))await p.screenshot({path:D+process.argv[2]+'-talk.png'});
  await p.click('#db button')}
 await p.reload();const st=await p.evaluate(()=>[T.K.vistas.length,T.K.dichos.length]);console.log('restored',st);
 const acc=async id=>{await p.evaluate(id=>T.meet(T.G.extra.find(x=>x.id==id)),id);await btn('Acusar');await btn('Acusar');const t=await p.textContent('#dt');return t};
 const bad=['mensajera','botanico','nocturna'].find(x=>x!=malo);console.log(await acc(bad));await btn('Seguir investigando');console.log(await acc(malo),'|',await p.textContent('#dx'));
 if(malo=='mensajera')await p.screenshot({path:D+process.argv[2]+'-fin.png'});await btn('Explorar el patio');await p.evaluate(()=>T.step(3));console.log(await p.textContent('#goalt'))}
await p.setViewportSize({width:390,height:844});await p.evaluate(()=>T.step(2));await p.click('#book');await p.screenshot({path:D+process.argv[2]+'-port.png'});await btn('Entrenar');await btn('Entrenar');await p.evaluate(()=>T.step(2));console.log(await p.textContent('#goalh'),await p.textContent('#goalt'));await p.screenshot({path:D+process.argv[2]+'-port2.png'});
// live loop + training finish + keyboard dialog
await p.evaluate(()=>{T.G.goals.Current=5;T.on.joy=true;T.step(3)});console.log('tras entrenar:',await p.textContent('#dt'));await p.keyboard.press('Enter');console.log(await p.evaluate(()=>T.K.on));
const L=await b.newPage({viewport:{width:500,height:260}});L.on('pageerror',e=>console.log('ERR',e));await L.goto(U.replace('#test',''));await L.keyboard.down('KeyW');await L.waitForTimeout(3000);await L.keyboard.up('KeyW');console.log('live',await L.evaluate(()=>T.G.pos));
await b.close()})()
