'use strict';
const {cards,dir,old}=require('./vault-queue.cjs'),fs=require('node:fs'),p=require('node:path');
const escape=s=>String(s).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
const rows=file=>{try{return fs.readFileSync(file,'utf8').trim().split('\n').map(l=>{try{return JSON.parse(l)}catch{return null}}).filter(Boolean)}catch{return []}};
const legacy=()=>rows(p.join(old,'local','wave2','events.jsonl'));
function status(){
 let hist=legacy().filter(e=>/^G27[789]$|^G280$/.test(e.id)),all=hist.concat(rows(p.join(dir,'events.jsonl')));
 const by=new Map(all.map(e=>[e.id,e]));
 const carry=[277,278,279,280].map(n=>require(p.join(old,'tasks','G'+n+'.json')));
 return [...carry,...cards].map(t=>({...t,state:'queued',...by.get(t.id)}));
}
function save(name,data){
 const tmp=p.join(dir,name+'.'+process.pid+'.tmp');fs.writeFileSync(tmp,data);
 fs.renameSync(tmp,p.join(dir,name));
}
const dt=n=>n?new Date(n).toLocaleString('zh-TW',{timeZone:'Asia/Taipei',month:'2-digit',day:'2-digit',hour12:false,hour:'2-digit',minute:'2-digit',second:'2-digit'}):'等待確認';
const states={review:'交件待審',starting:'執行中',queued:'待派送',paused:'暫停',blocked:'需檢查',deferred:'延後補試',skipped:'略過待查',retry:'補試中'};
function draw(mode='接續中',wake=0,finished=false){
 const list=status();
 const active=list.find(e=>['starting','retry'].includes(e.state));
 let q;try{q=JSON.parse(fs.readFileSync(p.join(dir,'quota.json')))}catch{try{q=JSON.parse(fs.readFileSync(p.join(old,'local','wave1','quota.json')))}catch{}}
 const tile=(n,label)=>'<article><small>'+label+'</small><strong>'+n+'</strong></article>';
 const count=kind=>list.filter(t=>kind.includes(t.state)).length;
 const done=count(['review']),pending=count(['queued']),issues=list.length-done-pending-(active?1:0);
 const group=type=>list.filter(t=>type.includes(t.state)).sort((a,b)=>Date.parse(b.at||0)-Date.parse(a.at||0));
 function row(t){
 const result=t.result&&/^G\d{3}-\d+\.txt$/.test(t.result)?'<a target="_blank" href="'+(t.legacy||!t.batch?'../../../Gemini-'+t.id+'/local/':'results/')+t.result+'">回覆 ↗</a>':+t.id.slice(1)>=281?'<a href="tasks/'+t.id+'.json" target="_blank">規格 ↗</a>':'';
 return '<div class="row '+t.state+'"><code>'+t.id+'</code><span title="'+escape(t.goal)+'">'+escape(t.title)+'</span><b>'+states[t.state]+'</b><small>'+escape(t.error||t.stage||(t.state==='queued'?'':dt(t.at)))+'</small>'+result+'</div>'
 }
 const title=active && !finished?active.id+'　'+active.title:mode;
 const events=rows(p.join(dir,'events.jsonl'));
 const start=events.findLastIndex(e=>e.id==='relay' && e.state==='window');
 const batch=start<0?null:events[start];
 const used=events.slice(start+1).filter(e=>e.state==='starting'||e.state==='retry').length;
 const file='<!doctype html><html lang="zh-Hant"><meta charset="utf-8"><title>霧嶺谷 · Gemini 即時任務</title>'+
 '<style>*{box-sizing:border-box}body{background:#0c1522;color:#eef6ff;margin:0 auto;padding:26px 24px;max-width:1060px;font:16px/1.65 "Microsoft JhengHei",sans-serif}header,section{display:flex;gap:12px;justify-content:space-between;flex-wrap:wrap}header{font-weight:bold;color:#80e7d4}small,code{font-size:13px;color:#a7bbcd}article,.now{background:#152538;border-radius:14px;padding:15px 20px;flex:1;min-width:130px}strong{display:block;font:600 30px system-ui;color:#f6d099}h1{font-size:24px;margin:8px 0}p{margin:6px 0;color:#dce9ee}.now{margin:16px 0;background:#133538;border:1px solid #265156}.row{display:grid;grid-template-columns:58px 2.4fr 98px 1.3fr 64px;gap:8px;padding:9px;border-bottom:1px solid #213043;font-size:14px}.review b,a,.starting b,.retry b{color:#87e5ca}.deferred b,.blocked b,.skipped b,#stale{color:#ffab8f}summary{cursor:pointer;font-weight:bold;margin:16px 0}details{margin-bottom:12px}progress{width:100%;accent-color:#81e4cb}a{text-decoration:none}@media(max-width:660px){.row{grid-template-columns:42px 1fr 80px 60px}.row small{display:none}}</style>'+
 '<header>STARGATE　 /　 GEMINI 4 NEON · MEDIUM <small>本週批次　'+dt(Date.now())+'</small></header><p id="stale"></p>'+
 (batch?'<p>本輪已送 '+used+(Number.isInteger(batch.limit)?' / '+batch.limit:'')+' 次（含補試）　·　派工截止 '+dt(batch.deadline)+'　·　截止前 5 分 40 秒停止接新單</p>':'')+
 '<section>'+tile(list.length,'本批總數 · 新增 719')+tile(pending,'待派送')+tile(active?1:0,'進行中')+tile(done,'交件待審')+tile(issues,'延後或待查')+'</section>'+
 '<div class="now"><small>'+escape(mode)+(wake?'　下次檢查 '+dt(wake):'')+'</small><h1>'+escape(title)+'</h1><p>'+escape(active?.goal||'成果保留待驗收，不自動寫入遊戲。')+'</p><small>'+(active?'已過 '+Math.max(0,Math.floor((Date.now()-Date.parse(active.at))/1000))+' 秒　':'')+'單工派發，完成即接下一單。單題最多補試一次。</small></div>'+
 '<section>'+['five','week'].map((k,i)=>tile(q?q[k].remaining+'%':'—',(i?'本週':'五小時')+'剩餘　·　重設 '+dt(q?.[k]?.reset))).join('')+'</section><small>額度讀取 '+dt(q?.at)+'　·　僅訂閱，不扣額外點數　·　每 6 秒更新　·　交件待審不等於已整合</small><progress max="'+list.length+'" value="'+done+'"></progress>'+
 [['目前執行',['starting','retry']],['延後與待查',['deferred','skipped','blocked','paused']],['已回覆',['review']],['待派送',['queued']]].map(([label,kind],i)=>{const subset=i===3?list.filter(t=>t.state==='queued'):group(kind);return subset.length?'<details open id="list'+i+'"><summary>'+label+' · '+subset.length+'</summary>'+subset.map(row).join('')+'</details>':''}).join('')+
 '<script>const stamp='+Date.now()+';'+(finished?"setTimeout(()=>location.reload(),30000)":"if(Date.now()-stamp>90000)document.getElementById('stale').innerText='看板未更新，請檢查電腦是否休眠或工作程序停止。';setTimeout(()=>location.reload(),6000)")+'</script></html>';
 save('index.html',file);
}
if(require.main===module){draw();if(process.argv.includes('--preview')){const timer=setInterval(()=>{if(fs.existsSync(p.join(dir,'live'))){clearInterval(timer);return}draw()},5000);setTimeout(()=>process.exit(),900000).unref()}}
module.exports={draw,save,legacy,status,rows};
