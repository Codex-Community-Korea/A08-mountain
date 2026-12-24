const fs=require('fs'),assert=require('assert')
const stub={style:{},children:[],classList:{toggle(){}},getContext(){return {}},append(){},querySelector(){return stub}}
function test(){
 const rows=[]
 for(let i=0;i<16;i++)for(const act of ['idle','side','pull']){
  first=3;amount=1;reset(3,true)
  p.x=336;p.y=205
  let e=es[0],a=tau*i/16,u=Math.cos(a),v=Math.sin(a)
  Object.assign(e,{x:p.x+44*u,y:p.y+44*v,vx:250*u,vy:250*v})
  grab(e)
  let reverse=0,slack=0,turn=0,last=rope.a,reach=[],travel=0
  for(let j=0;j<180;j++){
   const A=rope.a,x=e.x,y=e.y
   moveTug(speed()/120,act==='side'?-Math.sin(A):act==='pull'?Math.cos(A):0,act==='side'?Math.cos(A):act==='pull'?Math.sin(A):0,1/120)
   slow+=1/120
   if((e.x-x)*Math.cos(A)+(e.y-y)*Math.sin(A)>1e-6)reverse++
   if(rope.r<43.99)slack++
   if(j<60)turn+=Math.atan2(Math.sin(rope.a-last),Math.cos(rope.a-last))
   last=rope.a
   if(j>=120)reach.push(rope.r)
   travel+=hyp(e.x-x,e.y-y)
  }
  rows.push({act,i,reverse,slack,turn:turn*180/Math.PI,travel,span:Math.max(...reach)-Math.min(...reach),end:rope.r})
 }
 return rows
}
for(let [key,file] of [['before','QA-018/v11.html'],['after','index.html']]){
 const init=fs.readFileSync(file,'utf8').split('floor();reset(3)')[0]
 const rows=new Function('document',init.split('<script>')[1]+';return ('+test.toString()+')()')({getElementById(){return stub},createElement(){return stub}})
 fs.writeFileSync('QA-018/'+key+'.json',JSON.stringify(rows,null,2))
 console.log(key,rows.filter(r=>r.reverse||r.slack).length,rows.slice(0,3))
 for(const [tag,script] of [['idle','demo=true;for(let i=0;i<360;i++)step(1/120)'],['side','demo=true;for(let i=0;i<298;i++){if(phase==="tug")axis=[-Math.sin(rope.a),Math.cos(rope.a)];step(1/120)}']]){
 fs.writeFileSync('QA-018/'+key+tag+'.html',init+'floor();reset(0,true);'+script+';draw();ui();'+(key==='after'?'$("groups").children[4].click();':'$("groups").children[2].click();')+'</script></html>')
 }
}
