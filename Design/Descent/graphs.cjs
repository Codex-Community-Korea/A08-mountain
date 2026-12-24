const fs=require('fs')
const levels=require('./floors.json'),qa=require('./checks.json')
const colors={a:'#ffc56e',b:'#91e1cd',c:'#d592ad',d:'#b1aee2',text:'#f5e9d7',sub:'#c7b7c9'}
let parts=[]
const txt=(x,y,s,col=colors.text,size=16,anchor='middle')=>parts.push('<text x="'+x+'" y="'+y+'" fill="'+col+'" font-family="Malgun Gothic,sans-serif" text-anchor="'+anchor+'" font-size="'+size+'">'+s+'</text>')
const box=(x,y,w,h,col='#332b3b',stroke='none')=>parts.push('<rect x="'+x+'" y="'+y+'" width="'+w+'" height="'+h+'" rx="8" fill="'+col+'" stroke="'+stroke+'"/>')
const edge=(x,y,u,v,c)=>parts.push('<path d="M'+x+','+y+' L'+u+','+v+'" stroke="'+c+'" stroke-width="2" fill="none"/>')
const dot=(x,y,c,r=5)=>parts.push('<circle cx="'+x+'" cy="'+y+'" r="'+r+'" fill="'+c+'"/>')
function write(file,w,h){
 fs.writeFileSync(__dirname+'/'+file+'.svg','<svg xmlns="http://www.w3.org/2000/svg" width="'+w+'" height="'+h+'" viewBox="0 0 '+w+' '+h+'">'+parts.join('')+'</svg>')
 parts=[]
}
box(0,0,1080,1020,'#211c29')
txt(34,42,'수직 경로    /    13개 갱도',colors.a,22,'start')
txt(1044,42,'● 하강     ○ 착지     ─ 같은 층에서 이동',colors.sub,15,'end')
for(const [i,l] of levels.entries()){
 const y=98+95*i, col=l.shop?colors.b:colors.text,hub=510
 txt(34,y+6,'B'+l.n+'   '+l.name,col,17,'start')
 txt(1046,y+6,l.shop?'상점 · 휴식':l.count===0?'광맥 탐색':l.count+'마리',col,16,'end')
 const out=l.outgoing.length>1?[335,685]:[hub]
 const a=l.incoming.length>1?[335,685]:[hub]
 for(const x of a){
  edge(x,y-22,hub,y,colors.sub);dot(x,y-22,colors.b,7);dot(x,y-22,'#211c29',4)
 }
 for(let j=0;j<l.outgoing.length;j++){
  const x=out[j],key=l.routes[j],c=key==='plain'?colors.d:key==='calm'?colors.b:colors.a
  edge(hub,y,x,y+21,colors.sub);dot(x,y+21,c,7)
  edge(x,y+21,x,y+66,c)
  edge(x-5,y+57,x,y+66,c);edge(x+5,y+57,x,y+66,c)
  txt(x+13,y+48,{calm:'완만',rough:'균열',deep:'심층',plain:'일반'}[key]+'  '+qa.stats[i].seconds.toFixed(2)+'s',c,14,'start')
 }
 box(hub-62,y-15,124,30,l.shop?'#27554e':'#523947')
 if(l.shopKind==='branch'){
  edge(hub+62,y,hub+166,y,colors.b)
  box(hub+166,y-13,110,26,'#27554e')
  txt(hub+221,y+5,l.n===7?'남쪽 상점':'북쪽 상점',colors.b,14)
 }
 txt(hub,y+5,l.shop?(l.shopKind==='single'?'단독 상점':'갈림길'):l.n===10?'수문장':l.incoming.length>1?'복도 합류':l.outgoing.length>1?'갈림길':'중심 방',colors.text,14)
}
write('Routes',1080,1020)
box(0,0,1080,552,'#211c29')
txt(36,45,'성장 경로    /    노드당 구입 비용',colors.a,22,'start')
txt(1040,45,'도구는 상점 구입 · 능력은 성장 메뉴에서 해금',colors.sub,15,'end')
function node(x,y,name,price,color){
 box(x-83,y-21,166,42,'#32283a',color)
 txt(x,y+6,name+'  '+price,color,16)
}
const lines=[[128,106,374,106],[374,106,612,106],[374,106,612,163],[374,106,612,220],[374,106,864,106],[374,106,864,278],[128,333,864,278],[128,333,374,333],[374,333,612,333],[128,333,374,390],[128,473,374,473],[128,473,374,525]]
for(const [x,y,u,v] of lines){
 if(u===864&&v===106){edge(x,y,x,73,colors.a);edge(x,73,u,73,colors.a);edge(u,73,u,v,colors.a)}else if(v===278){
  let xx=x===128?242:484
  edge(x,y,xx,y,colors.c);edge(xx,y,xx,v,colors.c);edge(xx,v,u,v,colors.c)
 }else edge(x,y,u,v,colors.sub)
}
for(const [x,y,n,c] of [[128,106,'드릴','시작'],[374,106,'돌진',12],[612,106,'선회',14],[612,163,'벽 반사',16],[612,220,'홀드',20],[864,106,'재돌진',18]])node(x,y,n,c,colors.a)
node(864,278,'명중 로프',22,colors.c)
for(const [x,y,n,c] of [[128,333,'로프',18],[374,333,'로프 돌진',12],[612,333,'집중',12],[374,390,'회피 캐치',16]])node(x,y,n,c,colors.b)
node(128,473,'막대',16,colors.d);node(374,473,'회전',12,colors.d);node(374,525,'강타',14,colors.d)
txt(615,456,'공용 강화     /    각 8단계',colors.sub,16,'start')
txt(615,490,'공격력 +2       체력 +4',colors.text,17,'start')
txt(615,522,'8 → 12 → 16 → 20 → 24 → 28 → 32 → 36 G',colors.a,15,'start')
write('Tree',1080,552)

