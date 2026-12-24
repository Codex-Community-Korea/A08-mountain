const fs=require('fs'),z=require('zlib'),crypto=require('crypto')
const out='Assets/Descent/Art/',guid=k=>crypto.createHash('md5').update('DD:art:'+k).digest('hex')
const base=fs.readFileSync('Assets/Resources/MoleLoopStudy.png.meta','utf8')
const w32=v=>{let b=Buffer.alloc(4);b.writeUInt32BE(v>>>0);return b}
function chunk(k,buf){
 const b=Buffer.concat([Buffer.from(k),buf]);let v=-1
 for(let a of b){v^=a;for(let i=0;i<8;i++)v=(v>>>1)^((v&1)?0xedb88320:0)}
 return Buffer.concat([w32(buf.length),b,w32(~v)])
}
const W=960,H=540,dir=__dirname+'/'+(process.argv[2]||'Camera')+'/'
fs.mkdirSync(dir,{recursive:true})
function save(k,B){
 fs.writeFileSync(dir+k+'.png',Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([w32(W),w32(H),Buffer.from([8,6,0,0,0])])),chunk('IDAT',z.deflateSync(B)),chunk('IEND',Buffer.alloc(0))]))
}
const images={}
function img(key){
 if(images[key])return images[key]
 let buf=fs.readFileSync(key==='Hero'?'ArtReview/HeroReference/Hero26.png':out+key+'.png')
 let w=buf.readUInt32BE(16),h=buf.readUInt32BE(20),row=4*w,chunks=[]
 for(let i=8;i<buf.length;){
  const n=buf.readUInt32BE(i)
  if(buf.toString('ascii',i+4,i+8)==='IDAT')chunks.push(buf.subarray(i+8,i+8+n))
  i+=n+12
 }
 const data=z.inflateSync(Buffer.concat(chunks)),pix=Buffer.alloc(row*h)
 for(let y=0;y<h;y++){
  let type=data[y*(row+1)]
  for(let x=0;x<row;x++){
   const j=y*row+x,a=x>=4?pix[j-4]:0,b=y?pix[j-row]:0,c=y&&x>=4?pix[j-row-4]:0
   let p=a+b-c,u=Math.abs(p-a),v=Math.abs(p-b),t=Math.abs(p-c)
   pix[j]=data[j+y+1]+[0,a,b,(a+b)>>1,u<=v&&u<=t?a:v<=t?b:c][type]
  }
 }
 return images[key]={w,h,pix}
}
const names={}
for(const f of fs.readdirSync(out).filter(v=>v.endsWith('.png')))names[fs.readFileSync(out+f+'.meta','utf8').match(/guid: (\w+)/)[1]]=f.slice(0,-4)
const yaml=fs.readFileSync('Assets/Scenes/IncrementalDescent.unity','utf8')
const scene=[],depths={}
let floor
for(const text of yaml.split(/^--- !u!1 &/m).slice(1)){
 const label=text.match(/m_Name: (.+)/)[1]
 const vector=k=>text.split('m_'+k+': {')[1].split('}')[0].split(',').map(s=>Number(s.split(':')[1]))
 const [x,y,d]=vector('LocalPosition')
 if(/^B\d\d$/.test(label)){floor=+label.slice(1);depths[floor]=d}
 if(!text.includes('m_Enabled: 1')||['Gate','Descent'].includes(label)||floor!==10&&['Enemy','Guardian'].includes(label))continue
 const key=names[text.match(/m_Sprite: .*?guid: (\w+)/)[1]]
 const [sx,sy]=vector('LocalScale'),[, ,s,c]=vector('LocalRotation')
 scene.push({floor,x,y,depth:d+depths[floor],sx,sy,angle:2*Math.atan2(s,c),key,order:+text.match(/m_SortingOrder: (-?\d+)/)[1],rgb:vector('Color')})
}
const source=fs.readFileSync('Assets/Descent/DescentRun.cs','utf8')
const ramp=[...source.split('RockRamp={')[1].split('};')[0].matchAll(/new\((\d+),(\d+),(\d+),255\)/g)].map(m=>m.slice(1).map(v=>Number(v)/255))
const frames=[]
function project(name,floor,X,Y,Z,face){
 let B=Buffer.alloc((4*W+1)*H)
 const focal=H/2/Math.tan(50*Math.PI/180)
 const layers=scene.filter(o=>Math.abs(o.floor-floor)<=1)
 const actor={x:X,y:Y,depth:Z,sx:1,sy:1,angle:0,key:'Hero',order:22,rgb:[1,1,1]}
 layers.push(actor)
 if(face!==null)layers.push({...actor,x:X+.74*Math.cos(face),y:Y+.74*Math.sin(face),key:'Drill',angle:face,order:25})
 for(const o of layers.sort((a,b)=>b.order-a.order)){
  const dz=o.depth-Z,dist=dz+185/32
  if(dist<.06||dist>68)continue
  const scale=focal/dist,x0=W/2+(o.x-X)*scale,y0=H/2-(o.y-Y)*scale
  const {w,h,pix}=img(o.key),u=Math.cos(o.angle),v=Math.sin(o.angle)
  const rx=scale*(Math.abs(w*o.sx*u)+Math.abs(h*o.sy*v))/32,ry=scale*(Math.abs(w*o.sx*v)+Math.abs(h*o.sy*u))/32
  const k=Math.max(0,Math.min(1,(dz+3.6)/12.6)),light=o.order>0?1:1.23-1.145*k*k*(3-2*k)
  const above=Math.min(4.5,Math.max(0,Z-depths[o.floor]))
  const span=6+above*.75,bend=6-above*.75,d=Math.max(0,dz+above)
  const step=Math.floor((ramp.length-1)*(span+bend)/span*d/(d+bend))
  const [r,g,b]=o.key.startsWith('BoreStone')?ramp[Math.min(ramp.length-1,Math.max(0,step))]:o.rgb.map(n=>n*light)
  for(let y=Math.max(0,Math.floor(y0-ry));y<Math.min(H,y0+ry);y++)
  for(let x=Math.max(0,Math.floor(x0-rx));x<Math.min(W,x0+rx);x++){
   const j=y*(W*4+1)+x*4+1
   if(B[j+3])continue
   const dx=x+.5-x0,dy=y+.5-y0
   let i=Math.floor(w/2+(dx*u-dy*v)*16/(scale*o.sx)),l=Math.floor(h/2+(dy*u+dx*v)*16/(scale*o.sy))
   if(i<0||l<0||i>=w||l>=h)continue
   const p=4*(l*w+i)
   if(pix[p+3]<128)continue
   B[j]=Math.min(255,pix[p]*r);B[j+1]=Math.min(255,pix[p+1]*g);B[j+2]=Math.min(255,pix[p+2]*b);B[j+3]=255
  }
 }
 for(let y=0;y<H;y++)for(let x=0;x<W;x++){
  let j=y*(W*4+1)+x*4+1
  if(!B[j+3])B.writeUInt32BE(0x100e18ff,j)
 }
 save(name,B);frames.push({name,floor,X,Y,Z,cameraZ:Z-185/32})
}
for(const h of [0,1,3,5,7,12]){
 const t=Math.sqrt(2*h/16.25)
 const dx=2.3125-6.5*(1-Math.exp(-2.8*t))/2.8
 project('entry'+h,2,-25.5+dx,0,depths[2]+h,null)
}
if(!process.argv.includes('--entry')){
for(const n of [4,7,9]){
 const l=require('./floors.json')[n-1], [x,y]=l.shopAt
 project('shop'+n,n,x,y-3.5,depths[n],Math.PI/2)
 project('arrival'+n,n,...l.incoming[0],depths[n],Math.PI/2)
}
project('nest',10,0,require('./floors.json')[9].center[1]-6.5,depths[10],Math.PI/2)
project('last',9,.4,-24.9,depths[9]+30,null)
project('alley',2,-16.5,-1.32,depths[2],Math.PI)
project('01-approach',2,-21.75,0,depths[2],Math.PI)
project('02-fall',2,-24.85,.55,depths[2]+21,null)
project('02b-near',2,-24.85,.55,depths[3]-2,null)
project('03-landing',3,-24.85,.55,depths[3],Math.PI/2)
}
fs.writeFileSync(dir+'poses.json',JSON.stringify(frames,null,2))
