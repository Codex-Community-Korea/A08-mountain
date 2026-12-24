const fs=require('fs'),assert=require('node:assert/strict')
const src=fs.readFileSync('index.html','utf8').split('floor();reset(4)')[0]
const stub={children:[],style:{},classList:{toggle(){}},getContext(){return {}},append(){},querySelector(){return stub}}
const doc={getElementById(){return stub},createElement(){return stub}}
function test(){
 const tick=n=>{while(n--)step(1/120)}
 const aim=()=>{const e=es[0],d=dist(p,e)||1;axis=[(e.x-p.x)/d,(e.y-p.y)/d]}
 function start(m,auto=true){style=m;perk=false;$('autoDummy').checked=auto;axis=[0,0];reset(4,true)}
 for(let m of [1,2,3]){
  start(m);tick(120*120);console.log('passive',m,practice.hurt);assert.ok(practice.hurt>10&&es.length===1&&!screen&&p.hp===100)
 }
 start(2,false);dash();tick(42);assert.equal(practice.landed,1);tick(70);assert.ok(practice.walls>0)
 start(3,false);dash();tick(42);assert.equal(phase,'hold')
 const x=es[0].x;tick(720);assert.equal(es[0].x,x)
 for(let k=0;k<100;k++){
  aim();axis=axis.map(v=>-v);dash();tick(12);aim();dash();tick(16);assert.equal(phase,'hold')
 }
 console.log('hold',practice)
 for(let m of [1,2,3]){
  start(m);perk=true
  let e=es[0]
  while(!e.direct)tick(1)
  while(dist(e,p)>29)tick(1)
  axis=[0,-1];dash();tick(24);console.log('catch',m,phase,hits)
  assert.equal(phase,'tug');dash();tick(30);assert.equal(practice.landed,1)
 }
 for(let m of [1,2,3]){
  start(m)
  for(let j=0;j<36000;j++){
   let e=es[0];if(j%18===0){
    aim();if(m===1)axis=[-axis[1],axis[0]]
    if(phase==='hold')axis=axis.map(v=>-v)
    dash()
   }
   tick(1)
   assert.ok(es.length===1&&!screen&&e.hp===100&&p.hp===100&&Number.isFinite(p.x+e.y))
  }
  console.log('long',m,practice.landed,practice.hurt,hits,phase)
 }
}
new Function('document','assert',src.split('<script>')[1]+';('+test.toString()+')()')(doc,assert)
