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
    [BepInPlugin("local.silksong.fishjournal", "Silk & Scale", "1.1.1")]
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
                view.Build(label.canvas.rootCanvas, label.font, direct);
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
                    if (quick || Input.GetMouseButtonDown(1) || (view != null && view.Tick(act)))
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
        Vector3 lastMouse;
        public bool Alive { get { return root && root.gameObject.activeInHierarchy; } }
        public void Dispose() { if (root) UnityEngine.Object.Destroy(root.gameObject); }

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

        public void Build(Canvas c, Font f, bool direct)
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
            int caught = all.Count(item => item.IsListedInCollection());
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
            tabs[0] = Label("全部  "+all.Count,-370,245,170,46,22);
            tabs[1] = Label("已钓到  "+caught,-165,245,170,46,22);
            tabs[2] = Label("未钓到  "+(all.Count-caught),40,245,170,46,22);
            marker = Picture("Underline",null,-370,221,112,1.5f);
            marker.color = accent;
            Picture("Divider",null,265,0,1,495).color = new Color(1,1,1,.38f);
            Label("方向键  选择", -345,-260,160,40,18).color = muted;
            Label("Tab  筛选", -165,-260,160,40,18).color = muted;
            back = Label("Esc  返回",15,-260,160,40,18);
            back.color = muted;

            page = Place("Entries",0,0,1440,810,panel);
            content = page.gameObject.AddComponent<CanvasGroup>();
            cells = new Image[all.Count];
            for (int i=0; i<cells.Length; i++)
                cells[i] = Picture("Slot "+i,null,-525+i%Columns*80,164-i/Columns*74,64,64);
            selection = Place("Selection",0,0,74,74);
            if (corner)
            {
                Picture("Corner",corner,-20,20,47,47,selection);
                Picture("Corner",corner,20,-20,47,47,selection).rectTransform.localRotation = Quaternion.Euler(0,0,180);
            }
            else Picture("Focus",null,0,-32,52,2,selection);
            empty = Label("",-165,0,650,80,26);
            title = Label("",433,226,292,54,31);
            portrait = Picture("Specimen",null,433,132,119,119);
            status = Label("",433,43,300,40,20);
            status.color = accent;
            detail = Label("",433,-52,290,137,21,TextAnchor.UpperLeft);
            hint = Label("",433,-202,290,135,19,TextAnchor.UpperLeft);
            hint.color = muted;
            lastMouse = Input.mousePosition;
            Filter(0);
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
            var previous = visible.Count == 0 ? null : visible[index];
            filter = n;
            visible.Clear();
            foreach (var item in all)
                if (filter==0 || item.IsListedInCollection()==(filter==1)) visible.Add(item);
            index = Math.Max(0,visible.IndexOf(previous));
            for (int i=0; i<cells.Length; i++)
            {
                var cell = cells[i];
                cell.enabled = i < visible.Count;
                if (!cell.enabled) continue;
                var fish = visible[i];
                bool known = fish.IsListedInCollection();
                cell.sprite = known || !ring ? fish.GetCollectionIcon() : ring;
                cell.color = known ? Color.white : fish.HintColor;
                cell.rectTransform.sizeDelta = Vector2.one * (known ? 64 : 36);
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
            bool leaving = targetFilter != filter;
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
            empty.text = any ? "" : (filter==2 ? "所有种类都已钓到" : "尚无记录");
            if (!any) return;
            cursor = cells[index].rectTransform.anchoredPosition;
            var entry = visible[index];
            bool caught = entry.IsListedInCollection();
            int bag = entry.CollectedAmount;
            title.text = entry.GetCollectionName();
            portrait.sprite = entry.GetCollectionIcon();
            portrait.color = caught ? Color.white : new Color(.56f,.58f,.62f,1);
            status.text = !caught ? "未钓到" : (entry.IsVisibleInCollection() ? "已提交" : "已钓到")
                + (bag > 0 ? "    携带 "+bag+" 只" : "");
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
            index = next;
            Refresh();
            UIManager.instance.uiAudioPlayer.PlaySelect();
        }
        public bool Tick(HeroActions actions)
        {
            if ((Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) ||
                actions.MenuExtra.WasPressed || actions.MenuSubmit.WasPressed || Input.mouseScrollDelta.y<0)
                SelectFilter(targetFilter+1);
            else if (Input.mouseScrollDelta.y>0) SelectFilter(targetFilter-1);
            var keys = Keyboard.current;
            int dir = actions.Left.IsPressed || (keys != null && keys.leftArrowKey.isPressed) ? -1 :
                      actions.Right.IsPressed || (keys != null && keys.rightArrowKey.isPressed) ? 1 :
                      actions.Up.IsPressed || (keys != null && keys.upArrowKey.isPressed) ? -Columns :
                      actions.Down.IsPressed || (keys != null && keys.downArrowKey.isPressed) ? Columns : 0;
            if (dir!=0 && (dir!=held || Time.unscaledTime>=repeatAt))
            {
                int next = index+dir;
                if (Math.Abs(dir)==Columns && visible.Count>0)
                {
                    if (next < 0) next = index + ((visible.Count-1-index)/Columns)*Columns;
                    if (next >= visible.Count) next = index%Columns;
                }
                Move(next);
                repeatAt = Time.unscaledTime + (dir==held ? .115f : .34f);
            }
            held = dir;
            bool click = Input.GetMouseButtonDown(0);
            if (click || lastMouse!=Input.mousePosition)
            {
                lastMouse = Input.mousePosition;
                Vector2 point;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(panel,lastMouse,canvas.worldCamera,out point))
                    return false;
                if (click && back.rectTransform.rect.Contains((point-back.rectTransform.anchoredPosition)*2)) return true;
                if (click && Mathf.Abs(point.y-245)<24)
                    for (int i=0; i<3; i++)
                        if (Mathf.Abs(point.x-tabs[i].rectTransform.anchoredPosition.x)<86) SelectFilter(i);
                for (int i=0; i<visible.Count; i++)
                {
                    var delta = point-cells[i].rectTransform.anchoredPosition;
                    if (Mathf.Abs(delta.x)<40 && Mathf.Abs(delta.y)<37) Move(i);
                }
            }
            return false;
        }
    }
}
