const fs=require('fs')
let s=fs.readFileSync('v04.html','utf8')
function sub(a,b){if(!s.includes(a))throw Error(a);s=s.replace(a,b)}
sub('PROTOTYPE　/　01','PROTOTYPE　/　05')
sub('</nav>','<button>◆　스테이지</button></nav>')
sub('</canvas>',`</canvas><div id="panel" hidden><div><strong id="title"></strong><p id="report"></p><div id="choices"></div><small id="hint"></small></div></div></div>`)
sub('<canvas id','<div style="position:relative"><canvas id')
sub('</style>',`#panel:not([hidden]){position:absolute;inset:0;display:grid;place-items:center;text-align:center;background:#100d19de;border-radius:8px}#title{font-size:22px}#choices{display:flex;justify-content:center;gap:8px;flex-wrap:wrap;margin:16px 0}#choices button{padding:14px;font-size:14px}#choices .on{background:#ffd281}#report{white-space:pre-line;line-height:1.8}#panel small{color:#f4ddb8}article{align-self:start}
</style>`)
sub('캐치하면 기본 길이에 맞춰집니다. 이후 적에게서 멀어지면 더 늘어나요. 기둥 회전 반경은 별도입니다.','기본 길이까지는 느슨하고, 초과한 거리만큼 당깁니다. 여유분은 추가로 늘어날 수 있는 최대 거리입니다.')
sub("['k','탄성", "['extra','탄성 여유분',5,56,1,' px'],['k','탄성")
sub('length:44,k','length:44,extra:32,k')
sub('function reset(m=mode,go=false){',`
let stage=1,attack=40,armor=0,shots=0,record=[],screen='',select=0,edge=0,chain=0,best=0,bonus=0,chainUntil=0,realTime=0
const exit={x:436,y:145}
const rewards=['드릴 강화','보호구','응급 치료']
function hasPost(){return mode===2||mode===3&&stage>=2&&screen!=='exit'}
function reset(m=mode,go=false,next=false){
 const carry=p?.hp
 if(!next){stage=1;attack=40;armor=0;record=[]}
 screen='';select=shots=chain=best=bonus=chainUntil=realTime=0;edge=0
 post.y=m===3?91:145
`)
sub(" if(m===1)es.push",` if(m===3){
  p.x=95;if(next)p.hp=carry
  es=[[355,145],[340,220],[375,55]].slice(0,stage).map(([x,y],i)=>Object.assign(unit(x,y),{hp:stage===1?60:75,max:stage===1?60:75,wait:1+i*1.1,slot:i*5,wind:0}))
 }
 if(m===1)es.push`)
sub('function toggle(){',`function showPanel(){
 const el=$('panel');el.hidden=!['reward','dead','won'].includes(screen)
 if(el.hidden)return
 const reward=screen==='reward'
 $('title').textContent=reward?'STAGE 0'+stage+'   /   보상 선택':screen==='won'?'탐험 성공':'탐험 종료'
 $('report').textContent=record.map(r=>'0'+r.stage+'층  ·  '+r.time+'초  ·  돌진 '+r.shots+'회  ·  최고 '+r.best+'연쇄').join('\\n')+(reward?'\\n적은 횟수 보너스  +'+bonus+' HP   /   현재 '+p.hp.toFixed(0)+' HP':'\\nJ로 처음부터 다시 도전')
 const btns=reward?['드릴 강화 +15','피해 감소 +4','체력 회복 +40']:['다시 시작']
 $('choices').innerHTML=''
 btns.forEach((t,i)=>{let b=document.createElement('button');b.textContent=t;b.classList.toggle('on',select===i);b.onclick=()=>{select=i;choose()};$('choices').append(b)})
 $('hint').textContent=reward?'A · D 또는 스틱으로 선택  /  J 확정  /  클릭 가능':''
}
function choose(){
 if(screen==='reward'){
 if(select===0)attack+=15
 if(select===1)armor+=4
 if(select===2)p.hp=Math.min(100,p.hp+40)
 screen='exit';log(rewards[select]);ui()
 }else if(screen==='won'||screen==='dead')reset(3,true)
}
function finish(dead){
 record.push({stage,time:realTime.toFixed(1),shots,best})
 phase='free';rope=trail=null;slow=99;p.power=tension=0;select=0
 screen=dead?'dead':stage===3?'won':'reward'
 if(screen==='reward'){let hp=p.hp;p.hp=Math.min(100,p.hp+Math.max(0,stage*3-shots)*5);bonus=Math.round(p.hp-hp)}
 ui()
}
function ai(e,dt){
 if(e.power||e.cd>0||e.held)return
 let d=dist(e,p)||1
 if(e.wind>0){
   e.vx=e.vy=0;e.wind-=dt
   if(e.wind<=0){const v=185+stage*20;e.vx=e.ax*v;e.vy=e.ay*v;e.direct=true;e.power=16+stage*2;e.wait=1.4}
 }else if((e.wait-=dt)<=0){
   e.wind=.85;e.ax=(p.x-e.x)/d;e.ay=(p.y-e.y)/d
   if(d<1){e.ax=1;e.ay=0}
 }else{
   let a=e.slot*tau/16,dx=p.x+100*Math.cos(a)-e.x,dy=p.y+100*Math.sin(a)-e.y
   let scale=34/Math.max(10,hyp(dx,dy));e.vx=dx*scale;e.vy=dy*scale
 }
}
function toggle(){if(screen&&screen!=='exit')return;`)
sub('function dash(){',`function dash(){
 if(screen&&screen!=='exit'){choose();return}`)
sub("p.power=40;","p.power=mode===3?attack:40;shots++;")
sub(' axis=[x,y];if(pad)',` axis=[x,y]
 let dir=Math.abs(x)>.5?Math.sign(x):0
 if(screen==='reward'&&dir&&!edge){select=(select+dir+3)%3;showPanel()}
 edge=dir
 if(pad)`)
sub('if(run)paused=true','if(run&&(!screen||screen==="exit"))paused=true')
sub('o.power*=.84;combo++;o.flash=.12','o.power*=.84;combo++;o.flash=.12;if(mode===3){o.hp=Math.max(0,o.hp-8);o.life=Math.min(o.life||1,.65);addChain()}')
let start=s.indexOf(' const start=clamp'),stop=s.indexOf('function impact(')
s=s.slice(0,start)+`
 rope={e,a,r:dist(p,e),rest:cfg.length}
 e.held=true;e.power=0;e.direct=false;e.wind=0
 p.vx=p.vy=0;peak=0
}
function moveTug(dt,x,y){
 const r=rope,e=r.e,n=Math.max(1,hyp(x,y))
 r.rest=cfg.length
 const dx=p.x-e.x,dy=p.y-e.y,d=hyp(dx,dy)||.001,u=dx/d,v=dy/d
 const separating=(p.vx-e.vx)*u+(p.vy-e.vy)*v
 // Slack rope never pushes endpoints apart. Only outward motion above rest is damped.
 tension=d>r.rest?cfg.k*(d-r.rest)+cfg.d*Math.max(0,separating):0
 peak=Math.max(peak,tension)
 const decay=Math.exp(-6*dt)
 p.vx=p.vx*decay+x/n*145*(1-decay)-u*tension*.42*dt
 p.vy=p.vy*decay+y/n*145*(1-decay)-v*tension*.42*dt
 e.vx=e.vx*Math.exp(-2.3*dt)+u*tension*.58*dt
 e.vy=e.vy*Math.exp(-2.3*dt)+v*tension*.58*dt
 for(let b of [p,e]){b.x+=b.vx*dt;b.y+=b.vy*dt;wall(b)}
 const max=r.rest+cfg.extra
 r.a=Math.atan2(p.y-e.y,p.x-e.x)
 r.r=dist(p,e)
 if(r.r>max||r.r<21){
  const len=clamp(r.r,21,max),ux=Math.cos(r.a),uy=Math.sin(r.a),sx=ux*len,sy=uy*len
  e.x=clamp(e.x+(p.x-e.x-sx)*.5,26-Math.min(0,sx),454-Math.max(0,sx))
  e.y=clamp(e.y+(p.y-e.y-sy)*.5,34-Math.min(0,sy),259-Math.max(0,sy))
  p.x=e.x+sx;p.y=e.y+sy
  let rel=(p.vx-e.vx)*ux+(p.vy-e.vy)*uy
  if((r.r-len)*rel>0){p.vx-=ux*rel*.5;p.vy-=uy*rel*.5;e.vx+=ux*rel*.5;e.vy+=uy*rel*.5}
  r.r=len
 }
}
function addChain(){chain=clock>chainUntil?1:chain+1;chainUntil=clock+1.25;best=Math.max(best,chain)}
`+s.slice(stop)
sub(' let dmg=a.power;',` if(mode===3){if(b!==p){b.wind=0;b.life=1.1;b.wait=1.2}if(a!==p)a.wait=1.4;addChain()}
 let dmg=mode===3&&b===p?Math.max(1,a.power-armor):a.power;`)
sub(' if(!run||paused)return',` if(!run||paused||screen&&screen!=='exit')return
 if(mode===3&&!screen)realTime+=real`)
sub('if(mode===2&&dist','if(hasPost()&&dist')
sub(' if(e.held)continue',' if(e.held)continue\n if(mode===3){if(e.power&&!e.direct&&(e.life-=dt)<=0)e.power=0;ai(e,dt)}')
sub(' for(let a of es)for(let b of es)if(a!==b&&!a.held&&!b.held)impact(a,b)',` for(let a of es)for(let b of es)if(a!==b&&!a.held&&!b.held&&(!a.direct||mode!==3))impact(a,b)
 if(mode===3){
  es=es.filter(e=>e.hp>0)
  if(screen==='exit'){if(dist(p,exit)<21){stage++;reset(3,true,true)}}
  else if(!p.hp||!es.length)finish(!p.hp)
 }`)
sub("document.getElementById('demo').hidden=mode===2","showPanel();document.getElementById('demo').hidden=mode>=2")
sub(" $('guide').textContent=a;",` if(mode===3){
  if(phase==='free')a='붉은 예고선이 사라지면 달려오는 적을 가로질러 J로 회피하세요.'
  if(phase==='hit')a='피격! 다음 돌진을 받아쳐 보세요.'
  if(screen)a=screen==='exit'?'문이 열렸습니다. 오른쪽 빛나는 구멍으로 이동하세요.':screen==='reward'?'강화를 하나 고르세요.':'탐험 기록을 확인하세요.'
 }
 $('again').textContent=mode===3?'처음부터　R':'다시 배치　R'
 $('guide').textContent=a;`)
sub(" $('meter').innerHTML=",` if(mode===3)$('score').textContent='HP '+Math.ceil(p.hp)+'　돌진 '+shots+'　최고 '+best+'연쇄'
 $('meter').innerHTML=(mode===3?'공격 '+attack+'　방어 '+armor+'　'+realTime.toFixed(1)+'초<br>':'')+`)
sub('Math.ceil(o.hp/5)','Math.ceil(20*o.hp/(o.max||100))')
sub("if(mode!==2&&phase", "if(mode<2&&phase")
sub(' if(mode===2){for',` if(mode===3){
  txt(90,16,'STAGE  0'+stage+' / 03','#ffd588',11)
  txt(392,16,'ENEMY  '+es.length,'#ffa69c')
  box(417,123,39,44,'#17131b');box(419,125,35,40,'#41323a')
  if(screen==='exit'){dot(436,145,18,'#66e3c7');dot(436,145,14,'#0d131a');txt(436,148,'▼','#79ffe0');txt(436,115,'EXIT','#79ffe0')}
  else for(let i=0;i<4;i++)box(422+i*8,125,3,40,'#755756')
  for(let e of es)if(e.wind>0){line(e,{x:e.x+e.ax*490,y:e.y+e.ay*490},'#ff6262',1,[6,3]);txt(e.x,e.y-21,'!','#ff9d68',13)}
  if(chain>1&&clock<chainUntil)txt(240,277,chain+' CHAIN','#ffd372',12)
 }
 if(hasPost()){for`)
sub('floor();reset()','floor();reset(3)')
fs.writeFileSync('index.html',s)
