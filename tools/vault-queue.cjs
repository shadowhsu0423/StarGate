'use strict';
const fs=require('node:fs'),p=require('node:path'),{validate}=require('./dispatch.cjs');
const root=p.resolve(__dirname,'..'),old=p.resolve(root,'..','Codex-C002');
const resume=['--batch','--check-batch'].includes(process.argv[2]) && require.main?.filename===p.join(__dirname,'vault-relay.cjs');
const dir=p.join(resume?p.resolve(root,'../Codex-C021'):root,'local','relay');
const lines=fs.readFileSync(p.join(__dirname,'vault-topics.txt'),'utf8').trim().split(/\r?\n/);
const cards=[];
const context='StarGate 單人優先，Unity 6000.7.1f1 內建管線，Windows、RTX 4050。回聲暗室第三人稱紅披風旅人穿過淺水擊退守衛，左鍵揮槍，右鍵或左Shift閃避，空白跳。守衛一秒蓄力後砸地，範圍2.34，跳高0.66或閃避躲過。7次命中碎晶，拾取登壇。探索版左鍵短按揮擊、對地長按挖、單格附著放置，無方框無尺寸切換。非強制任務，不限天數，禁止持續自動發獎。';
function add(title,goal,extra,files,acceptance){
 const id='G'+(281+cards.length);
 const t={id,title,provider:'gemini',goal,context:context+extra,files:files.map(f=>'proposals/'+id+'/'+f),depends:['D002'],
 constraints:'僅文字交付，不調用工具、網路、代理、檔案、付費資源、反射或系統程序。僅使用此卡資訊。不得自稱執行。獨立候選，不修改既有程式或玩法。無外部依賴，C# 使用 namespace StarGate.Candidates.'+id+'。限制輸出在180行內，省略重述題目。',
 expected:'僅為指定新檔回傳完整 unified diff，路徑嚴格使用 b/proposals/'+id+'/，新檔來源 /dev/null。末尾列假設、驗證方式、未驗證風險。',acceptance:[acceptance,'明列可重現的通過條件、邊界與一個失敗復原情境。數值可調。']};
 validate(t,id);cards.push(t);
}
for(const [file,anchor,label,risk] of [
 ['VaultGame','void CameraTick','鏡頭','碰牆縮距、轉身、旅人突然消失'],
 ['Guardian','void Swing','戰鬥','背後攻擊、穿牆、掉落重領、跨幀時序'],
 ['VaultWorld','float Ground','移動','踏階掉落、地面夾住、穿過牆角'],
 ['VaultLens','void OnPreCull','水面反射','鏡像相機遮擋層、顯存生命週期與視窗縮放']]){
 const src=fs.readFileSync(p.join(root,'Unity','Assets','Vault',file+'.cs'),'utf8');
 if(!src.includes(anchor))throw Error(file);
 add(label+' · C020 實碼審查','逐段審閱 '+file+'.cs，聚焦'+risk+'。找最重要的可重現缺陷，以方法名與程式片段定位，提供最小修改建議和重現步驟。未提供的相依項明列未知，勿硬湊缺陷。','\n唯讀片段\n'+src.slice(src.indexOf(anchor)).replace(/\n +/g,'\n').slice(0,3550),[file+'Audit.md'],'最小案例、預期與實際推論、修正後測試，標記信心。');
}
const variants=[
 ['核心實作','寫獨立 C# 5 純邏輯模組與 static int Main 自測，禁止 Unity API，明確輸入輸出、數值安全與重設。',['.cs','Tests.cs'],'可分開編譯執行，測正常、邊界、無效輸入和重入'],
 ['Unity 接合','寫 Unity 6 可插拔視圖或 MonoBehaviour 適配器，公共事件輸入，不依賴未提供的核心，另交 Prefab 綁定與解除步驟，禁止自行發獎或更改世界。',['View.cs','Wiring.md'],'生命週期安全，停用再啟動不重複訂閱，熱路徑避免配置'],
 ['黑箱案例','設計 JSON 可重播的輸入與期望事件及不變量，附向量欄位規格與人工重現方法。不得仿寫核心邏輯。',['Cases.json','Protocol.md'],'至少八個含初始值、帶時間操作和可量化預期的獨立案例，明確區分假設'],
 ['效能與故障','寫獨立 C# 5 純記憶體診斷器，接收事件序列識別本主題的兩項異常及一項效能回歸。給出最小故障注入 static int Main 自測。不可讀寫外部資料。',['Probe.cs','ProbeTests.cs'],'有界緩衝，輸出首個反例與計數，驗證正常不誤報及復原'],
 ['體驗驗收','設計這項功能的實機盲測，建立具體 A/B 場景、觀測指標、失敗介面和修正優先順序，附可供 Unity 測試員使用的 JSON 參數預設。不可僅產生說明文。',['Trial.md','Tuning.json'],'同一變因、成功門檻、兩套控制值和驗收資料欄，涵蓋低效能電腦與無聲遊玩']];
for(let b=0;b<lines.length;b+=16)for(const [type,detail,suffix,criteria] of variants)for(const line of lines.slice(b,b+16)){
 const [name,topic,edge]=line.split(' '); if(!edge)throw Error(line);
 add(topic+' · '+type,topic+'。'+edge+'。'+detail,'\n這是獨立候選規格，需自足。專題 '+name+'，不要引入其他題目。',suffix.map(x=>name+x),criteria+'。'+edge);
}
if(cards.length!==719||new Set(cards.map(t=>t.title)).size!==719||new Set(cards.flatMap(t=>t.files)).size!==cards.flatMap(t=>t.files).length)throw Error('duplicate');
if(require.main===module){
 fs.mkdirSync(p.join(dir,'tasks'),{recursive:true});
 for(const t of cards){
  let file=p.join(dir,'tasks',t.id+'.json'),body=JSON.stringify(t,null,2)+'\n';
  if(!fs.existsSync(file))fs.writeFileSync(file,body,{flag:'wx'});
  else if(fs.readFileSync(file,'utf8')!==body)throw Error(t.id);
 }
 console.log(cards.length,cards[0].id,cards.at(-1).id);
}
module.exports={root,dir,old,cards};
