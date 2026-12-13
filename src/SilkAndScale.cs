using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using TeamCherry.NestedFadeGroup;
using HutongGames.PlayMaker.Actions;
using UnityEngine.InputSystem;
using GlobalEnums;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RavenSheng.Silksong
{
    // Preserve the Fish Journal ID so BepInEx recognizes upgrades.
    [BepInPlugin("local.silksong.fishjournal", "Silk & Scale", "1.2.3")]
    public sealed class SilkAndScale : BaseUnityPlugin
    {
        static SilkAndScale instance;
        Harmony hooks;
        InventoryPane pane;
        NestedFadeGroup fade;
        Sprite logo;
        int paneIndex;

        void Awake()
        {
            instance = this;
            hooks = new Harmony("local.silksong.fishjournal");
            hooks.Patch(AccessTools.Method(typeof(InventoryPaneList), "Awake"),
                postfix: new HarmonyMethod(typeof(SilkAndScale), "AddPane"));
            hooks.Patch(AccessTools.PropertyGetter(typeof(InventoryPane), "DisplayName"),
                prefix: new HarmonyMethod(typeof(SilkAndScale), "Title"));
            hooks.Patch(AccessTools.Method(typeof(SetPlayerDataInt), "OnEnter"),
                prefix: new HarmonyMethod(typeof(SilkAndScale), "KeepNativeIndex"));
            hooks.Patch(AccessTools.Method(typeof(CollectableItemManager), "InternalAddItem"),
                prefix: new HarmonyMethod(typeof(SilkAndScale), "BeforePickup"),
                postfix: new HarmonyMethod(typeof(SilkAndScale), "AfterPickup"));
            hooks.Patch(AccessTools.Method(typeof(SetCurrentInventoryPane), "OnEnter"),
                prefix: new HarmonyMethod(typeof(SilkAndScale), "PreferNewCatch"));
        }

        CollectableItemReelbug pendingCatch;
        PlayerData catchOwner;
        int catchSlot;

        // Remember a transition from unknown to collected, not an attempted pickup.
        static void BeforePickup(CollectableItem item, int amount, out bool __state)
        {
            var fish = item as CollectableItemReelbug;
            __state = fish && amount > 0 && !fish.IsListedInCollection();
        }

        static void AfterPickup(CollectableItem item, bool __state)
        {
            if (!__state || !instance || !instance.isActiveAndEnabled) return;
            var fish = item as CollectableItemReelbug;
            var gm = GameManager.SilentInstance;
            if (!fish || !gm || fish.CollectedAmount <= 0) return;
            if (!GlobalSettings.Reelbugs.GetAllReelbugs().Any(b =>
                b && b.ShowInCollection && b.GetCollectibleReelbug() == fish)) return;
            instance.pendingCatch = fish;
            instance.catchOwner = PlayerData.instance;
            instance.catchSlot = gm.profileID;
        }

        CollectableItemReelbug PendingCatch()
        {
            if (!pendingCatch) return null;
            var gm = GameManager.SilentInstance;
            if (gm && gm.profileID == catchSlot && ReferenceEquals(catchOwner, PlayerData.instance)
                && pendingCatch.IsListedInCollection()) return pendingCatch;
            ClearCatch();
            return null;
        }

        void ClearCatch()
        {
            pendingCatch = null;
            catchOwner = null;
        }

        // Only the normal inventory open uses a negative index. Explicit map,
        // tools and journal shortcuts keep their native targets.
        static void PreferNewCatch(SetCurrentInventoryPane __instance)
        {
            if (!instance || !instance.isActiveAndEnabled || !instance.pane ||
                __instance.PaneIndex.Value >= 0 || !instance.PendingCatch()) return;
            InventoryPaneList.SetNextOpen(instance.pane.name);
        }

        static bool Title(InventoryPane __instance, ref string __result)
        {
            if (!instance || __instance != instance.pane) return true;
            __result = "钓鱼图鉴";
            return false;
        }

        // The game writes its active index on both switch and close. Keep the last
        // native index on disk so saves also work after removing the plugin.
        static bool KeepNativeIndex(SetPlayerDataInt __instance)
        {
            if (!instance || !instance.pane || __instance.intName.Value != "currentInvPane" ||
                __instance.value.Value != instance.paneIndex) return true;
            __instance.Finish();
            return false;
        }

        static void AddPane(InventoryPaneList __instance, ref InventoryPane[] ___panes)
        {
            if (!instance || ___panes == null || ___panes.Length == 0) return;
            var go = new GameObject("Silk & Scale");
            go.SetActive(false);
            try
            {
                go.layer = ___panes[0].gameObject.layer;
                go.transform.SetParent(___panes[0].transform.parent, false);
                var pane = go.AddComponent<InventoryPane>();
                instance.fade = go.AddComponent<NestedFadeGroup>();
                if (!instance.logo) instance.logo = MakeLogo();
                AccessTools.Field(typeof(InventoryPane), "listIcon").SetValue(pane, instance.logo);
                AccessTools.Field(typeof(InventoryPane), "playerDataTest").SetValue(pane,
                    new PlayerDataTest { TestGroups = new PlayerDataTest.TestGroup[0] });
                pane.OnPaneStart += instance.StartPane;
                pane.OnPaneEnd += instance.EndPane;
                __instance.ClosingInventory += instance.EndPane;
                instance.paneIndex = ___panes.Length;
                instance.pane = pane;
                ___panes = ___panes.Concat(new[] { pane }).ToArray();
            }
            catch (Exception ex) { Destroy(go); instance.Logger.LogError(ex); }
        }

        // Draw a small, white fish with a forked tail and a crescent gill.
        static Sprite MakeLogo()
        {
            const int w=192, h=144;
            var tex = new Texture2D(w,h,TextureFormat.RGBA32,false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[w*h];
            for (int j=0; j<h; j++)
            for (int i=0; i<w; i++)
            {
                float x=(i-w*.5f)/2, y=(j-h*.5f)/2-.14f*x;
                float t=(x+44)/66, v=Mathf.Abs(y);
                bool body=t>=0 && t<=1 && v<20*Mathf.Pow(Mathf.Sin(t*Mathf.PI),.76f)*(1.2f-.5f*t);
                bool fin=x>-19 && x<12 && y>9 && y<29-.045f*(x-3)*(x-3) && x<22-.67f*y;
                bool tail=x>=11 && x<=44 && v<4+.65f*(x-11) && x<31+.54f*v;
                bool eye=(x+30)*(x+30)+(y-3)*(y-3)<18;
                bool gill=v<20 && Mathf.Abs(x+13+.019f*y*y)<2.45f;
                pixels[j*w+i]=new Color32(255,255,255,(byte)((body||tail||fin)&&!eye&&!gill ? 255 : 0));
            }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            return Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,.5f),200,0,SpriteMeshType.FullRect);
        }

        bool opening, inPane;
        int firstFrame, dismissFrame = -1;
        InputHandler input;
        EventSystem events;
        bool wasAccepting, wasNavigating, wasMouse;
        JournalView view;

        void StartPane()
        {
            if (!isActiveAndEnabled) return;
            inPane = true;
            Show(false);
        }

        void EndPane() { inPane = false; }

        void Show(bool direct)
        {
            try
            {
                if (view != null) view.Dispose();
                var label = UIManager.instance.pauseMenuScreen.GetComponentInChildren<Text>(true);
                view = new JournalView();
                var focus = PendingCatch();
                view.Build(label.canvas.rootCanvas, label.font, direct, Config, focus);
                if (focus && view.Selected == focus) ClearCatch();
                firstFrame = Time.frameCount;
            }
            catch (Exception ex) { Logger.LogError(ex); Close(false); }
        }

        static bool InPause(GameManager gm, UIManager ui)
        {
            return gm && gm.GameState == GameState.PAUSED && gm.isPaused && ui &&
                ui.uiState == UIState.PAUSED && ui.menuState == MainMenuState.PAUSE_MENU &&
                ui.pauseMenuScreen && ui.pauseMenuScreen.isActiveAndEnabled;
        }

        void LateUpdate()
        {
            if (view == null) return;
            if (!input)
            {
                if (!pane || !pane.gameObject.activeInHierarchy || !view.Alive) { Close(false); return; }
                // Track the same tween and fade as the other inventory panes.
                view.Animate(fade.AlphaTotal, pane.transform.localPosition.x * (1440f/31));
                return;
            }
            view.Animate(1, 0);
            // Let the cancel action clear before giving input back to the pause UI.
            if (dismissFrame < 0 || Time.frameCount <= dismissFrame) return;
            if (input.inputActions.Pause.WasPressed || input.inputActions.MenuCancel.WasPressed) return;
            Close(true);
        }

        void Update()
        {
            var gm = GameManager.SilentInstance;
            if (!gm || opening || !gm.inputHandler) return;
            bool quick = Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame;
            var act = gm.inputHandler.inputActions;
            if (input)
            {
                if (!InPause(gm, UIManager.instance) || !view.Alive) { Close(false); return; }
                if (dismissFrame >= 0 || Time.frameCount <= firstFrame) return;
                if (quick || Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1) ||
                    act.MenuCancel.WasPressed || act.Pause.WasPressed || view.Tick(act))
                    dismissFrame = Time.frameCount;
                return;
            }
            if (gm.GameState != GameState.PLAYING || !pane || gm.IsInSceneTransition) return;
            var fsm = gm.inventoryFSM;
            if (!fsm) return;
            if (PlayerData.instance.isInventoryOpen)
            {
                if (fsm.ActiveStateName != "Opened") return;
                if (inPane)
                {
                    if (quick || Input.GetMouseButtonDown(1) || (view != null && view.Tick(act, fsm)))
                        fsm.SendEvent("BACK");
                }
                else if (quick)
                {
                    fsm.FsmVariables.FindFsmInt("Target Pane Index").Value = paneIndex;
                    fsm.SendEvent("MOVE PANE TO");
                }
                return;
            }
            if (!quick || fsm.ActiveStateName != "Closed" || !HeroController.instance) return;
            var hero = HeroController.instance;
            if (hero.cState.lineCasterActive || !hero.CanOpenInventory())
            {
                if (gm.inputHandler.PauseAllowed) StartCoroutine(QuickOpen());
                return;
            }
            foreach (var item in fsm.FsmVariables.EnumVariables)
                if (item.Value is InventoryShortcutButtons) item.Value = InventoryShortcutButtons.Inventory;
            InventoryPaneList.SetNextOpen(pane.name);
            fsm.SendEvent("BUTTON PRESSED");
            InventoryPaneList.SetNextOpen(null);
        }

        // Fishing locks the inventory. Use the game's pause handling for F8 in that case.
        IEnumerator QuickOpen()
        {
            var gm = GameManager.SilentInstance;
            opening = true;
            yield return gm.PauseGameToggle(true);
            float limit = Time.realtimeSinceStartup + 1.2f;
            while (gm && gm.isPaused && Time.realtimeSinceStartup < limit &&
                   (!InPause(gm, UIManager.instance) || !gm.inputHandler.acceptingInput))
                yield return null;
            opening = false;
            var ui = UIManager.instance;
            if (!InPause(gm, ui)) yield break;
            Show(true);
            if (view == null) yield break;
            input = gm.inputHandler;
            events = EventSystem.current;
            wasAccepting = input.acceptingInput;
            wasNavigating = events.sendNavigationEvents;
            wasMouse = ui.inputModule.allowMouseInput;
            input.StopUIInput();
            ui.uiAudioPlayer.PlaySubmit();
        }

        void Close(bool byUser)
        {
            if (view == null) return;
            dismissFrame = -1;
            view.Dispose();
            view = null;
            var ui = UIManager.instance;
            var gm = GameManager.SilentInstance;
            if (input && InPause(gm, ui))
            {
                input.acceptingInput = wasAccepting;
                if (events) events.sendNavigationEvents = wasNavigating;
                ui.inputModule.allowMouseInput = wasMouse;
                if (byUser)
                {
                    ui.uiAudioPlayer.PlayCancel();
                    ui.TogglePauseGame();
                }
            }
            input = null;
        }

        void OnDisable() { Close(false); }

        void OnDestroy()
        {
            Close(false);
            if (logo) { Destroy(logo.texture); Destroy(logo); }
            if (hooks != null) hooks.UnpatchSelf();
            instance = null;
        }
    }

    // Inspect the same spawn tables as ReelbugSource without rolling a catch
    // or changing the persistent catch flag.
    internal static class FishingWater
    {
        static readonly System.Reflection.FieldInfo normal = AccessTools.Field(typeof(ReelbugSource), "reelbugGroup");
        static readonly System.Reflection.FieldInfo special = AccessTools.Field(typeof(ReelbugSource), "reelbugGroupPersistent");
        static readonly System.Reflection.FieldInfo chance = AccessTools.Field(typeof(ReelbugSource), "reelbugGroupPersistentChance");
        static readonly System.Reflection.FieldInfo used = AccessTools.Field(typeof(ReelbugSource), "caughtReelbugPersistent");
        static readonly System.Reflection.FieldInfo entries = AccessTools.Field(typeof(ReelbugGroup), "reelbugGroup");

        public static HashSet<CollectableItemReelbug> Read()
        {
            var local = new HashSet<CollectableItemReelbug>();
            if (normal == null || special == null || chance == null || used == null || entries == null)
                return local;
            var gm = GameManager.instance;
            foreach (var source in UnityEngine.Object.FindObjectsByType<ReelbugSource>(FindObjectsSortMode.None))
            {
                if (!source.isActiveAndEnabled || source.gameObject.scene.name != gm.sceneName || !source.CanCatchReelbug) continue;
                var extra = special.GetValue(source) as ReelbugGroup;
                float roll = extra && !(bool)used.GetValue(source) ? (float)chance.GetValue(source) : 0;
                // Native integer roll is inclusive from 1 to 99.
                if (roll >= 1) Add(local, extra);
                if (roll >= 99) continue;
                var group = normal.GetValue(source) as ReelbugGroup;
                if (!group && gm.gameMap)
                {
                    var zone = gm.gameMap.GetCurrentMapZone();
                    if ((int)zone >= 0) group = GlobalSettings.Reelbugs.GetGroupForMapZone(zone);
                }
                Add(local, group);
            }
            return local;
        }

        static void Add(HashSet<CollectableItemReelbug> result, ReelbugGroup group)
        {
            if (!group) return;
            var rows = entries.GetValue(group) as Probability.ProbabilityBase<Reelbug>[];
            if (rows == null) return;
            foreach (var row in rows)
            {
                if (row == null || !row.Item || row.Probability <= 0 || !row.Item.ShowInCollection) continue;
                int lure = (int)row.Item.GetRequiredLureType();
                if (lure >= 0 && lure != PlayerData.instance.LinecasterToolState) continue;
                var item = row.Item.GetCollectibleReelbug();
                if (item) result.Add(item);
            }
        }
    }

    internal sealed class JournalView
    {
        const int Columns = 10;
        readonly List<CollectableItemReelbug> all = new List<CollectableItemReelbug>();
        readonly List<CollectableItemReelbug> visible = new List<CollectableItemReelbug>();
        Image[] cells;
        CanvasGroup board, content;
        RectTransform panel;
        Vector2 cursor;
        float markerX, transition = 1;
        int targetFilter;
        static Sprite ring, corner, top, bottom;
        readonly Text[] tabs = new Text[3];
        readonly Color muted = new Color(.65f,.69f,.73f);
        readonly Color accent = new Color(.64f,.88f,.90f);
        Font font;
        RectTransform root, page, selection;
        Canvas canvas;
        Text title, detail, hint, status, empty, back;
        Image portrait, marker;
        int filter, index, held;
        float repeatAt;
        public CollectableItemReelbug Selected { get { return visible.Count == 0 ? null : visible[index]; } }
        public bool Alive { get { return root && root.gameObject.activeInHierarchy; } }
        sealed class Region
        {
            public string Id, Name;
            public readonly List<CollectableItemReelbug> Fish = new List<CollectableItemReelbug>();
            public string Progress { get { return Fish.Count(f=>f.IsListedInCollection())+"/"+Fish.Count; } }
            public string Caption
            {
                get { return Name+"  "+Progress; }
            }
        }

        readonly List<Region> regions = new List<Region>();
        readonly HashSet<CollectableItemReelbug> nearby = new HashSet<CollectableItemReelbug>();
        BepInEx.Configuration.ConfigEntry<string> bookmark;
        string savedItem;
        int area, targetArea, regionCursor;
        Text areaLabel, localLabel;
        Text[] choices;
        RectTransform picker;
        Outline[] rims;
        float selectedAt;
        bool choosing;

        // Short labels describe the collection clues, not map-zone IDs.
        static string RegionName(CollectableItemReelbug fish, int number)
        {
            var clue = fish.HintDescription;
            string text = clue.IsEmpty ? "" : clue.ToString();
            string[] keywords = { "大海","风暴","盐层","最深处","远离","熔岩湖","钢铁","灰烬","古老巨兽","荒沼","灰色平原","枝蔓","蜘蛛","圣堡","熔炼","堡垒","冰霜","牢笼","蛆虫","污浊","苍白","翠绿" };
            string[] names = { "外海","风暴群岛","盐层洞窟","深海","苔藓水域","熔岩湖","采矿设施","灰烬原野","巨兽骸骨","荒沼","高地密林","藤蔓林","蜘蛛神殿","圣堡急流","地下熔池","堡垒牢房","冰霜山峰","牢笼旁","污泥水域","停滞水道","苍白浅水","翠绿洞窟" };
            int i = Array.FindIndex(keywords,k=>text.Contains(k));
            if (i >= 0) return names[i];
            return String.IsNullOrEmpty(text) || text.Length > 14 ? "区域 "+number.ToString("00") : text.TrimEnd('。');
        }

        void CollectRegions(BepInEx.Configuration.ConfigFile config)
        {
            var field = AccessTools.Field(typeof(CollectableItemReelbug),"region");
            regions.Add(new Region { Id="all", Name="全部地区" });
            regions.Add(new Region { Id="local", Name="当前水域" });
            try { nearby.UnionWith(FishingWater.Read()); }
            catch (Exception e) { Debug.LogWarning("Silk & Scale: "+e.Message); }
            regions[0].Fish.AddRange(all);
            regions[1].Fish.AddRange(all.Where(f=>nearby.Contains(f)).OrderBy(f=>f.IsListedInCollection()));
            foreach (var fish in all)
            {
                var region = field == null ? null : field.GetValue(fish) as ReelbugRegion;
                string id = region ? region.name : "other";
                var group = regions.Find(r=>r.Id==id);
                if (group == null)
                {
                    group = new Region { Id=id, Name=region ? RegionName(fish,regions.Count-1) : "其他" };
                    regions.Add(group);
                }
                group.Fish.Add(fish);
            }
            bookmark = config.Bind("Journal","Slot"+GameManager.instance.profileID,"","Region, filter and selected Reelbug");
            var parts = bookmark.Value.Split('|');
            int n;
            if (parts.Length == 3 && int.TryParse(parts[1],out n) && n>=0 && n<=2)
            {
                area = Math.Max(0,regions.FindIndex(r=>r.Id==parts[0]));
                if (area==1 && regions[1].Fish.Count==0) area=0;
                filter=n;
                savedItem=parts[2];
            }
            targetArea=area;
        }

        void FocusCatch(CollectableItemReelbug fish)
        {
            if (!fish || !all.Contains(fish)) return;
            if (!regions[area].Fish.Contains(fish)) targetArea = area = 0;
            if (filter == 2) filter = 0;
            savedItem = fish.name;
        }

        void PickArea(int n)
        {
            targetArea=(n+regions.Count)%regions.Count;
            choosing=false;
            picker.gameObject.SetActive(false);
            page.gameObject.SetActive(true);
            held=0;
        }

        void HighlightArea(int n)
        {
            regionCursor=(n+regions.Count)%regions.Count;
            for(int i=0;i<choices.Length;i++)
            {
                choices[i].color=i==regionCursor ? accent : i==area ? Color.white : muted;
                choices[i].text=(i==regionCursor ? "◆  " : "")+regions[i].Caption;
            }
        }

        void TogglePicker()
        {
            if (choosing) { PickArea(area); return; }
            held=0;
            choosing=true;
            picker.gameObject.SetActive(true);
            page.gameObject.SetActive(false);
            HighlightArea(targetArea);
        }

        public void Dispose()
        {
            if (root) UnityEngine.Object.Destroy(root.gameObject);
            if (bookmark != null && area<regions.Count)
            {
                string item = visible.Count>0 && visible[index] ? visible[index].name : "";
                try { bookmark.Value=regions[area].Id+"|"+filter+"|"+item; }
                catch (Exception ex) { Debug.LogWarning("Silk & Scale: "+ex.Message); }
            }
        }

        RectTransform Place(string name, float x, float y, float w, float h, RectTransform parent = null)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent ? parent : page, false);
            rect.gameObject.layer = canvas.gameObject.layer;
            rect.sizeDelta = new Vector2(w,h);
            rect.anchoredPosition = new Vector2(x,y);
            return rect;
        }
        Image Picture(string name, Sprite sprite, float x, float y, float w, float h, RectTransform parent = null)
        {
            var im = Place(name,x,y,w,h,parent).gameObject.AddComponent<Image>();
            im.raycastTarget = false;
            im.sprite = sprite;
            im.preserveAspect = true;
            im.useSpriteMesh = true;
            return im;
        }
        Text Label(string str, float x, float y, float w, float h, int size, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var text = Place("Label",x,y,w*2,h*2).gameObject.AddComponent<Text>();
            text.rectTransform.localScale = Vector3.one*.5f;
            size *= 2;
            text.font = font;
            text.fontSize = size;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.supportRichText = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMaxSize = size;
            text.resizeTextMinSize = 26;
            text.lineSpacing = 1.08f;
            text.text = str;
            return text;
        }
        void Fit()
        {
            var area = root.rect;
            panel.localScale = Vector3.one * Mathf.Min(area.width / 1440f, area.height / 810f);
        }

        public void Build(Canvas c, Font f, bool direct, BepInEx.Configuration.ConfigFile config, CollectableItemReelbug focus)
        {
            canvas = c;
            font = f;
            // Follow the same ordering and eligibility as ReelbugBoardOwner.CountComplete.
            foreach (var bug in GlobalSettings.Reelbugs.GetAllReelbugs())
            {
                if (!bug || !bug.ShowInCollection) continue;
                var item = bug.GetCollectibleReelbug();
                if (item) all.Add(item);
            }
            CollectRegions(config);
            FocusCatch(focus);
            if (!ring || !corner || !top || !bottom)
            {
                var assets = Resources.FindObjectsOfTypeAll<Sprite>();
                ring = assets.FirstOrDefault(s => s.name == "reelbug_notch");
                corner = assets.FirstOrDefault(s => s.name == "Inv_0014_selection_cursor_anim0000");
                top = assets.FirstOrDefault(s => s.name == "Dialogue_fleur_top_Hornet0008");
                bottom = assets.FirstOrDefault(s => s.name == "Dialogue_fleur_bottom_Hornet0008");
            }
            root = Place("SilkAndScale",0,0,0,0,(RectTransform)c.transform);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            if (direct) root.gameObject.AddComponent<Image>().color = Color.black;
            if (!direct)
            {
                var layer = root.gameObject.AddComponent<Canvas>();
                layer.overrideSorting = true;
                // Above the inventory backboard, below its decorative frame.
                layer.sortingLayerName = "Inventory";
                layer.sortingOrder = 50;
            }
            panel = page = Place("Board",0,0,1440,810,root);
            board = panel.gameObject.AddComponent<CanvasGroup>();
            board.alpha = 0;
            Fit();
            if (direct)
            {
                if (top) Picture("Crest",top,0,351,362,60);
                Label("钓鱼图鉴",0,299,300,50,30);
                if (bottom) Picture("Flourish",bottom,0,-335,342,44);
            }
            tabs[0] = Label("",-484,245,140,46,21);
            tabs[1] = Label("",-322,245,140,46,21);
            tabs[2] = Label("",-160,245,140,46,21);
            marker = Picture("Underline",null,-484,221,108,1.5f);
            marker.color = accent;
            areaLabel = Label("",100,245,266,46,21);
            areaLabel.color = accent;
            Picture("Divider",null,265,0,1,495).color = new Color(1,1,1,.38f);
            localLabel = Label("Home  本地  "+regions[1].Progress,-465,-262,205,40,18);
            localLabel.color = nearby.Count>0 ? accent : muted;
            Label("R  地区",-279,-262,135,40,18).color = muted;
            Label("Tab  筛选",-133,-262,135,40,18).color = muted;
            Label("方向键  选择",20,-262,150,40,18).color = muted;
            back = Label("Esc  返回",174,-262,134,40,18);
            back.color = muted;
            picker = page = Place("Regions",0,0,1440,810,panel);
            choices = new Text[regions.Count];
            int rows=(regions.Count+2)/3;
            float pitch=Mathf.Min(53,420f/rows);
            for(int i=0;i<choices.Length;i++)
                choices[i]=Label("",-425+i%3*260,166-i/3*pitch,250,pitch-3,20);
            Label("地区收集进度",433,188,290,54,28);
            Label("已钓到 / 总种类",433,130,286,45,20).color=accent;
            Label("当前水域汇总本场景内\n适合当前鱼饵的鱼种，\n未钓到的排在前面。",433,20,287,135,21).color=muted;
            Label("方向键  选择\n回车  确认\nR  返回",433,-138,270,135,20);
            picker.gameObject.SetActive(false);
            page = Place("Entries",0,0,1440,810,panel);
            content = page.gameObject.AddComponent<CanvasGroup>();
            cells = new Image[all.Count];
            rims = new Outline[all.Count];
            for (int i=0; i<cells.Length; i++)
            {
                cells[i] = Picture("Slot "+i,null,-525+i%Columns*80,164-i/Columns*74,61,61);
                rims[i] = cells[i].gameObject.AddComponent<Outline>();
                rims[i].effectDistance = new Vector2(1.35f,-1.35f);
            }
            selection = Place("Selection",0,0,74,74);
            if (!direct)
            {
                // The inventory border masks the pane contents outside the frame.
                var cursorLayer = selection.gameObject.AddComponent<Canvas>();
                cursorLayer.overrideSorting = true;
                cursorLayer.sortingLayerName = "Inventory";
                cursorLayer.sortingOrder = 110;
            }
            if (corner)
            {
                Picture("Corner",corner,-20,20,47,47,selection);
                Picture("Corner",corner,20,-20,47,47,selection).rectTransform.localRotation = Quaternion.Euler(0,0,180);
            }
            else Picture("Focus",null,0,-32,52,2,selection);
            foreach (var edge in selection.GetComponentsInChildren<Image>())
            {
                var glow = edge.gameObject.AddComponent<Shadow>();
                glow.effectColor = new Color(.35f,.9f,1,.55f);
                glow.effectDistance = new Vector2(1.4f,-1.4f);
            }
            empty = Label("",-165,0,650,80,26);
            title = Label("",433,226,292,54,31);
            portrait = Picture("Specimen",null,433,132,119,119);
            status = Label("",433,43,300,40,20);
            status.color = accent;
            detail = Label("",433,-52,290,137,21,TextAnchor.UpperLeft);
            hint = Label("",433,-202,290,135,19,TextAnchor.UpperLeft);
            hint.color = muted;
            Filter(filter);
            marker.rectTransform.anchoredPosition = new Vector2(markerX,221);
        }

        void SelectFilter(int n)
        {
            targetFilter = (n+3)%3;
            markerX = tabs[targetFilter].rectTransform.anchoredPosition.x;
            for (int i=0; i<tabs.Length; i++) tabs[i].color = i==targetFilter ? Color.white : muted;
        }

        void Filter(int n)
        {
            SelectFilter(n);
            if (arrowSide != 0) FocusArrow(0);
            var previous = visible.Count == 0 ? null : visible[index];
            filter = n;
            if (targetArea==1 && area!=1) previous=null;
            area = targetArea;
            var group = regions[area];
            int caught=group.Fish.Count(f=>f.IsListedInCollection());
            tabs[0].text="全部  "+group.Fish.Count;
            tabs[1].text="已钓到  "+caught;
            tabs[2].text="未钓到  "+(group.Fish.Count-caught);
            areaLabel.text="<   "+group.Caption+"   >";
            visible.Clear();
            foreach (var item in group.Fish)
                if (filter==0 || item.IsListedInCollection()==(filter==1)) visible.Add(item);
            index = Math.Max(0,savedItem!=null ? visible.FindIndex(f=>f.name==savedItem) : visible.IndexOf(previous));
            savedItem=null;
            for (int i=0; i<cells.Length; i++)
            {
                var cell = cells[i];
                cell.enabled = i < visible.Count;
                if (!cell.enabled) continue;
                var fish = visible[i];
                bool known = fish.IsListedInCollection();
                cell.sprite = fish.GetCollectionIcon();
                if (!cell.sprite) cell.sprite=ring;
                cell.color = known ? Color.white : new Color(.095f,.115f,.15f,1);
                rims[i].enabled = !known;
                rims[i].effectColor = Color.Lerp(fish.HintColor,accent,.22f);
                cell.rectTransform.localScale=Vector3.one;
            }
            Refresh();
            selection.anchoredPosition = cursor;
        }

        public void Animate(float alpha, float offset)
        {
            Fit();
            panel.anchoredPosition = Vector2.right * offset * panel.localScale.x;
            board.alpha = alpha;
            float dt = Time.unscaledDeltaTime;
            float blend = 1 - Mathf.Exp(-27*dt);
            marker.rectTransform.anchoredPosition = Vector2.Lerp(marker.rectTransform.anchoredPosition,new Vector2(markerX,221),blend);
            selection.anchoredPosition = Vector2.Lerp(selection.anchoredPosition,cursor,blend);
            float age = Time.unscaledTime-selectedAt;
            float wave = Mathf.Sin(Time.unscaledTime*2.1f);
            portrait.rectTransform.anchoredPosition = new Vector2(433,132+wave*3.2f);
            portrait.rectTransform.localScale = Vector3.one*(1+.015f*wave-.07f*Mathf.Exp(-age*17));
            selection.localScale = Vector3.one*(1+.03f*wave+.14f*Mathf.Exp(-age*19));
            if (visible.Count>0)
            {
                var focus = cells[index].rectTransform;
                focus.localScale = Vector3.Lerp(focus.localScale,Vector3.one*(arrowSide==0 ? 1.09f : 1f),blend);
            }
            bool leaving = targetFilter != filter || area != targetArea;
            transition = Mathf.MoveTowards(transition,leaving ? 0 : 1,dt/(leaving ? .085f : .165f));
            if (leaving && transition == 0) Filter(targetFilter);
            content.alpha = Mathf.SmoothStep(0,1,transition);
            page.anchoredPosition = Vector2.up * ((leaving ? 12 : -12)*(1-content.alpha));
        }

        void Refresh()
        {
            bool any = visible.Count != 0;
            selection.gameObject.SetActive(any);
            portrait.enabled = title.enabled = status.enabled = detail.enabled = hint.enabled = any;
            empty.text = any ? "" : area==1 && regions[1].Fish.Count==0 ? "当前场景未识别到适用的钓点" : filter==2 ? "此范围内的鱼已全部钓到" : "尚无记录";
            if (!any) return;
            selectedAt = Time.unscaledTime;
            cursor = cells[index].rectTransform.anchoredPosition;
            var entry = visible[index];
            bool caught = entry.IsListedInCollection();
            int bag = entry.CollectedAmount;
            title.text = entry.GetCollectionName();
            portrait.sprite = entry.GetCollectionIcon();
            portrait.color = caught ? Color.white : new Color(.56f,.58f,.62f,1);
            status.text = !caught ? "未钓到" : (entry.IsVisibleInCollection() ? "已提交" : "已钓到")
                + (bag > 0 ? "    携带 "+bag+" 只" : "");
            if (area!=1 && nearby.Contains(entry)) status.text += "    本地可钓";
            detail.text = Wrap(entry.GetCollectionDesc(true),13);
            var clue = entry.HintDescription;
            hint.text = clue.IsEmpty ? "" : Wrap(clue.ToString(),14);
        }

        // Unity's legacy Text can shrink a whole Chinese sentence to fit one line.
        static string Wrap(string message, int width)
        {
            if (String.IsNullOrEmpty(message) || !message.Any(ch => ch >= '\u4e00' && ch <= '\u9fff')) return message;
            var lines = new List<string>();
            foreach (string paragraph in message.Split('\n'))
            {
                int start = 0;
                while (paragraph.Length-start > width)
                {
                    int length = width;
                    while (length>1 && "，。！？、；：）」』…".Contains(paragraph[start+length])) length--;
                    lines.Add(paragraph.Substring(start,length));
                    start += length;
                }
                lines.Add(paragraph.Substring(start));
            }
            return String.Join("\n",lines);
        }

        void Move(int next)
        {
            if (visible.Count==0) return;
            next = (next%visible.Count+visible.Count)%visible.Count;
            if (index==next) return;
            cells[index].rectTransform.localScale=Vector3.one;
            index = next;
            Refresh();
            UIManager.instance.uiAudioPlayer.PlaySelect();
        }
        int arrowSide;

        // Like the inventory, focus the side arrow without changing the selected item.
        void FocusArrow(int side)
        {
            arrowSide = side;
            selection.gameObject.SetActive(side != 0 || visible.Count != 0);
            if (side != 0) cursor = new Vector2(side * 646, 8);
            else if (visible.Count != 0) cursor = cells[index].rectTransform.anchoredPosition;
            if (selection.childCount == 2)
            {
                var offset = side == 0 ? new Vector2(-20,20) : new Vector2(-10,46);
                var size = Vector2.one * (side == 0 ? 47 : 68);
                ((RectTransform)selection.GetChild(0)).sizeDelta = size;
                ((RectTransform)selection.GetChild(1)).sizeDelta = size;
                ((RectTransform)selection.GetChild(0)).anchoredPosition = offset;
                ((RectTransform)selection.GetChild(1)).anchoredPosition = -offset;
            }
            selectedAt = Time.unscaledTime;
            UIManager.instance.uiAudioPlayer.PlaySelect();
        }

        static void SwitchPane(PlayMakerFSM inventory, int side)
        {
            inventory.SendEvent(side < 0 ? "MOVE PANE L" : "MOVE PANE R");
        }


        bool AtRowEdge(int direction)
        {
            if (direction == -1) return index % Columns == 0;
            return direction == 1 && ((index + 1) % Columns == 0 || index + 1 >= visible.Count);
        }

        public bool Tick(HeroActions actions, PlayMakerFSM inventory = null)
        {
            var keys = Keyboard.current;
            bool click = Input.GetMouseButtonDown(0);
            // The game can recenter a hidden cursor over slot 28 on keyboard input.
            Vector2 point=Vector2.zero;
            click = click && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                panel, Input.mousePosition, canvas.worldCamera, out point);
            if (click && back.rectTransform.rect.Contains((point-back.rectTransform.anchoredPosition)*2)) return true;
            if (inventory && !choosing)
            {
                bool left = actions.Left.WasPressed || actions.RsLeft.WasPressed ||
                    (keys != null && keys.leftArrowKey.wasPressedThisFrame);
                bool right = actions.Right.WasPressed || actions.RsRight.WasPressed ||
                    (keys != null && keys.rightArrowKey.wasPressedThisFrame);
                int side = left ? -1 : right ? 1 : 0;
                bool onArrow = click && Mathf.Abs(Mathf.Abs(point.x)-646)<42 && Mathf.Abs(point.y-8)<78;
                if (onArrow) side = point.x < 0 ? -1 : 1;
                if (arrowSide != 0)
                {
                    if (side == arrowSide || Platform.Current.GetMenuAction(actions,false,false) == Platform.MenuActions.Submit)
                    {
                        SwitchPane(inventory,arrowSide);
                        return false;
                    }
                    if (side == -arrowSide)
                    {
                        FocusArrow(0);
                        held = side;
                        repeatAt = Time.unscaledTime + .34f;
                        return false;
                    }
                    bool changeFilter = click || Input.mouseScrollDelta.y != 0 || actions.MenuExtra.WasPressed ||
                        (keys != null && (keys.tabKey.wasPressedThisFrame || keys.rKey.wasPressedThisFrame ||
                         keys.homeKey.wasPressedThisFrame || keys.pageUpKey.wasPressedThisFrame || keys.pageDownKey.wasPressedThisFrame));
                    if (!changeFilter) return false;
                    FocusArrow(0);
                }
                if (onArrow || (side != 0 && AtRowEdge(side)))
                {
                    FocusArrow(side);
                    return false;
                }
            }

            bool bottom=click && Mathf.Abs(point.y+262)<21;
            bool topRow=click && Mathf.Abs(point.y-245)<24;
            if ((keys!=null && keys.homeKey.wasPressedThisFrame) || (bottom && point.x < -363))
            {
                PickArea(targetArea==1 ? 0 : 1);
                return false;
            }
            if ((keys!=null && keys.rKey.wasPressedThisFrame) || actions.MenuExtra.WasPressed ||
                (bottom && Mathf.Abs(point.x+279)<68) || (topRow && Mathf.Abs(point.x-100)<102))
            {
                TogglePicker();
                return false;
            }
            if ((keys!=null && keys.pageUpKey.wasPressedThisFrame) || (topRow && Mathf.Abs(point.x+21)<19))
                PickArea(targetArea-1);
            else if ((keys!=null && keys.pageDownKey.wasPressedThisFrame) || (topRow && Mathf.Abs(point.x-221)<19))
                PickArea(targetArea+1);

            int stride=choosing ? 3 : Columns;
            int dir = actions.Left.IsPressed || (keys != null && keys.leftArrowKey.isPressed) ? -1 :
                      actions.Right.IsPressed || (keys != null && keys.rightArrowKey.isPressed) ? 1 :
                      actions.Up.IsPressed || (keys != null && keys.upArrowKey.isPressed) ? -stride :
                      actions.Down.IsPressed || (keys != null && keys.downArrowKey.isPressed) ? stride : 0;
            if (dir!=0 && (dir!=held || Time.unscaledTime>=repeatAt))
            {
                if (choosing) HighlightArea(regionCursor+dir);
                else if (!inventory || !AtRowEdge(dir))
                {
                    int next = index+dir;
                    if (Math.Abs(dir)==Columns && visible.Count>0)
                    {
                        if (next < 0) next = index + ((visible.Count-1-index)/Columns)*Columns;
                        if (next >= visible.Count) next = index%Columns;
                    }
                    Move(next);
                }
                repeatAt = Time.unscaledTime + (dir==held ? .115f : .34f);
            }
            held = dir;
            if (choosing)
            {
                if (click)
                    for(int i=0;i<choices.Length;i++)
                        if(choices[i].rectTransform.rect.Contains((point-choices[i].rectTransform.anchoredPosition)*2))
                        {
                            if (regionCursor!=i) HighlightArea(i);
                            PickArea(i);
                            break;
                        }
                if (actions.MenuSubmit.WasPressed || (keys!=null && keys.enterKey.wasPressedThisFrame)) PickArea(regionCursor);
                return false;
            }
            if ((keys!=null && keys.tabKey.wasPressedThisFrame) || actions.MenuSubmit.WasPressed ||
                Input.mouseScrollDelta.y<0 || (bottom && Mathf.Abs(point.x+133)<68)) SelectFilter(targetFilter+1);
            else if (Input.mouseScrollDelta.y>0) SelectFilter(targetFilter-1);
            if (topRow)
                for (int i=0; i<3; i++)
                    if (Mathf.Abs(point.x-tabs[i].rectTransform.anchoredPosition.x)<74) SelectFilter(i);
            if (click)
                for (int i=0; i<visible.Count; i++)
                {
                    var delta = point-cells[i].rectTransform.anchoredPosition;
                    if (Mathf.Abs(delta.x)<40 && Mathf.Abs(delta.y)<37) Move(i);
                }
            return false;
        }
    }
}
