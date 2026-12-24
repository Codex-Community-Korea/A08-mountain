const fs=require('fs')
let s=fs.readFileSync('index.html','utf8')
s=s.replace('const load=cfg.escape+pull\n const target=r.rest+Math.min(cfg.extra,load*6/cfg.k)','const idleStretch=Math.min(cfg.extra*.45,cfg.escape*6/cfg.k)\n const target=r.rest+Math.min(cfg.extra,idleStretch+pull*6/cfg.k)')
s=s.replace("if((e.x-ex)*u+(e.y-ey)*v>1e-8){e.x=ex;e.y=ey}",`if((e.x-ex)*u+(e.y-ey)*v>1e-8){
  if((e.x-ex)*u>0)e.x=ex
  if((e.y-ey)*v>0)e.y=ey
 }`)
s=s.replace("const tangent=r.strafe*(1+cfg.lateral*(real/dt-1))","const tangent=r.strafe*(1+cfg.lateral*(real/Math.max(dt,1e-8)-1))")
s=s.replace(" $('meter').innerHTML="," $('meter').innerHTML=(phase==='tug'?'도주 '+Math.round(hyp(rope.e.vx,rope.e.vy))+' · 횡이동 '+Math.round(Math.abs(rope.strafe||0))+' px/s<br>':'')+")
fs.writeFileSync('index.html',s)
