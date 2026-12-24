const fs=require('fs')
let s=fs.readFileSync('QA-019/v12.html','utf8')
function sub(a,b){if(!s.includes(a))throw Error(a);s=s.replace(a,b)}
sub('PROTOTYPE　/　09','PROTOTYPE　/　13')
sub('</style>',`#practice{margin:10px 0 8px;padding:10px;background:#211e30;border-radius:8px}#practice nav button{flex:1;padding:9px 5px}#practice .row{margin-top:9px;color:#dad6e7;font-size:13px}#practice label{display:flex;align-items:center;gap:6px;margin:0}#practice input{width:auto;margin:0;accent-color:#ffbd55}#practice button:disabled{opacity:.55}#practice small{font-size:12px;color:#ffdc94}#practice[hidden]{display:none}</style>`)
sub('◆　스테이지</button></nav>',`◆　스테이지</button><button>∞　더미 연습</button></nav>
<div id="practice" hidden>
<nav id="styles"><button>1　회피 캐치</button><button>2　돌진 반사</button><button>3　드릴 홀드</button></nav>
<div class="row"><label><input id="autoDummy" type="checkbox" checked>더미 반복 돌진</label><label><input id="perk" type="checkbox">회피 캐치 추가</label><small>체력 무제한 · R 재배치</small></div>
</div>`)
sub('function hasPost()',`let style=2,perk=false,practice
function practiceUI(){
 $('practice').hidden=mode!==4
 if(mode!==4)return
 $('perk').checked=style===1||perk
 $('perk').disabled=style===1
 $('autoDummy').disabled=style===1
 if(style===1)$('autoDummy').checked=true
 Array.from($('styles').children).forEach((b,i)=>b.classList.toggle('on',i+1===style))
}
Array.from($('styles').children).forEach((b,i)=>b.onclick=()=>{
 style=i+1
 $('autoDummy').checked=style===1||perk||practice.auto
 reset(4,true)
})
$('autoDummy').onchange=()=>reset(4,true)
$('perk').onchange=()=>{perk=$('perk').checked;reset(4,true)}
function newPractice(){
 const e=es[0]
 p.x=146;e.x=310
 practice={auto:$('autoDummy').checked,aim:0,landed:0,hurt:0,walls:0,streak:0,record:0}
 e.wait=1.2;e.wind=0
 practiceUI()
}
function launchDrill(a){
 drillAngle=practice.aim=a;drillFx=.15
 phase='drill';shots++;slow=99;rope=trail=null;tension=0
 Object.assign(p,{vx:480*Math.cos(a),vy:480*Math.sin(a),power:cfg.hit,cd:0,t:.43,glide:0})
}
function practiceAttack(){
 const e=es[0],aim=hyp(...axis)>.2?Math.atan2(axis[1],axis[0]):practice.aim
 if(phase==='hold'){
  e.held=false;e.wait=1.25;e.ignore=true
  launchDrill(aim)
  return
 }
 if(phase==='drill'&&style===3&&practice.redirect&&dist(p,e)>25){
  practice.redirect=false
  launchDrill(aim)
  return
 }
 if(phase!=='free')return
 run=true
 if(!practice.redirect)practice.streak=0
 practice.redirect=false
 launchDrill(aim)
 if(perk)deployTrail(Math.cos(aim),Math.sin(aim),1)
}
function dummyHit(e){
 const dx=e.x-p.x,dy=e.y-p.y,d=hyp(dx,dy)
 if(e.ignore||d>22)return
 const a=d>.01?Math.atan2(dy,dx):drillAngle
 if(dx*p.vx+dy*p.vy<0&&d>10)return
 practice.landed++;pulse=.08;trail=null;p.power=0;p.vx=p.vy=0;drillFx=0
 Object.assign(e,{direct:false,wind:0,wait:1.2,flash:.14,vx:0,vy:0,power:0})
 fx.push({x:e.x,y:e.y,t:.42,d:cfg.hit})
 if(style===3){
  phase='hold';e.held=true;practice.redirect=true
  practice.record=Math.max(practice.record,++practice.streak)
  practice.aim=drillAngle
  tone(520);log('드릴 고정 · '+practice.streak+'연속')
 }else{
  phase='free';e.power=cfg.hit;e.vx=Math.cos(a)*cfg.launch;e.vy=Math.sin(a)*cfg.launch
  roll(e,cfg.hit);tone(360);log('튕겨내기')
 }
}
function dummyStep(e,dt){
 if(e.ignore&&dist(e,p)>23)e.ignore=false
 if(!e.power&&practice.auto&&!e.ignore){
  if(e.wind>0){
   if((e.wind-=dt)<=0)Object.assign(e,{power:24,direct:true,vx:e.ax*cfg.charge,vy:e.ay*cfg.charge})
  }else if((e.wait-=dt)<=0){
   const a=Math.atan2(p.y-e.y,p.x-e.x)
   e.ax=Math.cos(a);e.ay=Math.sin(a);e.wind=cfg.warn
  }
 }
 if(e.power&&!e.direct&&(e.life-=dt)<=0)e.power=0
 if(!e.power)e.vx=e.vy=0
}
function hasPost()`)
sub("if(m===1)Object.assign","if(m===4)newPractice();else $('practice').hidden=true\n if(m===1)Object.assign")
sub("b.onclick=()=>reset(i)","b.onclick=()=>reset(i,i===4)")
sub("if(phase==='tug'||phase==='orbit')return action()",`if(mode===4&&paused)return
 if(phase==='tug'||phase==='orbit')return action()
 if(mode===4&&style!==1)return practiceAttack()`)
sub("phase='dash'\n // Reserve",`phase='dash'
 deployTrail(x,y,n)
 p.vx=x/n*415;p.vy=y/n*415;p.glide=0;p.t=.18
}
function deployTrail(x,y,n){
 // Reserve`)
sub("reach:cfg.length-13}\n p.vx=x/n*415;p.vy=y/n*415;p.glide=0;p.t=.18","reach:cfg.length-13}")
sub("drillFx=.18;drillAngle=a","if(mode===4)return launchDrill(a)\n drillFx=.18;drillAngle=a")
sub("onkeydown=e=>{if(e.repeat",`onkeydown=e=>{
 if(mode===4&&!e.repeat&&/^Digit[123]$/.test(e.code)){$('styles').children[Number(e.code.at(-1))-1].click();return}
 if(e.repeat`)
sub("mode===3&&o!==p?cfg.bounceK","(mode===3||mode===4)&&o!==p?cfg.bounceK")
sub("o.power*=.84;combo++","if(mode===4){practice.walls++;pulse=.05;limit(o)}o.power*=.84;combo++")
sub("if(phase==='tug')moveTug",`if(mode===4&&hyp(x,y)>.2&&['free','hold'].includes(phase))practice.aim=Math.atan2(y,x)
 if(phase==='hold'){drillAngle=practice.aim}
 else if(phase==='tug')moveTug`)
sub('if(mode===3){if(e.power','if(mode===4)dummyStep(e,dt)\n if(mode===3){if(e.power')
sub('const brake=mode===3?', 'const brake=mode>=3?')
sub(' wall(e)\n if(trail&&',` wall(e)
 if(mode===4){
  if(!e.power&&!e.wind&&e.wait<=0){e.wait=1;e.vx=e.vy=0}
  if(phase==='drill'&&dist(p,e)<=22&&!e.ignore&&!trail?.pending){dummyHit(e);continue}
 }
 if(trail&&`)
sub("if(trail&&['dash','free'].includes(phase))","if(trail&&(['dash','free'].includes(phase)||mode===4&&phase==='drill'))")
sub("if(dist(p,e)>=cfg.length&&outward>0)grab(e)","if(dist(p,e)>=cfg.length&&outward>0){p.power=0;grab(e)}")
sub(" if(phase==='drill'||phase==='hit'){",` if(mode===4){
  if(dist(p,e)<=22&&phase==='free'&&e.power&&!e.ignore&&p.cd<=0){
   practice.hurt++;practice.streak=0;practice.redirect=false
   notice(false,e.power);pulse=.08
   Object.assign(p,{cd:.32,flash:.16,vx:e.vx*.5,vy:e.vy*.5,glide:.2})
   Object.assign(e,{power:0,direct:false,wait:1,vx:0,vy:0})
  }
  if(phase==='free'&&!e.power&&!e.ignore&&dist(p,e)<22){
   const a=Math.atan2(p.y-e.y,p.x-e.x)
   p.x=e.x+22*Math.cos(a);p.y=e.y+22*Math.sin(a);wall(p)
  }
  continue
 }
 if(phase==='drill'||phase==='hit'){`)
sub(" if(trail?.pending)a=",` if(mode===4){
  if(phase==='free')a=style===1?'적이 가까워지면 옆으로 J 회피 → 줄이 팽팽해지면 J 반격':'WASD로 조준 · J로 선제 돌진'+(perk?' · 빗겨 지나가면 고리로 캐치':'')+' · 1 / 2 / 3 방식 변경'
  if(phase==='hold')a='고정 중 · WASD로 다음 방향 조준 → J로 다시 돌진 · 이탈 후 공중에서 J 한 번 더 가능'
  if(phase==='drill'&&practice.redirect)a='더미를 벗어나면 이동 방향 + J로 한 번 더 돌진'
 }
 if(trail?.pending)a=`)
sub("({free:'이동',tug:","({hold:'드릴 고정',free:'이동',tug:")
sub(" if(mode===3)$('score')",` if(mode===4)$('score').textContent='명중 '+practice.landed+'/'+shots+'　피격 '+practice.hurt+'　캐치 '+hits+(style===3?'　최장 '+practice.record+'연속':'　벽 '+practice.walls)
 if(mode===3)$('score')`)
sub(" for(let e of es)actor(e,false)",` if(mode===4){
  const e=es[0]
  if(e.wind>0){line(e,{x:e.x+e.ax*500,y:e.y+e.ay*500},'#ff6262',1,[6,3]);txt(e.x,e.y-21,'!','#ff9d68',13)}
  if(phase==='hold'||phase==='free'&&style!==1){
   const a=practice.aim,dx=Math.cos(a),dy=Math.sin(a)
   line(p,{x:p.x+206*dx,y:p.y+206*dy},'#8bfde2',2,[5,4])
   if(phase==='hold')txt(e.x,e.y-25,'HOLD ×'+practice.streak,'#ffdc64',11)
  }
  if(style===1&&phase==='free'){g.beginPath();g.arc(p.x,p.y,29,0,tau);g.strokeStyle='#ffcd73';g.lineWidth=1;g.stroke()}
 }
 for(let e of es)actor(e,false)`)
sub("if(phase==='drill'||drillFx>0)","if(phase==='hold'||phase==='drill'||drillFx>0)")
sub("floor();reset(3)","floor();reset(4)")
fs.writeFileSync('index.html',s)
