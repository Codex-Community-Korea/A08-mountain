const fs=require('fs')
const raw=fs.readFileSync(process.argv[2]||'index.html','utf8')
let js=raw.split('<script>')[1].split('floor();reset(')[0]
 .replace('shots++;','shots++;marks.push(0);')
 .replace('const chainHit=mode','if(a===p&&phase==="drill"){b.from=shots-1}else if(b!==p&&a!==p){b.from=a.from;if(a.from!=null)marks[a.from]++}else if(b!==p)b.from=null;const chainHit=mode')
 .replace('e.direct=true;e.power=16','e.from=null;e.direct=true;e.power=16')
const stub={style:{},children:[],classList:{toggle(){}},getContext(){return {}},append(){},querySelector(){return stub}}
function play(){
 let stats=[],pairs=0,ticks=0
 first=3;amount=16
 for(let i=0;i<30;i++){
  reset(3,true);marks.length=0
  let tag=null,held=0,side=[0,0],attempts=0,ready=0,hurt=0,angle=[],casts=0
  let key=(code,down)=>{if(down&&!keys.has(code))onkeydown({code,preventDefault(){}});if(!down)onkeyup({code})}
  function press(){key('KeyJ',true);key('KeyJ',false)}
  for(let f=0;f<120*5&&!screen;f++){
   let X=0,Y=0,fire=false
   if(phase==='tug'){
    if(rope!==tag){
     tag=rope;attempts++;held=0;tag.hp=p.hp;tag.aim=rope.a
     let a=Math.round((rope.a+(i%2?1:-1)*Math.PI/2)/(Math.PI/4))*Math.PI/4
     side=[Math.round(Math.cos(a)),Math.round(Math.sin(a))]
    }
    if(held>=18&&held<60)[X,Y]=side
    if(held===60)angle.push(Math.abs(Math.atan2(Math.sin(rope.a-tag.aim),Math.cos(rope.a-tag.aim)))*180/Math.PI)
    if(held===102){ready++;if(p.hp<tag.hp)hurt++;fire=true}
    held++
   }else if(phase==='orbit'){fire=true}
   else if(phase==='free'&&f%4===0){
    const e=es.filter(b=>b.power&&(p.x-b.x)*b.vx+(p.y-b.y)*b.vy>0).sort((a,b)=>dist(p,a)-dist(p,b))[0]
    if(e&&dist(p,e)<41+(i%15)*2){fire=true;casts++}
   }
   key('KeyA',X<0);key('KeyD',X>0);key('KeyW',Y<0);key('KeyS',Y>0);readAxis();if(fire)press()
   step(1/120);if(f%12===0&&f<120*5){ticks++;for(let a of es)for(let b of es)if(a!==b&&dist(a,b)<32)pairs++}
  }
  keys.clear()
  stats.push({i,screen,shots,chain:marks.filter(n=>n>0).length,multi:marks.filter(n=>n>1).length,collisions:marks.reduce((a,b)=>a+b,0),attempts,ready,hurt,angle,casts})
 }
 console.log("nearby pairs per sample",pairs/2/ticks,ticks);return stats
}
const source='const marks=[];'+js+';return ('+play.toString()+')()'
let stats=new Function('document','navigator',source)({getElementById(){return stub},createElement(){return stub}},{getGamepads:()=>[]})
const sum=k=>stats.reduce((s,v)=>s+v[k],0),angles=stats.flatMap(v=>v.angle).sort((a,b)=>a-b)
console.log(process.argv[2],Object.fromEntries(['shots','chain','multi','collisions','attempts','ready','hurt','casts'].map(k=>[k,sum(k)])),angles[Math.floor(angles.length/2)],stats.filter(v=>v.screen==='won').length)
fs.writeFileSync(process.argv[3],JSON.stringify(stats))
