const fs=require('fs')
for(let v of ['14','15']){
 let src=fs.readFileSync(v==='14'?'QA-021/v14.html':'index.html','utf8').split('floor();reset(4)')[0]
 for(const [k,script] of Object.entries({
  hold:'$("styles").children[3].click();press();tick(64)',
  release:'$("styles").children[3].click();press();tick(64);up();tick(4)',
  flight:'first=1;amount=1;reset(3,true);p.x=160;p.y=205;Object.assign(es[0],{x:210,y:205,hp:10,max:10,wait:5});grab(es[0]);press();up();tick(34)'
 })){
  fs.writeFileSync('QA-021/v'+v+k+'.html',src+'floor();tune(def);reset(4,true);function tick(n){while(n--)step(1/120)}function press(){onkeydown({code:"KeyJ",preventDefault(){}})}function up(){onkeyup({code:"KeyJ"})}'+script+';draw();ui()</script></html>')
 }
}
