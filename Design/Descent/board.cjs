const fs=require('fs')
const levels=require('./floors.json'),qa=require('./checks.json'),maps=require('../../ArtReview/Descent/maps.json')
const image=p=>'data:image/png;base64,'+fs.readFileSync(p).toString('base64')
const art=k=>image('Assets/Descent/Art/'+k+'.png')
const keys={plain:'일반',calm:'완만',rough:'균열',deep:'심층'}
const round=v=>+v.toFixed(2)
const csv=['층,이름,깊이,다음층까지 초,기본 적 수,상점,일반 HP,광맥,최대 획득 G,최대 누적 G,출구 수']
const routes=['출발,도착,종류,공유 X,공유 Y,시작 Z,착지 Z,거리,낙석 수']
const amounts=levels.map((l,i)=>{
 const result=qa.stats[i]
 const row=[l.n,l.name,l.depth,result.seconds||'—',l.count,l.shop?'O':'—',l.count?14+4*i:'—',l.cache?'8 G':'—',result.gold,result.total,l.outgoing.length]
 csv.push(row.join(','))
 l.outgoing.forEach(([x,y],j)=>routes.push([l.n,l.n+1,keys[l.routes[j]],x,y,l.depth,levels[i+1].depth,levels[i+1].depth-l.depth,{plain:0,calm:1,rough:2,deep:2}[l.routes[j]]].join(',')))
 return row
})
const skills=[...fs.readFileSync('Assets/Descent/DescentGrowth.cs','utf8').matchAll(/new\("([^"]+)","([^"]+)",(\d+)(?:,(\w+))?(?:,(\w+))?\)/g)]
const ids='Drill Rope Rod Drive Steer Bank Hold Redirect Counter Focus Dodge Link Spin Smash Strength Heart Tonic'.split(' ')
const labels=Object.fromEntries(ids.map((key,i)=>[key,skills[i][1]]))
const tree=skills.map(([,name,effect,price,from,other])=>[name,price,[labels[from],labels[other]].filter(Boolean).join(' + ')||(['막대','로프','회복약'].includes(name)?'중간 상점':'시작'),effect])
const physics=[
 ['기본 체력 / 이동','32 / 6.5 u/s','피격 무적 0.65초'],
 ['짧은 드릴','10 · 1.85 u · 0.29초','정면 약 113°'],
 ['돌진','18 · 21.82 u/s · 0.29초','최장 약 6.33 u · 재사용 0.36초'],
 ['로프','8 · 3.45 u · 0.38초','정면 약 76°에서 가장 가까운 적'],
 ['장력','2 u + 여유 1.45 u','적 도주 3.55 · 버티기 5.68 · 횡이동 9.1 u/s'],
 ['막대','13 · 2.45 u · 0.47초','약 174° · 회전 해금 시 360°'],
 ['충돌','벽 12 · 적끼리 각 14','발사 20.23 u/s · 전달 1.06배 · 상한 28'],
 ['일반 적','HP 14 + 4 × (층 − 1)','예고 0.46초 · 돌진 15 u/s · 피해 3'],
 ['수문장','HP 175 · 50 G','예고 0.32초 · 돌진 18 u/s · 피해 5'],
 ['갱도','반경 2.75 u · 진입 2.3125 u','벽 간격 0.375 u · 착지 위 6.25 u 비움'],
 ['공중','중력 16.25 · 조향 17.81 u/s²','저항 exp(−2.8 × dt) · 몸 반경 0.4375 u'],
 ['착지','낙석 1 · 착지 속력 >20.31이면 1','직전 0.36초 내 구르기 · 재사용 0.56초'],
 ['스탯','8 / 12 / 16 / 20 / 24 / 28 / 32 / 36 G','각 8단계 · 각각 총 176 G']
]
function file(name,data){fs.writeFileSync(__dirname+'/'+name+'.csv','\ufeff'+data.join('\r\n'))}
file('floors',csv);file('shafts',routes);file('upgrades',['항목,초기 가격 G,선행,효과',...tree.map(r=>r.join(','))]);file('balance',['구분,값,규칙',...physics.map(r=>r.join(','))])
function table(head,rows){return '<div class="scroll"><table><thead><tr>'+head.map(h=>'<th>'+h+'</th>').join('')+'</tr></thead><tbody>'+rows.map(r=>'<tr>'+r.map(t=>'<td>'+t+'</td>').join('')+'</tr>').join('')+'</tbody></table></div>'}
function draw(l,i){
 const m=maps[i],w=m.w,h=m.h
 const mark=(p,fill,r=8)=>'<circle cx="'+(w/2+16*(p[0]-m.x))+'" cy="'+(h/2-16*(p[1]-m.y))+'" r="'+r+'" fill="'+fill+'" stroke="#151222" stroke-width="2"/>'
 return '<figure><h3>B'+l.n+'　'+l.name+' <small> '+l.count+'적　'+(l.shop?(l.n===4?'단독 상점':l.n===7?'남쪽 상점':'북쪽 상점'):l.routes.map(r=>keys[r]).join(' / '))+'</small></h3><svg viewBox="-5 -5 '+(w+10)+' '+(h+10)+'"><image width="'+w+'" height="'+h+'" href="'+art(m.name)+'"/>'+l.gates.map(([x,y,a,b])=>'<rect x="'+(w/2+16*(x-m.x-a/2))+'" y="'+(h/2-16*(y-m.y+b/2))+'" width="'+16*a+'" height="'+16*b+'" fill="#e87840"/>').join('')+l.incoming.map(p=>mark(p,'#80e1d4',13)).join('')+l.outgoing.map(p=>mark(p,'#ffbe59',15)).join('')+l.spawns.map(p=>mark(p,'#ff7288')).join('')+l.walls.map(p=>mark(p,'#23192d',16*p[2])).join('')+(l.shop?mark(l.shopAt,'#a8e974',17):'')+(l.cache?mark(l.cache,'#e6b5ef',10):'')+'</svg></figure>'
}
const bar=(...a)=>'<div class="bar">'+a.map(x=>'<b>'+x+'</b>').join('<span>→</span>')+'</div>'
const diagram=levels.map(l=>'<div class="layer '+(l.shop?'store':'')+'"><b>B'+l.n+'　'+l.name+'</b><small>'+l.incoming.map(p=>'('+p.join(', ')+')').join('　/　')+'</small><em>'+l.routes.map(r=>keys[r]+' ↓').join('　　　　')+(l.n==10?'수문장 처치':'')+'</em></div>').join('')
const graph=name=>'<img style="image-rendering:auto" src="data:image/svg+xml;base64,'+fs.readFileSync(__dirname+'/'+name+'.svg').toString('base64')+'" alt="'+name+'">'
const html=`<!doctype html><html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Dungeon Deep · 심층 탐사 설계</title>
<style>*{box-sizing:border-box}body{margin:0;background:#16131e;color:#ece4d7;font:16px/1.65 "Malgun Gothic",sans-serif}main{max-width:1150px;margin:auto;padding:30px}h1{font-size:42px;margin:10px 0}h2{font-size:26px;margin:42px 0 12px;color:#ffcb74}h3{font-size:18px;margin:0 0 10px}p,small,span{color:#c3b9c9}small{font-size:13px}a{color:#9fdecf;text-decoration:none}nav,.bar{display:flex;flex-wrap:wrap;gap:12px;align-items:center}.bar b{background:#332839;padding:12px 14px;border-radius:7px}.bar{margin:8px 0}.grid{display:grid;grid-template-columns:1fr 1fr;gap:16px}figure,section{border:1px solid #48394b;padding:18px;margin:0;background:#211c29;border-radius:10px;break-inside:avoid}img{image-rendering:pixelated;width:100%;display:block}svg{width:100%;height:244px}.layer{display:grid;grid-template-columns:1.1fr 1.6fr 1fr;gap:10px;border-bottom:1px solid #423749;padding:10px;align-items:center}.layer small{color:#94d9d4}.store b{color:#a8e974}em{font-style:normal;color:#ffcb74}.scroll{overflow:auto}table{border-collapse:collapse;width:100%;font-size:14px;white-space:nowrap}th,td{padding:9px;text-align:left;border-bottom:1px solid #423749}th{color:#e5bf8b}tr:hover{background:#3a2b43}.tool{display:grid;grid-template-columns:50px 1fr;gap:12px;margin:12px 0}.tool img{width:42px}.tool div{border-left:2px solid #996a56;padding-left:14px}summary{cursor:pointer;color:#a4deda}@media(max-width:770px){.grid{grid-template-columns:1fr}main{padding:15px}.layer{display:block}.layer>*{display:block}h1{font-size:30px}}@media print{body{print-color-adjust:exact}table{white-space:normal}h2{break-after:avoid}tr{break-inside:avoid}.scroll{overflow:visible}}</style>
<main><nav><strong>DUNGEON DEEP　/　04</strong> <a href="#route">하강 경로</a><a href="#skills">성장</a><a href="#map">평면도</a><a href="#numbers">수치표</a><a href="#test">검증 범위</a></nav>
<h1>한 번 더 깊이, 한 가지 더 할 수 있게</h1>
<p>첫 탐사는 짧은 드릴 하나로 시작한다. 사냥과 곁길 탐색으로 금화를 모아 손에 익은 도구를 강화하거나, 다음 상점에서 다른 공격을 여는 데 쓴다.</p>
${bar('짧은 드릴','전투 · 광맥','영구 성장','갱도 선택','공중 조향 · 구르기','아래층')}
${bar('B4 · B7 · B9','도구 구입','새 트리 개방','능력 조합','B10 둥지')}
${bar('사망 또는 돌파','금화 · 도구 · 강화 유지','체력 회복','B1 재도전 ↺')}
<h2 id="route">낙하와 합류</h2>
<p>청록 좌표는 실제 착지 중심이다. 두 구멍에서 떨어진 플레이어는 아래층에서 각기 다른 곳에 도착하고, 걸어서 같은 방에 합류한다. 경로 선택은 4번, 총 16가지다. 4층은 착지와 하강이 한 상점방 안에서 이어진다. 7층과 9층은 양쪽 착지점에서 갈림길에 도달한다. 각각 남쪽과 북쪽에 상점이 있고 반대편은 하강로다.</p>
${graph('Routes')}<details><summary>층별 착지 좌표</summary><section>${diagram}</section></details>
<p>전투방에 들어가면 모든 골목이 닫힌다. 마지막 적을 처치하면 입구와 출구가 함께 열린다. 3층과 상점은 자유롭게 이동한다. 완만한 길도 돌 한 개가 있다. 균열과 심층은 두 개를 피한다.</p>
<h2 id="skills">도구가 열어 주는 선택</h2>${graph('Tree')}
<section>
<div class="tool"><img src="${art('Drill')}"><div><b>드릴　기본 지급</b><br>짧은 찌르기 → 돌진 ┬ 선회　├ 벽 반사　├ 고정　└ 재돌진<br>돌진 + 로프 소유 → 명중 로프</div></div>
<div class="tool"><img src="${art('Hook')}"><div><b>로프　18 G</b><br>정면 포획 ┬ 로프 돌진 → 집중　└ 회피 캐치</div></div>
<div class="tool"><img src="${art('Rod')}"><div><b>막대　16 G</b><br>가로 휘두르기 ┬ 회전　└ 강타</div></div></section>
<p>로프는 정면 범위에서 한 마리를 잡는다. 적이 도망가며 줄이 팽팽해지면 옆으로 이동해 조준하고 누르던 버튼을 뗀다. 로프 돌진으로 치명상을 입힌 적은 다음 충돌에서 죽는다. 명중 로프가 켜지면 드릴 홀드보다 먼저 적용된다.</p>
<p>첫 상점까지 모두 모으면 40 G. 로프 18 + 로프 돌진 12를 사면 10 G가 남는다. 막대 16 + 강타 14도 같은 예산이다. 회복약은 최대 체력에서 구입할 수 없다.</p>
${table(['능력','비용 G','선행','효과'],tree)}
<h2 id="map">방과 통로</h2><p>중앙 방은 비대칭 5~8각형, 발판은 비대칭 8각형이다. 골목 폭은 2.5 유닛이다. 직선과 45° 대각선으로 꺾인다.</p><p>청록 착지　·　금색 하강　·　분홍 적　·　연두 상점　·　보라 광맥　·　검정 장애물　·　주황 전투 중 봉쇄</p>
<div class="grid">${levels.map(draw).join('')}</div>
<h2>색면과 장비 두께</h2><img src="${image('ArtReview/Descent/Lineup.png')}"><p>주인공 메시와 새 시안을 5배 정수 확대했다. 16칸/유닛. 로프 5칸, 고리 18칸, 매듭은 남색이다. 위 그림은 정적 배치다.</p>
<h2 id="numbers">층별 예산</h2>${table(csv[0].split(','),amounts)}
<p>수문장 한 마리는 175 HP / 50 G다. 나머지는 처치 시 4 G부터 3층마다 1 G씩 증가한다. 첫 완전 탐사 수입은 최대 283 G이고, 능력과 도구 전부는 ${tree.slice(0,14).reduce((a,r)=>a+Number(r[1]),0)} G다. 수치 강화 두 종류를 모두 채우려면 추가로 352 G가 든다.</p>
${table(['전투 · 낙하','기준값','규칙'],physics)}
<details><summary>구멍별 착지 좌표와 깊이</summary>${table(routes[0].split(','),routes.slice(1).map(s=>s.split(',')))}</details>
<h2 id="test">검증 범위</h2><p>첨부 dungeon-deep.html의 5층 골격을 10층으로 확장했다. 구조 검사에서 70개 주요 지점과 13개 낙하 연결, 4,680개 착지점 표본을 확인했다. 낙하 전후 좌표 이동 보정은 없다. 전투방 6곳은 봉쇄와 개방을 각각 검사했다. 실제 유니티 화면, 밸런스, 입력 감각은 플레이 검증 전이다.</p>
</main></html>`
fs.writeFileSync(__dirname+'/Descent.html',html)
console.log(tree.length,html.length)

