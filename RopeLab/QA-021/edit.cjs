const fs=require('fs')
let s=fs.readFileSync('QA-021/v14.html','utf8')
function sub(a,b){if(!s.includes(a))throw Error(a);s=s.replace(a,b)}
sub('PROTOTYPE　/　14','PROTOTYPE　/　15')
sub('const presets={}',`const presets={}`)
sub('function restoreValues(){',`const baseKey='ropeLab-default-values-v15'
let userBase
function setBase(){
 userBase={...cfg}
 try{localStorage.setItem(baseKey,JSON.stringify(userBase));$('saved').textContent='현재 수치 36개를 기본값으로 고정했어요.'}
 catch{$('saved').textContent='현재 탭에서만 기본값을 유지합니다.'}
}
function restoreValues(){`)
sub(' tune({...def,...values},false)',` const base=readValues(baseKey)
 userBase={...def,...base}
 tune({...userBase,...(last||(!base&&values))},false)
 if(!base&&values)setBase()
 const pin=document.createElement('button')
 pin.textContent='현재 수치를 기본값으로'
 pin.onclick=setBase;$('slots').append(pin)`)
sub("$('defaults').onclick=()=>tune(def)","$('defaults').onclick=()=>{tune(userBase);$('saved').textContent='내 기본 수치를 적용했어요.'}")
sub('function toggle(){',`// A press starts the move. The same physical button stays armed across the catch.
let heldAction=null
function pressAction(source){
 if(paused||heldAction)return
 heldAction=source
 if(phase!=='tug')dash()
}
function releaseAction(source){
 if(heldAction!==source)return
 heldAction=null
 if(!paused&&run&&!screen&&phase==='tug')action()
}
function toggle(){`)
sub('else paused=!paused;ui()', 'else paused=!paused;if(paused)heldAction=null;ui()')
sub(' const carry=p?.hp',' heldAction=null\n const carry=p?.hp')
sub('if(b[0]&&!prev[0])dash();','if(b[0]&&!prev[0])pressAction("pad");if(!b[0]&&prev[0])releaseAction("pad");')
sub('prev=b}\n}',"prev=b}else{prev=[];if(heldAction==='pad')heldAction=null}\n}")
sub('({KeyJ:dash,Enter:toggle',"({KeyJ:()=>pressAction('key'),Enter:toggle")
sub('onkeyup=e=>keys.delete(e.code);onblur=()=>{keys.clear();',`onkeyup=e=>{keys.delete(e.code);if(e.code==='KeyJ')releaseAction('key')};onblur=()=>{heldAction=null;keys.clear();`)
sub("let a=phase==='orbit'?rope.a", "p.ropeStrike=phase==='tug'\n let a=phase==='orbit'?rope.a")
sub("function wall(o){",`function finishLaunch(o){
 if(!o.fatalFlight||o.hp<=0)return
 o.fatalFlight=false;o.hp=0;o.power=0
 pulse=.09;tone(1120);points+=250
 sparks.push({x:o.x,y:o.y,t:.45})
 log('충돌 처치')
}
function wall(o){`)
sub("if(o.power&&o!==p){if(mode===4)", "if(o.fatalFlight){finishLaunch(o);return}if(o.power&&o!==p){if(mode===4)")
sub("function catchable(e){","function catchable(e){\n if(e.fatalFlight)return false")
sub("if(n>22||a.cd>0||b.cd>0||!a.power",`const flying=mode===3&&a!==p&&b!==p&&(a.fatalFlight||b.fatalFlight)
 if(n>22||(!flying&&(a.cd>0||b.cd>0))||!a.power`)
sub(" const chainHit=mode===3",` const delayed=mode===3&&a===p&&phase==='drill'&&p.ropeStrike&&!b.fatalFlight&&a.power>=b.hp
 const chainHit=mode===3`)
sub(" if(chainHit){a.hp=",` const endA=a.fatalFlight,endB=b.fatalFlight
 if(chainHit){a.hp=`)
sub("b.hp=Math.max(0,b.hp-dmg);b.flash",`b.hp=delayed?1:Math.max(0,b.hp-dmg)
 if(delayed){b.fatalFlight=true;log('치명타 · 다음 충돌에 처치')}
 if(endA)a.hp=0
 if(endB)b.hp=0
 b.flash`)
sub("if(chainHit&&(a.hp<=0||b.hp<=0))","if((chainHit||endA||endB)&&(a.hp<=0||b.hp<=0))")
sub("if(e.power&&!e.direct&&(e.life-=dt)<=0){e.power=0;e.vx=e.vy=0}ai", "if(!e.fatalFlight&&e.power&&!e.direct&&(e.life-=dt)<=0){e.power=0;e.vx=e.vy=0}ai")
sub("const brake=mode>=3?", "const brake=e.fatalFlight?0:mode>=3?")
sub(' wall(e)\n if(mode===4){',` wall(e)
 if(e.fatalFlight&&hasPost()&&dist(e,post)<=21)finishLaunch(e)
 if(e.hp<=0)continue
 if(mode===4){`)
sub(" if(trail?.pending)a=",` if(phase==='tug')a=(heldAction?'조준 중 · J / A 떼기':'J / A 누른 채 조준 후 떼기')+(mode===4&&!mix.counter?' → 줄 해제':' → 로프 돌진')
 if(trail?.pending)a=`)
sub("if(hero){box(x-8", "if(o.fatalFlight)txt(x,y-22,'KO ↓','#ffdf78',10)\n if(hero){box(x-8")
s=s.replaceAll("장력 후 J 반격","장력 후 버튼 떼기").replaceAll('장력 후 J 해제','버튼 떼서 해제').replaceAll('줄다리기에서 J로 적에게 돌진합니다.', '줄다리기에서 J / A를 떼면 적에게 돌진합니다.').replaceAll('J 회피 → 고리 캐치','J 유지 → 캐치 후 떼기')
fs.writeFileSync('index.html',s)
