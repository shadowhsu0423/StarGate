# StarGate ｜ 星門彼端的生活（暫名）

**Windows 內測 C029 ｜ [落日溪谷玩法、實機畫面與測試](docs/C029.md)**
先採木搭橋，再到對岸搭階開箱。也可以直接進入暗室挑戰雙影、鏡柱或守衛。

![落日溪谷](docs/screens/C029-Valley.png)

開發進度見 [STATUS](docs/STATUS.md)。舊版 [山谷測試場](docs/P0.md) 保留供比較。此分支提供原始碼與重建說明，遊戲執行檔留在本機。

|想知道什麼|從這裡開始|
|---|---|
|玩法與定案界線|[GDD](docs/GDD.md) · [原始企劃和試算](design/Game-Design-v0.8.html) · [美術板](design/A-Concepts.png)|
|現在做到哪裡、費用、待決議題|[進度與決策](docs/STATUS.md)|
|何時能玩、誰負責|[里程碑與風險](docs/PLAN.md)|
|資料如何保存、模組怎麼接|[TDD](docs/TDD.md)|
|派工、測試、復原|[開發規範](AGENTS.md) · [任務卡](tasks/)|
|Gemini 實際產出|[審查結論](accepted/R001.md) · [原文](reviews/R001.txt) · [用量](reviews/R001.json)|

接手時先看 STATUS 和 AGENTS，再讀任務指定章節。若缺少原選項對照，保留原文並列待查。勿把範例、舊估算、美術板或 AI 意見直接當作需求。離線檢查可在本目錄執行 `node tests/check.cjs`。
