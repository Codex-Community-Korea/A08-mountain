const fs=require('fs')
const stub={style:{},children:[],getContext(){return {}},append(){},querySelector(){return stub}}
for(const file of [112]){
const src=fs.readFileSync('QA-016/trial112.html','utf8').replace('length:44','length:'+file).replace('if(trail&&(trail.t','if(trail&&!trail.pending&&(trail.t').split('<script>')[1].split('floor();reset(')[0].replace('trail.pending=e','{trail.pending=e;contact=[i,dist(p,e)]}')
const rows=new Function('document','let i,contact;'+src+`
const rows=[]
for(let m of [0,1])for(let f=m?0:130;f<(m?95:230);f++){
axis=[0,0];reset(m,true);contact=null
for(i=0;i<400;i++){if(i===f)dash();step(1/120);if(hits)break}
if(contact)rows.push({m,f,d:+contact[1].toFixed(1),start:contact[0],wait:hits?i-contact[0]:null})
}return rows`)({getElementById(){return stub},createElement(){return stub}})
console.log(file,rows.length,rows.filter(r=>r.wait===0).length,rows.filter(r=>r.wait===null).length,rows.filter(r=>[68,214].includes(r.f)))
fs.writeFileSync('QA-016/verify'+file+'.json',JSON.stringify(rows))
}



