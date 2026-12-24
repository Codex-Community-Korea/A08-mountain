const fs=require('fs')
for(const [v,file] of [['old','QA-017/v10.html'],['new','index.html']]){
const src=fs.readFileSync(file,'utf8').split('floor();reset(3)')[0]
for(const [label,script] of Object.entries({
 turn:'axis=[1,0];dash();tick(23);axis=[0,1];tick(22)',
 early:'tick(214);dash();tick(19)',
 touch:'tick(225);dash();tick(8)',
 kick:'tick(225);dash();tick(22)'
})){
fs.writeFileSync('QA-017/'+v+label+'.html',src+'floor();reset(0,true);axis=[0,0];function tick(n){for(let j=0;j<n;j++)step(1/120)}'+script+';draw();ui()</script></html>')
}
}
