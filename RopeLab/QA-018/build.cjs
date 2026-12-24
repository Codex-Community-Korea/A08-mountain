const fs=require('fs')
let s=fs.readFileSync('QA-018/v11.html','utf8')
function sub(a,b){if(!s.includes(a))throw Error(a);s=s.replace(a,b)}
sub('lateral:.8','escape:78,pull:125,strafe:200,response:22,bias:.35,kickScale:1,lateral:.95')
sub('</style>',`#groups{flex-wrap:wrap}#groups button{padding:7px 4px;white-space:nowrap}aside label em{display:block;font:12px/1.45 system-ui;color:#bcb9ce;margin:2px 0 12px}#slots{margin-top:10px;display:flex;gap:4px;flex-wrap:wrap}#slots button{font-size:12px;padding:6px}#saved{color:#91fce0;font-size:12px}</style>`)
sub('<button>접근</button></nav>',`<button>접근</button><button>줄다리기</button></nav><div id="tugPanel" hidden></div>`)
sub('<nav id="groups">',`<div id="slots"><button id="saveA">A 저장</button><button id="loadA">A 적용</button><button id="saveB">B 저장</button><button id="loadB">B 적용</button></div><div id="saved">슬라이더 전체를 두 세트로 비교할 수 있어요.</div><nav id="groups">`)
sub("'sliders','approach']","'sliders','approach','tugPanel']")
sub('for(const [id,title',`const hints={
 escape:'입력이 없을 때 적이 나를 끌고 달리는 속도입니다.',
 pull:'적 반대 방향으로 버티는 힘입니다. 도주 속도 이상이면 적을 멈출 수 있어요.',
 strafe:'줄과 직각으로 움직이는 최고 속도입니다. 높이면 조준 각도가 빨리 바뀝니다.',
 response:'높이면 횡이동을 시작하거나 멈출 때 밀리는 시간이 짧아집니다.',
 bias:'높이면 적이 잡히기 직전의 진행 방향을 더 유지합니다. 내 쪽으로는 달리지 않습니다.',
 kickScale:'캐치 순간 적의 진행 방향 반대로 밀리는 거리에 곱합니다. 0이면 반동이 꺼집니다.',
 lateral:'슬로우로 잃는 횡이동 속도를 복원합니다. 1이면 평소 속도입니다.',
 rear:'대시 시작 시 뒤로 펼치는 거리입니다. 고리 반경 13을 뺀 기본 길이까지 적용됩니다.',
 length:'이 거리에서 서로 멀어지면 캐치와 슬로우가 시작됩니다.',
 extra:'팽팽해진 뒤 반동과 당김으로 더 늘어날 수 있는 최대 거리입니다.',
 k:'높을수록 같은 힘으로 당겨도 줄이 덜 늘어납니다.',
 d:'높이면 캐치 후 길이 변화가 빨리 잦아듭니다.',
 rate:'캐치 직후 세계 시간 배율입니다. 1이면 정상 속도입니다.',
 time:'현실 시간 기준 슬로우 지속 시간입니다.',
 charge:'예고 후 적이 직선으로 돌진하는 속도입니다.',cap:'동시에 공격을 준비하거나 돌진할 수 있는 적 수입니다.',
 radius:'접근할 때 참고하는 플레이어 주변 16개 지점의 평균 거리입니다.',walk:'적이 돌진 전 접근하는 속도입니다.',
 showPath:'1이면 적의 접근 경로와 경유 지점을 표시합니다.',assist:'1이면 드릴 충돌 예상 지점과 반사 방향을 표시합니다.',shake:'0이면 타격과 캐치 때 카메라가 흔들리지 않습니다.',
 warn:'적이 방향을 예고한 뒤 출발하기까지의 시간입니다.',trap:'적에게 닿기 전 고리가 나를 따라오는 시간입니다.',
 turn:'대시 도중 방향을 바꿀 수 있는 최대 각속도입니다.',blend:'대시 속도가 걷기 속도로 돌아오는 시간입니다.',
 hp:'스테이지 적 체력입니다. 진행 중에는 남은 체력 비율을 유지합니다.',hit:'강화 보너스가 더해지기 전 드릴 피해입니다.',
 body:'돌진하지 않는 적과 맨몸으로 닿을 때의 기본 피해입니다.',grace:'구르기 감속 전 대기 시간입니다. 충돌 피해가 크면 길어집니다.',
 wallD:'날아간 적이 벽에 부딪힐 때 잃는 체력입니다.',bodyD:'연쇄 충돌한 두 적이 각각 받는 피해입니다.',
 launch:'드릴로 친 첫 적이 날아가는 속도입니다.',bounceK:'벽에 수직인 속도 성분에 곱합니다. 1보다 크면 더 세게 튕깁니다.',
 transfer:'다음 적에게 전달하는 속도의 비율입니다.',drag:'높이면 대기 시간이 지난 적이 더 빨리 멈춥니다.',life:'연쇄로 날아가는 적이 공격력을 유지하는 최대 시간입니다.'
}
for(const [id,title`)
sub(" ['lateral','횡이동",` ['escape','도주 속도',0,180,1,' px/s'],['pull','버티기',0,240,5,' px/s'],['strafe','횡이동 속도',60,320,5,' px/s'],['response','횡이동 반응',3,50,1,' /s'],['bias','진행 방향 유지',0,1,.05,'×'],['kickScale','캐치 반동',0,2,.05,'×'],
 ['lateral','횡이동`)
sub("const group=['charge'", "l.innerHTML+='<em>'+hints[id]+'</em>';const group=['escape','pull','strafe','response','bias','kickScale','lateral'].includes(id)?'tugPanel':['charge'")
sub('function tune(v)',`const presets={}
for(const slot of ['A','B'])for(const save of [true,false]){
 $((save?'save':'load')+slot).onclick=()=>{
  const key='ropeLab12-'+slot
  if(save)presets[slot]={...cfg}
  let local=true
  try{
   if(save)localStorage.setItem(key,JSON.stringify(cfg))
   else presets[slot]??=JSON.parse(localStorage.getItem(key))
  }catch{local=false}
  if(!presets[slot]){$('saved').textContent=slot+'에 먼저 저장하세요.';return}
  if(!save)tune(presets[slot])
  $('saved').textContent=slot+(save?' 저장됨':' 적용됨')+(local?'':' · 현재 탭에서만 유지')
 }
}
function tune(v)`)
sub('const amount=clamp(speed*.04,8,15)','rope.heading={x:e.vx/speed,y:e.vy/speed}\n  const amount=cfg.kickScale*clamp(speed*.04,8,15)')
sub(s.slice(s.indexOf(' // Slack rope'),s.indexOf(' if(r.kick?.left')),` // Separate outward flight, axial resistance and tangential steering.
 const pull=clamp((x*u+y*v)/n,0,1)*cfg.pull
 const side=(y*u-x*v)/n
 const heading=r.heading||{x:-u,y:-v}
 const drift=clamp((heading.y*u-heading.x*v)*cfg.bias,-.9,.9)
 const run=Math.max(0,cfg.escape-pull)
 const outward=run*Math.sqrt(1-drift*drift)
 e.vx=-u*outward-v*run*drift
 e.vy=-v*outward+u*run*drift
 const ex=e.x,ey=e.y
 e.x+=e.vx*dt;e.y+=e.vy*dt;wall(e)
 // A blocked component must not turn an escape into movement toward the player.
 if((e.x-ex)*u+(e.y-ey)*v>1e-8){e.x=ex;e.y=ey}
 e.vx=(e.x-ex)/dt;e.vy=(e.y-ey)/dt
 const along=e.vx*u+e.vy*v
 const load=cfg.escape+pull
 const target=r.rest+Math.min(cfg.extra,load*6/cfg.k)
 const gain=1-Math.exp(-(4+cfg.d*1.4)*dt)
 const radial=along+(target-d)*gain/dt
 r.strafe=(r.strafe||0)+(side*cfg.strafe-(r.strafe||0))*(1-Math.exp(-cfg.response*real))
 const tangent=r.strafe*(1+cfg.lateral*(real/dt-1))
 p.vx=u*radial-v*tangent;p.vy=v*radial+u*tangent
 p.x+=p.vx*dt;p.y+=p.vy*dt;wall(p)
`)
sub('  r.r=len\n }','  r.r=len\n }\n tension=Math.max(0,r.r-r.rest)*cfg.k;peak=Math.max(peak,tension)')
sub('방향키로 원하는 위치로 이동해 조준하세요.','WASD로 줄과 직각으로 움직여 조준하세요.')
sub('접근 탭에서 경로 보기','줄다리기 탭에서 도주와 횡이동을 조절하세요. 접근 탭에서 경로 보기')
fs.writeFileSync('index.html',s)
