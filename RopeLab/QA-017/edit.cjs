const fs=require('fs')
let s=fs.readFileSync('QA-017/v10.html','utf8')
function sub(a,b){if(!s.includes(a))throw Error(a);s=s.replace(a,b)}
function span(a,b,c){sub(s.slice(s.indexOf(a),s.indexOf(b,s.indexOf(a))),c)}
span("phase='dash';trail=","p.vx=x/n*415",`phase='dash'
 const reach=Math.min(cfg.rear,cfg.length)
 const points=Array.from({length:7},(_,i)=>{
  const d=reach*(i+1)/7
  return {x:clamp(p.x-x/n*d,15,W()-15),y:clamp(p.y-y/n*d,23,H()-20),vx:0,vy:0}
 })
 trail={points,t:cfg.trap,reach:cfg.length}
 `)
span('function catchable','function grab',`// The rendered chain is also the catch volume. No world-space dash history.
function followTrail(dt){
 let anchor=p
 const span=trail.reach/trail.points.length
 for(const q of trail.points){
  const x=q.x,y=q.y
  q.x+=q.vx*dt;q.y+=q.vy*dt
  const dx=q.x-anchor.x,dy=q.y-anchor.y,k=Math.min(1,span/(hyp(dx,dy)||1))
  q.x=clamp(anchor.x+dx*k,15,W()-15)
  q.y=clamp(anchor.y+dy*k,23,H()-20)
  q.vx=(q.x-x)/dt*.55;q.vy=(q.y-y)/dt*.55
  anchor=q
 }
}
function catchable(e){
 if(!trail||trail.pending||trail.t<=0||!e.power||e.held)return false
 let start=p
 for(const end of trail.points){
  const x=end.x-start.x,y=end.y-start.y,t=clamp(((e.x-start.x)*x+(e.y-start.y)*y)/(x*x+y*y||1),0,1)
  if(hyp(e.x-start.x-t*x,e.y-start.y-t*y)<13)return true
  start=end
 }
 return false
}
`)
sub('e.held=true;e.power=0',`const speed=hyp(e.vx,e.vy)
 if(speed>0){
  const amount=clamp(speed*.04,8,15)
  rope.kick={x:-amount*e.vx/speed,y:-amount*e.vy/speed,left:1}
  pulse=Math.max(pulse,.055)
 }
 e.held=true;e.power=0`)
sub(' const max=r.rest+cfg.extra',` if(r.kick?.left>0){
  const b=r.kick,next=Math.max(0,b.left-real/.075),delta=b.left*b.left-next*next
  p.x+=b.x*delta;p.y+=b.y*delta;b.left=next
  wall(p)
  if(hasPost()&&dist(p,post)<21){
   const a=Math.atan2(p.y-post.y,p.x-post.x)
   p.x=post.x+21*Math.cos(a);p.y=post.y+21*Math.sin(a)
  }
 }
 const max=r.rest+cfg.extra`)
sub('if(trail&&(trail.t','if(trail&&!trail.pending&&(trail.t')
sub('if(trail&&phase==="dash"){trail.end={x:p.x,y:p.y};trail.points.push(trail.end)}','')
sub(' for(let e of es){\n if(e.held',' if(trail&&!trail.pending)followTrail(dt)\n for(let e of es){\n if(e.held')
sub('if(dist(p,e)>=cfg.length)grab(e)',`const outward=(p.x-e.x)*(p.vx-e.vx)+(p.y-e.y)*(p.vy-e.vy)
    if(dist(p,e)>=cfg.length&&outward>0)grab(e)`)
sub('g.moveTo(trail.x,trail.y)','g.moveTo(p.x,p.y)')
sub('g.arc(trail.x,trail.y,12','const tip=trail.points[trail.points.length-1];g.arc(tip.x,tip.y,12')
sub("phase==='tug'?dist(p,rope.e).toFixed(1):'—'","phase==='tug'?dist(p,rope.e).toFixed(1):trail?.pending?dist(p,trail.pending).toFixed(1):'—'")
sub('민트색 회피 궤적에','따라오는 민트색 줄에')
sub('mode===0?1.78:.565','mode===0?1.875:.75')
sub('if(mode<2&&phase', 'if(mode<2&&phase')
s=s.replaceAll('p.x+53','p.x+29')
fs.writeFileSync('index.html',s)

