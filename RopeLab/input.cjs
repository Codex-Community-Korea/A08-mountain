const fs=require('fs'),assert=require('node:assert/strict')
const js=fs.readFileSync(__dirname+'/index.html','utf8').split('<script>')[1].split('floor();reset(')[0]
const stub={style:{},children:[],getContext(){return {}},append(){},querySelector(){return stub}}
const doc={getElementById(){return stub},createElement(){return stub}}
function verify(){
 const tick=n=>{for(let i=0;i<n;i++){readAxis();step(1/120)}}
 function key(code,down=true){(down?onkeydown:onkeyup)({code:'Key'+code,preventDefault(){}})}
 for(let [x,y,away,near,side] of [[1,0,'D','A','W'],[-1,0,'A','D','S'],[0,1,'S','W','A'],[0,-1,'W','S','D']]){
 for(let input of [away,near,side]){
 reset(0,true);let e=es[0];e.x=240;e.y=145;p.x=240+x*44;p.y=145+y*44;grab(e);slow=99
 let angle=rope.a;key(input);tick(1);if(input===side)assert.ok(Math.abs(rope.r-44)<.01);tick(input===side?29:11);key(input,false)
 if(input===away)assert.ok(rope.r>44)
 if(input===near)assert.ok(rope.r<44)
 if(input===side)assert.ok(Math.abs(rope.a-angle)>.2&&rope.r>44&&rope.r<=cfg.length+cfg.extra)
 }}
 for(let m of [0,1]){
 reset(m,true);key('K');key('K',false);assert.equal(phase,'free')
 tick(m?68:214);key('J');key('J',false);assert.equal(phase,'dash');tick(35);assert.equal(phase,'tug')
 key('J');key('J',false);assert.equal(phase,'drill');assert.equal(speed(),1)
 }
 
 reset(2,true);key('D');tick(80);assert.equal(phase,'free');assert.ok(dist(p,post)>=21);key('D',false)
 reset(2,true);key('J');tick(30);key('J',false);assert.equal(phase,'free')
 reset(2,true);key('D');key('J');tick(5);assert.equal(phase,'dash');tick(35);assert.equal(phase,'orbit');key('D',false);key('J',false);key('J');key('J',false);assert.equal(phase,'drill')
 reset(2,true);phase='drill';p.t=.43;p.vx=480;p.power=40;tick(15);assert.equal(phase,'orbit');assert.equal(p.power,0)
 let pad={axes:[1,0],buttons:Array.from({length:10},()=>({pressed:false}))}
 navigator.getGamepads=()=>[pad];reset(2,true);pad.buttons[0].pressed=true;tick(45);assert.equal(phase,'orbit')
 pad.buttons[0].pressed=false;tick(1);pad.buttons[0].pressed=true;tick(1);assert.equal(phase,'drill')

 console.log('12 movement checks + single button, post, miss, walking, drill and mock pad passed')
}
new Function('document','navigator','assert',js+';('+verify.toString()+')()')(doc,{getGamepads:()=>[]},assert)




