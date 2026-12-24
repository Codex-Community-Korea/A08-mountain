const fs=require('fs'),assert=require('node:assert/strict')
const js=fs.readFileSync(__dirname+'/index.html','utf8').split('<script>')[1].split('floor();reset(')[0]
const stub={style:{},children:[],getContext(){return {}},append(){},querySelector(){return stub}}
const doc={getElementById(){return stub},createElement(){return stub}}
function test(){
 let n=0
 for(const length of [30,44,60,80,96])for(const gap of [16,26,44,55,78,99])for(const rate of [.05,.25,1])for(const wallSide of [false,true]){
 reset(0,true);cfg.length=length;cfg.rate=rate
 const e=es[0];e.x=wallSide?454:245;p.x=e.x-gap;grab(e)
 for(let i=0;i<22;i++)step(1/120)
 assert.ok(dist(p,e)<=length+cfg.extra+.001);if(gap>=22&&gap<=length)assert.ok(Math.abs(dist(p,e)-gap)<.001);assert.equal(phase,'tug')
 cfg.length=62;for(let i=0;i<22;i++)step(1/120)
 assert.ok(dist(p,e)<=62+cfg.extra+.001)
 axis=[-1,0];for(let i=0;i<15;i++)step(1/120)
 assert.ok(dist(p,e)<=62+cfg.extra+.001);axis=[0,0];dash();assert.equal(phase,'drill');n++
 }
 console.log(n,'length cases passed')
}
new Function('document','assert',js+';('+test.toString()+')()')(doc,assert)

