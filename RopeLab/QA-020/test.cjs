const fs=require('fs'),assert=require('node:assert/strict')
const src=fs.readFileSync('index.html','utf8').split('floor();reset(4)')[0]
const els={},el=()=>({children:[],style:{},classList:{toggle(){}},getContext(){return {}},append(...a){this.children.push(...a)},querySelector(k){return this[k]??=el()},set id(k){els[k]=this}})
const doc={getElementById(k){return els[k]??=el()},createElement:el}
const mem={}
function test(){
 function tick(n){for(let i=0;i<n;i++)step(1/120)}
 function init(auto=false){$('autoDummy').checked=auto;axis=[0,0];reset(4,true)}
 let rows=[]
 for(let mask=0;mask<1024;mask++){
  options.forEach(([key],i)=>mix[key]=!!(mask&(1<<i)))
  init()
  const e=es[0];dash();tick(37)
  assert.equal(practice.landed,Number(mix.strike))
  assert.equal(phase==='hold',mix.hold&&mix.strike)
  assert.equal(!!trail?.linked,mix.link&&mix.strike)
  if(phase==='hold'){
   tick(120);assert.equal(e.x,310)
   axis=[-1,0];dash()
  }
  if(mix.strike)assert.equal(!!e.power,mix.knock)
  axis=[-1,0];tick(35)
  if(mix.strike&&mix.link){
   assert.equal(phase,'tug')
   assert.equal(speed()<1,mix.slow)
   dash();assert.equal(phase,mix.counter?'drill':'free')
  }
  init(true)
  for(let i=0;i<480;i++){
   if(i%36===0){axis=[Math.cos(i*.05),Math.sin(i*.05)];dash()}
   tick(1)
   assert.ok(Number.isFinite(p.x+p.y+es[0].x+es[0].y)&&es.length===1&&!screen)
  }
  rows.push({mask,hits,phase,landed:practice.landed})
 }
 selectRecipe(0);init(true);while(!es[0].direct)tick(1)
 while(dist(es[0],p)>29)tick(1)
 axis=[0,-1];dash();tick(24);assert.equal(phase,'tug')
 dash();tick(30);assert.equal(practice.landed,1)
 selectRecipe(1);mix.bank=true;init();axis=[-1,0];dash();tick(34);assert.ok(p.vx>0&&phase==='drill')
 mix.steer=true;init();dash();axis=[0,1];tick(10);assert.ok(p.vy>100)
 selectRecipe(2);init();dash();tick(45);axis=[-1,0];dash();tick(10);axis=[1,0];dash();tick(12);assert.equal(phase,'hold')
 selectRecipe(3);init();$('saveA').onclick();selectRecipe(2);$('saveB').onclick();$('loadA').onclick();assert.ok(mix.link&&!mix.hold);$('loadB').onclick();assert.ok(!mix.link&&mix.hold)
 selectRecipe(-1);init();dash();tick(1);assert.equal(phase,'dash');assert.ok(!trail)
 return rows
}
const rows=new Function('document','assert','localStorage',src.split('<script>')[1]+';return ('+test.toString()+')()')(doc,assert,{setItem(k,v){mem[k]=v},getItem(k){return mem[k]}})
console.log(rows.length)
fs.writeFileSync('QA-020/combinations.json',JSON.stringify(rows))
