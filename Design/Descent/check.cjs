const fs=require('fs'),assert=require('node:assert/strict')
const levels=require('./floors.json')
let gates=0,arenas=0
let openings=0,checks=0,landings=0,paths=1,total=0,stats=[]
const key=(x,y)=>x*10000+y
for(const l of levels){
 if(l.shop){
   const distances=l.incoming.map(p=>Math.hypot(p[0]-l.shopAt[0],p[1]-l.shopAt[1]))
   if(l.shopKind==='single'){
     assert.equal(l.polygons.length,1)
     assert.equal(l.incoming.length,1)
     assert(distances[0]<2.4)
   }else{
     assert(distances.every(d=>d>15))
     assert(l.shopAt[1]*l.outgoing[0][1]<0)
   }
 }
 const grid=new Set()
 assert(l.polygons.every(a=>a.length>=4&&a.length<=8))
 for(const {line,length,old} of l.paths){
  let sum=0
  for(let i=1;i<line.length;i++){
   const x=Math.abs(line[i][0]-line[i-1][0]),y=Math.abs(line[i][1]-line[i-1][1])
   assert(x<1e-6||y<1e-6||Math.abs(x-y)<1e-6)
   sum+=Math.hypot(x,y)
  }
  assert(Math.abs(length-sum)<1e-6)
  assert(length/old>=3&&length/old<=4,'B'+l.n+' '+length/old)
 }
 for(const [type,cx,cy,w,h,a] of l.walk){
  let u=Math.cos(a||0),v=Math.sin(a||0)
  const dx=h?(Math.abs(u)*w+Math.abs(v)*h)/2:w,dy=h?(Math.abs(v)*w+Math.abs(u)*h)/2:w
  for(let i=Math.floor((cx-dx)*5);i<=Math.ceil((cx+dx)*5);i++)
  for(let j=Math.floor((cy-dy)*5);j<=Math.ceil((cy+dy)*5);j++){
   const x=i/5-cx,y=j/5-cy
   if(type==='circle'?x*x+y*y<=w*w:Math.abs(x*u+y*v)<=w/2&&Math.abs(y*u-x*v)<=h/2)grid.add(key(i,j))
  }
 }
 function inside(x,y,r=.32){
  if(l.walls.some(([a,b,d])=>Math.hypot(x-a,y-b)<r+d))return false
  return [[0,0],[r,0],[-r,0],[0,r],[0,-r]].every(([i,j])=>grid.has(key(Math.round(5*(x+i)),Math.round(5*(y+j)))))
 }
 assert(l.incoming.length<=2 && l.outgoing.length<=2)
 if(l.count){
   arenas++
   assert.equal(l.gates.length,l.incoming.length+l.outgoing.length)
   gates+=l.gates.length
   const blocked=([x,y])=>l.gates.some(([a,b,w,h])=>Math.abs(x-a)<=w/2&&Math.abs(y-b)<=h/2)
   // Flood with zero body radius to detect even thin bypasses.
   const origin=l.center.map(v=>Math.round(v*5)),q=[origin],seen=new Set([key(...origin)])
   for(const [x,y] of q)for(const [u,v] of [[x+1,y],[x-1,y],[x,y+1],[x,y-1]]){
    if(!seen.has(key(u,v))&&inside(u/5,v/5,0)&&!blocked([u/5,v/5])){
      seen.add(key(u,v));q.push([u,v])
    }
   }
   const reached=([x,y])=>seen.has(key(Math.round(x*5),Math.round(y*5)))
   assert([...l.outgoing,...l.incoming].every(p=>!reached(p)))
   assert(l.spawns.every(reached))
   // Try to walk around the activation region, including diagonally.
   for(const p of l.incoming){
     const q=[p.map(v=>Math.round(v*5))],visited=new Set()
     for(const [a,b] of q)for(let dx=-1;dx<=1;dx++)for(let dy=-1;dy<=1;dy++){
       const x=a+dx,y=b+dy
       if(visited.has(key(x,y))||Math.max(Math.abs(x/5-l.center[0]),Math.abs(y/5-l.center[1]))<=l.radius-.14||!inside(x/5,y/5))continue
       visited.add(key(x,y));q.push([x,y])
     }
     for(const [x,y] of l.outgoing)assert(!visited.has(key(Math.round(x*5),Math.round(y*5))))
   }
 }
 if(l.shopKind==='branch'){
   // Removing the trader branch must leave both arrival routes usable.
   const q=[l.outgoing[0].map(v=>Math.round(v*5))],seen=new Set()
   for(const [x,y] of q)for(const [a,b] of [[x+1,y],[x-1,y],[x,y+1],[x,y-1]]){
    if(seen.has(key(a,b))||(Math.abs(a)<=10&&b*Math.sign(l.shopAt[1])>10)||!inside(a/5,b/5))continue
    seen.add(key(a,b));q.push([a,b])
   }
   for(const [x,y] of l.incoming)assert(seen.has(key(Math.round(x*5),Math.round(y*5))))
 }
 const from=l.incoming[0].map(x=>Math.round(x*5))
 const q=[from],seen=new Set([key(...from)])
 for(let k=0;k<q.length;k++){
  const [a,b]=q[k]
  for(const [i,j] of [[a-1,b],[a+1,b],[a,b-1],[a,b+1]]){
   if(seen.has(key(i,j))||!inside(i/5,j/5))continue
   seen.add(key(i,j));q.push([i,j])
  }
 }
 for(const [x,y] of [...l.incoming,...l.outgoing,...l.spawns,l.cache,l.shopAt].filter(Boolean)){
  checks++;assert(seen.has(key(Math.round(x*5),Math.round(y*5))),JSON.stringify([l.n,x,y,'unreachable']))
 }
 if(l.n>1)for(const [x,y] of l.incoming)for(let a=0;a<360;a++){
   landings++
   assert(inside(x+2.3125*Math.cos(a*Math.PI/180),y+2.3125*Math.sin(a*Math.PI/180)))
 }
 let seconds=0
 if(l.outgoing.length){
  openings+=l.outgoing.length;paths*=l.outgoing.length
  const next=levels[l.n]
  assert.deepEqual(l.outgoing,next.incoming)
  seconds=Math.sqrt(2*(next.depth-l.depth)/16.25)
 }
 const gold=l.count*(4+Math.floor((l.n-1)/3))+(l.n===10?43:0)+(l.cache?8:0)
 total+=gold
 stats.push({floor:l.n,seconds:+seconds.toFixed(3),gold,total})
}
const results={arenas,gates,openings,checks,landings,paths,total,stats}
fs.writeFileSync(__dirname+'/checks.json',JSON.stringify(results,null,2))
console.log(results)
