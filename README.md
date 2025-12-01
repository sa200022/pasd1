
帳號密碼登入系統


How to Use（快速開始）
1️⃣ 下載並啟動後端
git clone https://github.com/sa200022/pasd1.git
cd pasd1/AuthSystem
dotnet run



啟動後你會看到類似：

Now listening on: http://localhost:5xxx


這個網址（例如 http://localhost:5173
 ）就是前端頁面位置。

2️⃣ 開啟前端頁面

打開瀏覽器 → 輸入：

http://localhost:5xxx


你會看到登入 / 註冊的主頁面。

🧪 測試方式（面試官最關心）

下面是完整測試步驟，他照做就能驗證你所有功能。

3️⃣ 註冊帳號

切到 Register

輸入：

Username（4–32 字元）

Email

Password（12 位以上、含字母與數字）

Confirm Password

點 註冊

成功後會顯示「註冊成功」。
（系統不會自動登入）

4️⃣ 登入帳號

切到 Login

Identifier 可輸入 Username 或 Email

輸入 Password

勾選或不勾選「Remember Me」

點 登入

成功後頁面會自動切換為「已登入狀態」。

你會看到：

Username

Email

帳號狀態

最後登入時間（後端自動寫入）

5️⃣ 測試保護機制（選用）

你可以故意打錯 5 次密碼。

結果如下：

第 1–4 次：顯示密碼錯誤

第 5 次：帳號鎖定 15 分鐘（後端自動設定）

再次嘗試登入時會顯示：

ACCOUNT_LOCKED

6️⃣ 修改密碼（需登入）

登入後，在 User 區塊點 Change Password

輸入：

Old Password

New Password（長度與規則同註冊）

Confirm New Password

點 送出

成功後會顯示「修改成功」。

7️⃣ 登出

按 Logout → 回到登入畫面。

🔍 API 測試（選用）

如果面試官喜歡直接測 API，可用 Postman / Thunder Client：

POST /api/auth/register
POST /api/auth/login
GET  /api/auth/me
POST /api/auth/change-password
POST /api/auth/logout


登入後的 Cookie 會自動由瀏覽器 / 工具紀錄。
