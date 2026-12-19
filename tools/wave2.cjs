'use strict';
const fs=require('node:fs'),path=require('node:path'),cp=require('node:child_process');
const root=path.resolve(__dirname,'..'), dir=path.join(root,'local','wave2');
const modules=[
  "InputBinding 按鍵重綁 同鍵衝突與還原預設",
  "FocusGraph 手把焦點 對話框關閉後找回原焦點與跳過禁用項目",
  "PromptSwitch 裝置切換提示 搖桿漂移不得搶走鍵鼠提示",
  "TextLayout 長翻譯排版 全形中英文與無空格斷行保留數值單位",
  "CameraRig 鏡頭防穿牆 遮擋拉近和解除後平滑回復",
  "SpawnClearance 出生空間檢查 角色半徑與頭頂淨空及懸崖",
  "GroundMotion 地面移動 坡度與斜向速度和不同幀率",
  "JumpWindow 跳躍輸入緩衝 離地容許時間與連按防連跳",
  "ChunkBudget 區塊記憶體預算 淘汰遠區與保護未存資料",
  "MeshRevision 非同步網格回寫 遲到結果與卸載重建",
  "FaceMerge 體素合面 同材質矩形合併及孔洞",
  "BorderHalo 區塊邊界快取 跨負座標取樣與缺鄰區",
  "WorldOrigin 浮動原點 遠距座標精度和移動後相對位置",
  "LocalGravity 局部重力方向 球心退化和兩極穿越",
  "SeedStream 地形種子分流 不同區塊載入順序一致",
  "BiomeBlend 生態帶過渡 濕度高度溫度和邊界混合",
  "CaveAccess 洞窟出口驗證 密閉洞穴與可破壞牆的可達性",
  "ResourceVein 礦脈分布 有限礦產與跨區塊一致性",
  "TreeGrowth 植物再生 光照空間與地表被挖除",
  "SupportHint 建築支撐提示 簡化承重和孤立結構預警",
  "BlueprintAnchor 藍圖旋轉 非對稱結構與錨點旋轉四次復原",
  "BuildPreview 建造預覽 材料不足、碰撞、玩家占位",
  "SaveSlot 存檔槽索引 排序、損壞主檔和備份可用性",
  "MigrationPlan 存檔版本遷移 缺中間版本與未來版本唯讀拒載",
  "ReplayGuard 命令去重 重複要求與相同識別碼不同內容",
  "ClockStep 固定模擬時間步 暫停與卡頓補幀上限",
  "DayLight 晝夜光照 跨午夜和無固定天數限制",
  "NeedsToggle 生存項目開關 停用飢渴後不可累計懲罰",
  "HeatExposure 溫度暴露 裝備保暖與進出庇護所",
  "OxygenTank 水下氧氣 補氣與缺氧預警",
  "StaminaRun 衝刺耐力 耗盡解除及恢復門檻",
  "BedClaim 床重生綁定 床遭破壞與替代落點",
  "PickupRange 物品拾取 碰撞遮擋、容量不足、多人同取",
  "StackSplit 堆疊分割 拆分、取消、合併與守恆",
  "MaterialLock 稀有材料保護 禁止批量製造誤用",
  "RepairQuote 維修預覽 確認前耐久變化與材料保留",
  "LootWeight 掉落權重 零權重與條件限定池及可重播",
  "AffixPool 詞綴相容性 衝突群組、材質和來源條件",
  "GearPenalty 裝備能力不足 允許穿戴、效果上限與提示",
  "SocketMove 核心拆裝唯一性 武器機器傳送門間同時移轉",
  "ChainArc 連鎖閃電選敵 目標不重複、距離、連鎖次數",
  "GuardState 守衛戰鬥狀態 預警、攻擊、硬直與丟失目標",
  "DodgeWindow 閃避判定 體力、冷卻與命中順序",
  "BlockWindow 格擋招架 方向與招架時間窗",
  "QuestFacts 先做後接任務 重複領獎與未接先完成",
  "SecretClue 隱藏遺跡觸發 水位、地形改變及線索保留",
  "MapFog 探索迷霧 已探區與交易情報不同精度",
  "WaypointName 地圖標記 同名、改名與失效目的地",
  "PumpFlow 抽水機流量 能源不足與來源枯竭守恆",
  "Reservoir 水庫溢流 容量限制與排水分配",
  "PowerGrid 電力分配 優先順序、斷網與不足提示",
  "BeltStep 輸送帶單步 交叉路徑與末端堵塞",
  "Sorter 物品分類器 預設去向、滿倉及循環防護",
  "DepotReserve 倉庫預留 多產線爭用與逾時釋放",
  "OrderCancel 製造訂單取消 在途退回與重複取消",
  "Byproduct 工廠副產物 副產物滿倉不吞原料",
  "WorkerAssign 居民工作指派 角色忙碌、不可達與改派",
  "SupplyRoute 物流路線 斷橋、改道與無路可走",
  "TutorialHints 新手非強制引導 先做後提示與自由關閉",
  "PlaytestMetrics 本機試玩統計 不蒐集個資，區分中途退出與完整觀察"
];
const jobs=[];
for(const [kind,detail,ext,criteria] of [
  ['模組','用 C#5 純函數或狀態機實作候選模組，給公開 API 及另一個含 static int Main 的可編譯測試檔，總長 180 行內','cs','測邊界、正常、錯誤恢復與重複輸入，不可溢位或失敗後部分寫入'],
  ['驗收','用 JSON 編寫獨立黑箱驗收向量和期望結果，另用 Node assert 寫驗證資料一致性的 cjs。每筆包含前置狀態、步驟、預期結果和不變量，禁止複製實作邏輯','json','至少 8 個可重現情境，含邊界、重播、失敗及資源或狀態守恆，分開規格與假設'],
  ['提示','為該系統實作可選的輔助提示與診斷資料。用 JSON 繁中英文鍵值、條件、優先級、解決動作和隱藏規則，另附 Node assert 測試。一般玩家無程式背景，技術項目僅開發者面板使用','json','同語義雙語鍵和佔位符一致，至少六個情境，包含隱藏提示與錯誤復原，避免硬編碼按鍵']
]){
  for(const line of modules){
    const [name,topic,edge]=line.split(' ');
    const id='G'+String(jobs.length+18).padStart(3,'0');
    const base='proposals/'+id+'/'+name;
    jobs.push({id,title:topic+' · '+kind,provider:'gemini',goal:topic+'。'+detail,files:[base+'.'+ext,base+'Tests.'+(ext==='cs'?'cs':'cjs')],depends:['D002'],
      context:'重點為'+edge+'。獨立候選設計，未經核准不得定為正式規則。PC Unity 6，地形區塊32格，y向上，第一、第三、俯瞰，鍵鼠手把。無強制主線與期限，死亡背包可回收，耐久零消失，材料設備能源齊可即時批量製作。數值參數化。',
      constraints:'只回傳兩個新檔 unified diff，C# 限標準庫 namespace StarGate.Proposals.'+id+'，Node 只讀自己的 JSON。不可使用工具、讀寫工作區、連網、外部程式、原生調用、付費、呼叫其他代理。資料自足。不得假稱實測。',
      expected:'可單獨驗證的兩份補丁、執行方式、限制、待核對的設計假設。',acceptance:[criteria,edge,'不接入主分支，清楚分離候選規則與既有需求']});
  }
}
const {validate}=require('./dispatch.cjs');
for(const t of jobs) {
  validate(t,t.id);
  const p=path.join(root,'tasks',t.id+'.json');
  const value=JSON.stringify(t,null,2)+'\n';
  if(process.argv[2]==='--prepare')fs.writeFileSync(p,value,{flag:'wx'});
  else if(fs.readFileSync(p,'utf8').replaceAll('\r','')!==value)throw Error(t.id);
}
const resume=process.argv[2]==='--resume';
if(!resume && process.argv[2]!=='--send'){console.log('Validated',jobs.length);process.exit(0);}
const git=process.env.STUDIO_GIT||'git';
function g(cwd,...args){return cp.execFileSync(git,args,{cwd,encoding:'utf8',windowsHide:true,timeout:30000}).trim();}
if(g(root,'status','--porcelain'))throw Error('DIRTY');
const base=g(root,'rev-parse','HEAD');
const first=path.join(root,'local','wave1','events.jsonl');
fs.mkdirSync(dir,{recursive:true});
const log=path.join(dir,'events.jsonl');
const history=resume?fs.readFileSync(log,'utf8').trim().split('\n').map(s=>JSON.parse(s)):[];
if(resume && history.at(-1)?.state!=='stopped')throw Error('Not stopped');
if(!resume)fs.writeFileSync(log,'',{flag:'wx'});
function record(id,state,extra={}){fs.appendFileSync(log,JSON.stringify({id,state,at:new Date().toISOString(),base,...extra})+'\n');}
if(!resume)for(const t of jobs)record(t.id,'queued',{title:t.title});
const last=new Map(history.map(e=>[e.id,e]));
let deadline=(resume?Date.parse(history[0].at):Date.now())+18000000;
const stop=()=>Date.now()+400000>=deadline||fs.existsSync(path.join(dir,'STOP'));
async function run(){
  const current=require('./quota.cjs').update();
  if(current.five.reset && current.five.reset>Date.now())deadline=Math.min(deadline,current.five.reset);
  process.env.STUDIO_DEADLINE=String(deadline);
  while(!stop()){
    const a=fs.readFileSync(first,'utf8');
    if(a.includes('"state":"blocked"')||a.includes('"state":"paused"'))throw Error('WAVE1_BLOCKED');
    if(a.includes('"id":"wave1","state":"stopped"'))break;
    await new Promise(resolve=>setTimeout(resolve,12000));
  }
  let transient=0;
  for(const {id} of jobs){
    const prior=last.get(id);
    if(resume && !['queued','blocked','paused'].includes(prior?.state))continue;
    if(history.filter(e=>e.id===id&&e.state==='starting').length>=2)continue;
    if(stop()){record(id,'paused');break;}
    const cwd=path.resolve(root,'..','Gemini-'+id);
    record(id,'starting');
    try {
      if(prior?.state==='blocked' && fs.existsSync(cwd)){
        if(g(cwd,'branch','--show-current')!=='ai/gemini/'+id||g(cwd,'status','--porcelain')||fs.readdirSync(path.join(cwd,'local')).some(f=>f.endsWith('.txt')))throw Error('Check previous work');
        g(cwd,'merge','--ff-only','-q',base);
      }else{
        g(root,'worktree','add','--no-checkout','-q','-b','ai/gemini/'+id,cwd,base);
        g(cwd,'sparse-checkout','set','--cone','tools','tasks','accepted');
        g(cwd,'checkout','-q');
      }
      const folder=path.join(cwd,'local');
      const before=new Set(fs.existsSync(folder)?fs.readdirSync(folder):[]);
      const proc=cp.spawnSync(process.execPath,['tools/dispatch.cjs',id,'--send'],{cwd,encoding:'utf8',windowsHide:true,timeout:400000});
      const file=fs.readdirSync(folder).find(x=>x.endsWith('.json')&&!before.has(x));
      if(!file)throw Error('No new log');
      const info=JSON.parse(fs.readFileSync(path.join(folder,file),'utf8'));
      if(['MODEL_TIMEOUT','MODEL_UNAVAILABLE','ETIMEDOUT'].includes(info.error)&&!g(cwd,'status','--porcelain')&&g(cwd,'rev-parse','HEAD')===base){
        record(id,'deferred',{error:info.error});
        if(++transient>=2)break;
        continue;
      }
      if(proc.status!==0||info.changed||info.status!=='review'){record(id,'blocked',{error:info.error||'inspect'});break;}
      transient=0;
      record(id,'review',{result:file.replace('.json','.txt')});
    }catch(e){record(id,'blocked',{error:e.code||'inspect'});break;}
  }
}
run().catch(()=>record('wave2','blocked')).finally(()=>record('wave2','stopped'));
