# Silk & Scale · 丝与鳞

**A fishing journal for Hollow Knight: Silksong** · 《空洞骑士：丝之歌》钓鱼图鉴

[English](#english) · [简体中文](#简体中文) · [Releases / 版本下载](https://github.com/Raven-Sheng/Silksong-SilkAndScale/releases) · [Issues / 问题反馈](https://github.com/Raven-Sheng/Silksong-SilkAndScale/issues)

![All 60 Reelbugs in the inventory / 物品栏中的 60 种鱼](docs/inventory.png)

## English

Check your collection without going back to the manor. Open your inventory and look for the **fish icon immediately to the right of the map**. All 60 Reelbugs fit on one screen. If your line is already in the water, press **F8** to check the journal without reeling in.

### What the journal shows

- Filter by **All**, **Caught**, or **Uncaught**. Both carried and submitted catches count.
- Select a fish to see its portrait, name, description, and any location hints you've unlocked. The journal doesn't submit catches or claim rewards.
- After your first catch of a species, the next normal inventory open or F8 journal view selects it once. If you catch several new species, the most recent one takes priority. Map and other dedicated shortcuts still work. Moving the pointer alone never changes your selection.
- **R** opens the region list. Each row shows caught species over total species. Region labels summarize the game's clues. Locked clues may show a region number.
- **Home** combines active fishing spots in this scene, checks lure requirements, and lists missing species first. A fish may only appear in one of the pools. Open the journal again after moving or changing lures.
- The portrait floats gently and the selection frame pulses. Closing the journal remembers the selected fish, region, and filter for each save slot in the BepInEx configuration.
- **Spoiler notice** — Dark silhouettes with region-colored outlines mark uncaught species. Selecting one reveals its name, a dimmed portrait, and its description.

<details>
<summary>View regional progress (v1.2.1, location spoilers)</summary>

![Regional collection progress](docs/regions.png)

</details>

### Install or upgrade

1. Use the Windows version of Silksong with **BepInEx 5** installed. If upgrading from **Fish Journal**, close the game and move the old `FishJournal.dll` out of `BepInEx/plugins`. Both versions share a plugin ID.
2. Download **`SilkAndScale-v1.2.3.zip`** under **Assets** on the [Releases page](https://github.com/Raven-Sheng/Silksong-SilkAndScale/releases). The automatic source archives require compilation.
3. Close the game. If upgrading Silk & Scale, replace the existing DLL. Extract the ZIP into the folder containing `Hollow Knight Silksong.exe`. The installed file should be `BepInEx/plugins/SilkAndScale/SilkAndScale.dll`.
4. Start the game and open your inventory. If the fish icon is missing, look for `Silk & Scale` in `BepInEx/LogOutput.log`.

To uninstall, close the game and remove the `SilkAndScale` plugin folder. No other fishing mod is required.

### Controls

| Action | Input |
| --- | --- |
| Open the journal | Inventory → fish icon, or **F8** from gameplay |
| Switch inventory tabs | At a row edge, tap outward to select the side arrow. Press confirm or tap outward again to switch, or press inward to return to the fish. For direct switching, use `[` / `]` or controller bumpers |
| Select a species | Arrow keys, controller directions, or mouse click |
| Choose region | R or click the region name, then arrows and Enter or click a region |
| Previous / next region | Page Up / Page Down |
| Toggle local waters / all regions | Home or click the local count |
| Change filter | Tab, menu confirm, mouse wheel, or click a filter |
| Close | Esc, F8, right-click, or menu cancel |

While fishing, F8 pauses the game when allowed. Closing the journal resumes fishing. The journal's own labels are in Simplified Chinese. Fish names and descriptions use the game's localization.

### Build from source

On Windows, use PowerShell and the 64-bit .NET Framework C# compiler. Run this from the repository root with your own game path. The build reads your local game and BepInEx assemblies and writes the DLL and release ZIP to `dist/`.

```powershell
.\build.ps1 -GameDir 'C:\Games\Hollow Knight Silksong'
```

**Compatibility** — Inventory navigation in v1.2.3 was tested with simulated keyboard input on Windows, Silksong 1.1.33339 and BepInEx 5.4.23.3. Some fishing areas share a short name but track separate groups.

## 简体中文

不用再为了查看收藏往返盐沼庄园。打开物品栏，切换到**地图右侧的鱼形图标**，就能在同一屏查看 60 种鱼。如果已经抛竿，按 **F8** 就能查看图鉴，无需收竿。

### 图鉴内容

- 支持**全部、已钓到、未钓到**三种筛选。背包中携带的鱼和已提交的鱼都算已钓到。
- 选中鱼种可以查看图像、名称、说明及已解锁的区域提示。模组不会代为提交收藏或领取奖励。
- 首次钓到某个鱼种后，下次正常打开物品栏或按 F8 查看图鉴时会自动选中它一次。连续钓到多个新种时以最新的为准。地图等专用快捷键不受影响。移动鼠标不会改变选择，点击才会选中。
- 按 **R** 查看地区列表，每个地区显示已钓到种类数和总数。地区简称来自游戏收藏线索，线索未解锁时可能显示地区编号。
- 按 **Home** 查看当前场景内各个有效钓点的候选鱼种，按鱼饵要求筛选，未钓到的优先。有些鱼只在其中一处水域出没。换场景或鱼饵后，重新打开图鉴即可刷新。
- 右侧鱼像轻微浮动，选中框带呼吸动效。关闭图鉴后，模组会按存档槽记住地区、筛选和选中鱼种，记录写入 BepInEx 配置文件。
- **剧透提醒**　未钓到的鱼显示为带地区色描边的暗色剪影。选中后会显示名称、暗色图像及说明。

<details>
<summary>查看地区收集进度（v1.2.1，含地区剧透）</summary>

![地区收集进度](docs/regions.png)

</details>

### 安装与升级

1. 使用 Windows 版游戏，并先安装 **BepInEx 5**。从旧版 **Fish Journal** 升级时，请先退出游戏，将原有的 `FishJournal.dll` 移出 `BepInEx/plugins`。两个版本共用同一插件 ID。
2. 在 [Releases 页面](https://github.com/Raven-Sheng/Silksong-SilkAndScale/releases)的 **Assets** 中下载 **`SilkAndScale-v1.2.3.zip`**。GitHub 自动生成的 Source code 压缩包需要自行编译。
3. 退出游戏后解压到 `Hollow Knight Silksong.exe` 所在目录，升级时覆盖同名 DLL。确认文件路径为 `BepInEx/plugins/SilkAndScale/SilkAndScale.dll`。
4. 启动游戏并打开物品栏。如果没有看到鱼形图标，可在 `BepInEx/LogOutput.log` 中搜索 `Silk & Scale` 以检查加载情况。

卸载时，退出游戏并移除 `SilkAndScale` 插件文件夹即可。无需安装其他钓鱼模组。

### 操作方式

| 操作 | 按键 |
| --- | --- |
| 打开图鉴 | 物品栏 → 鱼形图标，或在游戏中按 **F8** |
| 切换物品栏分区 | 行首或行尾向外按一次选中箭头。确认或再向外按切栏，反方向返回原鱼格。直接切栏可用 `[` / `]` 或手柄肩键 |
| 选择鱼种 | 方向键、手柄方向或鼠标点击 |
| 选择地区 | R 或点击地区名，再用方向键和回车确认，或直接点击地区 |
| 上一地区 / 下一地区 | Page Up / Page Down |
| 当前水域 / 全部地区 | Home 或点击底部本地进度 |
| 切换筛选 | Tab、菜单确认键、鼠标滚轮或点击筛选文字 |
| 关闭图鉴 | Esc、F8、鼠标右键或菜单取消键 |

抛竿期间，如果游戏允许暂停，F8 会暂时停住游戏，关闭图鉴后继续钓鱼。模组自带的界面文字为简体中文，鱼名和说明沿用游戏语言。

### 从源码编译

在 Windows 上使用 PowerShell 和 64 位 .NET Framework C# 编译器。在仓库根目录执行以下命令，将示例路径换成自己的游戏目录。脚本从本机读取游戏和 BepInEx 程序集，在 `dist/` 下生成 DLL 和安装包。

```powershell
.\build.ps1 -GameDir 'C:\Games\Hollow Knight Silksong'
```

**兼容性**　v1.2.3 的物品栏导航已在 Windows、游戏 1.1.33339 和 BepInEx 5.4.23.3 环境下通过游戏内模拟键盘测试。部分地区简称相同，收集进度分别统计。

---

Unofficial fan mod. Hollow Knight: Silksong belongs to Team Cherry.<br>
本项目为玩家自制模组，与 Team Cherry 无官方关联。
