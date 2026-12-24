const fs=require('fs')
let s=fs.readFileSync('v05.html','utf8')
function sub(a,b){if(!s.includes(a))throw Error(a);s=s.replace(a,b)}
sub('PROTOTYPE　/　05','PROTOTYPE　/　06')
sub('<div id="sliders"></div>',`<nav id="groups"><button class="on">템포</button><button>충돌</button><button>로프</button></nav><div id="tempo"></div><div id="bounce" hidden></div><div id="sliders" hidden></div>`)
sub('</style>',`#groups{margin:12px 0;gap:6px}#groups button{flex:1}aside label{margin-top:11px}aside p{margin:8px 0}aside hr{margin:12px 0}article{position:sticky;top:8px}@media(max-width:920px){article{position:static}aside{display:block}}
</style>`)
sub('기본 길이까지는 느슨하고, 초과한 거리만큼 당깁니다. 여유분은 추가로 늘어날 수 있는 최대 거리입니다.','적 수치와 충돌 설정은 스테이지에 적용됩니다. 체력은 남은 비율을 유지합니다. 대시 중에도 방향을 꺾을 수 있어요.')
sub('const def={rear', 'const def={warn:.4,trap:.8,turn:7,blend:.12,hp:150,hit:18,wallD:32,bodyD:38,launch:445,bounceK:1.08,transfer:1.06,drag:.24,life:2.2,rear')
sub("of [['rear'",`of [
 ['warn','적 돌진 예고',.1,1.5,.05,' s'],['trap','회피 로프 유지',.2,2,.05,' s'],['turn','대시 선회 속도',0,16,.5,' rad/s'],['blend','대시 후 감속',0,.35,.01,' s'],['hp','적 체력',40,400,5,''],['hit','드릴 기본 피해',5,60,1,''],
 ['wallD','벽 충돌 피해',0,100,1,''],['bodyD','적끼리 충돌 피해',0,100,1,''],['launch','첫 타격 속도',150,650,5,' px/s'],['bounceK','벽 반사 배율',.5,1.5,.01,'×'],['transfer','적 충돌 속도 배율',.5,1.5,.01,'×'],['drag','이동 마찰',0,1,.02,''],['life','튕김 지속 시간',.5,5,.1,' s'],
 ['rear'`)
sub("$('sliders').append(l)",`const group=['warn','trap','turn','blend','hp','hit'].includes(id)?'tempo':['wallD','bodyD','launch','bounceK','transfer','drag','life'].includes(id)?'bounce':'sliders';$(group).append(l)`)
sub("cfg[id]=+i.value;",`if(id==='hp'&&mode===3)for(let e of es){e.hp=e.hp/e.max*(+i.value);e.max=+i.value}
 if(id==='hit')attack+=+i.value-cfg.hit
 cfg[id]=+i.value;`)
sub("tune(def);$('soft')","$('soft')")
sub('const exit={',`tune(def)
;[...$('groups').children].forEach((b,i)=>b.onclick=()=>['tempo','bounce','sliders'].forEach((id,j)=>{$(id).hidden=i!==j;$('groups').children[j].classList.toggle('on',i===j)}))
const exit={`)
sub('attack=40;armor','attack=cfg.hit;armor')
sub('hp:stage===1?60:75,max:stage===1?60:75','hp:cfg.hp,max:cfg.hp')
sub('e.wind=.85','e.wind=cfg.warn')
sub('t:.36};','t:cfg.trap,points:[{x:p.x,y:p.y}]};')
sub('p.t=.18','p.glide=0;p.t=.18')
sub('p.t=.43','p.glide=0;p.t=.43')
sub(" let x=trail.end.x-trail.x,y=trail.end.y-trail.y,t=clamp(((e.x-trail.x)*x+(e.y-trail.y)*y)/(x*x+y*y||1),0,1)\n return hyp(e.x-trail.x-t*x,e.y-trail.y-t*y)<13",` let start=trail
 for(let end of trail.points){
  let x=end.x-start.x,y=end.y-start.y,t=clamp(((e.x-start.x)*x+(e.y-start.y)*y)/(x*x+y*y||1),0,1)
  if(hyp(e.x-start.x-t*x,e.y-start.y-t*y)<13)return true
  start=end
 }
 return false`)
sub('if(trail&&phase==="dash")trail.end={x:p.x,y:p.y}',`if(trail&&phase==="dash"){trail.end={x:p.x,y:p.y};trail.points.push(trail.end)}`)
sub("if(phase==='free'){let n=Math.max(1,hyp(x,y));p.vx=x*112/n;p.vy=y*112/n}",`if(phase==='dash'&&hyp(x,y)>.15){
  const delta=Math.atan2(p.vx*y-p.vy*x,p.vx*x+p.vy*y)
  const theta=Math.atan2(p.vy,p.vx)+clamp(delta,-cfg.turn*dt,cfg.turn*dt)
  p.vx=415*Math.cos(theta);p.vy=415*Math.sin(theta)
 }
 if(phase==='free'){
  const n=Math.max(1,hyp(x,y)),k=p.glide>0?Math.min(1,dt/p.glide):1
  p.vx+=(x*112/n-p.vx)*k;p.vy+=(y*112/n-p.vy)*k
  p.glide=Math.max(0,(p.glide||0)-dt)
 }`)
sub("&&(p.t-=dt)<=0){phase='free'","&&(p.t-=dt)<=0){if(phase==='dash')p.glide=cfg.blend;phase='free'")
sub("phase='tug';trail=null","phase='tug';p.glide=0;trail=null")
sub("phase='hit';p.t=.23","phase='hit';p.glide=0;p.t=.23")
sub("line(trail,trail.end,'#81ffe6',3,[6,2]);",`g.beginPath();g.moveTo(trail.x,trail.y);for(let q of trail.points)g.lineTo(q.x,q.y);g.strokeStyle='#81ffe6';g.lineWidth=3;g.setLineDash([6,2]);g.stroke();g.setLineDash([]);`)
sub("o[v]*=o.power?-.87:0;",`o[v]*=o.power?-(mode===3&&o!==p?cfg.bounceK:.87):0;`)
sub("o.hp=Math.max(0,o.hp-8);o.life=Math.min(o.life||1,.65);addChain()",`if(o.wallTick!==clock){o.hp=Math.max(0,o.hp-cfg.wallD);o.wallTick=clock;fx.push({x:o.x,y:o.y,t:.42,d:cfg.wallD});addChain()}limit(o)`)
sub('function impact(a,b){',`function limit(o){const f=Math.min(1,700/(hyp(o.vx,o.vy)||1));o.vx*=f;o.vy*=f}
function impact(a,b){`)
sub("b.life=1.1","b.life=cfg.life")
sub(" let dmg=mode===3&&b===p?Math.max(1,a.power-armor):a.power;",` const chainHit=mode===3&&a!==p&&b!==p
 const knock=mode===3&&b!==p?(a===p?cfg.launch:Math.min(700,hyp(a.vx,a.vy)*cfg.transfer)):0
 if(chainHit){a.hp=Math.max(0,a.hp-cfg.bodyD);a.flash=.2;fx.push({x:a.x,y:a.y,t:.42,d:cfg.bodyD})}
 let dmg=chainHit?cfg.bodyD:mode===3&&b===p?Math.max(1,a.power-armor):a.power;`)
sub('b.power=dmg*.72','b.power=a.power*.72')
sub('b.vx=x*(135+dmg*6);b.vy=y*(135+dmg*6)','b.vx=x*(knock||135+dmg*6);b.vy=y*(knock||135+dmg*6)')
s=s.replaceAll('Math.exp(-.38*dt)','Math.exp(-(mode===3?cfg.drag:.38)*dt)')
sub("if(!e.power){e.vx", "if(!e.power){e.vx")
sub("if(mode===3){if(e.power&&!e.direct&&(e.life-=dt)<=0)e.power=0;ai(e,dt)}",`if(mode===3){if(e.power&&!e.direct&&(e.life-=dt)<=0){e.power=0;e.vx=e.vy=0}ai(e,dt)}`)
sub("if(!e.power&&e.cd<=0&&phase!=='tug'", "if(!e.power&&e.cd<=0&&phase!=='tug'")
sub('if(phase===\'drill\'||phase===\'hit\')impact(p,e)',"if(phase==='drill'||phase==='hit')impact(p,e)")
sub("b.hp=Math.max(0,b.hp-dmg)","b.hp=Math.max(0,b.hp-dmg)")
sub("if(trail){g.beginPath()", "if(trail){g.beginPath()")
fs.writeFileSync('index.html',s)
