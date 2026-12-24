const fs=require('fs'),assert=require('node:assert/strict')
const js=fs.readFileSync(__dirname+'/index.html','utf8').split('<script>')[1].split('floor();reset(')[0]
const stub={style:{},children:[],classList:{toggle(){}},getContext(){return {}},append(){},querySelector(){return stub}}
const doc={getElementById(){return stub},createElement(){return stub}}
function test(){
 function tick(n){for(let i=0;i<n;i++)step(1/120)}
 for(let i=0;i<8;i++)for(let reach of [0,14,28,44,72])for(let offset of [-5,7,16]){
 reset(0,true);cfg.rear=reach;p.x=240;let a=i*tau/8;axis=[Math.cos(a),Math.sin(a)];dash();tick(6)
 let e=es[0];e.x=240-axis[0]*(reach+offset);e.y=145-axis[1]*(reach+offset);e.power=30;e.direct=true
 assert.equal(catchable(e),offset<13);e.power=0;assert.ok(!catchable(e))
 }
 console.log('120 rear geometry tests passed')
 Object.assign(cfg,def)
 for(let pick of [0,1,2]){
 reset(3,true);axis=[0,0]
 for(let f=0;f<120*180;f++){
 if(screen==='dead'||screen==='won')break
 if(screen==='reward'){select=pick;choose()}
 axis=[0,0]
 if(screen==='exit'){let dx=exit.x-p.x,dy=exit.y-p.y,n=hyp(dx,dy);axis=[dx/n,dy/n]}
 else if(phase==='tug'&&slow>.27||phase==='orbit')dash()
 else if(phase==='free'){
 let e=es.find(b=>b.power&&dist(p,b)<47&&b.vx*(p.x-b.x)+b.vy*(p.y-b.y)>0)
 if(e){let v=hyp(e.vx,e.vy);axis=[-e.vy/v,e.vx/v];dash()}
 }
 tick(1)
 }
 assert.equal(screen,"won");assert.equal(record.length,3);assert.equal(attack,cfg.hit+(pick===0?30:0));assert.equal(armor,pick===1?8:0);console.log({pick,stage,screen,hp:p.hp,attack,armor,record})
 }
 reset(3,true);axis=[0,0];tick(120*70);assert.equal(screen,'dead');dash();assert.equal(stage,1);assert.equal(p.hp,100);assert.equal(screen,'')
 console.log('death/restart passed')
}
new Function('document','assert',js+';('+test.toString()+')()')(doc,assert)


