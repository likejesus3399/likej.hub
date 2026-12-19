# 專案工作規則

## WPF 程式修改後一定要發佈並重啟

- 只要修改了 `src/Likej.Hub` 或 `src/Likej.Hub.Core` 的程式碼，除非使用者明確說不要，預設在完成建置與測試後執行：

  ```powershell
  .\publish.cmd -Run
  ```

  這個指令會關閉執行中的 Likej.Hub、重新發佈單一執行檔到 `bin\Likej.Hub.exe`，並啟動新版本。

- 不要只跑 `dotnet build` 就當作完成；`dotnet build` 只產生 `bin\Release` 下的開發輸出，不會更新實際使用的 `bin\Likej.Hub.exe`。
- 發佈後要確認：
  - `bin\Likej.Hub.exe` 的 `LastWriteTime` 已更新。
  - `Likej.Hub` 程序存在，且 `StartTime` 是這次發佈的時間。
- 若只是文件、韌體、路由器腳本或測試腳本變更，不需要發佈 WPF 程式。
- 發佈會包含目前工作樹的程式碼；若工作樹有使用者尚未提交的變更，先確認那些變更也要一起發佈。

## 提交與推送

- 完成一輪工作後，依全域規則自動 commit 並 push 到 `origin` 目前分支。
- 只提交自己的變更；使用者資料（例如 `settings.json`）、密碼、QR 圖與 `bin` 產物不要提交。
- 推送前先看 `git status`，確認沒有把不該提交的檔案加入。
