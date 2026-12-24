const fs=require('fs')
let s=fs.readFileSync('QA-020/v13.html','utf8')
function sub(a,b){if(!s.includes(a))throw Error(a);s=s.replace(a,b)}
function block(a,b,c){sub(s.slice(s.indexOf(a),s.indexOf(b,s.indexOf(a))),c)}
sub('PROTOTYPE　/　13','PROTOTYPE　/　14')
sub('</style>',`#mix{display:grid;grid-template-columns:repeat(auto-fit,minmax(113px,1fr));gap:5px;margin-top:9px}#mix label{cursor:pointer;padding:6px;border:1px solid #464056;border-radius:6px;color:#b6b1c9;font-size:13px}#mix label:has(:checked){background:#203d3e;color:#98f8dc;border-color:#47766f}#mix input{margin:0}#comboHint{color:#e4dced;font-size:12px;line-height:1.5;margin:7px 0 0}#practice nav{gap:4px}#practice nav button{font-size:13px;white-space:nowrap}#practice .row{gap:5px}</style>`)
sub('<button>3　드릴 홀드</button></nav>','<button>3　드릴 홀드</button><button>4　로프 연계</button></nav><div id="mix"></div><p id="comboHint"></p>')
sub('<label><input id="perk" type="checkbox">회피 캐치 추가</label>','<button id="clearMix">모두 끄기</button>')
sub('슬라이더 전체를 두 세트로 비교할 수 있어요.','수치와 더미 공격 조합을 함께 저장합니다.')
sub("if(save)presets[slot]={...cfg}","if(save)presets[slot]={values:{...cfg},mix:{...mix},auto:$('autoDummy').checked}")
sub('JSON.stringify(cfg)','JSON.stringify(presets[slot])')
sub('if(!save)tune(presets[slot])',`if(!save){
   const v=presets[slot]
   tune(v.values||v)
   if(v.mix){
    Object.assign(mix,v.mix);$('autoDummy').checked=v.auto
    if(mode===4)reset(4,run)
   }
  }`)
block('let style=2','function newPractice()',`let practice
const options=[
 ['strike','선제 드릴','끄면 J로 일반 회피합니다.'],
 ['catch','회피 캐치','회피나 빗나간 돌진의 고리로 적의 공격을 받습니다.'],
 ['link','명중 로프','드릴이 직접 닿은 적에게 줄을 겁니다.'],
 ['knock','튕겨내기','명중한 적을 날립니다. 홀드 중에는 이탈할 때 적용합니다.'],
 ['hold','드릴 홀드','명중한 적을 고정하고 J로 다음 방향으로 떠납니다.'],
 ['redirect','공중 재돌진','돌진 중 방향과 J로 한 번 더 발사합니다.'],
 ['bank','드릴 벽 반사','드릴이 벽에 닿으면 한 번 반사합니다.'],
 ['steer','드릴 선회','돌진 도중 이동 입력으로 방향을 굽힙니다. 선회 속도는 템포 탭에서 조정합니다.'],
 ['counter','로프 반격','줄다리기에서 J로 적에게 돌진합니다. 끄면 줄만 놓습니다.'],
 ['slow','캐치 슬로우','줄이 팽팽해졌을 때 슬로우를 적용합니다.']
]
const recipes=[
 ['catch','knock','counter','slow'],
 ['strike','knock'],
 ['strike','hold','redirect'],
 ['strike','link','knock','counter','slow']
]
const mix={},checks={}
function selectRecipe(i){
 for(const [key] of options)mix[key]=!!recipes[i]?.includes(key)
 if(i===0)$('autoDummy').checked=true
}
selectRecipe(1)
for(const [key,name,desc] of options){
 const l=document.createElement('label'),c=document.createElement('input')
 c.type='checkbox';c.checked=mix[key];checks[key]=c;l.title=desc
 l.append(c,name);$('mix').append(l)
 c.onchange=()=>{mix[key]=c.checked;practiceUI()}
}
function practiceUI(){
 $('practice').hidden=mode!==4
 if(mode!==4)return
 for(const [key] of options)checks[key].checked=mix[key]
 Array.from($('styles').children).forEach((b,i)=>b.classList.toggle('on',options.every(([k])=>mix[k]===recipes[i].includes(k))))
 const path=[mix.strike?'선제 돌진':'회피']
 if(mix.catch)path.push('빗길 때 캐치')
 if(mix.strike||mix.catch&&mix.counter){
  if(mix.hold)path.push('고정 후 J 이탈')
  if(mix.knock)path.push('적 튕김')
  if(mix.link)path.push('명중 로프')
 }else if(!mix.strike)path.push('직접 공격 없음')
 if(mix.link||mix.catch)path.push(mix.counter?'장력 후 J 반격':'장력 후 J 해제')
 $('comboHint').textContent=path.join(' → ')+'　·　변경은 다음 동작부터 적용'
}
Array.from($('styles').children).forEach((b,i)=>b.onclick=()=>{selectRecipe(i);reset(4,true)})
$('autoDummy').onchange=()=>reset(4,true)
$('clearMix').onclick=()=>{selectRecipe(-1);reset(4,true)}
`)
sub('function launchDrill(a){',`function launchDrill(a,again=false){
 practice.redirect=mix.redirect&&!again
 practice.bank=mix.bank
 practice.steer=mix.steer`)
sub(" Object.assign(p,{vx:480", " if(mix.catch)deployTrail(Math.cos(a),Math.sin(a),1)\n Object.assign(p,{vx:480")
block(" if(phase==='hold'){\n  e.held", "function dummyHit",` if(phase==='hold'){
  e.held=false;e.wait=1.25;e.ignore=true
  const plan=practice.lock
  launchDrill(aim)
  if(plan.knock)throwDummy(e,plan.angle)
  if(plan.link)attachDummy(e)
  practice.lock=null
  return
 }
 if(phase==='drill'&&practice.redirect&&dist(p,e)>25){
  launchDrill(aim,true)
  return
 }
 if(phase!=='free')return
 run=true;practice.streak=0
 launchDrill(aim)
}
function attachDummy(e){
 trail={pending:e,linked:true}
 e.wind=0;e.direct=false
 log('명중 로프 연결')
}
function throwDummy(e,a){
 e.power=cfg.hit;e.vx=Math.cos(a)*cfg.launch;e.vy=Math.sin(a)*cfg.launch
 roll(e,cfg.hit)
}
`)
sub("if(style===3){\n  phase='hold';e.held=true;practice.redirect=true",`if(mix.hold){
  phase='hold';e.held=true;practice.lock={link:mix.link,knock:mix.knock,angle:a}
  if(mix.link)attachDummy(e)`)
sub("phase='free';e.power=cfg.hit;e.vx=Math.cos(a)*cfg.launch;e.vy=Math.sin(a)*cfg.launch","phase='free';if(mix.knock)throwDummy(e,a)")
sub("roll(e,cfg.hit);tone(360);log('튕겨내기')","tone(360);log(mix.knock?'튕겨내기':'드릴 명중')\n  if(mix.link)attachDummy(e)")
sub("if(!e.power&&practice.auto&&!e.ignore)","if(!e.power&&practice.auto&&!e.ignore&&!trail?.linked)")
sub("if(mode===4&&style!==1)return practiceAttack()",`if(mode===4&&trail?.linked&&phase!=='hold'){
  if(phase==='drill'&&practice.redirect&&dist(p,es[0])>25){
   practiceAttack();attachDummy(es[0])
  }else if(phase==='free'){trail=null;log('느슨한 줄 해제')}
  return
 }
 if(mode===4&&(mix.strike||phase==='hold'||phase==='drill'))return practiceAttack()`)
sub(' deployTrail(x,y,n)\n p.vx',' if(mode!==4||mix.catch)deployTrail(x,y,n)\n p.vx')
sub(" if(mode===4)return launchDrill(a)",` if(mode===4){
  if(mix.counter)return launchDrill(a)
  phase='free';rope=trail=null;slow=99;tension=0;p.vx=p.vy=0;es[0].wait=1
  log('줄 해제');return
 }`)
sub('^Digit[123]','^Digit[1234]')
sub(" if(o===p&&phase==='drill'){phase='free';p.power=0}",` if(o===p&&phase==='drill'){
  if(mode===4&&practice.bank){
   practice.bank=false;p[v]/=.87;drillAngle=practice.aim=Math.atan2(p.vy,p.vx)
   pulse=.045;log('드릴 반사')
  }else{phase='free';p.power=0}
 }`)
sub("log(e.direct?'돌진 캐치':'연쇄 반격');hits++;slow=0;",`log(trail?.linked?'명중 로프 장력':e.direct?'돌진 캐치':'연쇄 반격');hits++;slow=mode===4&&!mix.slow?99:0;`)
sub("if(phase==='dash'&&hyp(x,y)>.15)","if((phase==='dash'||mode===4&&phase==='drill'&&practice.steer)&&hyp(x,y)>.15)")
sub("p.vx=415*Math.cos(theta);p.vy=415*Math.sin(theta)",`const speed=phase==='drill'?480:415
  if(phase==='drill')drillAngle=practice.aim=theta
  p.vx=speed*Math.cos(theta);p.vy=speed*Math.sin(theta)`)
sub('if(!e.power||e.hp<=0)trail.pending=null','if((!e.power&&!trail.linked)||e.hp<=0)trail.pending=null')
sub('if(trail?.pending&&(!trail.pending.power','if(trail?.pending&&!trail.linked&&(!trail.pending.power')
block("  if(phase==='free')a=style===1", " $('again').textContent",`  if(phase==='free')a=mix.strike?'WASD 조준 · J 선제 돌진 · 1~4 프리셋':mix.catch?'가까이서 옆으로 J 회피 → 고리 캐치':'J 회피 · 선제 드릴과 회피 캐치 꺼짐'
  if(phase==='drill'&&practice.redirect)a='방향 + J로 공중 재돌진 1회'
  if(phase==='tug')a=mix.counter?'줄다리기 · 이동으로 조준 · J 반격':'줄다리기 · J로 줄 해제'
 }
 if(trail?.pending)a=trail.linked?'로프 연결 · 적에게서 멀어져 장력 만들기'+(phase==='free'?' · J 해제':''):'팽팽해지면 캐치'
 if(phase==='hold')a='고정 중 · WASD로 조준 → J 이탈'+(practice.lock.link?' · 로프 유지':'')+(practice.lock.knock?' · 적 튕김':'')
`)
sub("style===3?'　최장 '","practice.record?'　최장 '")
sub("phase==='free'&&style!==1","phase==='free'&&mix.strike&&!trail?.linked")
sub("if(style===1&&phase==='free')","if(mix.catch&&phase==='free')")
fs.writeFileSync('index.html',s)
