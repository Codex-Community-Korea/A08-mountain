const fs=require('fs'),assert=require('node:assert/strict')
const html=fs.readFileSync(__dirname+'/index.html','utf8')
const js=html.split('<script>')[1].split('</script>')[0]
const stub={style:{},children:[],textContent:'',getContext(){return {}},append(){},querySelector(){return stub}}
const document={getElementById(){return stub},createElement(){return stub}}
const tests=`
function sim(t){for(let j=0;j<Math.round(t*120);j++)step(1/120)}
function incoming(m,doDash=true){
 axis=[0,0];reset(m,true);sim(m===0?1.78:.565)
 if(doDash)dash();sim(.27)
 console.log({m,doDash,phase,hp:p.hp,hits,events})
 if(doDash){assert.equal(phase,'tug');assert.equal(hits,1);assert.equal(p.hp,100)}
 else assert.ok(p.hp<100)
}
incoming(0,false);incoming(1,false);assert.ok(p.hp>68)
for(let m of [0,1]){
 incoming(m);assert.equal(speed(),cfg.rate);sim(cfg.time-slow+.02);assert.equal(speed(),1)
 axis=[-1,0];sim(.4);axis=[0,0];action();sim(.3);assert.ok(combo>m)
}
reset(0,true);action();assert.equal(phase,'free');es[0].x=p.x;dash();sim(.1);assert.equal(hits,0)
reset(2,true);axis=[1,0];dash();sim(.11);assert.equal(phase,'orbit');sim(.4);action();assert.equal(phase,'drill')
for(const k of [40,200]){
 cfg.k=k;incoming(0);sim(.3);assert.ok(rope.r<=cfg.length+cfg.extra);axis=[Math.cos(rope.a),Math.sin(rope.a)];sim(.6);console.log(k,peak,rope.r);assert.ok(peak>0)
}
console.log('PASS')
`
new Function('document','assert',js.split('floor();reset(')[0]+tests)(document,assert)



