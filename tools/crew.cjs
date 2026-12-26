'use strict';
const fs=require('node:fs'),p=require('node:path'),cp=require('node:child_process');
const {createInterface}=require('node:readline/promises');
const root=p.resolve(__dirname,'..'),home=p.dirname(root),ledger=p.join(home,'Codex-C021/local/relay');
const business=p.join(home,'Codex-Business'),local=p.join(root,'local');
const live=p.join(ledger,'live'),stop=p.join(ledger,'STOP');
const muse='請接續 StarGate 上次交付，先核對上批最後一個已交編號和下一個缺件。從未完成或需修正項中挑一組回聲暗室相關的優先做，若均完成，請從未驗收原作依編號交下一組 3 件，不重製。每件列原 ID、材質及貼圖、三角面數、來源與限制、重用情況，分開附自含 GLB 和實際轉台預覽，讓我能逐件下載。保留琥珀與青藍對比、深色石材、磨損金屬，遊戲鏡頭能看懂用途。只用已有免費或贈送額度，不購點、不啟用付費工具、不公開、不寫 GitHub，不遞迴派工。交件後列下一批建議，等我指令。';
function read(f){return fs.readFileSync(f,'utf8').trim()}
function state(){
 const event=JSON.parse(read(p.join(ledger,'events.jsonl')).split('\n').at(-1));
 let q=JSON.parse(read(p.join(ledger,'quota.json')));
 console.log('\n霧嶺谷  /  StarGate     '+(fs.existsSync(live)?fs.existsSync(stop)?'暫停中，等本題結束':'派工鎖定中':'已停'));
 console.log('最後紀錄  '+event.id+'  '+(event.msg||event.stage||event.state)+'  '+new Date(event.at).toLocaleString('zh-TW'));
 if(fs.existsSync(live)&&q.five.remaining===0&&q.five.reset>Date.now())
  console.log('五小時額度用完，預計重設 '+new Date(q.five.reset).toLocaleString('zh-TW')+'。詳見看板。');
 console.log('上次讀取  '+new Date(q.at).toLocaleString('zh-TW')+'   五小時剩 '+q.five.remaining+'%    本週剩 '+q.week.remaining+'%');
}
function open(file){
 if(!file.startsWith('https://')&&!fs.existsSync(file))throw Error('找不到 '+file);
 const child=cp.spawn(p.join(process.env.SystemRoot,'explorer.exe'),[file],{detached:true,stdio:'ignore',windowsHide:true});
 child.unref();
}
function copy(text){
 const r=cp.spawnSync(p.join(process.env.SystemRoot,'System32','clip.exe'),[],{input:Buffer.from(text,'utf16le'),windowsHide:true});
 if(r.status!==0)throw Error('無法複製，請手動使用以下文字\n'+text);
}
async function run(){
 if(process.argv[2]==='--status'){state();return}
 const ui=createInterface({input:process.stdin,output:process.stdout});
 try{
 while(true){
  state();
  console.log('\n1   看 Gemini 工作看板與回覆\n2   暫停 Gemini，保留進行中的交件\n3   續派 Gemini 清單\n4   複製 Muse 續作指令並開啟網站\n5   複製商業帳號續作指令並開啟本機收件資料夾\n6   開啟圓桌，自訂問題或新任務\n7   啟動回聲暗室 C028\n0   關閉工作台，背景工作照常進行');
  const op=(await ui.question('選擇數字 > ')).trim();
  if(op==='0')break;
  try{
   if(op==='1')open(p.join(ledger,'index.html'));
   else if(op==='2'){
    if(fs.existsSync(live)&&!fs.existsSync(stop))fs.writeFileSync(stop,'pause from crew\n',{flag:'wx'});
    console.log('等待看板顯示停止後，可用 3 接續。');
   }else if(op==='3'){
    if(fs.existsSync(live)){console.log('尚有派工鎖，不會開第二輪。若看板過期，先查程序。');continue}
    const answer=(await ui.question('只送原清單，含補試。僅訂閱，最多到本週重設。輸入 1、10、30、100 確認次數，其他取消 > ')).trim();
    if(!['1','10','30','100'].includes(answer))continue;
    if(fs.existsSync(live))continue;
    const git=read(p.join(local,'crew-git.txt')).replace(/^\uFEFF/,'');
    if(!p.isAbsolute(git)||p.basename(git).toLowerCase()!=='git.exe'||!fs.existsSync(git))throw Error('請更新 local/crew-git.txt 的 Git 位置');
    const log=fs.openSync(p.join(local,'crew.log'),'a');
    try{
     const child=cp.spawn(process.execPath,[p.join(__dirname,'vault-relay.cjs'),'--batch',answer],{cwd:root,env:{...process.env,STUDIO_GIT:git},windowsHide:true,detached:true,stdio:['ignore',log,log]});
     child.unref();
    }finally{fs.closeSync(log)}
    console.log('已請求續派。登入與額度確認後才開始，結果請看工作看板。');
    open(p.join(ledger,'index.html'));
   }else if(op==='4'){
    const url=read(p.join(local,'muse-url.txt'));
    if(!/^https:\/\/muse\.ai\/thread\/[0-9a-f-]{36}$/.test(url))throw Error('請檢查 Muse 專案網址');
    copy(muse);open(url);console.log('已複製。確認是原對話，貼上後可自行改派，按送出才生效。');
   }else if(op==='5'){
    const url=read(p.join(local,'business-url.txt'));
    if(!/^https:\/\/chatgpt\.com\/local\/[0-9a-f-]{36}$/.test(url))throw Error('請檢查商業帳號工作網址');
    copy('請先查上一張任務是否已交付，未完成就接續原卡，已交付就繼續下一張。只做一張，測試後交付可下載的 ZIP，不使用額外付費服務。');
    console.log('已複製接續指令。請在已登入商業帳號的原頁貼上，不要重派進行中的卡。\n'+url);
    open(business);
   }else if(op==='6')open(p.join(home,'StudioChat/Open.cmd'));
   else if(op==='7')open(p.join(home,'outputs/EchoVault-C028/Windows/EchoVault.exe'));
  }catch(e){console.log(e.message)}
 }
 }finally{ui.close()}
}
run().catch(e=>{console.error(e.message);process.exitCode=1});
