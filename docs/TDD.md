# 技術設計 0.1 ｜ 待批准的工程方案

## 邊界
PC 離線原型先測 Unity + C#，備選 Godot。引擎負責畫面、音訊、碰撞、裝置與資源載入。規則層只用資料、ID 和固定模擬步，不儲存場景物件。先單程序，保留同一組命令供未來權威伺服器驗證。AI 只在開發時使用，玩家執行遊戲不需雲端 AI。

資料流由鍵鼠、手把與 UI 產生意圖，經命令佇列、權限及版本驗證，套用至世界，提交後發布事件給畫面、音效、任務與存檔。三個鏡頭只切換輸入和呈現。讀取事件不可再發放相同獎勵。

|模組|唯一寫入責任|讀取與驗證|
|---|---|---|
|World / Streaming|種子、區塊變更、碰撞版本、局部水體與支撐|讀取載入範圍，跨界重建相鄰面，忽略過期工作結果|
|Actor / Survival|位置、體力、床連結、生存、技能與寵物|讀地形、裝備和世界設定，落點須有支撐和淨空|
|Items / Economy|實例、容器、所有權、耐久、掉落與交易|檢查容量、重量、材料鎖、版本和權限|
|Combat / Loot|命中、傷害、掉落抽樣請求|種子加事件序號重播，交 Items 一次入帳|
|Craft / Logistics|配方、庫存目標、運輸預留與電力|共用 Items 交易，偵測循環配方，避免重複補貨|
|Travel / Story|門端、探勘、觸發紀錄、任務進度|目標先載入再轉移，失敗留原地。未接任務也保存世界事實|
|Society / Ecology|群體、居民、外交、科技與遠區更新|近景個體、遠景彙總，載入前後資源守恆|
|Persistence / Network|日誌、快照、遷移、連線順序|伺服器重新驗證命令。未知新版唯讀拒載，保留原檔|
|Presentation / Content|鏡頭、焦點、HUD、語系、藍圖與素材表|讀取快照，按動作名稱綁定裝置。資料包依版本及 ID 驗證|

## v1 介面草案
下列是型別契約，尚無遊戲實作。Id 是不可重用的不透明字串，Count 為非負整數，Tick 與 Revision 為單調遞增整數。磁碟大整數用十進位字串。世界以區塊座標加局部格定位，負座標採向下取整。球面重力方向由世界提供，預留跨星球的局部座標。

~~~text
ChunkKey = (worldId, bodyId, x, y, z)
Item = (instanceId, definitionId, ownerSlot, count, durability, affixIds, revision)
Command = (requestId, actorId, expectedRevision, action, payload)
Result = Ok(revision, events[]) | Rejected(code, currentRevision)
World.Edit(chunkKey, cell, materialId)
Items.Move(instanceId, source, destination, count)
Craft.Make(recipeId, count, inventoryId)
Factory.SetTarget(recipeId, count, depotId)
Actor.BindSpawn(bedId)
Travel.Use(portalId)
Save = (schemaVersion, generatorVersion, contentVersion, seed, tick, revision,
        chunkDeltas, actors, items, structures, portals, orders, facts, processedRequests)
~~~

所有變更用 Command 包裝。先查 requestId 與原請求是否相同，重送已成功操作只回傳原結果。版本過期、權限不足、缺料、容量不足、目標未就緒分別回傳 Stale、Denied、Missing、Full、Unavailable，零部分寫入。每次跨模組操作由同一交易提交。拆裝、死亡和傳送在同一 tick 依序處理。有效實例只有一個位置，耗盡的實例保留撤銷紀錄，神器事件需另驗身分。工廠需求量取 max(0, 目標 − 現貨 − 在途 − 已預留生產量)，三類數量互斥。

## 可靠性與效能實驗
- 先持久化有序交易日誌，快照寫暫存檔並驗證後原子替換，保留上版和必要日誌。只重播快照之後已完整提交的交易。注入斷電、磁碟不足、損壞尾端及重複請求。遷移用副本測試，禁止覆寫唯一存檔。
- 離開區塊前保留差量，讀回時套用相同生成器版本。近區優先碰撞，遠區降低細節，傳送等待目標就緒時仍可取消。水量測來源、流出、蒸發和邊界交換。支撐預設簡化，完整模式獨立測量。
- 延用 V0.8 同種子、插電、1080p 中畫質打包版三次，報中位與最差。32³ 為起始實驗，跨界編輯千格加鏡頭縮放，暫訂幀時間 p95 ≤22 ms。記錄碰撞、建網格、主執行緒、記憶體與顯存。兩據點傳送 20 次，背包、地形、床及門差異須為零。手把走完補貨、切長字串、焦點不丟失。以上都尚未量測。
