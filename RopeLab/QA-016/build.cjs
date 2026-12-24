const fs=require('fs'),src=fs.readFileSync('v10.html','utf8')
const alt=src.replace('length:44','length:112').replace('30,96,1','30,144,1').replace('if(trail&&(trail.t','if(trail&&!trail.pending&&(trail.t').replace("phase==='tug'?dist(p,rope.e).toFixed(1):'—'","phase==='tug'?dist(p,rope.e).toFixed(1):trail?.pending?dist(p,trail.pending).toFixed(1):'—'")
fs.writeFileSync('trial112.html',alt)
for(const [name,s] of [['base',src],['trial',alt]])for(const n of [233,264])fs.writeFileSync(name+n+'.html',s.split('floor();reset(3)')[0]+'floor();reset(0,true);axis=[0,0];for(let i=0;i<'+n+';i++){if(i===214)dash();step(1/120)}draw();ui()</script></html>')
