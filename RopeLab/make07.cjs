const fs=require('fs')
let s=fs.readFileSync('v06.html','utf8')
function sub(a,b){if(!s.includes(a))throw Error(a);s=s.replace(a,b)}
sub('PROTOTYPE　/　06','PROTOTYPE　/　07')
sub('<div style="position:relative"><canvas',`<div id="setup" class="row" style="margin:10px 0"><select id="level" aria-label="시작 층"><option value="1">1층 · 개활지</option><option value="2">2층 · 기둥</option><option value="3">3층 · 밀집전</option></select><span>적 수　<input type="range" id="amount" min="1" max="32" value="6" style="width:115px"><output id="count">6</output></span><button id="apply">선택한 층 시작</button></div><div style="position:relative"><canvas`)
sub('const def={warn','const def={arc:4.5,grace:.25,body:8,warn')
sub("['rear','뒤쪽", "['arc','조준 회전 속도',1,9,.25,' rad/s'],['rear','뒤쪽")
sub("['wallD','벽", "['body','맨몸 접촉 피해',1,25,1,''],['grace','구르기 감속 대기',0,.6,.05,' s'],['wallD','벽")
sub("['wallD','bodyD'","['body','grace','wallD','bodyD'")
sub("const exit={x:436,y:145}",`const exit={x:820,y:250},W=()=>mode===3?864:480,H=()=>mode===3?500:290
let first=1,amount=6,spawned=0,drillFx=0,drillAngle=0,feedback='',feedbackTime=0
$('amount').oninput=()=>$('count').textContent=$('amount').value
$('level').onchange=()=>{$('amount').value=[6,10,16][+$('level').value-1];$('amount').oninput()}
$('apply').onclick=()=>{first=+$('level').value;amount=+$('amount').value;reset(3,true);c.focus()}`)
sub('if(!next){stage=1;', 'drillFx=feedbackTime=0;feedback="";if(!next){stage=m===3?first:1;')
sub('post.y=m===3?91:145','post.x=m===3?432:230;post.y=m===3?179:145')
sub('p.x=95;if(next)p.hp=carry','p.x=336;p.y=250;if(next)p.hp=carry')
sub('es=[[355,145],[340,220],[375,55]].slice(0,stage).map(([x,y],i)=>Object.assign(unit(x,y),{hp:cfg.hp,max:cfg.hp,wait:1+i*1.1,slot:i*5,wind:0}))',`spawned=clamp(amount+(stage-first)*3,1,32)
  es=Array.from({length:spawned},(_,i)=>{
   let pack=Math.floor(i/4),a=pack*2.4,rad=stage===3?126+pack*9:165+pack*6
   let x=p.x+Math.cos(a)*rad+(i%2)*33,y=p.y+Math.sin(a)*rad+(Math.floor(i/2)%2)*33
   return Object.assign(unit(x,clamp(y,46,453)),{hp:cfg.hp,max:cfg.hp,wait:.75+i*.38,slot:(i*5)%16,wind:0})
  })`)
sub('Math.max(0,stage*3-shots)','Math.max(0,spawned*3-shots)')
sub('e.wind=cfg.warn;',`if(es.filter(o=>o.direct||o.wind>0).length>=stage+1){e.wait=.24;return}
   e.wind=cfg.warn;`)
sub('15,465','15,W()-15');sub('23,270','23,H()-20')
sub("phase='drill';p.vx", "drillFx=.18;drillAngle=a;phase='drill';p.vx")
sub("['x','vx',26,454],['y','vy',34,259]", "['x','vx',26,W()-26],['y','vy',34,H()-31]")
sub('454-Math.max','W()-26-Math.max');sub('259-Math.max','H()-31-Math.max')
sub('e.x>=454||e.y<=34||e.y>=259','e.x>=W()-26||e.y<=34||e.y>=H()-31')
sub('o.wallTick=clock;','o.wallTick=clock;roll(o,cfg.wallD);')
sub('function moveTug(dt,x,y){','function moveTug(dt,x,y,real=dt){')
sub(' const separating=',` // Keep a lateral press tangent as the player circles the target.
 if(hyp(x,y)<.18)r.lock=null
 else if(!r.lock||hyp(x/n-r.lock.x,y/n-r.lock.y)>.55){
   let side=u*y/n-v*x/n
   r.lock={x:x/n,y:y/n,sign:Math.abs(side)>.62?Math.sign(side):0}
 }
 if(r.lock?.sign){
   let angle=r.lock.sign*cfg.arc*Math.min(1,hyp(x,y))*real
   let a=Math.atan2(dy,dx)+angle
   const radial=(p.vx-e.vx)*u+(p.vy-e.vy)*v
   e.vx*=Math.exp(-4*dt);e.vy*=Math.exp(-4*dt)
   e.x+=e.vx*dt;e.y+=e.vy*dt
   tension=cfg.k*Math.max(0,d-r.rest);peak=Math.max(peak,tension)
   const radius=clamp(d+(radial*Math.exp(-cfg.d*dt)-tension*dt)*dt,22,r.rest+cfg.extra)
   const sx=radius*Math.cos(a),sy=radius*Math.sin(a)
   e.x=clamp(e.x,26-Math.min(0,sx),W()-26-Math.max(0,sx))
   e.y=clamp(e.y,34-Math.min(0,sy),H()-31-Math.max(0,sy))
   p.x=e.x+sx;p.y=e.y+sy;p.vx=e.vx;p.vy=e.vy;r.a=a;r.r=radius
   return
 }
 const separating=`)
sub('function impact(a,b){',`function roll(o,damage){
 o.rollTime=0;o.rollDamage=damage;o.life=cfg.life
}
function notice(block,damage){
 feedback=block?'드릴 방어 · 피해 0':'맨몸 피격 −'+Number(damage.toFixed(1))
 feedbackTime=.62
}
function impact(a,b){`)
sub(' const chainHit=',` if(a===p&&phase==='drill'){notice(true,0);drillFx=.16}
 const chainHit=`)
sub('b.vx=x*(knock','if(b!==p)roll(b,dmg);else notice(false,dmg)\n b.vx=x*(knock')
sub(' let dt=real*speed();',' drillFx-=real;feedbackTime-=real;let dt=real*speed();')
sub('else if(!e.direct){e.vx*=Math.exp(-(mode===3?cfg.drag:.38)*dt);e.vy*=Math.exp(-(mode===3?cfg.drag:.38)*dt);if(hyp(e.vx,e.vy)<65)e.power=0}',`else if(!e.direct){
   e.rollTime=(e.rollTime||0)+dt
   const strength=clamp((e.rollDamage||0)/32,.3,2)
   const elapsed=Math.max(0,e.rollTime-cfg.grace*strength)
   const brake=mode===3?cfg.drag*elapsed*6/strength:.38
   e.vx*=Math.exp(-brake*dt);e.vy*=Math.exp(-brake*dt)
   e.spin=(e.spin||0)+hyp(e.vx,e.vy)*dt/11
   if(hyp(e.vx,e.vy)<65)e.power=0
 }`)
sub("else if(phase!=='dash')impact(e,p)",`else if(phase!=='dash'){
   if(e.power)impact(e,p)
   else if(mode===3&&dist(e,p)<22&&p.cd<=0&&e.cd<=0&&!e.held){
    const dmg=Math.max(1,cfg.body-armor)
    p.hp=Math.max(0,p.hp-dmg);p.flash=.18;p.cd=.48;e.cd=.25;notice(false,dmg)
    const a=Math.atan2(e.y-p.y,e.x-p.x);e.vx=Math.cos(a)*150;e.vy=Math.sin(a)*150
    log('맨몸 접촉 '+dmg)
   }
 }`)
sub(' if(mode===3){\n  es=es.filter',` if(mode===3){
  for(let i=0;i<es.length;i++)for(let j=0;j<i;j++){
   const a=es[i],b=es[j],d=dist(a,b)
   if(a.power||b.power||a.held||b.held||d>=23)continue
   const angle=Math.atan2(a.y-b.y,a.x-b.x),dx=(23-d)*.5*Math.cos(angle),dy=(23-d)*.5*Math.sin(angle)
   a.x+=dx;a.y+=dy;b.x-=dx;b.y-=dy;wall(a);wall(b)
  }
  es=es.filter`)
sub('function ui(){','function ui(){\n $(\'setup\').style.display=mode===3?\'flex\':\'none\'')
sub('옆으로 이동해 조준','옆 방향 유지로 회전')
sub('g.rotate(clock*10)','g.rotate(o.spin||0)')
sub(' g.drawImage(bg,0,0)',` const cx=clamp(Math.round(p.x)-240,0,W()-480),cy=clamp(Math.round(p.y)-145,0,H()-290)
 g.save();g.translate(-cx,-cy)
 if(mode!==3)g.drawImage(bg,0,0)
 else{
  for(let i=0;i<3;i++)for(let j=0;j<3;j++)g.drawImage(bg,42,41,396,200,i*396,j*200,396,200)
  for(let i=0;i<W();i+=22){box(i,0,21,20,'#58404a');box(i,H()-19,21,19,'#58404a')}
  for(let i=0;i<H();i+=20){box(0,i,15,19,'#58404a');box(W()-15,i,15,19,'#58404a')}
  for(let i=32;i<864;i+=200)for(let j of [24,475]){dot(i,j,16,'#fcb44322');box(i-3,j-4,6,8,'#ffc463')}
 }`)
sub("  txt(90,16,'STAGE", "  g.save();g.translate(cx,cy);txt(90,16,'STAGE")
sub("  box(417,123", "  g.restore();g.save();g.translate(exit.x-436,exit.y-145);box(417,123")
sub("  for(let e of es)if(e.wind","  g.restore();for(let e of es)if(e.wind")
sub("txt(240,277,chain","txt(cx+240,cy+277,chain")
sub("if(phase==='drill'){g.save();g.translate(p.x,p.y);g.rotate(Math.atan2(p.vy,p.vx));for(let i=0;i<5;i++)box(9+i*4,i*2-10,4,20-4*i,i%2?'#8d899d':'#e1e7fc');g.restore()}",`if(phase==='drill'||drillFx>0||phase==='tug'){
   g.save();g.translate(p.x,p.y);g.rotate(phase==='tug'?rope.a+Math.PI:drillAngle)
   if(phase==='tug')g.scale(.65,.65)
   for(let i=0;i<6;i++)box(9+i*4,i*2-11,4,22-4*i,(i+Math.floor(clock*32))%2?'#8cabc8':'#effeff')
   g.restore()
 }`)
sub(' if(slow+1e-9<cfg.time){box',` g.restore()
 if(mode===3){
  box(384,224,90,58,'#100d1bee');box(386+cx/10,228+cy/10,48,29,'#554854')
  for(let o of es)dot(386+o.x/10,228+o.y/10,1.6,'#ff7867')
  if(screen==='exit')dot(386+exit.x/10,228+exit.y/10,3,'#ffe46a')
  dot(386+p.x/10,228+p.y/10,2,'#80ffcf')
 }
 if(feedbackTime>0){box(171,27,138,19,'#0d0a14ed');txt(240,40,feedback,feedback.startsWith('드릴')?'#78ffda':'#ff9179',11)}
 if(slow+1e-9<cfg.time){box`)
fs.writeFileSync('index.html',s)
