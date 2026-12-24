const fs=require('fs'),assert=require('node:assert/strict')
const stub={style:{},children:[],classList:{toggle(){}},getContext(){return {}},append(){},querySelector(){return stub}}
const before=require('./before.json'), after=require('./after.json')
assert.deepEqual(before,require('../QA-016/44.json'))
const src=fs.readFileSync('index.html','utf8').split('<script>')[1].split('floor();reset(')[0]
function run(){
 const tick=n=>{for(let j=0;j<n;j++)step(1/120)}
 const rows=[]
 for(let b of before){
  reset(b.m,true);axis=[0,0];tick(b.f);dash()
  for(let j=0;j<400-b.f&&!hits;j++)tick(1)
  let a=after.find(a=>a.f===b.f&&a.m===b.m)
  const row={...b,now:a||null,hits,hp:p.hp}
  if(hits){
   assert.ok(a.wait>0&&rope.r>=44&&speed()===.25&&tension>0)
   const k=rope.kick,e=rope.e
   assert.ok(k.x*e.vx+k.y*e.vy<0)
   row.kick=hyp(k.x,k.y)
   tick(9);assert.equal(k.left,0);dash();assert.equal(phase,'drill')
  }
  rows.push(row)
 }
 for(let m of [0,1]){reset(m,true);axis=[0,0];demo=true;tick(260);assert.equal(hits,1)}
 for(let a=0;a<16;a++){
  reset(0,true);p.x=240;axis=[Math.cos(a*tau/16),Math.sin(a*tau/16)];dash();tick(24);axis=[-axis[1],axis[0]]
  for(let j=0;j<60;j++){
   tick(1);const tip=trail.points.at(-1)
   assert.ok(dist(p,tip)<=31.001&&catchable({...tip,power:20}))
   assert.ok(!catchable({x:240,y:145,power:20}))
  }
 }
 let ret=[]
 for(let range of [53,35,31,29,27,25]){
 let caught=0
 for(let i=0;i<100;i++){
  reset(0,true);axis=[0,0];let e=es[0];e.used=true;e.x=215+i;e.y=145;p.x=e.x-44;grab(e);slow=99;action();let dodged=false
  for(let j=0;j<400;j++){
   if(e.vx<0&&e.x-p.x<range&&!dodged){dash();dodged=true}
   tick(1);if(p.hp<100||hits>1)break
  }if(hits===2)caught++
 }
 ret.push({range,caught})
 }
 const stages=[]
 for(let range of [47,32,29,26]){
 first=3;amount=16;axis=[0,0];reset(3,true);let count=0
 for(let i=0;i<120*60&&!screen;i++){
 axis=[0,0]
 if(phase==='tug'&&slow>.27||phase==='orbit')dash()
 else if(phase==='free'&&!trail?.pending){
 const e=es.find(b=>b.power&&dist(p,b)<range&&b.vx*(p.x-b.x)+b.vy*(p.y-b.y)>0)
 if(e){let v=hyp(e.vx,e.vy);axis=[-e.vy/v,e.vx/v];dash();count++}
 }
 tick(1);assert.ok(Number.isFinite(p.x+p.y))
 }
 stages.push({range,count,hits,shots,hp:p.hp})
 }
 console.log(rows.filter(r=>r.hits).length,rows.filter(r=>r.hp<100).length,ret,stages)
 return {rows,ret,stages}
}
const results=new Function('document','before','after','assert',src+';return ('+run.toString()+')()')({getElementById(){return stub},createElement(){return stub}},before,after,assert)
fs.writeFileSync('QA-017/data.json',JSON.stringify(results,null,2))
