# 1151VR-HW8-414262272-LCH

作業八：ClimbCloud 2D 物理跳躍與動畫小遊戲（CH09 Physics 與動畫）

- **學生學號**：414262272
- **學生姓名**：劉承勳

---

## 一、專案截圖

> （待於 Unity 執行遊戲後補上 GameScene / ClearScene 實機截圖）

---

## 二、GitHub 連結

- **GitHub Repository**: https://github.com/Johnson-bro-coder/1151VR-HW8-414262272-LCH

---

## 三、YouTube 演示影片

- **YouTube 演示影片**: （待錄製並上傳後補上連結）

---

## 四、說明製作流程和相關操作

### 1. Unity 2D 專案建置與素材資源
- **Unity 版本**：Unity 6 (`6000.3.25f1`) 2D Core。
- **2D Sprite 素材 (`Assets/Sprites/`)**：
  1. `cat_walk1.png` ~ `cat_walk3.png`：貓咪角色走路三格循環幀。
  2. `cat_jump1.png` ~ `cat_jump3.png`：貓咪角色跳躍動作幀。
  3. `cloud.png`：可供踩踏跳躍的雲朵平台。
  4. `flag.png`：關卡最高處的紅色終點旗。
  5. `background.png`：夜空漸層遊戲背景。
  6. `background_clear.png`：過關畫面背景（滿月 + `Game Clear` / `Tap to restart`）。

---

### 2. 遊戲場景建構 (`GameScene.unity` & `HW8SceneBuilder.cs`)
- **玩家角色 (`cat`)**：
  - 掛載 `SpriteRenderer`、`Rigidbody2D`、`CircleCollider2D`、`BoxCollider2D`、`Animator` 與 `PlayerController`。
  - **Rigidbody2D 設定**：`Body Type = Dynamic`、`Gravity Scale = 3`（依教材建議增加沉重感與跳躍手感）、`Constraints` 勾選 `Freeze Rotation Z` 避免角色翻倒。
  - **組合 Collider 設定（依 CH09 頁 39~44）**：腳底使用 `CircleCollider2D`（`Offset = (0, -0.34)`、`Radius = 0.18`）避免卡在雲朵邊緣，身體使用 `BoxCollider2D`（`Offset = (0, 0.05)`、`Size = (0.38, 0.56)`）。
- **雲朵平台 Prefab (`Assets/Prefabs/cloudPrefab.prefab`)**：
  - 掛載 `SpriteRenderer`、`BoxCollider2D`（`Offset = (0, -0.05)`、`Size = (1.9, 0.48)`）與 `Rigidbody2D`（`Body Type = Kinematic`、`Gravity Scale = 0`、`Freeze All`），使雲朵固定於空中並穩固承接玩家踩踏與起跳。
  - 場景中自起始平台 `y = -3.5` 至終點平台 `y = 15.5` 配置 11 座交錯雲朵階梯。
- **終點旗 (`flag`)**：
  - 置於最高雲朵上方 `(0.2, 16.5, 0)`，掛載 `BoxCollider2D` 並勾選 **`Is Trigger`**，讓玩家觸碰即觸發過關事件。

---

### 3. 角色控制器 (`PlayerController.cs`)
- **物理跳躍（防止空中連跳）**：
  - 偵測 `Space` 鍵且垂直速度 `Mathf.Abs(rigid2D.linearVelocity.y) < 0.01f` 時，以 `rigid2D.AddForce(transform.up * jumpForce)`（`jumpForce = 680f`）施力向上跳躍，並觸發 `JumpTrigger` 播放跳躍動畫。
- **左右移動與角色翻轉**：
  - 支援 `←` / `→` 方向鍵（及 `A` / `D`），在水平速度小於 `maxWalkSpeed = 2.0f` 時施加 `walkForce = 30.0f` 的橫向力。
  - 依行進方向設定 `transform.localScale = new Vector3(key, 1f, 1f)`（`±1`）翻轉面向。
- **動畫速度連動與掉落重置**：
  - 於地面移動時依水平速度動態調整 `animator.speed = speedx / 2.0f`（靜止時停在待機動作、加速時加快步伐）。
  - 若角色不慎跌出畫面（`transform.position.y < -10f`），自動重新載入 `GameScene`。
- **終點旗觸碰切換場景**：
  - 於 `OnTriggerEnter2D(Collider2D other)` 呼叫 `SceneManager.LoadScene("ClearScene")`。

---

### 4. 角色動畫與狀態機 (`Assets/Animations/`)
- **`Walk.anim`**：以 `cat_walk1` → `cat_walk2` → `cat_walk3` → `cat_walk2` → `cat_walk1` 建立循環走路動畫（`Loop Time = true`）。
- **`Jump.anim`**：以 `cat_jump1` → `cat_jump2` → `cat_jump3` → `cat_walk1` 建立跳躍動畫（`Loop Time = false`）。
- **`cat.controller` (Animator Controller)**：預設狀態為 `Walk`，透過 `JumpTrigger` 參數切換至 `Jump`，播放結束後自動回到 `Walk`。

---

### 5. 相機跟隨 (`CameraController.cs`)
- 掛載於 `Main Camera`，於 `Start()` 綁定 `cat` 物件。
- 於 `Update()` 同步相機的 `y` 座標與角色 `y` 座標（保持 `x`、`z` 不變）：
  ```csharp
  Vector3 playerPos = this.player.transform.position;
  transform.position = new Vector3(
      transform.position.x,
      playerPos.y,
      transform.position.z
  );
  ```

---

### 6. 過關畫面與場景切換 (`ClearScene.unity` & `ClearDirector.cs`)
- **`ClearScene.unity`**：配置 `Main Camera`、`background_clear` 與空物件 `ClearDirector`。
- **`ClearDirector.cs`**：於 `Update()` 偵測滑鼠左鍵點擊（`Input.GetMouseButtonDown(0)`），立即呼叫 `SceneManager.LoadScene("GameScene")` 返回遊戲場景。
- **Build Settings**：已將 `GameScene.unity`（Index 0）與 `ClearScene.unity`（Index 1）加入 Build Settings 場景列表。

---

### 7. 開啟與操作方式
1. 使用 **Unity Hub** 開啟本專案（Unity `6000.3.25f1`）。
2. 如需重新建置場景、動畫與 Prefab，點選上方選單 **`HW8 → Rebuild ClimbCloud Scenes`**。
3. 開啟 `Assets/Scenes/GameScene.unity` 並按下 **Play**：
   - **`←` / `→` 方向鍵（或 `A` / `D`）**：控制貓咪左右移動與翻轉方向。
   - **`Space` 鍵**：向上跳躍，沿著雲朵平台一路攀升。
   - **碰觸終點旗**：自動切換至 `ClearScene`（過關畫面）。
   - **點擊過關畫面**：立即切回 `GameScene` 重新遊玩。
