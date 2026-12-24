const fs=require('node:fs'), path=require('node:path')
const dir=__dirname, src=fs.readFileSync(path.join(dir,process.argv[2]||'index.html'),'utf8')
const stub={style:{},children:[],getContext(){return {}},append(){},querySelector(){return stub}}
const doc={getElementById(){return stub},createElement(){return stub}}
function suite(legacy){
 const rows=[],dt=1/120
 function ticks(n){for(let k=0;k<n;k++)step(dt)}
 function init(m=0){Object.assign(cfg,def);axis=[0,0];reset(m,true)}
 function record(test,i,ok,extra){
 rows.push({test,i,ok:!!ok,phase,hp:+p.hp.toFixed(3),hits,combo,...extra})
 }
 // Sweep around the marked dodge cue, including deliberately early and late inputs.
 for(let m of [0,1])for(let i=0;i<100;i++){
 init(m);let frame=m?i:130+Math.floor(i*1.2);ticks(frame);dash();ticks(180)
 let contact=m?98:233, damage=m?94:229;let expect=frame>=damage?p.hp<100:frame<=contact-Math.ceil(cfg.trap*120)?hits===0&&p.hp===100:hits===1&&p.hp===100;record(m?'chain':'direct',i,expect,{frame,offsetMs:Math.round((frame-(m?68:214))*1000/120),result:hits?'catch':p.hp<100?'damage':'avoid'})
 }
 function tug(x,y,a,r=cfg.length){
 init();let e=es[0];e.used=true;e.x=x;e.y=y;p.x=x+r*Math.cos(a);p.y=y+r*Math.sin(a);grab(e);slow=99;return e
 }
 for(let i=0;i<200;i++){
 let e=tug(240,145,0);cfg.k=10+5*(i%20)*2;cfg.d=Math.floor(i/20)*3
 axis=[1,0];ticks(72);let held=rope.r,v=rope.v
 axis=[0,0];ticks(12);let back=rope.r,minimum=back;for(let f=0;f<228;f++){ticks(1);minimum=Math.min(minimum,rope.r)}
 record('spring',i,Number.isFinite(rope.r)&&held>cfg.length&&held<=cfg.length+cfg.extra&&back<held&&Math.abs(dist(p,e)-rope.r)<.01,{k:cfg.k,d:cfg.d,held,back,v,minimum})
 }
 for(let i=0;i<100;i++){
 tug(240,145,0);slow=0;cfg.rate=(i%10+1)/10;cfg.time=(Math.floor(i/10)*4+i%4)/20
 let n=0;while(speed()<1&&n<300){ticks(1);n++}
 let expected=cfg.rate===1?0:Math.round(cfg.time*120)
 record('slow',i,n===expected&&speed()===1,{rate:cfg.rate,time:cfg.time,n,expected})
 }
 for(let i=0;i<150;i++){
 let a=tau*i/150,e=tug(240,145,a+Math.PI)
 // Begin on the inside of a wall then rotate outwards.
 e.x=240+(i%2?192:207)*Math.sign(Math.cos(a));e.y=145
 rope.a=Math.cos(a)>0?Math.PI:0
 axis=[1,1];let err=0,min=999
 for(let f=0;f<230;f++){let push=.3+.7*(i+1)/150;axis=legacy?[1,push]:[Math.cos(rope.a)*push-Math.sin(rope.a),Math.sin(rope.a)*push+Math.cos(rope.a)];ticks(1);err=Math.max(err,Math.abs(rope.r-dist(p,e)));min=Math.min(min,dist(p,e))}
 record('wall',i,err<.01&&min>=21.99,{err,min})
 }
 for(let i=0;i<100;i++){
 init();dash();ticks(22);let end={x:p.x,y:p.y};axis=[1,0];ticks(18+i%3)
 let e=es[0];e.power=30;e.direct=true;e.x=end.x+(i%2? -5:19)+(i/100);e.y=end.y+(i%9)
 record('trace',i,catchable(e)===!!(i%2),{expected:!!(i%2),actual:catchable(e)})
 }
 for(let i=0;i<100;i++){
 init(2);axis=[1,0];dash();ticks(11);if(phase!=="orbit")throw Error("post");ticks(1+i*2);let x=p.x-post.x,y=p.y-post.y;dash()
 record('orbit',i,phase==='drill'&&Math.abs(x*p.vx+y*p.vy)<.001&&Math.abs(hyp(p.vx,p.vy)-480)<.001,{angle:i})
 }
 for(let i=0;i<100;i++){
 let e=tug(215+i,145,Math.PI);action();let dodged=false
 for(let j=0;j<400;j++){
 if(i%2&&e.vx<0&&e.x-p.x<53&&!dodged){dash();dodged=true}
 ticks(1);if(p.hp<100||hits>1)break
 }
 record('return',i,i%2?hits===2&&p.hp===100:p.hp<100&&p.hp>60,{dodged})
 }
 for(let i=0;i<50;i++){
 init();let e=es[0];e.x=p.x;e.y=p.y-i;e.vx=i;action();dash();ticks(42);record('passive',i,!hits&&!rope,{})
 }
 return rows
}
const body=src.split('<script>')[1].split('floor();reset(')[0]
const rows=new Function('document',body+';return ('+suite.toString()+')('+!src.includes('const radial=')+')')(doc)
if(rows.length!==1000)throw Error('count')
for(let [test,items] of Object.entries(Object.groupBy(rows,r=>r.test))){
 let w=items.filter(r=>r.result==='catch')
 console.log(test,items.length,'failed',items.filter(r=>!r.ok).length,w.length?[w.length,w[0].offsetMs,w.at(-1).offsetMs,items.filter(r=>r.result==='damage').length]:[])
}
fs.writeFileSync(path.join(dir,process.argv[3]||'results.json'),JSON.stringify(rows,null,1))
if(rows.some(r=>!r.ok))process.exitCode=1





