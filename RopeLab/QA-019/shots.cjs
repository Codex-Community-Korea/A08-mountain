const fs=require('fs')
const src=fs.readFileSync('index.html','utf8').split('floor();reset(4)')[0]
for(const [name,act] of Object.entries({
 catch:'$("styles").children[0].click();while(!es[0].direct||dist(p,es[0])>29)tick(1);axis=[0,-1];dash();tick(24)',
 bounce:'dash();tick(53)',
 hold:'$("styles").children[2].click();dash();tick(48);axis=[.8,-.6];tick(1)',
 chain:'$("styles").children[2].click();dash();tick(48);axis=[-1,0];dash();tick(12);axis=[1,0];dash();tick(16)'
}))fs.writeFileSync('QA-019/'+name+'.html',src+'floor();reset(4);let total=0;function tick(n){while(n--&&total++<600)step(1/120);if(total>=600)throw Error("timeout")}'+act+';draw();ui()</script></html>')
