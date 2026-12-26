'use strict';
const fs=require('node:fs'),p=require('node:path'),cp=require('node:child_process');
const manual=process.argv[2]==='--batch';
// Reuse the original ledger and queue. Never start a second local copy.
const {dir,old,root,cards}=require('./vault-queue.cjs');
const {status,save,draw,legacy}=require('./vault-board.cjs');
const {validate}=require('./dispatch.cjs');
const model='gemini-4-neon-medium',sandbox=p.resolve(root,'..','Gemini-Vault');
const results=p.join(dir,'results'),log=p.join(dir,'events.jsonl'),stop=p.join(dir,'STOP');
const env={...process.env};
for(const k of Object.keys(env))if(/^(GOOGLE|GEMINI|VERTEX|AGY_|ANTIGRAVITY|CLOUDSDK|OPENAI|ANTHROPIC)/i.test(k))delete env[k];
const exe=p.join(env.LOCALAPPDATA,'agy','bin','agy.exe'),cfg=p.join(sandbox,'tools','no-credit.json');
const cli=(args,timeout=22000)=>new Promise((ok,no)=>{
 cp.execFile(exe,args,{env,cwd:sandbox,windowsHide:true,timeout,maxBuffer:1600000,encoding:'utf8'},(err,out,stderr)=>{
  if(err)return no(Error(err.killed?'TIMEOUT':reason(stderr+' '+out)));
  ok(out);
 });
});
function reason(s){
 if(/unauthorized|unauthenticated|permission denied|login required|not logged|authentication required/i.test(s))return 'AUTH';
 if(/quota|exhausted|rate.limit|429/i.test(s))return 'LIMIT';
 if(/timeout|timed out|deadline/i.test(s))return 'TIMEOUT';
 if(/unavailable|overloaded|503|ECONN|network|DNS/i.test(s))return 'SERVICE';
 return 'CLI';
}
function meter(raw){
 const fields=JSON.parse(raw).response.split(/\r?\n/).map(x=>x.split('\t'));
 let q={at:Date.now()};
 for(const [k,name] of [['week','Weekly'],['five','Five Hour']]){
  const found=fields.filter(x=>x[0]==='Gemini Models'&&x[1]===name+' Limit Remaining');
  if(found.length!==1||!/^\d+%$/.test(found[0][2])||parseInt(found[0][2])>100)throw Error('UNKNOWN');
  const reset=Date.parse(found[0][3]);
  q[k]={remaining:parseInt(found[0][2]),reset:Number.isFinite(reset)?reset:null};
 }
 return q;
}
function gate(q,end,now){
 if(now+340000>=end)return 'END';
 if(!q.week.reset||q.week.reset>end+90000||q.week.reset<=now)return 'UNKNOWN';
 if(q.week.remaining===0)return 'EMPTY';
 if(q.five.remaining===0)return 'REST';
 return 'OK';
}
function git(...args){return cp.execFileSync(env.STUDIO_GIT||'git',args,{cwd:sandbox,encoding:'utf8',windowsHide:true,timeout:15000}).trim()}
function safe(){
 if(git('branch','--show-current')!=='ai/gemini/vault-week'||git('rev-parse','--short=7','HEAD')!=='a853a0a'||git('status','--porcelain')||
 !fs.existsSync(p.join(sandbox,'accepted','D002.md'))||JSON.stringify(JSON.parse(fs.readFileSync(cfg)))!=='{"useG1Credits":false}')throw Error('WORKTREE');
}
const record=(id,state,extra={})=>fs.appendFileSync(log,JSON.stringify({id,state,at:new Date().toISOString(),batch:3,...extra})+'\n');
const delay=ms=>new Promise(resolve=>setTimeout(resolve,ms));
let label='準備派工',wake=0,deadline=0;
function show(){try{draw(label,wake)}catch(e){console.error(Date.now(),e.code||'BOARD')}}
async function wait(msg,ms){
 label=msg;wake=Math.min(deadline-340000,Date.now()+ms);show();
 while(Date.now()<wake && !fs.existsSync(stop))await delay(Math.min(5000,wake-Date.now()));
 wake=0;
}
function choose(list,now){
 const next=list.find(t=>t.state==='deferred'&&t.retryAt<=now&&t.attempt===1);
 return next||list.find(t=>t.state==='queued');
}
function batchDeadline(q,now){
 if(!Number.isSafeInteger(q.week.reset)||q.week.reset<=now+340000||q.week.reset>now+8*86400000)
  throw Error('WINDOW');
 return q.week.reset;
}
function batchSize(arg){
 if(!['1','10','30','100'].includes(arg))throw Error('BATCH');
 return Number(arg);
}
async function work(remaining){
 safe();
 let failures=0,down=0,rate=0;
 while(!fs.existsSync(stop) && Date.now()+340000<deadline){
  if(remaining<=0)return '這輪指定次數已用完，待派送項仍保留。工作台選 3 可續派';
  if(legacy().at(-1)?.state!=='stopped'){
   await wait('前四張使用原派工序列，完成即接續',7500);continue;
  }
  const list=status(),t=choose(list,Date.now());
  if(!t){
   if(list.some(x=>x.state==='deferred'&&x.retryAt)){await wait('等待最後的補試',30000);continue}
   return '本批已處理完，請查看待審與略過項';
  }
  let q;
  try{
   label='檢查訂閱額度 · 下一張 '+t.id;
   if(!(await cli(['login','--status'])).includes('Google OAuth'))throw Error('AUTH');
   q=meter(await cli(['usage','--json']));
   save('quota.json',JSON.stringify(q));
   if(gate(q,deadline,Date.now())==='UNKNOWN')throw Error('UNKNOWN');
   failures=0;
  }catch(e){
   if(++failures>6)return '登入或額度仍無法確認，已安全停止';
   await wait('登入或額度讀取失敗，自動重查 '+failures+'/6',[15000,45000,120000,300000,600000,900000][failures-1]);continue;
  }
  const rule=gate(q,deadline,Date.now());
  if(manual && q.week.reset!==deadline)return '週期已變更，請重新確認';
  if(manual && deadline>Date.parse('2026-12-26T05:58:46Z') && q.week.remaining<=15)return '週額度剩餘已達 15% 保留線，重設後可從工作台選 3 續派';
  if(rule==='EMPTY')return '本週訂閱額度已用完';
  if(rule==='REST'){
   rate=0;
   await wait('五小時額度暫時用完，重設後自動接續',q.five.reset>Date.now()?Math.min(q.five.reset-Date.now()+15000,18000000):300000);continue;
  }
  if(rule!=='OK'||fs.existsSync(stop))break;
  safe();
  const id=t.id,task=cards.find(x=>x.id===id)||require(p.join(old,'tasks',id+'.json'));
  const prompt=validate(task,id),attempt=(t.attempt||0)+1;
  if(fs.readdirSync(results).some(x=>x.startsWith(id+'-')&&x.endsWith('.txt')))return '偵測到未登記成果，停止重送 '+id;
  const common=p.resolve(sandbox,git('rev-parse','--git-common-dir')),lock=p.join(common,'studio-gemini.lock');
  let fd;
  try{fd=fs.openSync(lock,'wx')}catch(e){
   if(e.code!=='EEXIST')throw e;
   await wait('其他 Gemini 工作佔用派工鎖，等待釋放',30000);continue;
  }
  let error='',ok=false;
  try{
   const started=Date.now(),base=id+'-'+started;
   if(fs.existsSync(stop)||started+340000>=deadline)break;
   remaining--;
   record(id,attempt===1?'starting':'retry',{attempt,stage:attempt===1?'等待模型回覆':'精簡補試'});
   label='Gemini 執行中 · 逾時自動換單';show();
   try{
    const raw=await cli(['--no-server','--settings',cfg,'--mode','plan','--sandbox','--disable-slash-commands','--model',model,'--print-timeout','300s','--output-format','json','-p',prompt+(attempt===2?'\n這是唯一的補試。上次未取得可審交付。壓縮說明，優先輸出完整檔案及最小驗收案例，總長控制在110行。':'')],320000);
    const x=JSON.parse(raw);
    if(x.status!=='SUCCESS'||typeof x.response!=='string'||!x.response.trim())throw Error(reason(x.error||x.status||''));
    const reply=x.response.trim();
    const complete=task.files.every(f=>reply.includes(p.basename(f)))&&reply.length>=320;
    const file=base+'.txt';
    fs.writeFileSync(p.join(results,file),reply,{flag:'wx'});
    fs.writeFileSync(p.join(results,base+'.json'),JSON.stringify({id,attempt,started,ended:Date.now(),modelRequested:model,modelReported:x.model||null,usage:x.usage||null,complete}),{flag:'wx'});
    record(id,complete?'review':'skipped',{attempt,result:file,...(complete?{}:{error:'格式不完整，保留人工檢查'})});ok=true;
   }catch(e){
    if(e.code&&['ENOSPC','EACCES','EPERM','EEXIST'].includes(e.code))throw e;
    error=['TIMEOUT','SERVICE','LIMIT','AUTH','CLI'].includes(e.message)?e.message:'FORMAT';
    record(id,attempt===1?'deferred':'skipped',{attempt,error,retryAt:attempt===1?Date.now()+600000:null});
   }
   safe();
  }finally{fs.closeSync(fd);fs.unlinkSync(lock)}
  if(ok){down=rate=0;continue}
  if(error==='AUTH'||error==='LIMIT'){
   if(++rate>4 && error==='AUTH')return '服務持續拒絕登入，請重新驗證帳號';
   await wait('服務限流或登入失效，自動重查',[30000,120000,300000,900000][Math.min(rate-1,3)]);continue;
  }
  if(++down>=3)await wait('連續單題失敗，冷卻後換單',Math.min(900000,45000*2**Math.min(down-3,5)));
 }
 return fs.existsSync(stop)?'已依停止指示暫停':'本輪距週期截止不足一題預留時間（5 分 40 秒），已停派。重設後工作台選 3 可續派';
}
function checkLedger(){
 const history=fs.readFileSync(log,'utf8').trim().split(/\r?\n/).map(line=>JSON.parse(line));
 if(!history.some(e=>e.id==='G281' && e.state==='review'))throw Error('LEDGER');
 const pending=new Set(status().filter(t=>['deferred','queued'].includes(t.state)).map(t=>t.id));
 for(const card of cards.filter(t=>pending.has(t.id))){
  const saved=JSON.parse(fs.readFileSync(p.join(dir,'tasks',card.id+'.json')));
  if(JSON.stringify(saved)!==JSON.stringify(card))throw Error('QUEUE_CHANGED');
 }
 return pending.size;
}
async function start(){
 const run=p.join(dir,'live');
 const previousStop=manual && fs.existsSync(stop);
 fs.writeFileSync(run,String(process.pid),{flag:'wx'});
 deadline=Number(process.argv[3]);
 let timer;
 let msg='工作程序停止，請檢查紀錄';
 try{
  let limit=Infinity;
  if(manual){
   limit=batchSize(process.argv[3]);
   checkLedger();
   if(previousStop)fs.renameSync(stop,p.join(dir,'paused-'+Date.now()+'-'+process.pid));
   safe();
   if(!(await cli(['login','--status'])).includes('Google OAuth'))throw Error('AUTH');
   const q=meter(await cli(['usage','--json']));
   deadline=batchDeadline(q,Date.now());
   save('quota.json',JSON.stringify(q));
   if(status().some(t=>['starting','retry'].includes(t.state)))throw Error('UNFINISHED');
  }else if(!Number.isSafeInteger(deadline)||deadline!==Date.parse('2026-12-26T05:58:46Z'))throw Error('WINDOW');
  timer=setInterval(show,5000);
  fs.mkdirSync(results,{recursive:true});
  record('relay','window',{deadline,limit:manual?limit:null});
  msg=await work(limit);
 }catch(e){
  msg='停止，請檢查 '+(['WORKTREE','AUTH','WINDOW','BATCH','UNFINISHED','UNKNOWN','LIMIT','SERVICE','TIMEOUT','QUEUE_CHANGED','LEDGER'].includes(e.message)?e.message:'CLI');
  process.exitCode=1;
 }finally{
  clearInterval(timer);
  try{record('relay','stopped',{msg});draw(msg,0,true)}
  finally{fs.unlinkSync(run)}
 }
}
module.exports={gate,meter,reason,choose,batchSize,batchDeadline};
if(require.main===module&&process.argv[2]==='--check-batch'){
 safe();
 console.log('Ledger verified, pending',checkLedger());
}
if(require.main===module&&(manual||process.argv[2]==='--start'))start().catch(e=>{
 console.error(e.code==='EEXIST'?'已有派工程序，未重複啟動':'派工無法啟動');
 process.exitCode=1;
});
