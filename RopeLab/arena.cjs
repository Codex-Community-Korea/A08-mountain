const fs=require('fs'),assert=require('node:assert/strict')
const js=fs.readFileSync(__dirname+'/index.html','utf8').split('<script>')[1].split('floor();reset(')[0]
const stub={style:{},children:[],classList:{toggle(){}},getContext(){return {}},append(){},querySelector(){return stub}}
function test(){
 const tick=n=>{while(n--)step(1/120)}
 for(first=1;first<=3;first++)for(amount=1;amount<=32;amount++){
 reset(3,true);assert.equal(es.length,amount);assert.equal(stage,first);assert.ok(W()>480&&H()>290)
 tick(120);assert.ok(es.every(o=>o.x>=26&&o.x<=W()-26&&o.y>=34&&o.y<=H()-31))
 }
 first=1;amount=1
 for(let type of ['tug','orbit','body','direct']){
 reset(3,true);const e=es[0];e.wait=20
 if(type==='tug'){e.x=p.x+33;grab(e);dash()}
 if(type==='orbit'){phase='orbit';rope={a:-Math.PI/2};e.x=p.x+33;dash()}
 if(type==='body'||type==='direct'){e.x=p.x+20;if(type==='direct'){e.power=18;e.direct=true;e.vx=-200}}
 tick(5)
 console.log(type,p.hp,feedback)
 assert.equal(p.hp,type==='body'?92:type==='direct'?82:100)
 if(p.hp===100)assert.ok(feedback.includes('피해 0'))
 }
 const speeds=[]
 for(let dmg of [10,40]){
 reset(3,true);let e=es[0];e.power=10;e.vx=250;roll(e,dmg);tick(8);assert.equal(e.vx,250);tick(28);speeds.push(e.vx)
 }
 assert.ok(speeds[0]<speeds[1]);console.log('after 0.3s',speeds)
 reset(3,true);let e=es[0];e.x=p.x-44;grab(e);axis=[0,1];let sum=0;for(let f=0;f<180;f++){let prev=rope.a;tick(1);sum+=Math.atan2(Math.sin(rope.a-prev),Math.cos(rope.a-prev))}assert.ok(sum>0&&sum<Math.PI);axis=[0,0];tick(15);assert.ok(dist(p,e)<=cfg.length+cfg.extra+.01)
 console.log('96 stage configurations, collision, roll and orbit checks passed')
}
new Function('document','assert',js+';('+test.toString()+')()')({getElementById(){return stub},createElement(){return stub}},assert)


