# 交接紀錄 ｜ 2026-12-20 台灣

## C030 ｜ 2026-12-26 北岸鐵礦

基準 b7b975c。outputs/EchoVault-C030。過橋右轉，面向金色紋路按住左鍵。九段岩壁各出一鐵，兩鐵可在 B 行囊製作鐵鑿，自動加倍開採鐵礦速度。最深中央藏晶只領一次。行囊擴至 12 格，仍為單局。Windows -vaultCheck 通過，涵蓋擋路、放手取消、挖穿、工具扣料與防重、藏晶和舊關卡。礦區探針直接定位至北岸，未人工遊玩全程。

13:54 G692 後距舊週期不足 340 秒而停，19:13 確認 Google OAuth 與額度後從 G693 啟動 --batch 100，保留週額度 15% 停線。G693、694 已回，G693 原測試 CS0170，僅在 local/G693 初始化 o2 後通過 C#5 測試，未套用反射候選。原帳本在 Codex-C021/local/relay，勿重送。下次派工會顯示本輪次數與截止原因，離線測試及派工測試通過。

## C029 ｜ 2026-12-26 北岸搭建、石塔與日報回測

基準 d6a6a99，輸出 outputs/EchoVault-C029。兩堆木材各六份，北岸右鍵搭建、按住左鍵拆回。Windows -vaultCheck 及反射對照已執行。[玩法、實機截圖、測試數據與限制](C029.md)。保留暗室雙門檻和反射，溪谷略過反射相機。Gemini 第三批時窗已結束，307 項未執行，未自行重啟。

## C028 ｜ 2026-12-26 落日溪谷

基準 56deefa。Windows 試玩 outputs/EchoVault-C028。預設戶外，兩堆木料各三份，長按左鍵取材，靠近橋端右鍵續鋪五段，B017 驗相鄰。對岸兩座晶礦各兩顆，星門 E 入洞或 V 快速往返未開戰入口。材料和修橋狀態跨區保留，R 清除單局進度，換裝再戰仍留洞內。

Windows -vaultCheck 已實跑，移動採集、拒絕遠放、五段建橋、渡河、晶礦入包、傳送製作與原三路回歸通過，已檢視截圖。未人工完整遊玩。地景為程式生成的小型試驗區，岸邊及裝飾碰撞簡化，僅固定橋位，未開放任意改造地形、存檔或多人。

## C027 ｜ 2026-12-26 行囊與三條路線

基準 a784ccd，outputs/EchoVault-C027。在同一個暗室按 1 或走左側戰裂爪、燼眼，2 或右側旋轉三鏡，3 或中路打守衛。雙影和解謎各獎勵共四晶礦，完成後可按 3 接守衛。B 暫停並操作行囊，飾品單槽、護符、迅牙、藥水、預覽分解。Q 回血。重開清除單局用品。暫無永久背包、新地圖或獨立怪物骨架。

商務分支 cb6eb1f 與 d6c6368 兩批 48 組本機測試通過，B069–092 已派。選用 B010–013 與 B037、038、040，B045–068 仍隔離。Gemini G609、625、657 採用預覽、裝備保護與防重設計，未照搬另一套庫存。Muse 破甲殘片 pickup_marker 經 hash 核對 252 面，轉作雙影基底。兩敵共用基底，遠攻額外頭冠。

Windows -vaultCheck 三路入口、鏡柱移動解謎、連戰打斷與紅圈傷害、戰後停留、換裝分解喝藥、採礦和原戰鬥回歸通過。雙影測試有直接呼叫 Swing 和定位，非人工全流程。背包截圖為測試注入物資。

## C026 ｜ 2026-12-26 晶礦與護符

基準 da0540a。入口面向近處金色礦簇，長按左鍵 1.2 秒，放開取消。一次收兩顆，開戰前 E 製作一次性護符，優先抵消一擊，再用裝備盾。可略過。單局材料與護符隨重開清除，尚無通用背包介面和永久存檔。

商務交件 3a8f34d 在獨立分支，修正 B020 CS0675 後 16 組嚴格編譯測試通過。只接 B005、006、008、009、014、015，其餘未接。已續派 B021–044。Gemini G374 取 0.4 秒敲擊節奏，G378 取短時碎屑回饋，沿用本場景碎片，不引入第二套物理。Muse SG2-01241 core_diamond 由 tools/shard.cjs --ore 核對來源及 16 面，三顆組成礦簇。

第一次測試把出生落地時間算入採礦，失敗。等待落地後 Windows -vaultCheck 三頻率 30/60/144 Hz 均累積 500 ms，製作、防重、擋傷、守衛、掉寶、換裝及光束回歸通過。輸出 outputs/EchoVault-C026。未人工通關。

## C025 ｜ 2026-12-26 狂怒光束、重領保護與換裝比較

基準 14f30e1。獨立試玩 outputs/EchoVault-C025。參考 Gemini G454、G486、G518 的距離、預告、鎖定與掩體條件，改成單次判傷。換裝再戰時距離 3.15–8 公尺可啟動，追蹤 0.75 秒，鎖定 0.40 秒再發射，光束尾焰不重複扣血。第一戰不變。沿用 G607、G639 的預覽不改狀態原則，顯示移速、閃避冷卻縮減百分點差及護盾得失，尚無背包。Muse SG2-01241 的 guard_teeth 經 Blender 確認 192 面、無微小面，以 tools/shard.cjs --teeth 對應選項取出，用於蓄力旋轉。沿用自製材質。

商務分支 2f81204。B001–004 在 Windows C# 5 /checked+ /warnaserror+ 測試通過。B003 使用 Defeated 和 PickUp，沿用 Unity 命中計數。B002、B004 的攻速和暴擊規則保留隔離。B005–020 共 16 卡已發到原商務對話，細節見該分支 business/Batch02.md，待回收。Gemini G659 以後依看板為準。

可見視窗 -vaultCheck -screen-width 1280 -screen-height 720 通過，test-123824.log。驗證光束命中一次、側移、閃避、掩體、重複拾取、裝備切換及原 30／60／120 Hz 回歸。光束測試使用固定場景與合成輸入，未經真人平衡測試。包 SHA256 E765ED06AF74B95ADC2E50A84AC1B1365D0BF7F736951C24974452DA2D5D28C2。舊版可從 backup/develop-before-C025 另開工作樹。

## C024 ｜ 2026-12-26 碎晶裝備與再戰

本機 outputs/EchoVault-C024/Windows/EchoVault.exe。最終驗收 test-123212.log 通過。使用可見視窗 -vaultCheck -screen-fullscreen 0 -screen-width 1280 -screen-height 720，檢視 Screens/Reward.png 的數值和 F、R 選項。隱藏視窗 DX11、DX12 都會使 HUD 截圖全黑而被判失敗。內建 screencapture 模組只用於驗收。封裝 SHA256 為 7839062611AD8BD0BC5237AF1075893423E93EA8654CD1DB6A8FB41BDC5E6B22。原版可從 backup/develop-before-C024 另開工作樹。

從 C023 的 83ed237 分出。B001 取用 ai/business/B001 的 ace2fdc 兩份 C# 原碼，未合入雲端交接或私人資料。G291、G323、G339、G355 由 B001 審查，這輪採用 G307 的單次抽取、G355 重播、G536／G568／G600 的局內清理和保留已取得裝備原則。沒有套用整份補丁。Muse SG2-00071 新取 pedestal_pivot 的 364 個三角面，保留特製材質和升起動作，未新增碰撞。用 tools/shard.cjs 指定藏寶石龕原 GLB 及 --stand 重建。

守衛第七擊才抽取。拾取並登壇後，F 裝上並進入狂怒再戰，R 保留身上的重來。登壇後重開才推進種子。試驗值為首輪兩條，狂怒可有三條。移速提升 12–22%、閃避冷卻縮短 18–32%、每戰一次護盾。狂怒追擊速度 2.16 提高到 2.62，砸地後硬直 1.1 秒縮到 0.84 秒。維持七擊，無疊加，關閉遊戲不保存。B002–004 的預算、持久化與重播整合仍待後續驗收。這次的屬性數值不代表正式平衡。

使用 Windows csc /langversion:5 /checked+ /warnaserror+ 編譯 Unity/Assets/Vault/CrystalRoll.cs 和 tests/CrystalRollTests.cs，執行通過 10,000 種子與 10,000 重播。node tests/check.cjs 及派工測試通過。C024 Windows 新增護盾吸收、第二次受擊扣血、冷卻、位移、留裝與換裝驗證。測試用固定種子 177，實玩使用啟動時種子。單人內測未經真人驗收。

## C023 ｜ 2026-12-26 分段破甲、登壇和自助派工

先讀 [C023 審查與接手](C023.md)。Windows 獨立版通過 -vaultCheck，真人待測。G292、G297 部分採納，新增初篩 G532–659，Muse 採用踏板與守衛三件的合格子網格。未通過的整件、詞綴與其他候選保留待審。工作台從 Integration/Crew.cmd 開啟。商業帳號在 Codex-Business 的 B001–004 做打寶模組，主工程師勿重複實作。

## C022 ｜ 2026-12-26 回聲暗室戰鬥與掉落驗收

本機 Windows 試玩與操作說明在 outputs/EchoVault-C022/Windows，舊版仍在 outputs/EchoVault-Unity。參見 [C022 審查紀錄](C022.md)。採用 G277、G281–284 的部分建議、SG2-00071 的寶物幾何與 SlashFX MIT 著色器。批次初篩 G277–531 共 255 件，107 組雙檔純 C# 可編譯，18 件補丁行數錯誤。其餘尚未逐件驗收，勿整批執行。

Unity 6000.7.1f1、Windows DX12、RTX 4050 Laptop、1600×900 測試目標。最終 test-075810.log 為 C022 test PASS。通過縮放鏡面、遮罩、隔牆、移動、戰鬥、單次拾取、重來及 30／60／120 Hz 固定步長測試。六張畫面已檢視。入口 135 幀短測約 88.9 FPS。DX12 除錯佇列介面查詢回報 0x80004002，未見測試中斷。真人試玩及長時間壓測待做。

## C021 ｜ 2026-12-25 Gemini 本週派工與看板

從 C020 的 a853a0a 建立 ai/codex/C021 與唯讀派工用 ai/gemini/vault-week。前批 Codex-C002 的 G277–G280 已交件待審。G281–G284 讀取四段 C020 原始碼審查鏡頭、戰鬥、移動和水面反射。之後 143 個單人主題各有核心、Unity 接合、黑箱測試、效能與故障、體驗驗收五種獨立提案。候選規格不代表已確認新玩法。

本次依玩家要求可用到週額度歸零。Google OAuth，停用額外點數，只限本週。台灣時間 12/26 13:58:46 重設，提前 340 秒停止接新單。短期額度耗盡等重設後重查，單題 300 秒逾時，320 秒外層上限，失敗換單，十分鐘後最多補試一次。格式不全保留待查。帳號或額度持續無法核對會停線。未授權自動跨週。

在 Codex-C021 查看 local/relay/index.html，歷史見 local/relay/events.jsonl，額度快照在 quota.json。live 為派工程序 PID，運作中勿重啟或刪鎖。如需暫停，建立 local/relay/STOP，當前呼叫結束後生效。保留成果與日誌，續接前先核對截止時間、最後事件、實際程序及結果，禁止重送已交件。只審閱 local/relay/results 文字，隔離測試後才採用。不要提交本機回覆與用量。

在 C021 跑 node tools/vault-queue.cjs 核對 719 張規格，node tools/vault-relay.test.cjs 驗證 16 項派工邏輯。首輪實測已從原佇列自動接續 G281，22:23:44 收到 VaultGameAudit.md 文字提案，22:23:48 自動派 G282，723 個本機看板連結皆可定位。完整執行狀態以看板為準。沒有變更遊戲程式或存檔。

## C020 ｜ 2026-12-23 回聲暗室 Windows 獨立試玩，待真人確認

分支 ai/codex/C020 從整合基準 7e51214 分出。依玩家要求保留 Blender 原創場景，工具和重建方式見 docs/C020.md。採美術頻道的入口留白、靠近喚醒和雙拳預告。未接既有世界或存檔。G277 停線未重派。

Unity 6000.7.1f1、RTX 4050 Laptop，build5 的 play5.log 與 play5default.log 均為 C020 test PASS（local/Vault）。Direct3D 11 / 12、1600 × 900 離屏入口 135 幀約 90 FPS（上限 90）。七次命中、掉落拾取和登壇，以及 30、60、120 Hz 的跳躍、閃避、受傷倒地與重置已自測。畫面複核修正了入口被背牆晶簇擋住、靠牆披風遮擋、戰鬥視角偏低及祭壇泛白。靠牆過近暫隱角色。四張無 HUD 的 Unity 圖與本機試玩版見工作區 outputs/EchoVault-Unity。

尚待玩家驗證滑鼠靈敏度、首戰辨識、長時間效能與主觀畫質。旅人採分件動畫，敵人與聲音為試作。未合併、未公開。

## C019 ｜ 先試操作

ai/codex/C019 從 C018 分出，保留主線。Trial-24a2KV 完成 Windows 打包與 16 項 Unity 自測，桌面兩個入口。鍵鼠與 RT 模擬 30/60/120 FPS。冒險與 -sparring 練習分開寫入。實機截圖確認新版生命、倒數與跳躍提示，真人手感與實體手把尚待驗證。

Gemini CLI G267、G268 已回傳審查建議，批次交件後停止。戰鬥頻道 GPT、Gemini 兩輪討論及測試頻道回饋用於彈回、青核、挖掘中斷及生命標示。後續觀察新玩家第二次橫掃的反應，評估揚塵和聲音能否取代部分文字。保留週額度，勿自動開新輪。

## C018 ｜ 獨立開局試玩，待真人盲測

Windows Trial-6yMADD 於 1280×720 實機截圖；首包 0gSB1V 提示擋車及冷爐裁切，擴大視野並移動提示，已重驗 15 項 Unity 場景，世界測試、66 組模組、3 組資料與 217 任務檢查通過。未驗真人鍵鼠及實體手把，車道直線，沒有金屬錠或繞道。開局可跳過。測試請先問「你想做什麼」及「車為何停下」，不要先講解。

圓桌建造與物理有 GPT、Gemini 的回覆，測試頻道有 GPT 的停車辨識建議，已記入決策。G253–260 為候選稿，G261–266 是後續操作候選，實際狀態看 Codex-C002/local/wave2/events.jsonl。下一輪先查額度及已回傳成果，勿重送。

## C017 ｜ 礦場再戰，待真人試玩

Windows Trial-o9rzyx。14 項 Unity 場景檢查、世界測試、66 模組及 3 組資料檢查通過。前一包 GVh10K 有材質初始化順序問題，且晶刺測試向右撞上地形的可能性高，已改為逐幀正常速度後退，驗證離開落點。新版截圖確認金屬材質與跳躍提示。跳躍測試採控制器分步抬升，鍵盤、實體手把時機與多人尚未驗收。存讀檔與試玩方式見 P1。

Gemini G231–240 已回傳，僅擷取合適的設計與測試思路。新時窗派出 G170、G213 與 G241–252，查看 Codex-C002/local/wave2/events.jsonl 核對狀態。G213 只做獨立公會提案。看板改按實際執行狀態優先。

## C016 ｜ 風壓遺室，待真人試玩

試玩路線及存檔見 docs/P1.md。Windows Trial-58cyCp 通過 13 項場景檢查。首包 V0IT35 預覽發現風口被樹擋住，已排除區域植被，重建後核對預覽。GaleTests 含同材重建、保床、舊檔、掩體、領獎寫入失敗、磨損與重載。ZIP 共 165 個檔案，已逐項解壓讀取。仍需真人測窄門、手把、預警與詞綴強度，部分室頂露天，仍用原型美術。

Gemini CLI G226–230 由 Codex-C002 b98d27c 派發並已全部回件，隊列停止。參考 G226、228 補測及提示，其他為候選，未直接合併。下次先核實授權時窗和額度。維持單人優先。

## C015 ｜ 回聲暗室，待真人試玩

基準 0116df9。見 [路線與操作](P1.md)、GDD P08。Windows 本機入口 Codex-C015/local/Trial-Wjwzc9/Builds/StarGate.exe，壓縮包 local/MistVale-C015-Windows.zip 165 項讀取通過，SHA256 17BFBB557E82E65ADC0C824172DB936E746AD37B8111929808C0AE8BCA835173。不要使用早期 C015-internal.zip。首包確認開箱，第二包 EiGLR2 新增角色實走與聲光回饋，發現重建地形後樹木長進階梯，最終 Wjwzc9 排除範圍並以 preview.png 確認。Unity 6000.7.1f1 Windows -trialCheck 共 12 項，ECHO_PASS 包含二次敲鐘、階梯碰撞、角色下樓、開匣重讀與感應礦石。node tools/check-world.cjs 世界 21、模組 66、資料 3 組通過。實體手把、新手盲測、異機及長時效能待驗。裝飾無碰撞，美術仍為試作。

存檔 0x50410107 於地形後寫入開門、圖紙、工單存在旗標，及已放回原材質的格子，再視需要寫入原工單。未使用新狀態沿用舊格式。C014 及更早檔未保留原材質回填來源，遷移時無法辨識，舊檔本體不動。開箱存獨立檢查點，F9 以本機檔案時間取較新檔。請保留原檔及 .previous。撤銷、滿包、存檔失敗、誤材、床、重刷、天然來源、損壞重製、版本遷移見 EchoTests。

Gemini CLI 派工分支 Codex-C002 f31c590，限 G214–225 單人候選，沿用核准時段與訂閱護欄。G214、G215 的案例與選礦原則已轉寫，G216–218 部分概念用於聲光提示與單次領取，不自動套用候選補丁。Claude 及 Gemini 網頁版另行複核提示、找礦與防刷，採納範圍見戰鬥與打寶頻道。其餘回件按 local/wave2/events.jsonl 逐項審查，保留多人暫緩。

## 最新順序 ｜ 單人優先

先按 [單人試玩計畫](PLAN.md) 改進探索、戰鬥、打寶與再次探索。wave2 已設 STOP，保留回件，未開始的多人任務暫緩。Claude 的測試頻道委託改為單人新手體驗，尚未取得回覆。舊的雙人審查單保留作日後參考。

## C014 ｜ 內部單人版，待畫面和真人驗收

基準 b7fe1cd。見 [試玩操作](P1.md)、[線上規劃](COOP.md)、GDD P07 / A11。回件 G199、204、205 經審查重寫整合，採送達才結單。StudioChat 工業頻道 Gemini 提醒暫領遺失風險，保管數與在途步數存入同份 0x50410106 存檔，未開工沿用 05。完成和披風由進度推導。測試建立守衛勝利前需先揭開封印，固定採礦樣本避開青晶。

Codex-C014/local/all.log 世界測試 20 組、模組 66、資料 3 組通過。Trial-OBRDM3/smoke.log 含 LIGHT_PASS 和既有十項。隱藏預覽灰畫面，顯示視窗自動審核遇限，未驗收畫面、手把、長時效能或異機。內部 ZIP 165 檔可讀，SHA256 935BD2ECBF8C295022EA6EE8EF7B4ABA560F28250211540B019131D3CDF475C5。未公開，未部署多人。

Gemini G169 已回件，G170 登入前檢失敗。本人核准新一輪，重查 OAuth 和額度通過。Codex-C002 b35cdad 排 G206–213 優先，再續 G170 起，週餘額低於 18% 停派。狀態以 Codex-C002/local/wave2/events.jsonl 為準。Claude 免費版只備妥人工審查單。

## C013 ｜ 兩條探索路線，待真人操作

基準 e3663a1，試玩入口 Codex-C013/local/Trial-B9EdVT/Builds/StarGate.exe。操作和已知限制見 [P1](P1.md)，設計見 GDD P06。採用圓桌 12B 掃描、切斷刻痕、回震、木閘古鐘與晶獸找礦。首包 Trial-hh0ONt 發現第三人稱擋住刻痕，調整為肩側攝影機。StudioChat 戰鬥頻道 Gemini 指出回震訊號不足，增加逆向刻痕、停轉和反擊倒數。第二包 smoke.log 有 TRACE_PASS 與既有九項，local/all.log 包含 19 組世界測試、66 個模組與 3 組資料檢查。實體手把、長時效能、陌生玩家能否看懂待驗證。

派工分支 Codex-C002 提交 c506d50，G152 完成後先排 G198–G205，再續 G153，仍用同一授權額度時段。已將 G198 八組情境轉成世界測試，位置以整格界定，回震只給機會，不採用自動獎勵。採納 G200 的首響記錄原則，直接從現有格子判定水閘，無第二份地圖。G199 以製造20盞當成可領獎，尚缺送達狀態，等 G204 一起審查。G201 的多出口生物行為與後續回件須另驗，本版只演示固定通路。佇列輸出不自動合併。舊版記錄如下。

## C012 ｜ 護礦機械，待真人試玩

基準 09f4e50，啟動 Codex-C012/local/Trial-vQR3j3/Builds/StarGate.exe。方向見 GDD A10、P05，操作與存讀限制見 [P1](P1.md)。本機 StudioChat「戰鬥與打寶」有 GPT、Gemini 的原始意見與 Codex 取捨紀錄。接入 G059。初包 Trial-DgPn6d 已看預覽，依 Gemini 的公平性意見加入實際遮蔽與出圈提示、放寬反擊範圍、近床保護及觸發前警告。第二包 smoke.log 通過 KEEPER_PASS 和其餘八項。QuarryTests 驗證三擊、反擊上限、撤退、牆、震波及勝利存讀。仍需真人檢視視野遮擋、難度、反擊手感與探索動機。沒有改變正式死亡規則。新開對話可主動在圓桌討論具體設計分歧，遵守費用與資訊界線。

## C011 ｜ Gemini 驗收資料與探索試玩

基準 3a47a99，試玩入口 Codex-C011/local/Trial-Q5sjiu/Builds/StarGate.exe。G022 鏡頭與 G063 線索已接入。G081–G137 回件狀態、限制見 [審查表](ReviewVectors.md)，G138 起屬下一批提示文案，不自動合併。操作見 [P1](P1.md)。local/all.log、local/vectors-Oloulz 及 Trial-Q5sjiu/smoke.log 為驗證紀錄。Windows 自動測試通過 CAMERA_PASS、DISCOVERY_PASS 及 C010 既有六項。待玩家實測窄洞視角、提示方向、長時效能和手把。未進行美術改動。

## C010 ｜ 固定整格，正常遊玩停用花渡

同層 Codex-C010/local/Trial-6ZWElA/Builds/StarGate.exe，基準 9264cc0。截圖 Trial-WSf0GQ 是 C005 舊實驗版，C009 仍有花渡計數無限增加的問題。移除一般模式的花渡物件、循環、路徑更新及提示，保留診斷專用測試。按 A09 維持固定整格及按住挖掘。手動玩感待確認。C010 的 FieldPackTests 包含舊站點採集、改建與存讀，local/all.log 通過，Unity smoke.log 的 SANDBOX_PASS 已驗證接通後沒有自動運送。詳見 [P1](P1.md)，舊檔限制亦見該頁。後續開發不把花渡列為已確認玩法。

## C009 ｜ 隨身製造與耐久，待真人試玩

先前試玩入口在同層 Codex-C009/local/Trial-coBO1Z/Builds/StarGate.exe。操作與限制見 [P1](P1.md)。原六景美術目標保留，依本人指示延後美術，未調整世界觀。以下舊版試玩路徑只供回溯。

基準 aaa2214，任務見 [C009](../tasks/C009.json)。採用 G011、G013、G052。舊存檔推算庫存無法反映已耗用的製造材料，改為同檔保存背包與耐久並測舊檔遷移。Gemini 經本機聊天室介面獨立審查製造及存讀片段，未指出材料複製問題，未涵蓋全部相依程式，紀錄在 Codex-C009/local/workshop-review.txt。初次紀錄因目錄尚未建立而失敗，建立後連同存讀片段複核。測試初版將 IEnumerable 誤當陣列，改用 Any。

Windows Unity 6000.7.1f1。local/all.log 記錄 16 組世界測試、66 個模組、3 組資料一致性檢查。新版 smoke.log 包含 CONTACT_PASS、PACK_PASS、CAMP_PASS、CRAFT_PASS、GRID_PASS。初包 Trial-M1pYLL 的選取辨識度低，第二包加括號並擴充敲擊、讀檔與修理驗證。測試為自動執行，真人操作、實體手把及長時效能待驗。下一步審查 G081 起回件，再依 GDD 串接死亡重生與掉落回收。不得自動合併回件或開新額度時段。

## 歷史紀錄

歷史試玩版 C003 霧嶺谷。本人選 C 混合體素。從 Codex-C003/local/Trial-YK1EWt/Builds/StarGate.exe 啟動，勿用首輪有著色器錯誤的 Trial-xX1K7i。已修正 DirectX 保留字問題，使用獨立存檔。Windows 實機測試 smoke.log 顯示 HYBRID_PASS casts=36 chunks=9 dig fill grid。離線讀回 310,497 取樣一致。實機輸入與畫面、長時效能、地形邊界與手把仍待驗收。見 [操作說明](P0.md)。

**P0 進行中**　[本人確認 AACA](../accepted/D002.md)。[試驗場操作、存檔和測試](P0.md)。美術沿用原六景，主角重設延後。Unity Hub 4.0.3 安裝完成，編輯器選用 6000.7.1f1。開發用量取自 Antigravity CLI，手機 Gemini 顯示的重設時間不同。任務日誌留在各工作樹 local，不主動回報用量。

|卡|狀態|證據與下一步|
|---|---|---|
|[R001](../tasks/R001.json)|分析已審，規格有偏差|[審查](../accepted/R001.md)。回覆 661 字元含格式與換行，超過 550 目標，保留原文，不重送。|
|[D001](../tasks/D001.json)|準備交付|主庫標籤 prep-v1 與同層 Backups/StarGate-prep-v1.bundle 為基準。用 git bundle verify 和獨立還原驗證。|
|[D002](../tasks/D002.json)|已核准|AACA，見決策原文摘要。|
|[C001](../tasks/C001.json) 與 [G001](../tasks/G001.json)|通過|座標與提示資料已合併。|
|G002、G003|離線測試通過|先重現土變岩石再加入 SG02 校驗。9 項非法存檔拒載。|
|G004|部分驗證|Windows XInput 模組在未接手把時測過啟動事件，以簡化數學替身測試 25 組搖桿值，未測實體。|
|G005、C002|Windows 已打包，待真人試玩|Unity 6000.7.1f1。修正無效套件與建置時遺漏的著色器。node tools/check-world.cjs 通過，Windows 啟動測試 TRIAL_PASS casts=36 chunks=9。三次視角切換、出生落地、放置和移除碰撞皆通過。實際操控、效能及手把仍待驗收。|
|G006–G017|12 份回覆待審|原始補丁在各工作樹 local，無自動套用。|
|G018–G197|第二批已啟動|2026-12-19 18:58 台灣開始。依 Codex-C002/local/wave2/events.jsonl 判斷最新進度。只在一個五小時時段內執行，約到 23:58 前，結束前保留派工緩衝。|

## 本機看板與續接
留存 Codex-C002 工作樹。試玩檔為該目錄 local/Trial-uSDwe2/Builds/StarGate.exe，同目錄上層有 build.log、smoke.log、play.log。不要誤用較早的測試目錄。遊戲未正式發行。

在 Codex-C002 開啟 local/wave1/index.html 看合併佇列，讀取模型群組額度的程序每分鐘查詢一次，六小時後結束。之後雙擊同工作樹 Gemini-Status.cmd 可手動查詢並再次開啟。只顯示最近一次成功查詢的時間與剩餘量。不要在 main 直接啟動，因為 local 資料不會跟著 Git 轉移。

第一批指定 gemini-4-neon-low。之後改用 gemini-4-neon-medium。僅 G018–G197 放寬五小時下限為剩餘至少 1%，週下限仍為 15%。需暫停在 Codex-C002/local/wave2 建立 STOP 空檔，當前一張回傳後停止。每張僅送一次，CLI 失敗或額度不明會中止。不得盲目重送已派卡。新時段未授權自動續跑。

## 準備階段本機快照（安裝 Unity 前）
Windows 筆電，i7-12700H、32 GB、RTX 4050 Laptop 6 GB，C 槽約剩 276 GB。Node 26.15.1。Git 2.56.0.windows.4 由 Codex 內附，普通終端未在 PATH 找到。當次路徑如下，更新 Codex 後重查。

~~~powershell
$env:STUDIO_GIT = 'C:\Program Files\WindowsApps\OpenAI.CodexPrimaryRuntime.v26-1218-836-0_26.1218.836.0_x64__3k8sg7r9htsxt\dependencies\native\git\cmd\git.exe'
$env:Path = (Split-Path $env:STUDIO_GIT) + ';' + $env:Path
git worktree list
node tests/check.cjs
~~~

未在檢查位置找到 Unity、Godot、Unreal 或 .NET SDK。已有執行環境及舊編譯器，尚未驗證遊戲建置。Git 主庫 StarGate 無遠端，兄弟目錄 Codex-D001、Gemini-R001 是隔離工作樹，保留已完成工作現場。新卡從最新 main 開分支。外部 GameStudio 是舊 API 路線，不啟動、不放進本庫。

## 決策日誌
- ADR-01 保留設計原稿，技術設計獨立待審。C 管架構、核心、整合、驗收，G 接獨立實作、內容與測試。檔案衝突時先凍結共同介面。
- ADR-02 原 Gemini CLI 0.74.1 仍在，舊設定指向 API key，未使用。[Google 個人帳號遷移公告](https://github.com/google-gemini/gemini-cli/discussions/28017) 後改用 Antigravity CLI 1.6.1。執行檔在 %LOCALAPPDATA%\agy\bin\agy.exe。已驗證 SHA512、Google OAuth 登入與真實 [headless](https://antigravity.google/docs/cli/headless/) 呼叫。依 [點數設定](https://antigravity.google/docs/cli/credits/) 在本派工程序指定 useG1Credits=false。非全域帳單上限。未啟用 Claude。
- ADR-03 Google OAuth 成功，CLI 顯示模型池未顯示訂閱名稱。需本人核對是否為 Pro 帳戶。模型要求 gemini-4-neon-low，回應未另報實際模型 ID。R001 一輪約 23 秒，輸入 12,827、輸出 2,053、合計 14,880 token，thinking 1,587 不重複相加。CLI 額外上下文顯著，後續合併相關小問題，勿用模型做機械檢查。
- 快照。Google 五小時、每週餘額均從 100% 顯示為 99%，百分比有取整。Codex Plus 當時五小時已用 26%、每週已用 22%，未取得單卡 token。不得換算為固定每日額度。R001 無改檔，僅證明文字派工、回傳、紀錄通路。自動改碼、完整遊戲測試與長期配額仍未驗證。

## 後續更新格式
日期、任務、基準與分支、狀態、已完成、測試指令及結果、問題與重現、剩餘工作、負責人、token／額度、人時、核准紀錄。若額度中斷，保留已審補丁和未提交差異摘要，先查現場，勿盲目重跑。

## C005 | E 試作待體驗
Codex 於 ai/codex/C005 自 26380ee 建立。已驗證世界測試與 Windows GRID_PASS，含 36 條碰撞射線、六格距、開通、送達、拆路及復原。純邏輯另驗繞行、旋轉貼上、備份與讀回。執行方式與限制見 P0。獨立試作，未獲正式設計確認。待玩家評估建造精度與遊戲辨識度，未驗證長時間效能、手把及完整文明循環。未新增付費服務。

## C006 ｜ 固定格距與挖放
本人確認 D/B/B/C，詳見 GDD A09。自 941fd83 分出 ai/codex/C006，Unity 仍保留 C005 原始格資料結構，但玩家只用固定整格。取消平面投射與目標框，保留中央準星。按住逐格挖掘，接面、角色、遮擋、距離逐次檢查。覆蓋率見 BlockWorkTests、ValleyView.CheckScene 及 P0。Windows Trial-XB7TnW 通過 CONTACT_PASS、GRID_PASS、check-world.cjs 與獨立敲擊畫面檢查。早期 Trial-zY7YUC 的裂紋著色器編譯失敗，請勿用該包。實體手把、聲音聽感與長時間遊玩待驗。尚未完成建築零件、居民施工、用途辨識、完整支撐模擬及工具系統。未新增訂閱或付費服務。

## C007 ｜ P1 採集背包試玩
基準 cd74540，ai/codex/C007。已盤點 G006–G080 共 75 份，見 Gemini-review.md。採用 G010 的 Inventory 與配套測試，僅使用固定材料定義。詳見 P1.md。Unity 試玩 Trial-7UuFMh 通過 CONTACT_PASS、PACK_PASS、GRID_PASS，另檢視 preview.png 材料列。尚需真人試玩及手把驗證。原派工時段到期，不自動續跑。單次 Gemini 片段複核見 local/review-C007.txt。前兩項多格和覆蓋疑慮由既有前置條件擋下並補測。第三項異常中斷風險，Set 對有效固定陣列沒有正常業務拒絕路徑，資源耗盡等致命例外不保證記憶體交易復原，檔案以校驗、暫存及前版備援保護。

## C008 ｜ 2026-12-20
基準 4b5f92c。G006–G080 初審結果見 Review75.md，後續 G081 起仍由獨立佇列處理。G015 修正重力與側流順序，G030 修正測試短路。C008 首次打包遺漏 Rebuild，已還原並重新打包。Unity Trial-0Qudqx 通過 CONTACT_PASS、PACK_PASS、CAMP_PASS、GRID_PASS，已檢查預覽圖。Gemini 單次覆核床位存讀及落點，未指出重大缺陷。真人遊玩、手把、效能基準、死亡與合成尚待驗收。先做庫存帳本遷移，接著串 G011 與 G052。
