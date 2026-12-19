# 開發與接手規範

2026-12-19 本人更新。優先交由 Gemini 實作獨立工作。一般模型足夠時維持原設定，若需高或極高推理先說明用途和收益，等本人決定。用量留在本機紀錄，平常不主動報 token，接近限額、付費或阻塞才提醒。D002 已核准，見 accepted/D002.md。

先讀 docs/STATUS.md，核對 Git 分支、任務卡及未提交差異。本人決策優先，設計見 docs/GDD.md 和 design 原稿。原稿不可覆寫。重大設計、核心架構、任何費用、安全風險、不可逆操作、外部公開均等本人明確同意。D002 尚未批准時不得開始 P0。禁止模擬其他模型產出。

## 每階段十步
1. 對照 GDD 編號與批准範圍，列出玩家要完成的行為。
2. 設計契約、失敗路徑、相容性與復原方式。
3. 拆 tasks/字母三位數.json，指定 id、provider、goal、files、depends、context、constraints、expected、acceptance。列相對檔名、排他寫入範圍、依賴與可重現驗收條件。審查卡只讀。
4. 各自從乾淨 main 的指定提交建立 worktree。先完成相依卡，平行卡不得共寫檔案。共享契約由 C 先凍結。G 交補丁，C 檢查路徑、用途和依賴後才手動套入隔離區。
5. 跑單元、邊界、故障注入與存讀回歸。測試資料固定種子，記錄指令、結果及環境。
6. Codex 讀完整差異，查安全、成本、效能、授權、資料一致性與測試盲點。未信任輸出不得自動執行。重要自寫模組另安排獨立審查。
7. 缺陷記最小重現、根因、嚴重度、修正和防回歸測試。保留功能，禁止以刪功能關單。
8. 審查和測試通過才整合，明列檔名提交，main 再跑一次。禁止強推、清工作樹或覆蓋玩家變動。
9. 打包實玩，記錄裝置、路線、卡點、效能與存讀。工具卡改做真實命令或復原演練。真人未試不得聲稱通過。
10. 回報 ID、基準提交、修改檔案、測試與證據、已知問題、未完成、用量、人時及重做。更新 STATUS、決策與風險，通過才由 C 寫 accepted/ID.md。狀態依序為待核准、就緒、執行、待審、驗收。阻塞時保留分支、失敗摘要和下一步。

## 程式與資料
UTF-8，兩空格 JSON，C# 四空格、公開型別方法 PascalCase、參數 camelCase。Node CommonJS 用 camelCase。目錄依模組，UI 不直接寫世界。資料鍵用小寫命名空間如 item.ore，顯示文字走語系表。每次修改儲存格式附版本、遷移與舊檔測例。禁止把金鑰、OAuth、個資或完整提示日誌提交。僅提交審過的必要回覆。

## 派工（PowerShell，在主庫）
Git 不在 PATH 時，指定已驗證的 Codex 內附 git.exe 完整路徑至 $env:STUDIO_GIT，並將其目錄加入當前程序 PATH。Node 只用標準庫。下例待 D002 通過並提交後使用。先檢閱 preview 再決定送出，禁止重送 R001。

~~~powershell
git worktree add -b ai/gemini/G001 ../Gemini-G001 main
Set-Location ../Gemini-G001
node tools/dispatch.cjs G001 --preview
node tools/dispatch.cjs G001 --send
~~~

Codex 卡用 ai/codex/ID 手動執行，支援預覽。Gemini 由 Google agy OAuth 執行，僅傳任務 JSON 和限制文字，CLI 自有上下文另計。plan、sandbox、停用斜線命令及禁工具指示屬多層限制，worktree 只隔離修改，無法替代系統權限隔離。只在可信乾淨分支執行，勿放秘密。回覆存 local/時間戳檔，JSON 記基準、日期、用量及錯誤。非零退出、空回覆、意外改檔一律停審。前置檢查失敗從終端記入 STATUS。中斷留鎖時先確認無進程再人工處理。

providers 使用 (prompt, log) → 文字，只有 gemini 啟用。新供應商需另核准、獨立認證與額度檢查、失敗測試。無 Claude、API 或自動轉單。最多 C 與 G 各一張並行。G 共用 Git 鎖，模型 150 秒、程序 175 秒、各前檢 20 秒，自動重試零次。故障定位後人工最多補跑一次。五小時或週餘額低於 15%、未知、授權異常都停送。Codex 手動檢查限制，接近耗盡先交接。依通過驗收的實作卡預估工時觀察 G/C 約 70/30，按品質與返工調整。禁止代理互叫與購點。

## 備份
在 main 驗收後建立唯一版本標籤，執行 git bundle create ../Backups/新檔名.bundle --all 和 git bundle verify ../Backups/新檔名.bundle。以 git clone -b main ../Backups/新檔名.bundle ../全新還原目錄 驗證，重跑測試並核對提交。復原優先用新目錄。要撤銷整合，在新修復分支 git revert 指定提交，合併提交先確認主父節點，測試審查後再合回。未提交、忽略檔及外部工具不在備份內。同磁碟無法防硬碟損毀，異地備份須另徵同意。
