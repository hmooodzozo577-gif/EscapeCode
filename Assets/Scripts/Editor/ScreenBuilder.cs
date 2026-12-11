using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static EscapeCode.EditorTools.UIFactory;

namespace EscapeCode.EditorTools
{
    /// <summary>
    /// Builds every generated screen with the design package UI kit, following the package mockups
    /// (UI/HUD/mockup_hud_en.png, UI/MainMenu/mockup_main_menu_en.png and the per-screen READMEs).
    /// Gameplay is shown at 3x (640x360 reference): the top wall rows are 192 px and the bottom wall row
    /// 96 px tall on the 1080p canvas, and the HUD is placed inside those wall bands.
    /// </summary>
    public static class ScreenBuilder
    {
        static readonly Color Dim = GameColors.TextDim;
        static readonly Color Cyan = GameColors.Cyan;
        static readonly Color White = GameColors.Text;
        static readonly Color Ink = new Color(0.04f, 0.08f, 0.14f);

        // ================================================================== shared panels
        public static SettingsPanel BuildSettings(Transform parent)
        {
            var panel = Panel(parent, "SettingsPanel", new Vector2(1060, 900), true, out var window);
            var settings = panel.gameObject.AddComponent<SettingsPanel>();
            settings.panel = panel;
            var content = Go("Content", window);
            Stretch(RT(content), 64, 72, 44, 44);
            VLayout(content, 12, Pad(0, 0, 0, 0), TextAnchor.UpperCenter);

            var titleRow = Go("TitleRow", content.transform);
            HLayout(titleRow, 16, Pad(0, 0, 0, 0), TextAnchor.MiddleCenter);
            Layout(Image(titleRow.transform, "Icon", Style.Icon("gear"), Cyan), 44, 44);
            Layout(Text(titleRow.transform, "Title", "settings.title", 54, White, TextAlignmentOptions.Center, false, false, true), -1, 72);
            Divider(content.transform, 860);
            Spacer(content.transform, 4);

            settings.language = Row(content.transform, "LanguageRow", "settings.language", "globe", r => Selector(r, "LanguageSelector", 420));
            Slider master = null, music = null, sfx = null;
            TMP_Text mv = null, muv = null, sv = null;
            Row(content.transform, "MasterRow", "settings.master", "speaker", r => { master = SliderWithValue(r, out mv); return master; });
            Row(content.transform, "MusicRow", "settings.music", "music", r => { music = SliderWithValue(r, out muv); return music; });
            Row(content.transform, "SfxRow", "settings.sfx", "speaker", r => { sfx = SliderWithValue(r, out sv); return sfx; });
            settings.masterSlider = master; settings.masterValue = mv;
            settings.musicSlider = music; settings.musicValue = muv;
            settings.sfxSlider = sfx; settings.sfxValue = sv;
            settings.fullscreenToggle = Row(content.transform, "FullscreenRow", "settings.fullscreen", "screen", r =>
            {
                var holder = Go("ToggleHolder", r);
                HLayout(holder, 0, Pad(0, 0, 0, 0), TextAnchor.MiddleCenter);
                Layout(holder.transform, 420, 60);
                return Toggle(holder.transform, "FullscreenToggle");
            });
            settings.resolution = Row(content.transform, "ResolutionRow", "settings.resolution", "screen", r => Selector(r, "ResolutionSelector", 420));

            var resetRow = Go("ResetRow", content.transform);
            HLayout(resetRow, 20, Pad(0, 0, 10, 0), TextAnchor.MiddleCenter);
            settings.resetRow = resetRow;
            settings.resetButton = Button(resetRow.transform, "ResetButton", "settings.reset", "warning", new Vector2(440, 68), 28, TextAnchor.MiddleCenter, false, ButtonStyle.Danger);

            var status = Text(content.transform, "Status", null, 24, GameColors.Gold, TextAlignmentOptions.Center);
            settings.statusLabel = status.gameObject.AddComponent<LocalizedText>();
            Layout(status, 860, 34);
            Spacer(content.transform, 0, 1);
            settings.backButton = Button(content.transform, "BackButton", "common.back", "back", new Vector2(360, 76), 30, TextAnchor.MiddleCenter, true);
            panel.defaultSelection = settings.language;
            panel.gameObject.SetActive(false);
            return settings;
        }

        static T Row<T>(Transform parent, string name, string labelKey, string icon, System.Func<Transform, T> control) where T : Component
        {
            var row = Go(name, parent);
            HLayout(row, 18, Pad(0, 0, 0, 0), TextAnchor.MiddleLeft);
            row.AddComponent<RtlMirror>().mirrorPosition = false;
            Layout(row.transform, 900, 66);
            Layout(Image(row.transform, "Icon", Style.Icon(icon), Dim), 32, 32);
            var label = Text(row.transform, "Label", labelKey, 30, White, TextAlignmentOptions.Left);
            Layout(label, -1, 60, 1);
            return control(row.transform);
        }

        static Slider SliderWithValue(Transform row, out TMP_Text value)
        {
            var holder = Go("SliderHolder", row);
            HLayout(holder, 14, Pad(0, 0, 0, 0), TextAnchor.MiddleLeft);
            Layout(holder.transform, 420, 60);
            var s = Slider(holder.transform, "Slider", 316);
            value = Literal(holder.transform, "Value", "80%", 28, Cyan, TextAlignmentOptions.Right);
            Layout(value, 90, 50);
            return s;
        }

        public static ConfirmDialog BuildConfirm(Transform parent)
        {
            var panel = Panel(parent, "ConfirmDialog", new Vector2(840, 400), true, out var window);
            var dialog = panel.gameObject.AddComponent<ConfirmDialog>();
            dialog.panel = panel;
            var content = Go("Content", window);
            Stretch(RT(content), 56, 64, 44, 40);
            VLayout(content, 22, Pad(0, 0, 0, 0), TextAnchor.MiddleCenter);
            Layout(Image(content.transform, "Icon", Style.Icon("warning"), GameColors.Gold), 52, 52);
            var msg = Text(content.transform, "Message", "menu.quit_confirm", 32, White, TextAlignmentOptions.Center, true);
            Layout(msg, 700, 100);
            dialog.message = msg.GetComponent<LocalizedText>();
            var buttons = Go("Buttons", content.transform);
            HLayout(buttons, 30, Pad(0, 0, 0, 0), TextAnchor.MiddleCenter);
            buttons.AddComponent<RtlMirror>().mirrorPosition = false;
            dialog.yesButton = Button(buttons.transform, "YesButton", "common.yes", "check", new Vector2(260, 76), 32, TextAnchor.MiddleCenter, false, ButtonStyle.Primary);
            dialog.noButton = Button(buttons.transform, "NoButton", "common.no", "back", new Vector2(260, 76), 32, TextAnchor.MiddleCenter, true);
            panel.defaultSelection = dialog.noButton;
            panel.gameObject.SetActive(false);
            return dialog;
        }

        // ================================================================== in-level UI
        public static GameplayUI BuildGameplayUI()
        {
            var canvas = Canvas("GameplayUI", 10);
            var ui = canvas.gameObject.AddComponent<GameplayUI>();
            var t = canvas.transform;
            FullScreenImage(t, "Vignette", Style.vignette, new Color(1, 1, 1, 0.45f));

            ui.hud = BuildHUD(t);

            // Intro card
            var intro = Panel(t, "IntroPanel", new Vector2(1080, 480), true, out var iw);
            intro.transform.Find("Dim").GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.08f, 0.45f);
            var ic = Go("Content", iw);
            Stretch(RT(ic), 64, 72, 48, 40);
            VLayout(ic, 10, Pad(0, 0, 0, 0), TextAnchor.UpperCenter);
            var lvl = Text(ic.transform, "LevelLabel", "level.label", 28, Cyan, TextAlignmentOptions.Center, false, true, true);
            Layout(lvl, 900, 40);
            var title = Text(ic.transform, "Title", "level1.title", 68, White, TextAlignmentOptions.Center, false, false, true);
            Layout(title, 940, 92);
            Divider(ic.transform, 700);
            var introText = Text(ic.transform, "IntroText", "level1.intro", 30, White, TextAlignmentOptions.Center, true);
            Layout(introText, 900, 120);
            Spacer(ic.transform, 0, 1);
            var press = Text(ic.transform, "PressStart", "level.press_start", 26, Cyan, TextAlignmentOptions.Center, false, false, true);
            Layout(press, 900, 40);
            var pulse = press.gameObject.AddComponent<Pulse>();
            pulse.minAlpha = 0.35f;
            pulse.frequency = 0.9f;
            ui.introPanel = intro;
            ui.introLevelLabel = lvl.GetComponent<LocalizedText>();
            ui.introTitle = title.GetComponent<LocalizedText>();
            ui.introText = introText.GetComponent<LocalizedText>();
            intro.gameObject.SetActive(false);

            // Failure
            var fail = Panel(t, "FailurePanel", new Vector2(860, 560), true, out var fw);
            var fc = Go("Content", fw);
            Stretch(RT(fc), 56, 64, 44, 40);
            VLayout(fc, 12, Pad(0, 0, 0, 0), TextAnchor.UpperCenter);
            Layout(Image(fc.transform, "Icon", Style.Icon("fail"), GameColors.Red), 72, 72);
            var ft = Text(fc.transform, "Title", "fail.title", 60, GameColors.Red, TextAlignmentOptions.Center, false, false, true);
            Layout(ft, 740, 80);
            var fr = Text(fc.transform, "Reason", "fail.reason.drone", 30, White, TextAlignmentOptions.Center, true);
            Layout(fr, 740, 50);
            var tip = Text(fc.transform, "Tip", "fail.tip.drone", 24, Dim, TextAlignmentOptions.Center, true);
            Layout(tip, 740, 64);
            Spacer(fc.transform, 0, 1);
            var fb = Go("Buttons", fc.transform);
            HLayout(fb, 26, Pad(0, 0, 0, 0), TextAnchor.MiddleCenter);
            fb.AddComponent<RtlMirror>().mirrorPosition = false;
            ui.retryButton = Button(fb.transform, "RetryButton", "fail.retry", "restart", new Vector2(330, 78), 32, TextAnchor.MiddleCenter, false, ButtonStyle.Primary);
            ui.failureMenuButton = Button(fb.transform, "MenuButton", "pause.main_menu", "home", new Vector2(330, 78));
            ui.failurePanel = fail;
            ui.failureReason = fr.GetComponent<LocalizedText>();
            ui.failureTip = tip.GetComponent<LocalizedText>();
            fail.defaultSelection = ui.retryButton;
            fail.gameObject.SetActive(false);

            // Complete
            var done = Panel(t, "CompletePanel", new Vector2(1080, 560), true, out var cw);
            var cc = Go("Content", cw);
            Stretch(RT(cc), 56, 64, 44, 40);
            VLayout(cc, 12, Pad(0, 0, 0, 0), TextAnchor.UpperCenter);
            Layout(Image(cc.transform, "Icon", Style.Icon("check"), GameColors.Gold), 72, 72);
            var ct = Text(cc.transform, "Title", "complete.title", 60, Cyan, TextAlignmentOptions.Center, false, false, true);
            Layout(ct, 940, 80);
            var cs = Text(cc.transform, "Subtitle", "complete.subtitle", 32, White, TextAlignmentOptions.Center);
            Layout(cs, 940, 48);
            var stats = Text(cc.transform, "Stats", "complete.stats_time", 26, Cyan, TextAlignmentOptions.Center);
            Layout(stats, 940, 40);
            Spacer(cc.transform, 0, 1);
            var cb = Go("Buttons", cc.transform);
            HLayout(cb, 22, Pad(0, 0, 0, 0), TextAnchor.MiddleCenter);
            cb.AddComponent<RtlMirror>().mirrorPosition = false;
            ui.nextButton = Button(cb.transform, "NextButton", "complete.next", "play", new Vector2(310, 78), 32, TextAnchor.MiddleCenter, false, ButtonStyle.Primary);
            ui.replayButton = Button(cb.transform, "ReplayButton", "complete.replay", "restart", new Vector2(280, 78));
            ui.completeMenuButton = Button(cb.transform, "MenuButton", "pause.main_menu", "home", new Vector2(310, 78));
            ui.completePanel = done;
            ui.completeTitle = ct.GetComponent<LocalizedText>();
            ui.completeSubtitle = cs.GetComponent<LocalizedText>();
            ui.completeStats = stats.GetComponent<LocalizedText>();
            ui.nextLabel = ui.nextButton.transform.Find("Label").GetComponent<LocalizedText>();
            done.defaultSelection = ui.nextButton;
            done.gameObject.SetActive(false);

            // Pause
            var pause = Panel(t, "PausePanel", new Vector2(660, 660), true, out var pw);
            var pc = Go("Content", pw);
            Stretch(RT(pc), 64, 72, 48, 48);
            VLayout(pc, 16, Pad(0, 0, 0, 0), TextAnchor.UpperCenter);
            var ptRow = Go("TitleRow", pc.transform);
            HLayout(ptRow, 16, Pad(0, 0, 0, 0), TextAnchor.MiddleCenter);
            Layout(Image(ptRow.transform, "Icon", Style.Icon("pause"), Cyan), 44, 44);
            Layout(Text(ptRow.transform, "Title", "pause.title", 58, White, TextAlignmentOptions.Center, false, false, true), -1, 78);
            Divider(pc.transform, 480);
            Spacer(pc.transform, 6);
            var bsize = new Vector2(480, 80);
            ui.resumeButton = Button(pc.transform, "ResumeButton", "pause.resume", "play", bsize, 32, TextAnchor.MiddleLeft, false, ButtonStyle.Primary);
            ui.restartButton = Button(pc.transform, "RestartButton", "pause.restart", "restart", bsize, 32, TextAnchor.MiddleLeft);
            ui.pauseSettingsButton = Button(pc.transform, "SettingsButton", "menu.settings", "gear", bsize, 32, TextAnchor.MiddleLeft);
            ui.pauseMenuButton = Button(pc.transform, "MenuButton", "pause.main_menu", "home", bsize, 32, TextAnchor.MiddleLeft);
            ui.pausePanel = pause;
            pause.defaultSelection = ui.resumeButton;
            pause.gameObject.SetActive(false);

            ui.settings = BuildSettings(t);
            ui.confirm = BuildConfirm(t);
            ui.settings.confirm = ui.confirm;
            return ui;
        }

        static HUDController BuildHUD(Transform parent)
        {
            var hudGo = Go("HUD", parent);
            Stretch(RT(hudGo));
            var hud = hudGo.AddComponent<HUDController>();

            // red edge flash during the last seconds of the countdown (design: ui_warning_vignette)
            var danger = FullScreenImage(hudGo.transform, "DangerVignette", Style.warningVignette, Color.white);
            danger.type = UnityEngine.UI.Image.Type.Sliced;
            hud.dangerVignette = danger.gameObject.AddComponent<CanvasGroup>();
            hud.dangerVignette.alpha = 0f;
            hud.dangerVignette.blocksRaycasts = false;

            // top-left level badge: "LEVEL 4 / Countdown Escape" + chip counter (mirrors to the right in Arabic)
            var badge = Image(hudGo.transform, "LevelBadge", Style.panel, Color.white, true);
            Place(RT(badge), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -22), new Vector2(520, 104));
            var bh = HLayout(badge.gameObject, 24, Pad(26, 26, 12, 16), TextAnchor.MiddleLeft);
            var fitter = badge.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            badge.gameObject.AddComponent<RtlMirror>();
            var titles = Go("Titles", badge.transform);
            VLayout(titles, 0, Pad(0, 0, 0, 0), TextAnchor.MiddleLeft);
            titles.AddComponent<RtlMirror>().mirrorPosition = false;
            var level = Text(titles.transform, "LevelLabel", "level.label", 20, Cyan, TextAlignmentOptions.Left, false, true, true);
            Layout(level, 260, 28);
            var levelTitle = Text(titles.transform, "LevelTitle", "level1.title", 30, White, TextAlignmentOptions.Left, false, false, true);
            Layout(levelTitle, 260, 44);
            var chipRow = Go("ChipRow", badge.transform);
            HLayout(chipRow, 10, Pad(0, 0, 0, 0), TextAnchor.MiddleLeft);
            chipRow.AddComponent<RtlMirror>().mirrorPosition = false;
            Layout(Image(chipRow.transform, "ChipIcon", Style.Icon("chip"), GameColors.Gold), 40, 40);
            var chipCount = Literal(chipRow.transform, "ChipCount", "0/1", 38, White, TextAlignmentOptions.Left);
            Layout(chipCount, 90, 50);
            hud.levelLabel = level.GetComponent<LocalizedText>();
            hud.levelTitle = levelTitle.GetComponent<LocalizedText>();
            hud.chipGroup = chipRow;
            hud.chipCount = chipCount;

            // top-right: countdown box + pause button
            var right = Go("TopRight", hudGo.transform);
            Place(RT(right), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -22), new Vector2(350, 88));
            HLayout(right, 14, Pad(0, 0, 0, 0), TextAnchor.UpperRight);
            right.AddComponent<RtlMirror>();
            var timer = Image(right.transform, "TimerPanel", Style.panel, Color.white, true);
            Layout(timer, 236, 88);
            HLayout(timer.gameObject, 12, Pad(22, 22, 8, 10), TextAnchor.MiddleCenter);
            var timerIcon = Image(timer.transform, "TimerIcon", Style.Icon("timer"), Cyan);
            Layout(timerIcon, 40, 40);
            var timerText = Literal(timer.transform, "TimerText", "01:00", 42, White, TextAlignmentOptions.Center);
            Layout(timerText, 130, 70);
            hud.timerGroup = timer.gameObject;
            hud.timerFrame = timer;
            hud.timerText = timerText;
            hud.timerIcon = timerIcon;
            hud.timerPulseTarget = RT(timer);
            var pauseButton = IconButton(right.transform, "PauseButton", "pause", new Vector2(88, 88));
            SetNavigationNone(pauseButton);
            hud.pauseButton = pauseButton;

            // bottom-centre objective bar (inside the bottom wall row)
            var bar = Image(hudGo.transform, "ObjectiveBar", Style.panel, Color.white, true);
            Place(RT(bar), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(1120, 72));
            HLayout(bar.gameObject, 22, Pad(30, 30, 8, 12), TextAnchor.MiddleLeft);
            bar.gameObject.AddComponent<RtlMirror>().mirrorPosition = false;
            var objCaption = Text(bar.transform, "Caption", "hud.objective", 22, Cyan, TextAlignmentOptions.Left, false, true, true);
            Layout(objCaption, 150, 50);
            var objective = Text(bar.transform, "Objective", "objective.chip", 25, White, TextAlignmentOptions.Left);
            Layout(objective, -1, 50, 1);
            hud.objectiveLabel = objective.GetComponent<LocalizedText>();

            // contextual notification (top-centre, below the wall band)
            var hint = Image(hudGo.transform, "Notification", Style.notification, Color.white, true);
            Place(RT(hint), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -214), new Vector2(900, 74));
            hud.hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            hud.hintGroup.blocksRaycasts = false;
            var hintText = Text(hint.transform, "Text", "hint.move", 27, White, TextAlignmentOptions.Center, true);
            Stretch(RT(hintText), 30, 30, 6, 10);
            hintText.verticalAlignment = VerticalAlignmentOptions.Middle;
            hud.hintLabel = hintText.GetComponent<LocalizedText>();

            // movement keys (shown in Level 1 only) at the bottom-left, inside the bottom wall row
            var keys = Image(hudGo.transform, "KeyHints", Style.panel, Color.white, true);
            Place(RT(keys), new Vector2(0, 0), new Vector2(0, 0), new Vector2(22, 12), new Vector2(250, 72));
            HLayout(keys.gameObject, 14, Pad(18, 18, 6, 8), TextAnchor.MiddleLeft);
            keys.gameObject.AddComponent<RtlMirror>();
            var wasd = Go("WASD", keys.transform);
            Layout(wasd.transform, 104, 58);
            Keycap(wasd.transform, "W", new Vector2(0, 15));
            Keycap(wasd.transform, "A", new Vector2(-34, -15));
            Keycap(wasd.transform, "S", new Vector2(0, -15));
            Keycap(wasd.transform, "D", new Vector2(34, -15));
            var move = Text(keys.transform, "Label", "hud.move", 24, White, TextAlignmentOptions.Left, false, false, true);
            Layout(move, 90, 50);
            hud.keyHints = keys.gameObject;
            return hud;
        }

        static void Keycap(Transform parent, string letter, Vector2 pos)
        {
            var cap = Image(parent, "Key" + letter, Style.keycap, Color.white, true);
            Place(RT(cap), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(30, 28));
            var l = Literal(cap.transform, "Letter", letter, 17, White, TextAlignmentOptions.Center);
            Stretch(RT(l), 0, 0, 0, 4);
        }

        // ================================================================== main menu
        public static MainMenuController BuildMainMenu(List<Sprite> previews)
        {
            var canvas = Canvas("MainMenuUI", 10);
            var t = canvas.transform;
            var menu = canvas.gameObject.AddComponent<MainMenuController>();
            FullScreenImage(t, "Vignette", Style.vignette, new Color(1, 1, 1, 0.5f));

            // design: dark panel 760 px wide stretched on the left (right in Arabic) over the Level 1 room
            var mainRoot = Go("MainPanel", t);
            Stretch(RT(mainRoot));
            mainRoot.AddComponent<CanvasGroup>();
            var main = mainRoot.AddComponent<UIPanel>();
            var column = Image(mainRoot.transform, "Column", Style.panel, new Color(1, 1, 1, 0.97f), true);
            column.raycastTarget = true;
            var crt = RT(column);
            crt.anchorMin = new Vector2(0, 0);
            crt.anchorMax = new Vector2(0, 1);
            crt.pivot = new Vector2(0, 0.5f);
            crt.sizeDelta = new Vector2(760, 0);
            crt.anchoredPosition = Vector2.zero;
            column.gameObject.AddComponent<RtlMirror>();
            main.window = crt;
            var col = Go("Content", column.transform);
            Stretch(RT(col), 84, 84, 120, 52);
            VLayout(col, 22, Pad(0, 0, 0, 0), TextAnchor.UpperLeft);
            col.AddComponent<RtlMirror>().mirrorPosition = false;

            var logo = Image(col.transform, "Logo", Style.Icon("logo"), Color.white);
            Layout(logo, 592, 148);
            var sub = Text(col.transform, "Tagline", "menu.subtitle", 30, White, TextAlignmentOptions.Left, true);
            Layout(sub, 592, 84);
            Spacer(col.transform, 26);
            var size = new Vector2(592, 88);
            menu.playButton = Button(col.transform, "PlayButton", "menu.play", "play", size, 38, TextAnchor.MiddleCenter, false, ButtonStyle.Primary);
            menu.levelSelectButton = Button(col.transform, "LevelSelectButton", "menu.level_select", "levels", size, 36);
            menu.settingsButton = Button(col.transform, "SettingsButton", "menu.settings", "gear", size, 36);
            menu.quitButton = Button(col.transform, "QuitButton", "menu.quit", "exit", size, 36, TextAnchor.MiddleCenter, true);
            Spacer(col.transform, 8);
            var cont = Text(col.transform, "ContinueLabel", "menu.new_game_hint", 26, Cyan, TextAlignmentOptions.Left);
            Layout(cont, 592, 40);
            menu.continueLabel = cont.GetComponent<LocalizedText>();
            Spacer(col.transform, 0, 1);
            var footer = Go("Footer", col.transform);
            HLayout(footer, 16, Pad(0, 0, 0, 0), TextAnchor.MiddleLeft);
            footer.AddComponent<RtlMirror>().mirrorPosition = false;
            Layout(footer.transform, 592, 64);
            var version = Text(footer.transform, "Version", "menu.footer", 22, Dim, TextAlignmentOptions.Left, true);
            Layout(version, -1, 56, 1);
            menu.languageButton = Button(footer.transform, "LanguageButton", "lang.switch", "globe", new Vector2(220, 60), 26);
            menu.mainPanel = main;
            main.defaultSelection = menu.playButton;

            menu.levelSelect = BuildLevelSelect(t, previews);
            menu.settings = BuildSettings(t);
            menu.storyPanel = BuildStory(t, out var begin, out var skip);
            menu.storyBeginButton = begin;
            menu.storySkipButton = skip;
            menu.confirm = BuildConfirm(t);
            menu.settings.confirm = menu.confirm;
            return menu;
        }

        static LevelSelectController BuildLevelSelect(Transform parent, List<Sprite> previews)
        {
            var panel = Panel(parent, "LevelSelectPanel", new Vector2(1780, 820), true, out var window);
            var ls = panel.gameObject.AddComponent<LevelSelectController>();
            ls.panel = panel;
            var content = Go("Content", window);
            Stretch(RT(content), 52, 62, 44, 40);
            VLayout(content, 18, Pad(0, 0, 0, 0), TextAnchor.UpperCenter);
            var titleRow = Go("TitleRow", content.transform);
            HLayout(titleRow, 16, Pad(0, 0, 0, 0), TextAnchor.MiddleCenter);
            Layout(Image(titleRow.transform, "Icon", Style.Icon("levels"), Cyan), 44, 44);
            Layout(Text(titleRow.transform, "Title", "levelselect.title", 56, White, TextAlignmentOptions.Center, false, false, true), -1, 74);
            Divider(content.transform, 1500);
            var row = Go("Cards", content.transform);
            HLayout(row, 24, Pad(0, 0, 8, 8), TextAnchor.MiddleCenter);
            row.AddComponent<RtlMirror>().mirrorPosition = false;
            Layout(row.transform, 1660, 500);
            var cards = new List<LevelCard>();
            for (int i = 0; i < 5; i++) cards.Add(BuildCard(row.transform, i + 1, i < previews.Count ? previews[i] : null));
            ls.cards = cards.ToArray();
            var hint = Text(content.transform, "LockedHint", "levelselect.hint", 24, Dim, TextAlignmentOptions.Center);
            Layout(hint, 1500, 34);
            Spacer(content.transform, 0, 1);
            ls.backButton = Button(content.transform, "BackButton", "common.back", "back", new Vector2(340, 76), 30, TextAnchor.MiddleCenter, true);
            panel.defaultSelection = cards[0].button;
            panel.gameObject.SetActive(false);
            return ls;
        }

        static LevelCard BuildCard(Transform parent, int number, Sprite preview)
        {
            var go = Go($"Card{number:00}", parent);
            var bg = go.AddComponent<Image>();
            bg.sprite = Style.cardUnlocked;
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            var button = go.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.75f, 1f, 1f);
            colors.selectedColor = new Color(0.75f, 1f, 1f);
            colors.pressedColor = new Color(0.55f, 0.85f, 0.95f);
            colors.disabledColor = Color.white;
            button.colors = colors;
            Layout(button, 304, 484);
            var fx = go.AddComponent<UIButtonFX>();
            fx.selectedScale = 1.05f;
            VLayout(go, 10, Pad(18, 18, 22, 22), TextAnchor.UpperCenter);
            var card = go.AddComponent<LevelCard>();
            card.levelNumber = number;
            card.button = button;
            card.background = bg;
            card.unlockedSprite = Style.cardUnlocked;
            card.lockedSprite = Style.cardLocked;
            card.completedSprite = Style.cardCompleted;
            var num = Text(go.transform, "Number", "level.label", 26, Cyan, TextAlignmentOptions.Center, false, true, true);
            Layout(num, 268, 36);
            var frame = Image(go.transform, "PreviewFrame", Style.panel, Color.white, true);
            Layout(frame, 268, 160);
            var prev = Image(frame.transform, "Preview", preview, Color.white);
            Stretch(RT(prev), 8, 8, 8, 8);
            var lockOverlay = Image(frame.transform, "LockOverlay", Style.white, new Color(0.02f, 0.03f, 0.07f, 0.6f));
            lockOverlay.preserveAspect = false;
            Stretch(RT(lockOverlay), 8, 8, 8, 8);
            var lockIcon = Image(lockOverlay.transform, "LockIcon", Style.Icon("lock"), GameColors.TextDim);
            Place(RT(lockIcon), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56, 56));
            var title = Text(go.transform, "Title", $"level{number}.title", 28, White, TextAlignmentOptions.Center, true, false, true);
            Layout(title, 268, 84);
            Spacer(go.transform, 0, 1);
            var statusRow = Go("Status", go.transform);
            HLayout(statusRow, 10, Pad(0, 0, 0, 0), TextAnchor.MiddleCenter);
            statusRow.AddComponent<RtlMirror>().mirrorPosition = false;
            Layout(statusRow.transform, 268, 40);
            var sIcon = Image(statusRow.transform, "StatusIcon", Style.Icon("lock"), GameColors.TextDim);
            Layout(sIcon, 28, 28);
            var sText = Text(statusRow.transform, "StatusText", "levelselect.locked", 24, GameColors.TextDim, TextAlignmentOptions.Center);
            Layout(sText, -1, 36);
            card.preview = prev;
            card.numberLabel = num.GetComponent<LocalizedText>();
            card.titleLabel = title.GetComponent<LocalizedText>();
            card.statusLabel = sText.GetComponent<LocalizedText>();
            card.statusIcon = sIcon;
            card.lockOverlay = lockOverlay.gameObject;
            card.lockIcon = Style.Icon("lock");
            card.checkIcon = Style.Icon("check");
            card.playIcon = Style.Icon("play");
            return card;
        }

        static UIPanel BuildStory(Transform parent, out Button begin, out Button skip)
        {
            var panel = Panel(parent, "StoryPanel", new Vector2(1240, 880), true, out var window);
            var content = Go("Content", window);
            Stretch(RT(content), 64, 72, 48, 44);
            VLayout(content, 16, Pad(0, 0, 0, 0), TextAnchor.UpperCenter);
            var bannerFrame = Image(content.transform, "BannerFrame", Style.panel, Color.white, true);
            Layout(bannerFrame, 1000, 380);
            var cover = Style.Icon("cover");
            var bannerGo = Go("Banner", bannerFrame.transform);
            Stretch(RT(bannerGo), 10, 10, 10, 10);
            var raw = bannerGo.AddComponent<RawImage>();
            raw.texture = cover != null ? cover.texture : null;
            raw.uvRect = new Rect(0f, 0.17f, 1f, 0.66f); // crop the 16:9 key art to the banner shape
            raw.raycastTarget = false;
            var title = Text(content.transform, "Title", "story.title", 50, Cyan, TextAlignmentOptions.Center, false, false, true);
            Layout(title, 1000, 66);
            var text = Text(content.transform, "Story", "story.text", 28, White, TextAlignmentOptions.Center, true);
            Layout(text, 1080, 190);
            Spacer(content.transform, 0, 1);
            var buttons = Go("Buttons", content.transform);
            HLayout(buttons, 26, Pad(0, 0, 0, 0), TextAnchor.MiddleCenter);
            buttons.AddComponent<RtlMirror>().mirrorPosition = false;
            begin = Button(buttons.transform, "BeginButton", "story.begin", "play", new Vector2(400, 84), 34, TextAnchor.MiddleCenter, false, ButtonStyle.Primary);
            skip = Button(buttons.transform, "SkipButton", "story.skip", "arrow_right", new Vector2(270, 84), 30);
            panel.defaultSelection = begin;
            panel.gameObject.SetActive(false);
            return panel;
        }

        // ================================================================== victory
        public static VictoryController BuildVictory(Sprite solvedScene, Sprite[] escapeFrames, Sprite[] victoryFrames)
        {
            var canvas = Canvas("VictoryUI", 10);
            var t = canvas.transform;
            var victory = canvas.gameObject.AddComponent<VictoryController>();

            // the solved Level 5 render (640x352) shown at exactly 3x, centred
            var stage = Go("Stage", t);
            Place(RT(stage), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1056));
            var bg = Image(stage.transform, "SolvedLevel5", solvedScene, Color.white);
            bg.preserveAspect = false;
            Stretch(RT(bg));
            // ECHO stands in the open final gate (tile x = 10, feet at y = 8.5): the escape effect plays there
            var escape = Image(stage.transform, "EscapeFx", escapeFrames.Length > 0 ? escapeFrames[0] : null, Color.white);
            Place(RT(escape), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.14f), new Vector2(0, 816), new Vector2(192, 192));
            escape.enabled = false;
            victory.escapeFx = escape;
            victory.escapeFrames = escapeFrames;

            var dimGo = Go("Dim", t);
            Stretch(RT(dimGo));
            var dimImg = dimGo.AddComponent<Image>();
            dimImg.sprite = Style.white;
            dimImg.color = new Color(0.02f, 0.03f, 0.08f, 1f);
            dimImg.raycastTarget = false;
            victory.dim = dimGo.AddComponent<CanvasGroup>();
            victory.dim.alpha = 0f;

            // celebrating ECHO on the left (right in Arabic)
            var celebrate = Go("Celebration", t);
            Place(RT(celebrate), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(470, -20), new Vector2(480, 480));
            celebrate.AddComponent<RtlMirror>();
            var fx = Image(celebrate.transform, "EscapeLoop", escapeFrames.Length > 0 ? escapeFrames[0] : null, Color.white);
            Stretch(RT(fx));
            var echo = Image(celebrate.transform, "ECHO", victoryFrames.Length > 0 ? victoryFrames[0] : null, Color.white);
            Stretch(RT(echo));
            victory.celebration = celebrate;
            victory.echoImage = echo;
            victory.echoFx = fx;
            victory.victoryFrames = victoryFrames;

            var panel = Panel(t, "VictoryPanel", new Vector2(800, 700), false, out var window);
            Place(window, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-90, 0), new Vector2(800, 700));
            window.gameObject.AddComponent<RtlMirror>();
            var content = Go("Content", window);
            Stretch(RT(content), 60, 70, 48, 44);
            VLayout(content, 14, Pad(0, 0, 0, 0), TextAnchor.UpperCenter);
            var kicker = Text(content.transform, "Kicker", "victory.kicker", 26, Cyan, TextAlignmentOptions.Center, false, true, true);
            Layout(kicker, 680, 38);
            var title = Text(content.transform, "Title", "victory.title", 70, White, TextAlignmentOptions.Center, false, false, true);
            Layout(title, 680, 92);
            Divider(content.transform, 560);
            var text = Text(content.transform, "Story", "victory.text", 28, White, TextAlignmentOptions.Center, true);
            Layout(text, 670, 170);
            Spacer(content.transform, 0, 1);
            var size = new Vector2(480, 78);
            victory.replayButton = Button(content.transform, "ReplayButton", "victory.replay", "restart", size, 32, TextAnchor.MiddleCenter, false, ButtonStyle.Primary);
            victory.levelSelectButton = Button(content.transform, "LevelSelectButton", "menu.level_select", "levels", size, 30);
            victory.menuButton = Button(content.transform, "MenuButton", "pause.main_menu", "home", size, 30);
            panel.defaultSelection = victory.replayButton;
            victory.panel = panel;
            panel.gameObject.SetActive(false);
            return victory;
        }
    }
}
