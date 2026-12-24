const fs=require('fs'),assert=require('node:assert/strict')
const js=fs.readFileSync(__dirname+'/index.html','utf8').split('<script>')[1].split('floor();reset(')[0]
const stub={style:{},children:[],getContext(){return {}},append(){},querySelector(){return stub}}
function test(){
 const tick=n=>{while(n--)step(1/120)}
 for(let sign of [-1,1])for(let turn of [0,4,7,12,16])for(let blend of [0,.12,.35]){
 reset(0,true);cfg.turn=turn;cfg.blend=blend;axis=[1,0];dash();tick(4);axis=[0,sign];tick(18)
 assert.equal(phase,'free');assert.equal(sign*(p.y-145)>0,turn>0)
 for(let q of trail.points)assert.ok(catchable({...q,power:10}))
 axis=[0,0];tick(1);assert.equal(hyp(p.vx,p.vy)>0,blend>0)
 tick(45);assert.ok(hyp(p.vx,p.vy)<.001)
 }
 reset(3,true);let e=es[0];p.x=e.x-20;p.vx=480;p.power=attack;phase='drill';impact(p,e)
 assert.equal(e.hp,132);assert.equal(e.vx,445);e.x=W()-25;wall(e);assert.equal(e.hp,100);assert.ok(e.vx< -445)
 e.cd=0;let b=unit(e.x-20,e.y);impact(e,b);assert.equal(e.hp,62);assert.equal(b.hp,62);assert.ok(b.vx< -480)
 console.log('30 steering cases + damage transfer passed')
}
new Function('document','assert',js+';('+test.toString()+')()')({getElementById(){return stub},createElement(){return stub}},assert)

