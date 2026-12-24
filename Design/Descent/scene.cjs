const fs=require('fs'),assert=require('node:assert/strict')
const scene=fs.readFileSync('Assets/Scenes/ControlTest.unity','utf8').replaceAll('\r','')
const template=scene.slice(scene.indexOf('--- !u!1 &'),scene.indexOf('--- !u!1 &7173301'))
const parts=template.split(/(?=--- !u!)/)
assert.equal(parts.length,3)
let id=10000
const root={id,name:'Descent',x:0,y:0,z:0,children:[]}
function add(parent,name,x,y,z=0,w=1,h=1,hex='',order=0,angle=0){
 const obj={id:id+=10,name,x,y,z,w,h,hex,order,angle,parent,children:[]}
 parent.children.push(obj)
 return obj
}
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
const depths=[0,1250,2390,3830,5030,6280,7420,8860,10060,11660,13388,15116,16844]
const layout=[entrance,fork,empty,inn,boss,fork,inn,entrance,inn,boss,boss,entrance,boss]
const arm=25.5
let incoming=[[-arm,0]]
const holes=[
 entrance.holes,fork.holes,empty.holes,inn.holes,
 [{x:1100,y:810,route:'rough'},{x:1820,y:300,route:'calm'}],
 fork.holes,inn.holes,[{x:960,y:655,route:'rough'},{x:1765,y:535,route:'deep'}],
 [{x:1410,y:355,route:'deep'}],[{route:'deep'}],[{route:'rough'},{route:'calm'}],[{route:'deep'}],[]]
const names=['입구 굴','갈림 굴','빈 굴','동앗줄 쉼터','교차 분지','뿌리 굴','광부 상점','울림 굴','마지막 쉼터','둥지','거대 공동','쌍둥이 심연','심층 왕좌']
const packs=[1,3,0,0,6,7,0,8,0,9,12,14,16]
for(let n=1;n<=depths.length;n++){
 const i=n-1,data=layout[i],depth=depths[i]/32,shop=[4,7,9].includes(n)
 const floor=add(root,'B'+String(n).padStart(2,'0'),0,0,depth)
 const outgoing=holes[i].filter(h=>!h.fence).map((h,j)=>{
  const r=(n>=10?1.5:1)*(j?-arm:arm)*([3,4,9].includes(n)?-1:1)
  return n===3?[-arm,-10]:n%2?[0,r]:[r,0]
 })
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
 // A solo shop contains both landing and drop. Other traders are on dead ends.
 const center=n===4?[-arm,-5]:[0,0],radius=n>10?20+(n-11)*2:n===10?12:n===1?8:shop?6.5:9+n%3*.5
 level.bore=n>=10?5.5:2.75;level.center=center;level.radius=radius;level.gates=[];level.hazards=[];level.paths=[];level.polygons=[]
 // Clip unequal corners, keeping an axis-aligned throat for each passage.
 function polygon([cx,cy],r,cuts){
  const pts=[]
  for(let j=0;j<4;j++){
   const u=[1,1,-1,-1][j],v=[-1,1,1,-1][j],a=cuts[j]*r,b=a*(j%2?.81:1.07)
   const pair=[[u*(r-a),v*r],[u*r,v*(r-b)]]
   if(j%2)pair.reverse()
   for(const [x,y] of pair.slice(0,a?2:1))pts.push([cx+x,cy+y])
  }
  level.polygons.push(pts)
  const rows=Math.ceil(2*r/.16),height=2*r/rows
  for(let j=0;j<rows;j++){
   const y=cy-r+(j+.5)*height, xs=[]
   pts.forEach(([x1,y1],k)=>{
    const [x2,y2]=pts[(k+1)%pts.length]
    if((y1>y)!=(y2>y))xs.push(x1+(x2-x1)*(y-y1)/(y2-y1))
   })
   assert.equal(xs.length,2)
   const x=(xs[0]+xs[1])/2,w=Math.abs(xs[1]-xs[0])
   add(floor,'Stratum',x,y,0,w,height+.045)
   level.walk.push(['box',x,y,w,height+.045,0])
  }
 }
 const forms=[[.45,0,.63,.29],[0,.68,.22,.5],[.65,.39,0,0],[.56,0,0,0],[.53,.34,.68,.38],[.58,.28,0,.62],[0,.65,0,.43],[.26,.62,.5,.68],[0,.26,.55,.4],[.64,.34,.55,.47],[.38,.62,.21,.45],[.58,.26,.64,.31],[.45,.38,.55,.5]]
 if(n===4)polygon(center,8.75,[.52,.56,.39,.63])
 else if(n===7||n===9){
  // The west landing is the main room. Only the east ledge and shop are side rooms.
  polygon([-arm,0],radius,forms[i])
  link([-arm,0],[0,0],2.5)
  disk([0,0],1.25)
 }else polygon(center,radius,forms[i])
 if(!shop)add(floor,'Arena',...center,0,radius*2,radius*2)
 function spoke(p,isEntry){
  if(n===4)return
  if(shop&&isEntry&&p[0]<0)return
  if(n===3&&!isEntry){
   const route=[[0,-8],[0,-11],[-4,-15],[-14,-15],[-19,-10],p]
   route.forEach((a,k)=>{if(k)link(route[k-1],a,2.5);if(k&&k<route.length-1)disk(a,1.25)})
   polygon(p,3.55,[.27,.43,.38,.25])
   return
  }
  if(shop)link(center,[Math.sign(p[0])*radius,Math.sign(p[1])*radius],2.5)
  const j=level.paths.length,u=Math.sign(p[0]),v=Math.sign(p[1])
  const at=(d,b=0)=>[center[0]+u*d-v*b,center[1]+v*d+u*b]
  const distance=Math.hypot(p[0]-center[0],p[1]-center[1])
  const cr=n>10||n===10&&!isEntry?7.5:isEntry?3.65:3.55
  const free=distance-radius-cr, old=17-(shop?7:radius)-cr
  const sign=(n+j)%2?-1:1
  const swing=n>=10&&cr>4?free*.29:Math.max(n===10?.82:1.32,Math.min(free*.314,(old*3.62-free)/(2*(Math.SQRT2-1))))
  const start=radius+(free-2*swing)*(.27+.04*((n+j)%4)),end=radius+free-(free-2*swing)*.27
  const line=[at(radius),at(start),at(start+swing,sign*swing),at(end-swing,sign*swing),at(end),at(radius+free)]
  const length=free+2*swing*(Math.SQRT2-1)
  level.paths.push({line,length,old,width:2.5,entry:isEntry})
  const points=[at(radius-.65),...line.slice(1,-1),p]
  points.forEach((a,k)=>{if(k)link(points[k-1],a,2.5);if(k&&k<points.length-1)disk(a,1.25)})
  polygon(p,cr,[[.49,.26,.45,.32],[.24,.53,.29,.47],[.36,.17,.5,.29]][(j+n)%3])
  if(!level.count)return
  const [x,y]=at(radius+.86)
  level.gates.push([x,y,p[0]?1:3.3,p[0]?3.3:1])
  const gate=add(floor,'Gate',x,y,-.12,.825,.5,'ff956b',6,p[0]?Math.PI/2:0)
  gate.sprite='Barricade'
 }
 for(const p of incoming){
  spoke(p,true);add(floor,'Landing',...p)
 }
 outgoing.forEach((p,j)=>{
  spoke(p,false)
  const type=level.routes[j]
  add(floor,'Drop_'+type,...p,0,level.bore/2.75,level.bore/2.75)
  const length=depths[i+1]/32-depth
  for(let k=0;k*.375+.12<length-6.25;k++){
   const h=k*.375+.12
   const tile=add(floor,'Strata',...p,h,1,1,'ffffff',-2-k*2)
   tile.sprite=(n>=10?'DeepStone':'BoreStone')+(k%32||'')
  }
  const rocks=type==='calm'?[[-42,14,.48]]:type==='rough'?[[30,16,.32],[-28,-20,.65]]:type==='deep'?[[42,-15,.36],[-25,20,.68]]:[]
  for(const [dx,dy,f] of rocks){
   const at=[p[0]+dx*level.bore/88,p[1]+dy*level.bore/88,length*f]
   const rock=add(floor,'Outcrop',...at,.90625,.90625,'d18a75',-1-2*Math.round(length*f/.375))
   rock.sprite='Rock';level.hazards.push(at)
  }
 })
 if(shop){
  level.shopKind=n===4?'single':'branch'
  if(n===4)level.shopAt=[-arm+1.8,-8.6]
  else{
   const sign=n===7?-1:1
   const path=[[0,0],[0,6*sign],[-4,10*sign],[-4,17*sign],[0,21*sign],[0,25*sign]]
   path.forEach((p,j)=>{if(j)link(path[j-1],p,2.5);if(j&&j<path.length-1)disk(p,1.25)})
   polygon(path.at(-1),5,[.46,.25,.63,.29])
   level.shopAt=[0,25*sign]
  }
  add(floor,'Shop',...level.shopAt,0,1,1,'ffffff',4)
 }
 else{
  if(n>1)for(const sign of [-1,1]){
   const p=[sign*radius*.49,center[1]+sign*radius*.48]
   level.walls.push([...p,1]);add(floor,'Rock',...p,0,2,2,'ffffff',4)
  }
  for(let j=0;j<level.count;j++){
   const a=j*2*Math.PI/level.count+i*.45,r=n>10?radius*(j%2?.36:.78):n===10?5:3.4
   const p=j===0?center:[r*Math.cos(a),center[1]+r*Math.sin(a)]
   level.spawns.push(p)
   const actor=add(floor,(n===10||n===13)&&j===0?'Guardian':'Enemy',...p,0,1,1,'ffffff',5)
   actor.sprite=actor.name==='Guardian'?'Guardian':j%2?'Burrower':'Wasp'
  }
  if(n!==13){
   level.cache=[-radius*.54,radius*.48]
   add(floor,'Cache',...level.cache,0,1,1,'ffffff',4)
  }
 }
 incoming=outgoing
}
function artGuid(name){
 return fs.readFileSync('Assets/Descent/Art/'+name+'.png.meta','utf8').match(/^guid: (.+)$/m)[1]
}
fs.writeFileSync('Design/Descent/floors.json',JSON.stringify(levels,null,2))
require('../../ArtReview/Descent/build.cjs')
const atlas=JSON.parse(fs.readFileSync('ArtReview/Descent/maps.json'))
root.children.forEach((l,i)=>{
 const m=atlas[i]
 const floor=add(l,'CaveSurface',m.x,m.y,0,1,1,'ffffff',0)
 floor.sprite=m.name
 const exits=levels[i].outgoing
 const bed=add(l,'Bedrock',0,i===2?-10:0,.02,4,4,'ffffff',-1,i===2?Math.PI:exits.length?Math.atan2(exits[0][1],exits[0][0]):0)
 bed.sprite=(i>=9?'DeepBacking':'Bedrock')+exits.length
 for(let j=1;j<=18;j++){
  const value=[122,136,146,154,161,176,150,168,179,190,202,180,194,204,214,222,229,206][j-1].toString(16)
  const wall=add(l,'StackWall',m.x,m.y,-j/16,1,1,value.repeat(3),j)
  wall.sprite=(j===18?'Crown':j>11?'Ledge':j>6?'Cliff':'Edge')+m.name.slice(-2)
 }
 for(const o of l.children)if(o.hex)o.order-=320*(i+1)
 for(let obj of l.children){
  if(obj.name==='Shop'||obj.name==='Cache'){
   obj.sprite=obj.name==='Shop'?'Trader':'Ore';obj.w=obj.h=1;obj.hex='ffffff'
  }
  if(obj.name==='Rock'){obj.sprite='Rock';obj.w/=2;obj.h/=2;obj.hex='ffffff'}
 }
})
function prop(parent,name,key,x,y,z,order,scale=1){
 const p=add(parent,name,x,y,z,scale,scale,'ffffff',order);p.sprite=key;return p
}
for(const i of [3,6,8]){
 const [x,y]=levels[i].shopAt
 prop(root.children[i],'Workbench','Bench',x-4,y,0,-320*(i+1)+5)
}
const maps=JSON.parse(fs.readFileSync('ArtReview/Descent/camp.json'))
for(let i=0;i<2;i++){
 const room=add(root,i?'Practice':'Camp',0,0,i?0:-32)
 const m=maps[i],order=i?-320:-40
 const x=i?-35.5:-30.5,y=i?0:-4
 add(room,'Stratum',x,y,0,i?12:19,i?14:19)
 prop(room,'Ground',m.name,m.x,m.y,0,order)
 for(let j=1;j<=18;j++){
  const p=prop(room,'Rampart',(j===18?'Crown':j>11?'Ledge':j>6?'Cliff':'Edge')+(11+i),m.x,m.y,-j/16,order+j)
  p.hex=(120+j*6).toString(16).repeat(3)
 }
 if(i){prop(room,'Return','Board',x,-4.7,0,-316);add(room,'Dummy',x,4);continue}
 prop(room,'Backing','CampBacking',x,0,.02,-41,4)
 prop(room,'Workbench','Bench',x-4,-8,0,-34)
 prop(room,'Shop','Trader',x+4,-8,0,-34,1.3)
 add(room,'Spawn',x,-6.5)
 for(const bx of [-35.5,-25.5]){
  add(room,bx===-35.5?'PracticeDrop':'Drop_plain',bx,0)
  prop(room,'Sign','Board',bx,-3.65,0,-35)
  for(let k=0;k*.375+.12<32-6.25;k++)
   prop(room,'Strata','BoreStone'+(k%32||''),bx,0,k*.375+.12,-42-k*2)
 }
}
function render(o){
 let t=parts.join('').replaceAll('1872455',o.id).replaceAll('1872456',o.id+1).replaceAll('1872457',o.id+2)
 .replace('m_Name: Inset','m_Name: '+o.name)
 .replace('m_Father: {fileID: 1944272583}','m_Father: {fileID: '+(o.parent?o.parent.id+1:0)+'}')
 .replace(/m_LocalPosition:.*/,'m_LocalPosition: {x: '+o.x+', y: '+o.y+', z: '+o.z+'}')
 .replace(/m_LocalScale:.*/,'m_LocalScale: {x: '+(o.w||1)+', y: '+(o.h||1)+', z: 1}')
 .replace(/m_LocalRotation:.*/,'m_LocalRotation: {x: 0, y: 0, z: '+Math.sin((o.angle||0)/2)+', w: '+Math.cos((o.angle||0)/2)+'}')
 if(o.children.length)t=t.replace('m_Children: []','m_Children:\n'+o.children.map(c=>'  - {fileID: '+(c.id+1)+'}').join('\n'))
 if(!o.hex){
  t=t.split('--- !u!212')[0]
  if(o!==root)t=t.replace('  - component: {fileID: '+(o.id+2)+'}\n','')
  else{
   t+=fs.readFileSync('Design/Descent/root.txt','utf8').trimEnd()+'\n'
   t+='  titleLogo: {fileID: 2800000, guid: d7865bb0f3a54ba1bb4df6d2b22c1d5e, type: 3}\n'
   for(const k of ['Burrower','Wasp','Guardian','Hook','Cord','Drill','Rod','Tonic','Ore','Trader','Rock','Bench','Shard','Jewel','BoreStone']){
    t+='  art'+k+': {fileID: 21300000, guid: '+artGuid(k)+', type: 3}\n'
   }
  }
 }else{
  if(o.sprite)t=t.replace('f44299c659bdb7c4297fcaae616a54eb',artGuid(o.sprite))
  if(['Room','Stratum','Passage'].includes(o.name))t=t.replace('m_Enabled: 1','m_Enabled: 0')
  const rgb=o.hex.match(/../g).map(c=>parseInt(c,16)/255)
  t=t.replace('m_SortingOrder: 3','m_SortingOrder: '+o.order).replace(/m_Color:.*/,'m_Color: {r: '+rgb[0]+', g: '+rgb[1]+', b: '+rgb[2]+', a: 1}')
  if(o.name==='Passage'||o.name==='Stratum')t=t.replace('f44299c659bdb7c4297fcaae616a54eb','13bae29fbea30d3499501aa97ec4673d')
 }
 return t+o.children.map(render).join('')
}
const output=scene.split('--- !u!1 &')[0]+render(root)+'--- !u!1660057539 &9223372036854775807\nSceneRoots:\n  m_ObjectHideFlags: 0\n  m_Roots:\n  - {fileID: 10001}\n'
const ids=[...output.matchAll(/^--- !u!\d+ &(\d+)/gm)].map(m=>m[1])
assert.equal(ids.length,new Set(ids).size)
for(const m of output.matchAll(/\{fileID: (\d+)\}/g))if(m[1]!=='0'&&+m[1]>=10000)assert(ids.includes(m[1]),m[1])
// Hand-edited Unity scenes contain persistent references. Keep generated input separate.
fs.writeFileSync('Design/Descent/IncrementalDescent.source.txt',output)
fs.writeFileSync('Design/Descent/floors.json',JSON.stringify(levels,null,2))
console.log(ids.length)

