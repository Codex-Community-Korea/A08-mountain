const fs=require('fs'),assert=require('node:assert/strict')
const js=fs.readFileSync(__dirname+'/index.html','utf8').split('<script>')[1].split('floor();reset(')[0]
const stub={style:{},children:[],classList:{toggle(){}},getContext(){return {}},append(){},querySelector(){return stub}}
function test(){
 first=3;amount=16;reset(3,true)
 assert.equal(new Set(es.map(o=>o.slot)).size,16)
 let checks=0,highest=0,charges=0,curved=0
 for(let e of es){
 const g=guide(e);assert.ok(dist(g,p)>=4*U-.001&&dist(g,p)<=6*U+.001)
 const v=route(e);if(Math.abs((p.x-e.x)*v.y-(p.y-e.y)*v.x)>1)curved++
 }
 for(let f=0;f<120*6&&!screen;f++){
 const prior=es.map(e=>[e,e.wind,e.ax,e.ay])
 axis=[Math.sin(f/100),Math.cos(f/100)];step(1/120)
 highest=Math.max(highest,es.filter(e=>e.direct||e.wind>0).length)
 for(const [e,w,x,y] of prior)if(e.direct){
 if(w>0)charges++
 assert.ok(Math.abs(e.vx-x*cfg.charge)<1e-6&&Math.abs(e.vy-y*cfg.charge)<1e-6);checks++
 }
 }
 console.log({checks,highest,charges,curved});assert.ok(highest===3&&checks>0)
 reset(3,true)
 let [a,b,c]=es;es=[a,b,c];a.x=200;b.x=360;c.x=260;a.y=b.y=c.y=155
 assert.equal(prediction(a,0,a).target,c)
 a.owner=0;chains=[0];credit(a,b);credit(b,c);assert.equal(points,300)
 console.log('path, ray and score checks passed')
}
new Function('document','assert',js+';('+test.toString()+')()')({getElementById(){return stub},createElement(){return stub}},assert)
