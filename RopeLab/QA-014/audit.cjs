const fs=require('fs'),path=require('path')
const dir=__dirname, html=fs.readFileSync(path.join(dir,'../index.html'),'utf8')
const expected='b62ff0175759cb2793bfb535533e4724cf59999003a24fde8e70e79226f06ca6'
if(require('crypto').createHash('sha256').update(html).digest('hex')!==expected)throw Error('Version changed')
const init=html.split('floor();reset(3)')[0]
const sim=`
function tick(n){for(let j=0;j<n;j++)step(1/120)}
function boot(){first=3;amount=16;axis=[0,0];reset(3,true)}
function parallel(angle=0,gap=32){
 reset(0,true);axis=[1,0];dash()
 let e=es[0];Object.assign(e,{x:p.x-gap,y:p.y,vx:250*Math.cos(angle),vy:250*Math.sin(angle),direct:true,power:36,used:true})
 tick(1)
}
function reward(){
 first=1;amount=6;reset(3,true);axis=[0,0]
 for(let f=0;f<120*100&&!screen;f++){
 axis=[0,0]
 if(phase==='tug'&&slow>.27||phase==='orbit')dash()
 else if(phase==='free'){
 let e=es.find(b=>b.power&&dist(p,b)<47&&b.vx*(p.x-b.x)+b.vy*(p.y-b.y)>0)
 if(e){let v=hyp(e.vx,e.vy);axis=[-e.vy/v,e.vx/v];dash()}
 }
 tick(1)
 }
 if(screen!=='reward')throw Error('No reward')
}
`
const stub={style:{},children:[],classList:{toggle(){}},getContext(){return {}},append(){},querySelector(){return stub}}
const probes=`
const angles=[]
for(const a of [0,30,45,60,90,135,180])for(let gap of [24,32,36]){
 parallel(a*tau/360,gap)
 angles.push({angle:a,gap,phase,distance:dist(p,es[0]),tension,speed:speed(),playerV:p.vx,enemyV:es[0].vx,screenVelocity:es[0].vx*speed()})
}
parallel();let d0=dist(p,es[0]);tick(6);let d1=dist(p,es[0]),t1=tension
parallel();dash();let release={phase,speed:speed()}
boot();let d=es[0];d.x=335;d.y=205;d.vx=365;d.vy=0;d.direct=true;d.power=22;dash();tick(1)
const inside={distance:dist(p,d),phase,playerSpeed:hyp(p.vx,p.vy)}
reward();const clear={shots,hp:p.hp,bonus,screen};select=2;choose();clear.after=p.hp;clear.afterScreen=screen
boot();let minimum=Infinity,max=-1;const spawns=[]
for(let m=1;m<=3;m++)for(let n=1;n<=32;n++){first=m;amount=n;reset(3,true);for(let e of es){let d=dist(e,post);if(hasPost()&&d<21)spawns.push([m,n,d]);minimum=Math.min(minimum,dist(p,e))}}
return {angles,d0,d1,t1,release,inside,clear,minimum,spawns}
`
const results=new Function('document',init.split('<script>')[1]+sim+probes)({getElementById(){return stub},createElement(){return stub}})
console.log(results.angles.filter(v=>v.phase==='tug'&&v.distance<44).length,JSON.stringify({...results,angles:results.angles[1],spawns:results.spawns.length}))
fs.writeFileSync(path.join(dir,'measure.json'),JSON.stringify(results,null,2))
for(const [key,script] of Object.entries({
 '00-before':'reset(0,true);axis=[1,0];Object.assign(es[0],{x:113,y:145,vx:250,vy:0,direct:true,power:36,used:true});dash()',
 '00-contact':'parallel()',
 '01-slack':'parallel();tick(6)',
 '02-wave':"$('level').value='3';$('level').onchange();$('apply').click();tick(116)",
 '03-reward':'reward()',
 '04-warning':"$('level').value='3';$('level').onchange();$('apply').click();tick(185)"
})){
 const out=init+'floor();reset(3);'+sim+script+';draw();ui()</script></html>'
 fs.writeFileSync(path.join(process.env.TEMP,'DD014-'+key+'.html'),out)
}

