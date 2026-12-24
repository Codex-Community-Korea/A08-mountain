const fs=require('fs'),z=require('zlib'),crypto=require('crypto')
const out='Assets/Descent/Art/',guid=k=>crypto.createHash('md5').update('DD:art:'+k).digest('hex')
const base=fs.readFileSync('Assets/Resources/MoleLoopStudy.png.meta','utf8')
const w32=v=>{let b=Buffer.alloc(4);b.writeUInt32BE(v>>>0);return b}
function chunk(k,buf){
 const b=Buffer.concat([Buffer.from(k),buf]);let v=-1
 for(let a of b){v^=a;for(let i=0;i<8;i++)v=(v>>>1)^((v&1)?0xedb88320:0)}
 return Buffer.concat([w32(buf.length),b,w32(~v)])
}
const colors={a:'451934',b:'712839',c:'a7402a',d:'dc6537',e:'ff975b',f:'ffd598',g:'ffc923',h:'e78c10',i:'b55409',j:'fff097',k:'232044',l:'323970',m:'535995',n:'889ada',o:'d1e0ee',p:'3c2949',q:'76406a',r:'ad5481',s:'ff8192',t:'413344',u:'407473',v:'5aa78d',w:'a9e5ad',x:'271933',y:'8e543b',z:'d28d58'}
let W,H,B;const start=(w,h)=>{W=w;H=h;B=Buffer.alloc((w*4+1)*h)}
function put(x,y,c){
 x=Math.round(x);y=Math.round(y);if(x<0||y<0||x>=W||y>=H)return
 const p=y*(1+4*W)+1+x*4
 B.writeUInt32BE(c?parseInt((colors[c]||c)+'ff',16):0,p)
}
function save(k){
 if(process.argv.includes('--bore-only')&&!k.startsWith('BoreStone'))return
 fs.writeFileSync(out+k+'.png',Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([w32(W),w32(H),Buffer.from([8,6,0,0,0])])),chunk('IDAT',z.deflateSync(B)),chunk('IEND',Buffer.alloc(0))]))
 fs.writeFileSync(out+k+'.png.meta',base.replace(/^guid:.*/m,'guid: '+guid(k)).replace('spritePixelsToUnits: 24','spritePixelsToUnits: 16').replace(/spriteID: .*/,'spriteID: '+guid('spr'+k)).replace('isReadable: 0','isReadable: '+Number(['Floor','Wall'].includes(k))))
}
function box(x,y,w,h,c){for(let j=0;j<h;j++)for(let i=0;i<w;i++)put(x+i,y+j,c)}
function oval(x,y,w,h,c){
 for(let j=0;j<h;j++)for(let i=0;i<w;i++)if(((i+.5)/w*2-1)**2+((j+.5)/h*2-1)**2<=1)put(x+i,y+j,c)
}
function path(x,y,str){str.split('/').forEach((s,j)=>[...s].forEach((c,i)=>{if(c!=='.')put(x+i,y+j,c)}))}
function claw(x,y,flip,c='d'){
 for(let i=0;i<5;i++){box(x+flip*i,y+Math.floor(i*.6),2,3,c);box(x+4*flip,y+3,2,3,'b')}
}
function eyes(x,y){box(x,y,3,4,'x');box(x+1,y,2,1,'j');put(x+2,y+1,'g')}
start(26,26)
oval(3,19,8,5,'b');oval(16,20,7,4,'a')
oval(3,8,20,14,'b');oval(3,5,20,14,'c');oval(4,4,18,11,'d')
oval(6,4,12,7,'e');box(7,6,5,2,'f')
path(2,0,'...ff..............f/...gf.............gf/..gg..............gg/..gh.............hgh/..ihh...........hhi/..cihh.........hhic')
oval(5,11,16,10,'a');oval(6,11,15,8,'b')
eyes(7,12);eyes(16,12);path(10,17,'ef...ef/.f...f./.f..ff')
claw(4,13,-1);claw(20,13,1);save('Burrower')
start(26,24)
oval(1,1,9,13,'l');oval(1,1,7,11,'m');oval(3,2,4,7,'n')
oval(15,0,10,15,'m');oval(16,0,9,10,'n');oval(17,1,5,5,'o')
oval(3,8,20,14,'p');oval(4,7,19,11,'q');oval(5,6,16,9,'r')
path(8,4,'..ss...ss/.ss......s/ss.......s')
box(6,12,14,5,'a');eyes(7,12);eyes(16,12)
path(7,17,'..ggghhhggg./...hhhihhi../....bbaab.../.....eh...../.....g....../.....j......')
save('Wasp')
start(42,38)
for(let i=0;i<3;i++){claw(5,14+i*6,-1,'i');claw(35,14+i*6,1,'i')}
oval(4,6,34,28,'a');oval(5,5,32,24,'b')
oval(5,5,15,19,'c');oval(22,5,15,19,'c')
oval(6,5,12,14,'d');oval(24,5,12,14,'d')
oval(7,6,8,6,'e');oval(26,6,7,5,'e')
for(let i=0;i<12;i++){box(19-Math.floor(i/4),i,4+2*Math.floor(i/4),1,'h');box(20,i,2,1,'g')}
box(16,0,4,3,'j');box(22,0,4,3,'g')
oval(8,15,26,16,'p');oval(10,15,22,12,'q')
path(11,19,'ggg..............ggg/.jjjgg........ggjji./..jjjgh......hgjjj../...hhh........hhh')
for(let i=0;i<7;i++){let k=Math.floor(i*i/10);box(8+k,24+i,5,3,'z');box(29-k,24+i,5,3,'f')}
box(14,32,3,2,'j');box(25,32,3,2,'j');save('Guardian')
start(28,30)
oval(4,24,9,5,'b');oval(16,24,8,5,'a')
oval(1,9,12,17,'y');box(2,12,6,8,'z');box(2,14,6,2,'i')
oval(6,11,19,16,'u');box(9,17,14,7,'v');box(12,20,7,6,'u')
oval(5,4,20,14,'b');oval(7,5,18,11,'c');oval(16,10,12,6,'e')
box(25,10,3,3,'s');box(15,9,2,3,'x');box(15,9,1,1,'f')
oval(5,0,18,9,'u');oval(6,0,15,6,'v');box(10,1,6,2,'w');box(4,6,21,2,'u')
box(18,4,5,4,'g');box(19,4,3,2,'j')
path(8,14,'..zzzzzee../.zzhghhhhhh/..ddiiihhh./..hh..ee.../..ii.......')
oval(5,17,7,6,'c');oval(6,17,5,4,'e');oval(20,18,7,5,'e')
save('Trader')
start(18,18)
oval(0,0,18,18,'i');oval(0,0,18,16,'h');oval(1,0,16,14,'g')
oval(4,3,10,11,'i');oval(5,4,8,9,null)
path(1,1,'....jjjj/..jjj/.jj/jj')
box(13,10,4,3,'h');box(7,14,5,4,'l');box(7,14,4,2,'n');save('Hook')
start(8,5);path(0,0,'hhffhhff/hggghggg/ggghgggh/hhii hhii/ibiiibii'.replace(' ',''));save('Cord')
start(22,12);box(0,3,7,6,'l');box(1,3,4,2,'n');box(5,0,4,12,'h');box(6,1,2,5,'g')
for(let i=0;i<13;i++){let a=Math.floor(i*.38);box(9+i,1+a,1,10-2*a,'l');box(9+i,1+a,1,Math.max(1,6-a),'m');box(9+i,1+a,1,2,'n');put(9+i,1+a,'o')}
for(let i=0;i<3;i++)for(let j=0;j<8-2*i;j++)put(10+i*4+(j>>1),2+i+j,'k')
save('Drill')
start(30,9);box(0,3,26,4,'y');box(1,2,25,3,'z');box(3,2,8,1,'f')
box(20,0,9,9,'y');box(21,0,9,7,'z');box(22,1,6,1,'f')
for(const x of [3,6,19,23]){box(x,1,2,7,'l');box(x,1,2,2,'n')}save('Rod')
start(16,18);oval(1,4,14,14,'q');oval(1,4,14,11,'r');oval(2,5,11,8,'s')
box(5,2,6,5,'n');box(4,0,8,3,'y');box(4,0,7,1,'f')
box(7,7,2,7,'j');box(5,9,6,2,'j');box(3,7,2,2,'o');save('Tonic')
start(18,16);oval(0,7,18,9,'i');oval(0,5,17,9,'h')
path(1,0,'.......jj/......jjgg...f/..f..jgggh..gg/.jgg.jgggh.ggh/jggg.jggghgggh/jgghh.gghhgggh/ggghh.gghhgggh/.ghhh.ghhhghh/.hhhhhihhhhh')
save('Ore')
let seed=77
function rnd(n){seed=seed*16807%2147483647;return Math.floor(seed/2147483647*n)}
start(64,64);box(0,0,64,64,'413440')
for(let i=0;i<29;i++){
 const x=rnd(60),y=rnd(61)
 oval(x,y,4+rnd(16),3+rnd(8),['453741','3c303d','463841'][rnd(3)])
 if(i%3===0){box(x,y,3+rnd(4),1,'54414a');put(x-1,y+1,'352d3a')}
}
save('Floor');const soil=B
start(64,32);box(0,0,64,32,'2a2232')
for(let j=0;j<3;j++){
 let x=j===1?-9:-1
 while(x<64){
  let w=12+rnd(13),y=j*10+rnd(3)
  oval(x,y,w,12,'342735');box(x+2,y+3,w-3,6,'3c2c39')
  box(x+3,y+2,w-5,4,'513744');box(x+4,y+1,w-8,2,'60404a')
  box(x+4,y+1,3,1,'815450');put(x+2,y+6,'654048')
  x+=w-1
 }
}
save('Wall')
// Freestanding stones, with a broad broken top plane and a darker foot.
// Each pattern is a complete 1:1 sprite with transparent corners.
const masonry={}
const faces={a:'302638',b:'44303f',c:'553947',d:'674551',e:'785356',f:'916057'}
function stoneProp(id,rows){
 const lines=rows.split('/'),w=Math.max(...lines.map(t=>t.length))
 start(w,lines.length)
 lines.forEach((line,y)=>[...line].forEach((c,x)=>{if(faces[c])put(x,y,faces[c])}))
 save(id)
 masonry[id]={w,h:H,pixels:B}
}
stoneProp('ShelfLong','.....eeeeee..dddd/..deeefeeeeeddddddd/.deeeeeeeeeddddddcec/dddddeeeeeedddccceee/ddddddddddcccceeeeed/ddddddddcccccdddddcc/.ccccccbbcccccccccc/.cccccccbcccccbbbbb/..bbccccbbbbbbaaa/....bbbbbbbaaa')
stoneProp('ShelfSplit','...ffffee...../..eeeeeeee.ddd/.eeeeedddddeeee/deeedddccddeeeee/dddddcccbcddeedd/.ddccccbbccdddc/.cccccbbbcccccc/..ccbbbabbcccb/..bbbbbaabbbb/...baa...bb')
stoneProp('ShelfBend','.....eeee/....eeffee/...eeeeeed/..deeeeddd/.deeeddddd/ddddddddcc/dddddccccc/.dddccccccb/.cccccbbcbb/..ccbbbbb/...bbbb/....ab')
stoneProp('ShelfCorner','....eee/..deeefee/.deeeeeedd/.dddeeeeddd/dddccdddddd/dddcccddccc/.dccccccccc/.cccbccccbb/..bbbbbbb/...abbbb')
stoneProp('ShelfChip','..eeee/.defeee/dddddcc/.ddcccc/..ccbb/...bb')
start(64,32)
for(let y=0;y<32;y++)for(let x=0;x<64;x++){
 const band=Math.floor(x/8),t=x%8
 if(y<3+band%2||y>28-band%3)continue
 put(x,y,(t===0?'352638':t<=2?'97604f':y<9?'815143':'593749'))
 if(y===10||y===23)put(x,y,'372539')
}
save('Barricade')
start(32,32)
oval(0,1,32,31,'261e30');oval(1,0,30,27,'442e3f')
oval(3,1,26,19,'654550');oval(5,1,21,13,'805653')
box(9,2,10,3,'996a56');box(5,6,5,2,'a2735d');box(18,18,9,2,'573544')
save('Rock')
// Wrap a continuous field of chipped stone faces around the aperture.
// Their edges cross the slice boundaries, so no slice has an outline.
const facets=[
 '....eeeffe.../..deeeeeeddd../.ddeeeedddddcc/dddddddddccccc/ddddddcccccccb/.cccccbbbcccb/..bbccbb..bb',
 '......eeeeee/....eefeedddd/...eeeeedddddc/..ddddddcccccc/.dddddcccccbb/ddddccccbbb./.cccccbb.../..bbbbb',
 '...eee.../..eeeeee./.ddeeeddde/ddddddddee/ddddccdddd/cccbbccccc/.cbb..cccb/.......bb',
 '....eeeedd...../..deeeddddddd../.dddddddddccddd/ccddddccccccccc/.cccccbbaacccb/..bbb....bbc',
 '...dddeee.../.dddddeffeed/dddccddeeeee/ccccccdddddd/.bbcbbcddccc/.....bbcccb/.......bb'
].map(p=>p.split('/'))
// Approved B2: dark three swatches of B at 90%, highlights unchanged.
const tones={a:'67667c',b:'7d7a8f',c:'9795a4',d:'d6ced1',e:'efd8ce',f:'ffe9cd'}
const width=288,period=32*6,rock=new Array(width*period).fill(tones.c)
let randState=920
function stoneRandom(n){randState=randState*16807%2147483647;return randState%n}
for(let band=0;band<16;band++){
 const offset=stoneRandom(width)
 for(let start=0;start<width;){
  const shape=facets[stoneRandom(facets.length)],flip=stoneRandom(2)
  const w=14+stoneRandom(14),h=10+stoneRandom(10),y0=band*12+stoneRandom(6)
  for(let j=0;j<h;j++)for(let i=0;i<w;i++){
   const line=shape[Math.floor(j*shape.length/h)]
   const col=tones[line[Math.floor((flip?w-1-i:i)*15/w)]]
   if(col)rock[(offset+start+i)%width+((y0+j)%period)*width]=col
  }
  start+=w-7
 }
}
for(const big of [false,true])for(let slice=0;slice<32;slice++){
 start(big?288:192,big?288:192)
 const phase=slice*Math.PI/16
 for(let y=0;y<H;y++)for(let x=0;x<W;x++){
  const dx=x-W/2+.5,dy=y-H/2+.5,r=Math.hypot(dx,dy)
  const a=Math.atan2(dy,dx)
  const seam=2.05*Math.sin(5*a+.36*Math.sin(phase)) + 1.55*Math.cos(9*a+.48*Math.cos(phase)) + .85*Math.sin(14*a-phase)
  const lip=(big?88.8:44.8)+seam
  if(r<lip||r>W/2-1)continue
  const u=Math.floor((a+Math.PI)*width/(2*Math.PI))%width
  const v=(period+slice*6-Math.floor(r-(big?89:45))+Math.round(2*Math.sin(3*a)))%period
  put(x,y,rock[u+v*width])
 }
 save((big?'DeepStone':'BoreStone')+(slice||''))
}
if(process.argv.includes('--bore-only'))return
// Solid unexcavated rock blocks sightlines outside the cave, including at oblique angles.
for(let count=0;count<=2;count++){
 start(400,400)
 box(0,0,W,H,'100e18')
 if(count)oval(290,188,24,24,null)
 if(count===2)oval(86,188,24,24,null)
 save('Bedrock'+count)
 start(480,480);box(0,0,W,H,'100e18');if(count)oval(370,217,46,46,null);if(count===2)oval(64,217,46,46,null);save('DeepBacking'+count)
}
// Same pixel pitch for room edges, directional wall strata and all actors.
function bake(l){
 const field=new Set()
 const pitch=16, stride=32768
 let left=1e6,right=-1e6,bottom=1e6,top=-1e6
 for(const [type,cx,cy,w,h,a] of l.walk){
  const ax=Math.cos(a||0),ay=Math.sin(a||0)
  const dx=h?(Math.abs(ax)*w+Math.abs(ay)*h)/2:w,dy=h?(Math.abs(ay)*w+Math.abs(ax)*h)/2:w
  for(let i=Math.floor((cx-dx)*pitch);i<=Math.ceil((cx+dx)*pitch);i++)
  for(let j=Math.floor((cy-dy)*pitch);j<=Math.ceil((cy+dy)*pitch);j++){
   let x=(i+.5)/pitch-cx,y=(j+.5)/pitch-cy
   if(type==='circle'?x*x+y*y<=w*w:Math.abs(x*ax+y*ay)<=w/2&&Math.abs(y*ax-x*ay)<=h/2){
    field.add(i+j*stride)
    left=Math.min(i,left);right=Math.max(i,right);bottom=Math.min(j,bottom);top=Math.max(j,top)
   }
  }
 }
 left-=25;right+=25;top+=25;bottom-=25
 start(right-left+1,top-bottom+1)
 const dist=new Int16Array(W*H).fill(300)
 const inside=(i,j)=>field.has(i+j*stride)
 for(let i=left;i<=right;i++)for(let j=bottom;j<=top;j++){
  let k=i-left+(top-j)*W
  if(inside(i,j))dist[k]=0
  
 }
 for(let d=1;d<=8;d++)for(let k=W+1;k<dist.length-W-1;k++)
  if(dist[k]>d&&Math.min(dist[k-1],dist[k+1],dist[k-W],dist[k+W])<d)dist[k]=d
 for(let i=left;i<=right;i++)for(let j=bottom;j<=top;j++){
  const x=i-left,y=top-j,k=x+y*W
  if(dist[k]>8)continue
  let floor=dist[k]===0
  const radial=points=>Math.min(...points.map(([a,b])=>Math.hypot(i+.5-a*16,j+.5-b*16)))
  const hole=radial(l.outgoing)
  if(hole<(l.bore||2.75)*16)continue
  const ledge=radial(l.incoming)

  if(!floor){put(x,y,'2f2334');continue}
  let c=soil.readUInt32BE(1+((x+l.n*7)%64)*4+(y%64)*257)
  let shade=floor?(!inside(i,j+4)?.76:!inside(i,j+8)?.89:1):dist[k]>6?.62:1
  if(ledge<60)shade*=1+.09*(1-ledge/60)
  let shift=l.n%3
  let rgb=[(c>>>24)+(shift===2?3:0),(c>>>16&255)+(shift===1?3:0),(c>>>8&255)+(shift===0?6:0)]
  put(x,y,rgb.map(n=>Math.floor(n*shade).toString(16).padStart(2,'0')).join(''))
 }
 const name='Cavern'+String(l.bore&&l.n>10?l.n+2:l.n).padStart(2,'0')
 save(name)
 start(W,H)
 const anchors=[],used=new Uint8Array(W*H)
 const at=(x,y)=>dist[x+y*W]===0?1:0
 for(let y=9;y<H-9;y++)for(let x=9;x<W-9;x++){
  const d=dist[x+y*W]
  if(d<1||d>8)continue
  put(x,y,d<4?'382839':'432f3e')
  if(d!==5||used[x+y*W])continue
  let nx=0,ny=0
  for(let k=-6;k<=6;k++){
   nx+=at(x+6,y+k)-at(x-6,y+k)
   ny+=at(x+k,y+6)-at(x+k,y-6)
  }
  const diagonal=Math.min(Math.abs(nx),Math.abs(ny))>3
  const id=diagonal?(rnd(3)?'ShelfBend':'ShelfCorner'):(rnd(3)?'ShelfLong':'ShelfSplit')
  const r=diagonal?8:11
  for(let j=-r;j<=r;j++)for(let i=-r;i<=r;i++)if(i*i+j*j<r*r)used[x+i+(y+j)*W]=1
  anchors.push({x,y,id,vertical:Math.abs(nx)>Math.abs(ny),flip:nx*ny<0})
 }
 const baseWall=Buffer.from(B)
 const stamp=({x,y,id,vertical,flip},face=false)=>{

  const {w,h,pixels}=masonry[id]
  for(let j=0;j<h;j++)for(let i=0;i<w;i++){
   const c=pixels.readUInt32BE(1+4*i+j*(w*4+1));if(!c)continue
   let a=i-(w>>1),b=j-(h>>1)
   if(id==='ShelfBend'){if(flip)a=-a}
   else if(vertical)[a,b]=[-b,a]
   const pixel=face? (c>>>24>113?0x60404bff:c>>>24>85?0x563945ff:c>>>24>60?0x4d3442ff:0x422f3fff) : c
   B.writeUInt32BE(pixel,1+(x+a)*4+(y+b)*(W*4+1))
  }
 }
 for(const [i,label] of ['Edge','Cliff','Ledge'].entries()){
  B=Buffer.from(baseWall)
  anchors.forEach((p,j)=>{
   const along=[0,5,-3][i]+(j*7+i*3)%5-2
   const id=p.id==='ShelfBend'||p.id==='ShelfCorner'?((j+i)%2?'ShelfBend':'ShelfCorner'):((j+i)%3?'ShelfLong':'ShelfSplit')
   stamp({...p,id,x:p.x+(p.vertical?0:along),y:p.y+(p.vertical?along:0)},true)
  })
  save(label+name.slice(-2))
 }
 B=Buffer.from(baseWall)
 for(const p of anchors)stamp(p)
 for(const p of anchors)if(!rnd(4))stamp({...p,id:'ShelfChip',x:p.x+rnd(5)-2,y:p.y-2})
 save('Crown'+name.slice(-2))
 return {name,x:(left+right+1)/32,y:(bottom+top+1)/32,w:W,h:H}
}
const maps=require('../../Design/Descent/floors.json').map(bake)
fs.writeFileSync('ArtReview/Descent/maps.json',JSON.stringify(maps,null,2))


// The surface and practice mine share the dungeon's 16 px grid.
const rooms=[
 {n:11,walk:[['box',-30.5,-4,19,19,0]],incoming:[],outgoing:[[-35.5,0],[-25.5,0]]},
 {n:12,walk:[['box',-35.5,0,12,14,0]],incoming:[[-35.5,0]],outgoing:[]}
]
fs.writeFileSync('ArtReview/Descent/camp.json',JSON.stringify(rooms.map(bake)))
start(192,192);box(0,0,W,H,'100e18');for(const x of [76,116])oval(x-12,84,24,24,null);save('CampBacking')
start(42,30)
for(const x of [3,32]){box(x,13,6,16,'462736');box(x,15,3,12,'90543c')}
box(4,19,33,4,'61353a');box(0,8,42,9,'6b3438');box(0,8,42,5,'c37a45');box(2,8,32,2,'eaaa58')
for(const x of [4,31]){box(x,12,5,6,'39405c');box(x+1,13,3,2,'8991a6')}
box(7,5,11,4,'39405c');box(9,3,7,3,'718299');box(21,6,13,3,'6d4137')
box(26,1,6,6,'8791a5');box(26,1,6,2,'c7d1be');save('Bench')
start(26,24);box(11,8,4,16,'63393a');box(2,3,22,13,'64373a');box(1,2,24,6,'94553c');box(2,2,19,2,'b87445');box(2,10,22,4,'814539');save('Board')
for(const [name,pal] of [['Shard',['174855','278c83','6de5c3','cdf5dc']],['Jewel',['522e72','9857bc','d38afe','ffe4ff']]]){
 start(18,18)
 for(let y=1;y<17;y++){
  const half=Math.min(8,3+y,17-y)
  for(let x=9-half;x<9+half;x++)put(x,y,pal[y<5?2:x<7?(y<10?2:1):x>11?0:1])
 }
 box(5,3,5,2,pal[3]);box(5,5,2,3,pal[3]);save(name)
}
