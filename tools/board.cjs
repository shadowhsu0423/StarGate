'use strict';
const fs=require('node:fs'), path=require('node:path');
const root=path.resolve(__dirname,'..'),dir=path.join(root,'local','wave1');
const escape=x=>String(x).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
const title={G017:'幀時間與流暢度',G006:'安全重生點',G007:'區塊重建排程',G008:'挖掘與放置選格',G009:'地形編輯復原',G010:'背包容量與堆疊',G011:'製造材料計算',G012:'死亡回收紀錄',G013:'裝備耐久',G014:'傳送門安全抵達',G015:'局部水流守恆',G016:'工廠自動補貨'};
function render(){
  const events=fs.readFileSync(path.join(dir,'events.jsonl'),'utf8').trim().split('\n').map(x=>{try{return JSON.parse(x)}catch{return null}}).filter(Boolean);
  const wave2=path.join(root,'local','wave2','events.jsonl');
  const next=fs.existsSync(wave2);
  if(next) for(const line of fs.readFileSync(wave2,'utf8').trim().split('\n')){
    try{const ev=JSON.parse(line);if(ev.title)title[ev.id]=ev.title;events.push(ev)}catch{}
  }
  const jobs=new Map();
  for (const ev of events){
    if(!title[ev.id])continue;
    const job=jobs.get(ev.id)||{...require('../tasks/'+ev.id+'.json')};
    if(ev.state==='starting')job.start=Date.parse(ev.at);
    jobs.set(ev.id,Object.assign(job,ev));
  }
  const rows=[...jobs.values()],done=rows.filter(t=>t.state==='review').length;
  const active=rows.find(t=>t.state==='starting'||t.state==='blocked'||t.state==='paused');
  const stopped=events.at(-1)?.state==='stopped' && (!next||events.at(-1)?.id==='wave2');
  const time=n=>new Date(n).toLocaleTimeString('zh-TW',{hour12:false});
  const seconds=t=>Math.floor(((t.state==='starting'?Date.now():Date.parse(t.at))-t.start)/1000);
  const current=active?active.id+'　'+title[active.id]:done===rows.length?'回覆已收齊':'等待下一張任務';
  const status={review:'已回傳 · 待審',starting:'已派送 · 等待回覆',blocked:'阻塞',paused:'暫停',queued:'排隊中',deferred:'延後 · 待檢查'};
  const alerts=rows.filter(t=>['blocked','deferred'].includes(t.state)).map(t=>escape(t.id+' '+(t.error||'inspect'))).join(' ｜ ');
  const html=`<!doctype html><html lang="zh-Hant"><meta charset="utf-8">${stopped?'':'<meta http-equiv="refresh" content="4">'}<title>Gemini ｜ StarGate 工作看板</title>
<style>*{box-sizing:border-box}body{margin:0;background:#10191e;color:#f3f4eb;font:16px/1.5 "Microsoft JhengHei",sans-serif}main{max-width:1040px;margin:26px auto;padding:0 24px}header,section,.row{display:flex;justify-content:space-between;align-items:center;gap:14px}header{font-weight:bold;color:#88daca;letter-spacing:1px}small,aside{color:#a0b8c4;font-size:13px}section{margin:20px 0 14px;background:#183237;border-radius:16px;padding:22px 26px;border:1px solid #285156}h1{font-size:25px;margin:5px 0}p{margin:0;color:#c7dcde;max-width:650px}strong{font:700 32px system-ui;color:#f4cf8f;white-space:nowrap}progress{display:block;width:100%;height:8px;accent-color:#75d4bb;margin:12px 0 18px}.row{display:grid;grid-template-columns:64px 1fr 155px 75px 80px;padding:9px 14px;border-bottom:1px solid #25333b;font-size:15px}code{color:#97afc0}.starting{background:#224347;border-radius:6px}.starting b,.blocked b{color:#ffd58f}.review b,a{color:#85dfc4}.queued{color:#9ab1bc}b{font-size:14px}aside{margin-top:16px}a{text-decoration:underline;text-underline-offset:4px}@media(max-width:680px){.row{grid-template-columns:48px 1fr 96px;gap:4px}.row small{display:none}section{display:block}header{flex-wrap:wrap}}</style>
<main><header>STARGATE　 /　 GEMINI 開發佇列 <small>${stopped?'本批已停止':'每 4 秒更新'}　${time(Date.now())}</small></header>
<section><div><small>${active?status[active.state]+'　'+(active.start?time(active.start)+' 起':''):'第一批候選模組'}</small><h1>${current}</h1><p>${active?escape(active.goal):'所有回覆均須審查和測試，才能納入遊戲。'}</p></div><strong>${done} / ${rows.length}<br><small>已收到回覆</small></strong></section>
<progress max="${rows.length}" value="${done}"></progress>
${rows.map(t=>`<div class="row ${t.state}"><code>${t.id}</code><span title="${escape(t.goal)}">${title[t.id]}</span><b>${status[t.state]}</b><small>${t.start?seconds(t)+' 秒':'—'}</small>${t.result&&/^G\d+-\d+\.txt$/.test(t.result)?'<a target="_blank" href="../../../Gemini-'+t.id+'/local/'+t.result+'">看回覆 ↗</a>':'<small>—</small>'}</div>`).join('')}
<aside>來源為本機派工紀錄。計時含登入與額度檢查。Gemini 一次回傳整份程式與測試，執行中沒有逐字輸出。已回傳的工作仍待 Codex 驗收。<br>前五張工作已收到採集提示、壞檔測試、存檔校驗、手把輸入與雙語介面。此頁只讀，不會觸發新任務。</aside></main></html>`;
  let q;
  try{q=JSON.parse(fs.readFileSync(path.join(dir,'quota.json'),'utf8'));}catch{}
  const stamp=ms=>ms?new Date(ms).toLocaleString('zh-TW',{month:'numeric',day:'numeric',hour:'2-digit',minute:'2-digit',second:'2-digit',hour12:false}):'等待新時段';
  const tile=(key,label)=>'<div style="flex:1">'+label+'剩餘　<strong>'+q[key].remaining+'%</strong><progress max="100" value="'+q[key].remaining+'"></progress><small>重設　'+stamp(q[key].reset)+'</small></div>';
  const stats='<section style="gap:42px">'+(q?tile('five','五小時')+tile('week','每週'):'等待 Google 回傳額度')+'</section><small>Antigravity CLI · Gemini Models　'+(q?stamp(q.at):'')+'　'+(q&&Date.now()-q.at>125000?'讀取延遲，顯示上次結果':'每分鐘查詢')+'　·　第二批指定 Gemini 4 Neon (Medium)</small>';
  const tmp=path.join(dir,'board-'+process.pid+'.tmp');
  try{
    fs.writeFileSync(tmp,html.replace('</header>','</header>'+stats+(alerts?'<p>'+alerts+'</p>':'')).replace('本批已停止','佇列已停止').replace('<title>',stopped?'<meta http-equiv="refresh" content="15"><title>':'<title>'));
    fs.renameSync(tmp,path.join(dir,'index.html'));
  }catch(e){if(!['EBUSY','EPERM','EACCES','UNKNOWN'].includes(e.code))throw e;}
  return stopped;
}
render();
if(!process.argv.includes('--once')){
  const update=()=>{try{require('./quota.cjs').update()}catch{} render()};
  update();
  setInterval(update,60000);
  setInterval(render,4000);
  setTimeout(()=>process.exit(0),6*3600000);
}
