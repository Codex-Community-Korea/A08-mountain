// Split each floor into aligned rooms and corridor sprites, preserving every authored pixel.
const fs=require('fs'),z=require('zlib'),crypto=require('crypto'),assert=require('assert')
const out='Assets/Descent/Sections/',art='Assets/Descent/Art/'
fs.mkdirSync(out,{recursive:true})
const base=fs.readFileSync(art+'Cavern01.png.meta','utf8')
const guid=k=>crypto.createHash('md5').update('DescentSection'+k).digest('hex')
function u(n){const b=Buffer.alloc(4);b.writeUInt32BE(n>>>0);return b}
function chunk(k,data){
 const bytes=Buffer.concat([Buffer.from(k),data]);let c=-1
 for(const b of bytes){c^=b;for(let j=0;j<8;j++)c=c>>>1^((c&1)?0xedb88320:0)}
 return Buffer.concat([u(data.length),bytes,u(~c)])
}
const plan=[]
for(const l of require('./floors.json')){
 const {x,y,w,h,name}=require('../../ArtReview/Descent/maps.json')[l.n-1]
 const owner=new Uint8Array(w*h),queue=new Int32Array(w*h),parts=[]
 let end=0
 for(const [type,cx,cy,a,b,r] of l.walk){
  const room=b<.3
  if(parts.at(-1)?.room!==room)parts.push({room,count:0,left:w,right:0,top:h,bottom:0})
  parts.at(-1).count++
  const c=Math.cos(r||0),s=Math.sin(r||0),dx=b?(Math.abs(c)*a+Math.abs(s)*b)/2:a,dy=b?(Math.abs(s)*a+Math.abs(c)*b)/2:a
  const ox=w/2+(cx-x)*16,oy=h/2-(cy-y)*16
  for(let j=Math.floor(oy-dy*16);j<oy+dy*16;j++)for(let i=Math.floor(ox-dx*16);i<ox+dx*16;i++){
   const px=(i+.5-ox)/16,py=(oy-j-.5)/16
   if(b?Math.abs(px*c+py*s)>a/2||Math.abs(py*c-px*s)>b/2:px*px+py*py>a*a)continue
   const k=j*w+i
   if(!owner[k])queue[end++]=k
   if(!owner[k]||room)owner[k]=parts.length
  }
 }
 for(let t=0;t<end;t++){
  const k=queue[t]
  for(const n of [k-1,k+1,k-w,k+w])if(owner[n]===0){owner[n]=owner[k];queue[end++]=n}
 }
 const layers=[name,...['Edge','Cliff','Ledge','Crown'].map(k=>k+name.slice(-2))].map(k=>{
  const png=fs.readFileSync(art+k+'.png')
  const raw=z.inflateSync(png.subarray(41,41+png.readUInt32BE(33)))
  assert.equal(raw.length,h*(4*w+1))
  for(let j=0;j<h;j++){
   assert.equal(raw[j*(w*4+1)],0)
   for(let i=0;i<w;i++)if(raw[j*(w*4+1)+4*i+4]){
    const p=parts[owner[j*w+i]-1]
    p.left=Math.min(p.left,i);p.right=Math.max(p.right,i);p.top=Math.min(p.top,j);p.bottom=Math.max(p.bottom,j)
   }
  }
  return raw
 })
 parts.forEach((p,i)=>{
  const W=p.right-p.left+1,H=p.bottom-p.top+1
  p.x=x+(p.left+p.right+1-w)/32;p.y=y-(p.top+p.bottom+1-h)/32
  p.key='B'+String(l.n).padStart(2,'0')+'_'+i+'_'
  layers.forEach((raw,n)=>{
   const data=Buffer.alloc((W*4+1)*H),id=p.key+n
   for(let j=0;j<H;j++)for(let k=0;k<W;k++){
    const a=k+p.left,b=j+p.top
    if(owner[b*w+a]===i+1)data.writeUInt32BE(raw.readUInt32BE((4*w+1)*b+1+4*a),(4*W+1)*j+1+4*k)
   }
   fs.writeFileSync(out+id+'.png',Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([u(W),u(H),Buffer.from([8,6,0,0,0])])),chunk('IDAT',z.deflateSync(data)),chunk('IEND',Buffer.alloc(0))]))
   fs.writeFileSync(out+id+'.png.meta',base.replace(/^guid: .*/m,'guid: '+guid(id)).replace(/spriteID: .*/,'spriteID: '+guid('sprite'+id)))
  })
  plan.push({...p,floor:p.key.slice(0,3)})
 })
}
fs.writeFileSync('Design/Descent/sections.json',JSON.stringify({parts:plan},null,2))
console.log(plan.length)
