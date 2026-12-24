const fs=require('fs'),assert=require('node:assert/strict'),path=require('path')
const s=fs.readFileSync('Assets/Scenes/IncrementalDescent.unity','utf8')
const files=fs.readdirSync('Assets/Descent',{recursive:true}).map(f=>'Assets/Descent/'+f)
const meta=files.filter(f=>f.endsWith('.meta')).concat(['Assets/MolePixels.mat.meta','Assets/MoleHead.asset.meta','Assets/MoleBody.asset.meta','Assets/ArenaRect.png.meta','Assets/ArenaDisk.png.meta'])
const ids=new Set(meta.map(f=>fs.readFileSync(f,'utf8').match(/^guid: (\w+)/m)[1]))
assert.equal(meta.length,ids.size)
const refs=[...new Set([...s.matchAll(/guid: (\w{32})/g)].map(m=>m[1]).filter(x=>!x.startsWith('0000000000000000')))]
for(const id of refs)assert(ids.has(id),id)
const checks={Arena:7,Gate:16,StackWall:180,Strata:1157,Bedrock:10,Drop_:13,Landing:14,Shop:3,CaveSurface:10,Enemy:33,Guardian:1,Cache:6}
for(const [k,n] of Object.entries(checks))assert.equal(s.split('  m_Name: '+k).length-1,n,k)
for(const k of ['Edge','Ledge','Cliff','Crown'])for(let n=1;n<=10;n++){
 const guid=fs.readFileSync('Assets/Descent/Art/'+k+String(n).padStart(2,'0')+'.png.meta','utf8').match(/^guid: (\w+)/m)[1]
 assert(refs.includes(guid))
}
assert(!refs.includes(fs.readFileSync('Assets/Descent/Art/Wall.png.meta','utf8').match(/^guid: (\w+)/m)[1]))
const board=fs.readFileSync(__dirname+'/Descent.html','utf8')
assert.equal(board.split('data:image/svg+xml;base64,').length-1,2)
assert.equal(board.split('<figure>').length-1,10)
const art=files.filter(f=>f.endsWith('.png'))
for(const file of art){
 const side=fs.readFileSync(file+'.meta','utf8')
 assert(side.includes('spritePixelsToUnits: 16')&&side.includes('enableMipMap: 0')&&side.includes('filterMode: 0'))
}
const stats=require('./checks.json')
const skills=fs.readFileSync(__dirname+'/upgrades.csv','utf8').trim().split(/\r?\n/).slice(1)
assert.equal(skills.length,17)
let cost=skills.slice(0,14).reduce((a,r)=>a+Number(r.split(',')[1]),0)
const result={refs:refs.length,art:art.length,...checks,abilityCost:cost,allCost:cost+352,firstShopMax:stats.stats[2].total,fullRunMax:stats.total}
console.log(result)
fs.writeFileSync(__dirname+'/audit.json',JSON.stringify(result,null,2))
