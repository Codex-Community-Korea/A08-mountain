const fs=require('fs'),z=require('zlib'),crypto=require('crypto')
const out='Design/Descent/BeforeB2/',guid=k=>crypto.createHash('md5').update('DD:art:'+k).digest('hex')
const base=fs.readFileSync('Assets/Resources/MoleLoopStudy.png.meta','utf8')
const w32=v=>{let b=Buffer.alloc(4);b.writeUInt32BE(v>>>0);return b}
function chunk(k,buf){
 const b=Buffer.concat([Buffer.from(k),buf]);let v=-1
 for(let a of b){v^=a;for(let i=0;i<8;i++)v=(v>>>1)^((v&1)?0xedb88320:0)}
 return Buffer.concat([w32(buf.length),b,w32(~v)])
}
const W=1280,H=450,dir=__dirname+'/ShadeStudy/'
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
const {pix}=img('BoreStone'),hero=img('Hero').pix
const palette=['817f97','9e99ad','b8b4c4','d6ced1','efd8ce','ffe9cd']
const expanded=['72718a','8b889f','a8a5b6','d6ced1','efd8ce','ffe9cd']
const ids=Array.from({length:192*192},(_,p)=>palette.indexOf(pix.toString('hex',4*p,4*p+3)))
const tint=[81,62,73]
const B=Buffer.alloc(H*(4*W+1))
function dot(x,y,c){B.writeUInt32BE(c*256+255,y*(4*W+1)+1+x*4)}
for(let y=0;y<H;y++)for(let x=0;x<W;x++)dot(x,y,0x18151f)
for(let i=0;i<4;i++){
 const count=new Array(7).fill(0)
 for(let y=0;y<192;y++)for(let x=0;x<192;x++){
  const p=y*192+x,n=ids[p]
  if(n<0)continue
  const tone=Buffer.from(expanded[n],'hex').map(v=>Math.round(v*(n<3?1-i*.05:1)))
  count[n]++
  const rgb=Buffer.from(tone,'hex').reduce((c,a,k)=>c*256+Math.floor(a*tint[k]/255),0)
  dot(320*i+64+x,8+y,rgb)
  if(x>=58&&x<134&&y>=1&&y<47)
   for(let a=0;a<4;a++)for(let b=0;b<4;b++)dot(320*i+8+(x-58)*4+a,212+(y-1)*4+b,rgb)
 }
 for(let p=0;p<676;p++)if(hero[p*4+3])dot(i*320+147+p%26,91+Math.floor(p/26),hero.readUIntBE(p*4,3))
 const glyph={B:'11110/10001/10001/11110/10001/10001/11110',1:'00100/01100/00100/00100/00100/00100/01110',2:'11110/00001/00001/01110/10000/10000/11111',3:'11110/00001/00001/01110/00001/00001/11110'}
 const label=i?'B'+i:'B'
 Array.from(label).forEach((letter,j)=>glyph[letter].split('/').forEach((row,y)=>Array.from(row).forEach((v,x)=>{
  if(v==='1')for(let a=0;a<3;a++)for(let b=0;b<3;b++)dot(i*320+160-10*label.length+j*20+x*3+a,412+y*3+b,0xf2d6ad)
 })))

}
save('B-Darker',B)


