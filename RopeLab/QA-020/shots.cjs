const fs=require('fs')
const src=fs.readFileSync('index.html','utf8').split('floor();reset(4)')[0]
for(const [key,script] of Object.entries({
 link:'dash();tick(37)',taut:'dash();tick(55)',hold:'checks.hold.click();dash();tick(50);axis=[-1,0];tick(1)',
 bank:'checks.bank.click();axis=[-1,0];dash();tick(36)'
})){
 fs.writeFileSync('QA-020/'+key+'.html',src+'floor();reset(4);$("styles").children[3].click();function tick(n){while(n--)step(1/120)}'+script+';draw();ui()</script></html>')
}
