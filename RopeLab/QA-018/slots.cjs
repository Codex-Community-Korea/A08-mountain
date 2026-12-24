const fs=require('fs'),assert=require('node:assert/strict')
const src=fs.readFileSync('index.html','utf8').split('<script>')[1].split('floor();reset(')[0]
const mem={},els={},el=()=>({children:[],style:{},classList:{toggle(){}},getContext(){return {}},append(){},querySelector(k){return this[k]??=el()},set id(k){els[k]=this}})
new Function('document','localStorage','assert',src+`
reset(0,true)
$('saveA').onclick();tune({escape:45,strafe:250});$('saveB').onclick()
$('loadA').onclick();assert.equal(cfg.escape,78);assert.equal(cfg.strafe,200)
$('loadB').onclick();assert.equal(cfg.escape,45);assert.equal(cfg.strafe,250)
assert.ok(Object.keys(def).every(k=>hints[k]))
console.log('AB ok',Object.keys(def).length)
`)({getElementById(k){return els[k]??=el()},createElement:el},{setItem(k,v){mem[k]=v},getItem(k){return mem[k]}},assert)
