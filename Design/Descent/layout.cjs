const xy=([x,y])=>[(x-1360)/40,(540-y)/40]
function parseLayout(){
 const src=fs.readFileSync('Design/Descent/reference-layout.txt','utf8')
 const data=src.slice(src.indexOf('['),src.lastIndexOf(']')+1)
 .replace(/(room|octagon|corridor)\(([^()]*)\)/g,(_,name,args)=>'["'+name+'",'+args+']')
 .replace(/(\w+):/g,'"$1":')
 return JSON.parse(data)
}
const [entrance,fork,empty,inn,boss]=parseLayout()
const levels=[]
const depths=[0,1250,2390,3830,5030,6280,7420,8860,10060,11660]
const layout=[entrance,fork,empty,inn,boss,fork,inn,entrance,inn,boss]
let incoming=[xy(entrance.landing)]
const holes=[
 entrance.holes,fork.holes,empty.holes,inn.holes,
 [{x:1100,y:810,route:'rough'},{x:1820,y:300,route:'calm'}],
 fork.holes,inn.holes,[{x:960,y:655,route:'rough'},{x:1765,y:535,route:'deep'}],
 [{x:1410,y:355,route:'deep'}],[]]
const names=['입구 굴','갈림 굴','빈 굴','동앗줄 쉼터','교차 분지','뿌리 굴','광부 상점','울림 굴','마지막 쉼터','둥지']
const packs=[1,3,0,0,6,7,0,8,9,9]
for(let n=1;n<=10;n++){
 const i=n-1,data=layout[i],depth=depths[i]/32,shop=[4,7,9].includes(n)
 const floor=add(root,'B'+String(n).padStart(2,'0'),0,0,depth)
 const outgoing=holes[i].filter(h=>!h.fence).map(h=>xy([h.x,h.y]))
 const level={n,name:names[i],depth,shop,count:shop?0:packs[i],incoming,outgoing,routes:holes[i].filter(h=>!h.fence).map(h=>h.route),walk:[],walls:[],spawns:[]}
 levels.push(level)
 function disk(p,r){
  add(floor,'Room',...p,0,2*r,2*r,data.side.slice(1),0)
  level.walk.push(['circle',...p,r])
 }
 function link(a,b,width){
  const dx=b[0]-a[0],dy=b[1]-a[1],ang=Math.atan2(dy,dx),len=Math.hypot(dx,dy)
  if(len<.01)return
  const x=(a[0]+b[0])/2,y=(a[1]+b[1])/2
  add(floor,'Passage',x,y,0,len+.1,width,data.side.slice(1),0,ang)
  level.walk.push(['box',x,y,len+.1,width,ang])
 }
 function path(ps,w){ps.forEach((p,i)=>{disk(p,w/2);if(i)link(ps[i-1],p,w)})}
 for(const [type,points,extra,rx,ry] of data.shapes){
  if(type==='corridor'){path(points.map(xy),(extra||40)/20);continue}
  if(type==='octagon'){disk(xy([points,extra]),Math.min(rx,ry)/40);continue}
  const pts=points.map(xy)
  const ys=pts.map(p=>p[1]),min=Math.min(...ys),max=Math.max(...ys)
  const strips=Math.ceil((max-min)*2),h=(max-min)/strips
  for(let j=0;j<strips;j++){
   const y=min+(j+.5)*h,xs=[]
   for(let k=0;k<pts.length;k++){
    const [x1,y1]=pts[k],[x2,y2]=pts[(k+1)%pts.length]
    if((y1>y)!==(y2>y))xs.push(x1+(x2-x1)*(y-y1)/(y2-y1))
   }
   xs.sort((a,b)=>a-b)
   for(let k=0;k<xs.length;k+=2){
    const x=(xs[k]+xs[k+1])/2,w=xs[k+1]-xs[k]
    add(floor,'Stratum',x,y,0,w,h+.015,(extra==='side'?data.side:data.ground).slice(1),1)
    level.walk.push(['box',x,y,w,h+.015,0])
   }
  }
 }
 const center=xy(data===boss?[1480,530]:data===fork?[1000,440]:data===empty?[1750,500]:data===entrance?[1120,610]:[1220,345])
 level.center=center
 for(const p of incoming){
  disk(p,3.35)
  if(Math.hypot(p[0]-center[0],p[1]-center[1])>4){
   const bend=[p[0]*.55+center[0]*.45,p[1]*.3+center[1]*.7]
   path([p,bend,center],3.25)
  }
  add(floor,'Landing',...p,0,3,3,'736357',2)
 }
 for(const h of holes[i]){
  const a=xy([h.x,h.y])
  if(h.fence){
   level.walls.push([...a,1.75]);add(floor,'Fence',...a,0,3.5,3.5,'815448',4);continue
  }
  disk(a,2.12)
  add(floor,'Rim',...a,0,2.85,2.85,h.route==='calm'?'71cebb':h.route==='plain'?'c9a971':'dc7351',3)
  add(floor,'Drop_'+h.route,...a,0,2.5,2.5,'100f1c',4)
 }
 for(const [x,y,r] of data.walls){
  const p=xy([x,y])
  if(incoming.some(a=>Math.hypot(a[0]-p[0],a[1]-p[1])<4.2))continue
  level.walls.push([...p,r/40]);add(floor,'Rock',...p,0,r/20,r/20,'1c1820',4)
 }
 if(shop){level.shopAt=xy(data.rope);add(floor,'Shop',...level.shopAt,0,2.6,2.6,'e3b05e',4)}
 else{
  for(let j=0;j<level.count;j++){
   const a=j*2*Math.PI/level.count,r=data===boss?6:3.9
   let p=data.spawns[j]?xy(data.spawns[j]):[center[0]+r*Math.cos(a),center[1]+r*Math.sin(a)]
   if(n===5&&j===0)p=xy([1740,500])
   level.spawns.push(p)
   add(floor,n===10&&j===0?'Guardian':'Enemy',...p,0,.7,.7,'de7961',5)
  }
  if(n!==10){
   const x=center[0]+(n%2?-11:11),y=center[1]+(n%2?4:6)
   path([center,[x,y]],2.8);disk([x,y],2.4)
   level.cache=[x,y];add(floor,'Cache',x,y,0,1.1,1.1,'ffdb77',4)
  }
 }
 incoming=outgoing
}
