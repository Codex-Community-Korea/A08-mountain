const fs=require('fs'),assert=require('node:assert/strict')
const harness=fs.readFileSync('QA-020/test.cjs','utf8').split('function test(){')[0].split('const src=')[1]
function suite(){
 const tick=n=>{while(n--)step(1/120)}
 const key={code:'KeyJ',preventDefault(){}}
 for(const pad of [false,true]){
  const button={pressed:false}
  navigator.getGamepads=()=>pad?[{axes:[0,0],buttons:[button]}]:[]
  const press=()=>{if(!pad)return onkeydown(key);button.pressed=true;readAxis()}
  const up=()=>{if(!pad)return onkeyup(key);button.pressed=false;readAxis()}
  selectRecipe(3);$('autoDummy').checked=false;reset(4,true)
  press();tick(60);assert.equal(phase,'tug');assert.equal(shots,1)
  up();assert.equal(phase,'drill');assert.equal(shots,2);up();assert.equal(shots,2)
  reset(4,true);press();tick(60);toggle();up();toggle();assert.equal(phase,'tug')
  press();assert.equal(phase,'tug');up();assert.equal(phase,'drill')
  selectRecipe(0);reset(4,true)
  tick(144);let safety=200
  while(dist(p,es[0])>29&&--safety)tick(1)
  press();tick(24);assert.equal(phase,'tug');up();assert.equal(phase,'drill')
  console.log(pad?'pad':'keyboard','OK')
 }

 function strike(stageNo=1,hp=10){
  first=stageNo;amount=1;reset(3,true)
  es.length=1
  axis=[0,0];p.x=160;p.y=205
  const e=es[0];Object.assign(e,{x:210,y:205,hp,max:hp,wait:5})
  grab(e);pressAction('key');releaseAction('key')
  tick(10);return e
 }
 let e=strike();assert.ok(e.fatalFlight&&e.vx>0&&e.hp===1)
 tick(160);assert.ok(!es.length&&screen==='reward')
 e=strike(2);tick(200);assert.equal(e.hp,0)
 e=strike();cfg.bodyD=0
 let other=Object.assign(unit(e.x+23,e.y),{wait:3,hp:100,band:0,slot:-1})
 es.push(other);tick(1);assert.equal(e.hp,0);assert.ok(other.power)
 e=strike();cfg.wallD=0;cfg.life=.01;cfg.drag=1;tick(200);assert.equal(e.hp,0)
 e=strike(1,100);assert.equal(e.hp,82);assert.ok(!e.fatalFlight)
 e=strike();tick(22);p.x=e.x+20;p.cd=0;tick(1);assert.equal(e.hp,0);assert.ok(p.hp<100)
 first=1;reset(3,true);const b=es[0];b.x=p.x+20;b.y=p.y;b.hp=1;phase='orbit';rope={a:-Math.PI/2};action();impact(p,b);assert.equal(b.hp,0)
 console.log('wall, post, chain, timeout, nonlethal, player, orbit OK')
}
new Function('fs','assert','suite','const src='+harness+`
mem['ropeLab-last-values']=JSON.stringify({length:61,k:125})
function load(extra){new Function('document','assert','navigator','localStorage',src.split('<script>')[1]+extra)(doc,assert,{getGamepads:()=>[]},{setItem(k,v){mem[k]=v},getItem(k){return mem[k]}})}
load(';reset(4);assert.equal(cfg.length,61);tune({length:76});')
load(';reset(4);assert.equal(cfg.length,76);$("defaults").onclick();assert.equal(cfg.length,61);assert.equal(cfg.k,125);tune(def);('+suite.toString()+')()')
`)(fs,assert,suite)


