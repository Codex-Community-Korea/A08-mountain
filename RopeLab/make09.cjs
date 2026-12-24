const fs=require('fs')
let s=fs.readFileSync('v08.html','utf8')
function sub(a,b){if(!s.includes(a))throw Error(a);s=s.replace(a,b)}
sub('PROTOTYPE　/　08','PROTOTYPE　/　09')
sub('<button>로프</button></nav>','<button>로프</button><button>접근</button></nav><div id="approach" hidden></div>')
sub("['tempo','bounce','sliders']", "['tempo','bounce','sliders','approach']")
sub("const def={","const def={charge:365,cap:3,radius:5,walk:64,showPath:0,assist:1,shake:1,")
sub("of [\n ['warn'",`of [
 ['charge','적 돌진 속도',200,560,5,' px/s'],['cap','동시 예고·돌진 상한',1,8,1,''],['radius','경유 반경 중심',4,6,.25,' u'],['walk','접근 속도',30,110,2,' px/s'],['showPath','접근 경로 보기',0,1,1,''],['assist','충돌 예측선',0,1,1,''],['shake','화면 흔들림',0,1,1,''],
 ['warn'`)
sub("const group=['warn'", "const group=['charge','cap','radius','walk','showPath','assist','shake'].includes(id)?'approach':['warn'")
sub('let chains=[];',`let points=0,pulse=0,sparks=[],audio=null,muted=false
const U=22
function unlock(){
 if(typeof window==='undefined'||!window.AudioContext||muted)return
 try{audio??=new AudioContext();if(audio.state==='suspended')audio.resume().catch(()=>{})}catch{}
}
function tone(hz,vol=.045){
 if(!audio||muted||audio.state!=='running')return
 const o=audio.createOscillator(),v=audio.createGain(),t=audio.currentTime
 o.type='triangle';o.frequency.value=hz;v.gain.setValueAtTime(vol,t);v.gain.exponentialRampToValueAtTime(.0001,t+.14)
 o.connect(v);v.connect(audio.destination);o.start(t);o.stop(t+.15)
}
if(typeof window!=='undefined'){
 window.addEventListener('pointerdown',unlock)
 window.addEventListener('keydown',unlock)
 $('sound').onclick=()=>{muted=!muted;$('sound').textContent=muted?'효과음 꺼짐':'효과음 켜짐';if(!muted)unlock()}
}
let chains=[];`)
sub('<button id="defaults">','<button id="sound">효과음 켜짐</button><button id="defaults">')
sub('chains=[];screen=',"points=pulse=0;sparks=[];chains=[];screen=")
sub('slot:(i*5)%16,wind:0','slot:-1,band:((i*7)%9-4)/4,wind:0')
sub(' if(m===1)es.push',' if(m===3)planRoutes()\n if(m===1)es.push')
sub("record.push({stage,time","record.push({stage,points,time")
sub("+r.best+'연쇄'", "+r.best+'연쇄  ·  '+r.points+'점'")
sub("+'　최고 '+best+'연쇄'", "+'　최고 '+best+'연쇄　'+points+'점'")
const i=s.indexOf('function ai('),j=s.indexOf('function toggle()',i)
s=s.slice(0,i)+`// Assign each wave a nearby, unoccupied approach direction. The guide bends the path, not the destination.
function planRoutes(){
 const sorted=[...es].sort((a,b)=>Math.atan2(a.y-p.y,a.x-p.x)-Math.atan2(b.y-p.y,b.x-p.x))
 for(const [i,e] of sorted.entries()){
  e.slot=Math.floor(i*16/sorted.length+8.5)%16
  e.lane=i%2?1:-1
 }
}
function guide(e){
 const a=e.slot*tau/16,rad=U*clamp(cfg.radius+e.band*.75,4,6)
 return {x:p.x+rad*Math.cos(a),y:p.y+rad*Math.sin(a)}
}
function route(e){
 const q=guide(e),d=dist(e,p)||1
 const ux=(e.x-p.x)/d,uy=(e.y-p.y)/d
 const side=((q.y-p.y)*ux-(q.x-p.x)*uy)/U
 const bend=clamp(side*.36+e.lane*.32,-1.35,1.35)*clamp((d-55)/88,0,1)
 let dx=-ux-uy*bend,dy=-uy+ux*bend
 for(const b of es)if(b!==e){
  const h=dist(e,b)
  if(h<52&&h>.001){let repel=(52-h)/52*1.45/h;dx+=(e.x-b.x)*repel;dy+=(e.y-b.y)*repel}
 }
 const forward=dx*ux+dy*uy
 if(forward>-.28){dx-=ux*(forward+.28);dy-=uy*(forward+.28)}
 const n=hyp(dx,dy)||1
 return {x:dx/n,y:dy/n}
}
function ai(e,dt){
 if(e.power||e.cd>0||e.held)return
 const d=dist(e,p)
 if(e.wind>0){
  e.vx=e.vy=0;e.wind-=dt
  if(e.wind<=0){const v=cfg.charge;e.vx=e.ax*v;e.vy=e.ay*v;e.owner=null;e.direct=true;e.power=16+stage*2;e.wait=1.4}
  return
 }
 e.wait-=dt
 if(e.wait<=0&&d<168&&es.filter(b=>b.direct||b.wind>0).length<cfg.cap){
  e.wind=cfg.warn;e.ax=(p.x-e.x)/(d||1);e.ay=(p.y-e.y)/(d||1)
  if(d<1){e.ax=1;e.ay=0}
  e.vx=e.vy=0;return
 }
 const dir=route(e),q=guide(e),near=clamp((d-45)/40,0,1)
 // Steer past the guide toward the player. Peel away when another attacker has priority.
 let x=dir.x,y=dir.y
 if(d<78){
  const a=Math.atan2(e.y-p.y,e.x-p.x),escape=clamp((78-d)/30,0,1)
  x=x*near+escape*(Math.cos(a)-e.lane*Math.sin(a)*.65)
  y=y*near+escape*(Math.sin(a)+e.lane*Math.cos(a)*.65)
 }
 const k=1-Math.exp(-9*dt),speed=cfg.walk/Math.max(1,hyp(x,y))
 e.vx+=(x*speed-e.vx)*k;e.vy+=(y*speed-e.vy)*k
}
`+s.slice(j)
sub('if(!e.power){e.vx*=Math.exp','if(!e.power){if(mode!==3||e.cd>0){e.vx*=Math.exp')
sub('e.vy*=Math.exp(-8*dt)}','e.vy*=Math.exp(-8*dt)}}')
sub('chain=++chains[b.owner];',`chain=++chains[b.owner];points+=100*chain;tone(320*Math.pow(2,Math.min(chain,12)/12));pulse=.09;`)
sub(' if(b!==p)roll(b,dmg);',` if(chainHit&&(a.hp<=0||b.hp<=0)){
  points+=250;tone(1120)
  for(let o of [a,b])if(o.hp<=0)sparks.push({x:o.x,y:o.y,t:.45})
 }
 if(dmg>=30)pulse=.09
 if(b!==p)roll(b,dmg);`)
sub('o.wallTick=clock;roll','o.wallTick=clock;if(cfg.wallD>=30)pulse=.08;roll')
sub('drillFx-=real;', 'pulse-=real;sparks=sparks.filter(o=>(o.t-=real)>0);drillFx-=real;')
sub('function draw(){',`function prediction(origin,angle,ignore){
 const ux=Math.cos(angle),uy=Math.sin(angle)
 let distance=Math.min(290,ux>0?(W()-26-origin.x)/ux:ux<0?(26-origin.x)/ux:Infinity,uy>0?(H()-31-origin.y)/uy:uy<0?(34-origin.y)/uy:Infinity),target=null
 for(const other of es){
  if(other===ignore||other.hp<=0)continue
  const x=other.x-origin.x,y=other.y-origin.y,along=x*ux+y*uy,off=x*uy-y*ux
  if(along<=0||Math.abs(off)>22)continue
  const t=Math.max(0,along-Math.sqrt(484-off*off))
  if(t<distance){target=other;distance=t}
 }
 return {x:origin.x+distance*ux,y:origin.y+distance*uy,target}
}
function preview(o,a){
 const hit=prediction(o,a,o);line(o,hit,'#91ffe2',2,[4,4])
 if(!hit.target)return
 let b=hit.target;g.beginPath();g.arc(b.x,b.y,15,0,tau);g.strokeStyle='#ffdc64';g.lineWidth=2;g.stroke()
 const angle=Math.atan2(b.y-hit.y,b.x-hit.x)
 line(b,{x:b.x+65*Math.cos(angle),y:b.y+65*Math.sin(angle)},'#ffdc64',1,[3,3])
}
function draw(){`)
sub(' g.save();g.translate(-cx,-cy)',` const caught=phase==='tug'&&slow<cfg.time,zoom=caught?1+.055*Math.sin(Math.PI*slow/cfg.time):1
 const wobble=cfg.shake&&pulse>0?pulse*22:0
 g.save();g.translate(240+wobble*Math.sin(clock*210),145+wobble*Math.cos(clock*155));g.scale(zoom,zoom);g.translate(-240-cx,-145-cy)`)
sub("  g.restore();for(let e of es)if(e.wind",`  g.restore()
  if(cfg.showPath){
   for(let i=0;i<16;i++){let a=tau*i/16;dot(p.x+cfg.radius*U*Math.cos(a),p.y+cfg.radius*U*Math.sin(a),2,'#9fbbcc')}
   for(let e of es)if(!e.power&&!e.held&&e.wind<=0){
    const q=guide(e),v=route(e);dot(q.x,q.y,2,'#61dbc7');line(e,{x:e.x+v.x*24,y:e.y+v.y*24},'#61dbc7',1,[2,2])
   }
  }
  for(let e of es)if(e.wind`)
sub(" if(rope){let e=rope.e||post;",` if(caught){box(cx,cy,480,290,'#100a214d');dot(rope.e.x,rope.e.y,17,'#7bffdf66')}
 if(rope){let e=rope.e||post;`)
sub(" line(rope.e||p,{x:p.x+185", " if(cfg.assist&&rope.e)preview(e,a);else line(rope.e||p,{x:p.x+185")
sub(' for(let f of fx)txt',` for(let f of sparks){
  for(let i=0;i<10;i++){let r=9+(.45-f.t)*62;box(f.x+r*Math.cos(i*tau/10),f.y+r*Math.sin(i*tau/10),3,3,'#ffcc57')}
  txt(f.x,f.y-24,'CHAIN KO','#fff3ad',11)
 }
 for(let f of fx)txt`)
sub("480*(1-slow/cfg.time)),4,'#91fce0'","480*(1-slow/cfg.time)),4,cfg.time-slow<.2?'#ffae57':'#91fce0'")
sub('화면 밖 적은 점, 이동 중인 위협은 화살표로 보입니다. 붉은 화살표는 내 쪽으로 향하는 공격입니다.','접근 탭에서 경로 보기 1로 16방향과 접근 벡터를 확인하세요. 민트색 점선은 예상 경로, 노란색은 첫 충돌 대상과 진행 방향입니다.')
fs.writeFileSync('index.html',s)
