const fs=require('fs'),assert=require('node:assert/strict')
const harness=fs.readFileSync('QA-020/test.cjs','utf8').split('function test(){')[0].split('const src=')[1]
new Function('fs','assert','const src='+harness+`
const load=(test)=>new Function('document','localStorage','assert',src.split('<script>')[1]+';reset(4);'+test)(doc,{getItem(k){return mem[k]},setItem(k,v){mem[k]=v}},assert)
mem['ropeLab12-A']=JSON.stringify({charge:420,length:53})
load('assert.equal(cfg.length,53);assert.equal(cfg.charge,420);assert.ok(mix.knock)')
mem['ropeLab12-B']=JSON.stringify({values:{length:66},mix:{hold:true}})
load('assert.equal(cfg.length,53);$("slots").children.at(-1).onclick();assert.equal(cfg.length,66);assert.ok(!mix.hold);$("charge").value=455;$("charge").oninput()')
load('assert.equal(cfg.length,66);assert.equal(cfg.charge,455);assert.ok(!mix.hold);assert.equal(cfg.extra,32)')
console.log('restore ok')
`)(fs,assert)

