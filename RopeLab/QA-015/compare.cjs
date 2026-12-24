const fs=require('fs'),path=require('path'),assert=require('node:assert/strict')
const old=fs.readFileSync(path.join(__dirname,'../QA-014/audit.cjs'),'utf8')
const setup=old.slice(old.indexOf('const sim='),old.indexOf('const probes='))
const {sim,stub}=new Function(setup+'return {sim,stub}')()
const rows={}
for(const v of ['09','10']){
 const init=fs.readFileSync(path.join(__dirname,v==='09'?'v09.html':'../index.html'),'utf8').split('floor();reset(3)')[0]
 rows[v]=new Function('document',init.split('<script>')[1]+sim+`
 const result=[]
 for(const angle of [0,30,45,60,90,135,180])for(const gap of [24,32,36]){
 parallel(angle*tau/360,gap)
 const frames=[]
 for(let i=1;i<=120;i++){
 frames.push({i,d:dist(p,es[0]),phase,hits,tension,rate:speed(),vx:p.vx,ex:es[0].vx})
 if(hits)break
 tick(1)
 }
 dash()
 result.push({angle,gap,frames,release:phase})
 }
 return result`)({getElementById(){return stub},createElement(){return stub}})
 for(const n of [1,7,9]){
 fs.writeFileSync(path.join(process.env.TEMP,'dd'+v+'-'+n+'.html'),init+'floor();reset(3);'+sim+'parallel();tick('+(n-1)+');draw();ui()</script></html>')
 }
}
fs.writeFileSync(path.join(__dirname,'comparison.json'),JSON.stringify(rows,null,2))
const baseline=require('../QA-014/measure.json').angles
rows['10'].forEach(({frames,release},i)=>{
 const b=rows['09'][i].frames[0],f=frames.at(-1)
 assert.equal(b.d,baseline[i].distance)
 assert.ok(b.d<44&&b.rate===.25&&b.hits===1)
 assert.ok(frames.slice(0,-1).every(q=>q.d<44&&q.rate===1&&!q.hits&&!q.tension))
 assert.ok(f.d>=44&&f.hits===1&&f.rate===.25&&f.tension>0&&release==='drill')
})
console.log(rows['10'].map(r=>r.frames.length),rows['10'][1].frames.at(-1))
const guard=new Function('document','assert',fs.readFileSync(path.join(__dirname,'../index.html'),'utf8').split('<script>')[1].split('floor();reset(3)')[0]+sim+`
parallel();trail.t=.01;tick(2);assert.ok(!trail&&!hits&&speed()===1)
parallel();es[0].power=0;tick(1);assert.ok(!trail?.pending&&!hits)
parallel();dash();assert.equal(phase,'dash')
for(const len of [30,44,60,80,96]){
 cfg.length=len;parallel(Math.PI);while(!hits&&clock<.6){assert.ok(dist(p,es[0])<len&&speed()===1);tick(1)}
 assert.ok(hits===1&&dist(p,es[0])>=len)
}
`)
guard({getElementById(){return stub},createElement(){return stub}},assert)

