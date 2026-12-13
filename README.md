# Silk & Scale · 丝与鳞

**A fishing journal for Hollow Knight: Silksong** · 《空洞骑士：丝之歌》钓鱼图鉴

[English](#english) · [简体中文](#简体中文) · [Releases / 版本下载](https://github.com/Raven-Sheng/Silksong-SilkAndScale/releases) · [Issues / 问题反馈](https://github.com/Raven-Sheng/Silksong-SilkAndScale/issues)

![All 60 Reelbugs in the inventory / 物品栏中的 60 种鱼](docs/inventory.png)

## English

Check your collection without going back to the manor. Open your inventory and look for the **fish icon immediately to the right of the map**. All 60 Reelbugs fit on one screen. If your line is already in the water, press **F8** to check the journal without reeling in.

### What the journal shows

- Filter by **All**, **Caught**, or **Uncaught**. Both carried and submitted catches count.
- Select a fish to see its portrait, name, description, and any location hints you've unlocked. The journal doesn't submit catches or claim rewards.
- **Spoiler notice** — Colored rings mark uncaught species. Selecting one reveals its name, a dimmed portrait, and its description.

<details>
<summary>Preview the Uncaught filter (spoilers)</summary>

![Uncaught species and location hint](docs/uncaught.png)

</details>

### Install or upgrade

1. Use the Windows version of Silksong with **BepInEx 5** installed. If upgrading from **Fish Journal**, close the game and move the old `FishJournal.dll` out of `BepInEx/plugins`. Both versions share a plugin ID.
2. Download **`SilkAndScale-v1.1.1.zip`** under **Assets** on the [Releases page](https://github.com/Raven-Sheng/Silksong-SilkAndScale/releases). The automatic source archives require compilation.
3. Extract the ZIP into the folder containing `Hollow Knight Silksong.exe`. The installed file should be `BepInEx/plugins/SilkAndScale/SilkAndScale.dll`.
4. Start the game and open your inventory. If the fish icon is missing, look for `Silk & Scale` in `BepInEx/LogOutput.log`.

To uninstall, close the game and remove the `SilkAndScale` plugin folder. No other fishing mod is required.

### Controls

| Action | Input |
| --- | --- |
| Open the journal | Inventory → fish icon, or **F8** from gameplay |
| Switch inventory tabs | Your usual tab controls, e.g. `[` / `]` or controller bumpers |
| Select a species | Arrow keys, controller directions, or mouse |
| Change filter | Tab, menu confirm, mouse wheel, or click a filter |
| Close | Esc, F8, right-click, or menu cancel |

While fishing, F8 pauses the game when allowed. Closing the journal resumes fishing. The journal's own labels are in Simplified Chinese. Fish names and descriptions use the game's localization.

### Build from source

On Windows, use PowerShell and the 64-bit .NET Framework C# compiler. Run this from the repository root with your own game path. The build reads your local game and BepInEx assemblies and writes the DLL and release ZIP to `dist/`.

```powershell
.\build.ps1 -GameDir 'C:\Games\Hollow Knight Silksong'
```

**Compatibility** — The screenshots and gameplay tests are from Fish Journal 1.1.0 on Windows, game 1.1.33339 and BepInEx 5.4.23.3. Version 1.1.1 renames the plugin and keeps the same journal behavior.

## 简体中文

不用再为了查看收藏往返盐沼庄园。打开物品栏，切换到**地图右侧的鱼形图标**，就能在同一屏查看 60 种鱼。如果已经抛竿，按 **F8** 就能查看图鉴，无需收竿。

### 图鉴内容

- 支持**全部、已钓到、未钓到**三种筛选。背包中携带的鱼和已提交的鱼都算已钓到。
- 选中鱼种可以查看图像、名称、说明及已解锁的区域提示。模组不会代为提交收藏或领取奖励。
- **剧透提醒**　彩色圆环代表未钓到的种类。选中后会显示名称、暗色图像及说明。

<details>
<summary>查看未钓到的鱼种和区域提示（含剧透）</summary>

![未钓到筛选](docs/uncaught.png)

</details>

### 安装与升级

1. 使用 Windows 版游戏，并先安装 **BepInEx 5**。从旧版 **Fish Journal** 升级时，请先退出游戏，将原有的 `FishJournal.dll` 移出 `BepInEx/plugins`。两个版本共用同一插件 ID。
2. 在 [Releases 页面](https://github.com/Raven-Sheng/Silksong-SilkAndScale/releases)的 **Assets** 中下载 **`SilkAndScale-v1.1.1.zip`**。GitHub 自动生成的 Source code 压缩包需要自行编译。
3. 解压到 `Hollow Knight Silksong.exe` 所在目录，确认文件路径为 `BepInEx/plugins/SilkAndScale/SilkAndScale.dll`。
4. 启动游戏并打开物品栏。如果没有看到鱼形图标，可在 `BepInEx/LogOutput.log` 中搜索 `Silk & Scale` 以检查加载情况。

卸载时，退出游戏并移除 `SilkAndScale` 插件文件夹即可。无需安装其他钓鱼模组。

### 操作方式

| 操作 | 按键 |
| --- | --- |
| 打开图鉴 | 物品栏 → 鱼形图标，或在游戏中按 **F8** |
| 切换物品栏分区 | 沿用游戏原有绑定，例如 `[` / `]` 或手柄肩键 |
| 选择鱼种 | 方向键、手柄方向或鼠标 |
| 切换筛选 | Tab、菜单确认键、鼠标滚轮或点击筛选文字 |
| 关闭图鉴 | Esc、F8、鼠标右键或菜单取消键 |

抛竿期间，如果游戏允许暂停，F8 会暂时停住游戏，关闭图鉴后继续钓鱼。模组自带的界面文字为简体中文，鱼名和说明沿用游戏语言。

### 从源码编译

在 Windows 上使用 PowerShell 和 64 位 .NET Framework C# 编译器。在仓库根目录执行以下命令，将示例路径换成自己的游戏目录。脚本从本机读取游戏和 BepInEx 程序集，在 `dist/` 下生成 DLL 和安装包。

```powershell
.\build.ps1 -GameDir 'C:\Games\Hollow Knight Silksong'
```

**兼容性**　截图和游戏内测试来自改名前的 Fish Journal 1.1.0，环境为 Windows、游戏 1.1.33339 和 BepInEx 5.4.23.3。1.1.1 更换了模组名称，图鉴操作保持不变。

---

Unofficial fan mod. Hollow Knight: Silksong belongs to Team Cherry.<br>
本项目为玩家自制模组，与 Team Cherry 无官方关联。
