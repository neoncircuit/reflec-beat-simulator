#if UNITY_EDITOR
using ReflecBeatSimulator.Gameplay;
using ReflecBeatSimulator.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ReflecBeatSimulator.EditorTools
{
    /// <summary>
    /// Builds the UI of each scene in the "Afterimage" look. Sizes are for a 1920-wide canvas.
    /// <see cref="M1SceneBuilder"/> calls this and puts the result into the scenes.
    /// </summary>
    internal sealed class SceneUi
    {
        /// <summary>Fonts and shapes that all screens use.</summary>
        internal struct Assets
        {
            public Font Regular;
            public Font Bold;
            public Sprite Rounded;
            public Sprite Disc;
        }

        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = Vector2.one;
        private static readonly Vector2 BottomRight = new Vector2(1f, 0f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);

        private readonly Assets _assets;

        internal SceneUi(Assets assets)
        {
            _assets = assets;
        }

        // --- Screens ---

        /// <summary>Builds the score side of the play screen. The canvas is shared with the other play UI.</summary>
        internal GameplayUI CreateGameplay(GameObject canvas)
        {
            GameObject root = Stretch(canvas, "GameplayUI");
            var group = root.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            Label(root, "ComboLabel", "Combo", TopLeft, new Vector2(48f, -52f), new Vector2(280f, 40f), 30, TextAnchor.UpperLeft, DefaultVisualTheme.TextMuted);
            Text combo = Label(root, "ComboText", "0", TopLeft, new Vector2(48f, -88f), new Vector2(290f, 110f), 92, TextAnchor.UpperLeft, DefaultVisualTheme.TextPrimary, bold: true);
            Label(root, "ScoreLabel", "Score", TopLeft, new Vector2(48f, -230f), new Vector2(280f, 40f), 30, TextAnchor.UpperLeft, DefaultVisualTheme.TextMuted);
            Text score = Label(root, "ScoreText", "0.0%", TopLeft, new Vector2(48f, -268f), new Vector2(290f, 60f), 48, TextAnchor.UpperLeft, DefaultVisualTheme.TextPrimary, bold: true);

            Text judgment = Label(root, "JudgmentText", string.Empty, BottomCenter, new Vector2(0f, 80f), new Vector2(400f, 100f), 56, TextAnchor.MiddleCenter, DefaultVisualTheme.TextPrimary, bold: true);
            judgment.rectTransform.pivot = Center;
            judgment.gameObject.SetActive(false);

            var ui = root.AddComponent<GameplayUI>();
            Wire(ui, ("_scoreText", score), ("_comboText", combo), ("_judgmentText", judgment), ("_hudGroup", group));
            return ui;
        }

        /// <summary>Builds the HP bars and the Reflect button at the right of the playfield.</summary>
        internal DuelUI CreateDuel(GameObject canvas)
        {
            GameObject root = Stretch(canvas, "DuelPanel");

            (Text playerHp, Slider playerBar) = HpBar(root, "Player", "You", -52f, DefaultVisualTheme.Player);
            (Text rivalHp, Slider rivalBar) = HpBar(root, "Rival", "Rival", -184f, DefaultVisualTheme.Rival);

            Image back = Shape(root, "ReflectTrack", _assets.Disc, BottomRight, new Vector2(-58f, 170f), new Vector2(244f, 244f), DefaultVisualTheme.Track);
            Image ring = Shape(back.gameObject, "GaugeRing", _assets.Disc, Center, Vector2.zero, new Vector2(244f, 244f), DefaultVisualTheme.Accent);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillAmount = 0f;

            Image face = Shape(back.gameObject, "ReflectButton", _assets.Disc, Center, Vector2.zero, new Vector2(212f, 212f), DefaultVisualTheme.Surface);
            face.raycastTarget = true;
            Button button = MakeButton(face);
            Text reflect = Label(face.gameObject, "Text", "Reflect", Center, new Vector2(0f, 14f), new Vector2(200f, 60f), 42, TextAnchor.MiddleCenter, DefaultVisualTheme.TextMuted, bold: true);
            Text gauge = Label(face.gameObject, "GaugeText", "0%", Center, new Vector2(0f, -34f), new Vector2(200f, 40f), 28, TextAnchor.MiddleCenter, DefaultVisualTheme.TextMuted);

            var ui = root.AddComponent<DuelUI>();
            Wire(ui, ("_playerHpBar", playerBar), ("_rivalHpBar", rivalBar), ("_gaugeRing", ring), ("_reflectFace", face),
                ("_reflectButton", button), ("_playerHpText", playerHp), ("_rivalHpText", rivalHp), ("_reflectText", reflect), ("_gaugeText", gauge));
            return ui;
        }

        /// <summary>Builds the panel that shows the songs of a file. It covers the song menu and fits on a phone.</summary>
        internal AddSongsUI CreateAddSongs(GameObject canvas)
        {
            const float width = 952f;
            GameObject root = Stretch(canvas, "AddSongsUI");
            GameObject panel = Stretch(root, "AddSongsPanel");
            panel.AddComponent<Image>().color = DefaultVisualTheme.Dimmer;
            GameObject card = Shape(panel, "Card", _assets.Rounded, Center, Vector2.zero, new Vector2(1080f, 746f), DefaultVisualTheme.Surface).gameObject;
            Text title = Label(card, "TitleText", "Add songs", TopLeft, new Vector2(64f, -44f), new Vector2(width, 68f), 54, TextAnchor.UpperLeft, DefaultVisualTheme.TextPrimary, bold: true);
            Text file = Label(card, "FileText", "File", TopLeft, new Vector2(64f, -120f), new Vector2(width, 44f), 30, TextAnchor.UpperLeft, DefaultVisualTheme.TextMuted);
            FitInside(file, 18);
            Text message = Label(card, "MessageText", "Message", TopLeft, new Vector2(64f, -190f), new Vector2(width, 372f), 38, TextAnchor.UpperLeft, DefaultVisualTheme.TextPrimary);
            FitInside(message, 24);

            GameObject view = Rect(card, "SongsToAdd", TopLeft, new Vector2(64f, -190f), new Vector2(width, 372f));
            RectTransform content = ScrollView(view, 0f);
            GameObject row = Rect(content.gameObject, "Row", TopLeft, Vector2.zero, new Vector2(width, 124f));
            row.AddComponent<LayoutElement>().preferredHeight = 124f;
            Shape(row, "Divider", null, TopLeft, Vector2.zero, new Vector2(width, 2f), DefaultVisualTheme.Divider);
            FitInside(Label(row, "TitleText", "Title", TopLeft, new Vector2(0f, -18f), new Vector2(760f, 52f), 40, TextAnchor.UpperLeft, DefaultVisualTheme.TextPrimary, bold: true), 22);
            Label(row, "StatusText", "Ready to play", TopLeft, new Vector2(0f, -72f), new Vector2(760f, 40f), 28, TextAnchor.UpperLeft, DefaultVisualTheme.GradeGreat);
            Label(row, "LevelText", "Level 1", TopRight, new Vector2(0f, 0f), new Vector2(180f, 124f), 34, TextAnchor.MiddleRight, DefaultVisualTheme.Accent, bold: true);
            row.SetActive(false);

            Button cancel = TextButton(card, "CancelButton", "Cancel", TopLeft, new Vector2(64f, -594f), new Vector2(416f, 104f), accent: false);
            Button add = TextButton(card, "AddButton", "Add songs", TopLeft, new Vector2(512f, -594f), new Vector2(504f, 104f), accent: true);
            panel.SetActive(false);

            var ui = root.AddComponent<AddSongsUI>();
            Wire(ui, ("_panel", panel), ("_titleText", title), ("_fileText", file), ("_messageText", message), ("_list", view.GetComponent<ScrollRect>()), ("_rowTemplate", row),
                ("_cancelButton", cancel), ("_cancelLabel", cancel.GetComponentInChildren<Text>(true)), ("_addButton", add), ("_addLabel", add.GetComponentInChildren<Text>(true)));
            return ui;
        }

        /// <summary>Builds the pause button, the menu, and the count-in. The button is away from the hands of the player.</summary>
        internal PauseUI CreatePause(GameObject canvas)
        {
            GameObject root = Stretch(canvas, "PauseUI");
            Image face = Shape(root, "PauseButton", _assets.Rounded, TopLeft, new Vector2(48f, -384f), new Vector2(116f, 116f), DefaultVisualTheme.SurfaceSelected);
            face.raycastTarget = true;
            Button pause = MakeButton(face);
            foreach (float x in new[] { -14f, 14f })
                Shape(face.gameObject, "Bar", null, Center, new Vector2(x, 0f), new Vector2(14f, 44f), DefaultVisualTheme.TextPrimary);

            GameObject menu = Stretch(root, "PauseMenu");
            menu.AddComponent<Image>().color = DefaultVisualTheme.Dimmer;
            GameObject panel = Shape(menu, "PausePanel", _assets.Rounded, Center, Vector2.zero, new Vector2(744f, 660f), DefaultVisualTheme.Surface).gameObject;
            Label(panel, "TitleText", "Paused", TopLeft, new Vector2(64f, -56f), new Vector2(616f, 80f), 60, TextAnchor.UpperLeft, DefaultVisualTheme.TextPrimary, bold: true);
            Text song = Label(panel, "SongText", "Song", TopLeft, new Vector2(64f, -136f), new Vector2(616f, 48f), 34, TextAnchor.UpperLeft, DefaultVisualTheme.TextMuted);
            FitInside(song, 20);
            Button resume = TextButton(panel, "ResumeButton", "Resume", TopLeft, new Vector2(64f, -236f), new Vector2(616f, 104f), accent: true);
            Button retry = TextButton(panel, "RetryButton", "Retry", TopLeft, new Vector2(64f, -364f), new Vector2(616f, 104f), accent: false);
            Button songList = TextButton(panel, "SongListButton", "Choose a song", TopLeft, new Vector2(64f, -492f), new Vector2(616f, 104f), accent: false);
            menu.SetActive(false);

            GameObject countIn = Stretch(root, "CountIn");
            var veil = countIn.AddComponent<Image>();
            veil.color = DefaultVisualTheme.CountInDimmer;
            veil.raycastTarget = false;
            Text count = Label(countIn, "CountText", "3", Center, new Vector2(0f, 150f), new Vector2(500f, 320f), 300, TextAnchor.MiddleCenter, DefaultVisualTheme.Accent, bold: true);
            Label(countIn, "ReadyText", "Get ready", Center, new Vector2(0f, -30f), new Vector2(500f, 60f), 44, TextAnchor.MiddleCenter, DefaultVisualTheme.TextPrimary);
            countIn.SetActive(false);

            var ui = root.AddComponent<PauseUI>();
            Wire(ui, ("_pauseButton", pause), ("_menu", menu), ("_songText", song), ("_resumeButton", resume), ("_retryButton", retry),
                ("_songListButton", songList), ("_countIn", countIn), ("_countText", count));
            return ui;
        }

        /// <summary>Builds the results panel. It is hidden until the chart ends.</summary>
        internal ResultsUI CreateResults(GameObject canvas)
        {
            GameObject dimmer = Stretch(canvas, "ResultsDimmer");
            var dimmerImage = dimmer.AddComponent<Image>();
            dimmerImage.color = DefaultVisualTheme.Dimmer;
            dimmer.SetActive(false);

            GameObject panel = Shape(canvas, "ResultsPanel", _assets.Rounded, Center, Vector2.zero, new Vector2(1160f, 700f), DefaultVisualTheme.Surface).gameObject;
            panel.SetActive(false);
            panel.AddComponent<CanvasGroup>().alpha = 0f;
            var fade = panel.AddComponent<PanelFadeSlide>();

            Text headline = Label(panel, "HeadlineText", string.Empty, TopLeft, new Vector2(64f, -52f), new Vector2(1000f, 80f), 60, TextAnchor.UpperLeft, DefaultVisualTheme.TextPrimary, bold: true);
            Text grade = Label(panel, "GradeText", string.Empty, TopLeft, new Vector2(64f, -160f), new Vector2(480f, 250f), 210, TextAnchor.MiddleLeft, DefaultVisualTheme.Accent, bold: true);
            Label(panel, "RateLabel", "Score", TopLeft, new Vector2(600f, -176f), new Vector2(240f, 40f), 30, TextAnchor.UpperLeft, DefaultVisualTheme.TextMuted);
            Text rate = Label(panel, "RateText", string.Empty, TopLeft, new Vector2(600f, -214f), new Vector2(260f, 80f), 60, TextAnchor.UpperLeft, DefaultVisualTheme.TextPrimary, bold: true);
            Label(panel, "ComboLabel", "Max combo", TopLeft, new Vector2(860f, -176f), new Vector2(240f, 40f), 30, TextAnchor.UpperLeft, DefaultVisualTheme.TextMuted);
            Text combo = Label(panel, "ComboText", string.Empty, TopLeft, new Vector2(860f, -214f), new Vector2(240f, 80f), 60, TextAnchor.UpperLeft, DefaultVisualTheme.TextPrimary, bold: true);

            Text just = Count(panel, "Just", 600f, DefaultVisualTheme.GradeJust);
            Text great = Count(panel, "Great", 730f, DefaultVisualTheme.GradeGreat);
            Text good = Count(panel, "Good", 860f, DefaultVisualTheme.GradeGood);
            Text miss = Count(panel, "Miss", 990f, DefaultVisualTheme.GradeMiss);
            Text sync = Label(panel, "SyncText", string.Empty, TopLeft, new Vector2(64f, -474f), new Vector2(1032f, 40f), 26, TextAnchor.MiddleLeft, DefaultVisualTheme.TextMuted);

            Button retry = TextButton(panel, "RetryButton", "Retry", TopLeft, new Vector2(64f, -540f), new Vector2(500f, 104f), accent: false);
            Button back = TextButton(panel, "BackButton", "Choose a song", TopLeft, new Vector2(596f, -540f), new Vector2(500f, 104f), accent: true);

            var ui = panel.AddComponent<ResultsUI>();
            Wire(ui, ("_panel", panel), ("_panelFade", fade), ("_dimmer", dimmer), ("_headlineText", headline), ("_gradeText", grade),
                ("_rateText", rate), ("_comboText", combo), ("_justText", just), ("_greatText", great), ("_goodText", good), ("_missText", miss),
                ("_syncText", sync), ("_retryButton", retry), ("_backButton", back));
            return ui;
        }

        /// <summary>Builds the calibration screen.</summary>
        internal (CalibrationUI ui, CalibrationBeatMarker marker) CreateCalibration(GameObject canvas)
        {
            Backdrop(canvas);
            Label(canvas, "TitleText", "Calibrate timing", TopLeft, new Vector2(96f, -80f), new Vector2(1000f, 80f), 60, TextAnchor.UpperLeft, DefaultVisualTheme.TextPrimary, bold: true);
            Text instruction = Label(canvas, "InstructionText", "Tap in time with the clicks.", TopLeft, new Vector2(96f, -160f), new Vector2(1200f, 50f), 34, TextAnchor.UpperLeft, DefaultVisualTheme.TextMuted);

            Image track = Shape(canvas, "BeatRing", _assets.Disc, Center, new Vector2(0f, 90f), new Vector2(330f, 330f), DefaultVisualTheme.SurfaceSelected);
            Shape(track.gameObject, "BeatRingInner", _assets.Disc, Center, Vector2.zero, new Vector2(314f, 314f), DefaultVisualTheme.MenuBackground);
            var marker = Shape(track.gameObject, "CalibrationBeatMarker", _assets.Disc, Center, Vector2.zero, new Vector2(210f, 210f), DefaultVisualTheme.Accent)
                .gameObject.AddComponent<CalibrationBeatMarker>();

            Text last = Stat(canvas, "LastDelta", "Last tap", -440f);
            Text average = Stat(canvas, "Average", "Average", 0f);
            Text stored = Stat(canvas, "StoredOffset", "Saved offset", 440f);
            Button down = TextButton(canvas, "NudgeDownButton", "-5 ms", BottomCenter, new Vector2(340f, 90f), new Vector2(180f, 84f), accent: false);
            Button up = TextButton(canvas, "NudgeUpButton", "+5 ms", BottomCenter, new Vector2(540f, 90f), new Vector2(180f, 84f), accent: false);

            GameObject done = Rect(canvas, "DoneGroup", BottomCenter, new Vector2(-220f, 90f), new Vector2(640f, 84f));
            done.SetActive(false);
            done.AddComponent<CanvasGroup>().alpha = 0f;
            var fade = done.AddComponent<PanelFadeSlide>();
            Button retry = TextButton(done, "RetryButton", "Retry", TopLeft, Vector2.zero, new Vector2(300f, 84f), accent: false);
            Button finish = TextButton(done, "DoneButton", "Done", TopLeft, new Vector2(324f, 0f), new Vector2(316f, 84f), accent: true);

            var ui = Rect(canvas, "CalibrationUI", Center, Vector2.zero, Vector2.zero).AddComponent<CalibrationUI>();
            Wire(ui, ("_instructionText", instruction), ("_lastDeltaText", last), ("_averageText", average), ("_storedOffsetText", stored),
                ("_doneGroup", done), ("_donePanelFade", fade), ("_retryButton", retry), ("_doneButton", finish), ("_nudgeUpButton", up), ("_nudgeDownButton", down));
            return (ui, marker);
        }

        /// <summary>Builds the song list, the play settings, and the Play button.</summary>
        internal ChartSelectUI CreateChartSelect(GameObject canvas, string cardPrefabPath)
        {
            Backdrop(canvas);
            GameObject root = Stretch(canvas, "ChartSelectUI");
            Text title = Label(root, "TitleText", "Choose a song", TopLeft, new Vector2(96f, -80f), new Vector2(746f, 80f), 60, TextAnchor.UpperLeft, DefaultVisualTheme.TextPrimary, bold: true);
            FitInside(title, 30);
            Button addSongs = TextButton(root, "AddSongsButton", "+  Add songs", TopRight, new Vector2(-714f, -76f), new Vector2(340f, 92f), accent: false);

            RectTransform content = SongList(root);

            const float columnWidth = 546f;
            GameObject settings = Shape(root, "PlaySettings", _assets.Rounded, TopRight, new Vector2(-96f, -200f), new Vector2(columnWidth, 736f), DefaultVisualTheme.Surface).gameObject;
            Text settingsTitle = Label(settings, "SettingsTitle", "Play settings", TopLeft, new Vector2(44f, -36f), new Vector2(400f, 50f), 36, TextAnchor.UpperLeft, DefaultVisualTheme.TextPrimary, bold: true);

            GameObject speed = Row(settings, "NoteSpeed", "Note speed", 0);
            Button previous = TextButton(speed, "PrevButton", "<", TopRight, new Vector2(-196f, -12f), new Vector2(72f, 72f), accent: false);
            Text speedValue = Label(speed, "Value", "1.00 s", TopRight, new Vector2(-72f, -12f), new Vector2(124f, 72f), 32, TextAnchor.MiddleCenter, DefaultVisualTheme.TextPrimary, bold: true);
            Button next = TextButton(speed, "NextButton", ">", TopRight, new Vector2(0f, -12f), new Vector2(72f, 72f), accent: false);
            Toggle autoplay = ToggleRow(settings, "AutoplayToggle", "Autoplay", 1);
            Button rivalView = ChoiceRow(settings, "RivalView", "Rival notes", "Show", 2);
            Button notePaths = ChoiceRow(settings, "NotePaths", "Note paths", "Angled", 3);
            Toggle syncCheck = ToggleRow(settings, "SyncCheckToggle", "Sync check", 4);
            Button calibrate = TextButton(root, "CalibrateButton", "Calibrate timing", TopRight, new Vector2(-140f, -818f), new Vector2(columnWidth - 88f, 84f), accent: false);

            Button remove = TextButton(root, "RemoveButton", "Remove", TopRight, new Vector2(-140f, -818f), new Vector2(221f, 84f), accent: false);
            remove.GetComponentInChildren<Text>().color = DefaultVisualTheme.Rival;
            remove.gameObject.SetActive(false);

            Button play = TextButton(root, "PlayButton", "Play", BottomRight, new Vector2(-96f, 72f), new Vector2(columnWidth, 128f), accent: true);
            Text playLabel = play.GetComponentInChildren<Text>();
            playLabel.fontSize = 42;
            FitInside(playLabel, 24);

            var ui = root.AddComponent<ChartSelectUI>();
            Wire(ui, ("_titleText", title), ("_content", content), ("_chartButtonPrefab", CreateSongCard(cardPrefabPath)), ("_autoplayToggle", autoplay),
                ("_syncCheckToggle", syncCheck), ("_rivalViewButton", rivalView), ("_rivalViewLabel", rivalView.transform.Find("Value").GetComponent<Text>()),
                ("_notePathsButton", notePaths), ("_notePathsLabel", notePaths.transform.Find("Value").GetComponent<Text>()), ("_calibrateButton", calibrate), ("_addSongsButton", addSongs), ("_removeButton", remove), ("_playButton", play), ("_playLabel", playLabel),
                ("_approachTimeLabel", speedValue), ("_approachTimePrevButton", previous), ("_approachTimeNextButton", next));

            var layout = root.AddComponent<ChartSelectLayout>();
            Wire(layout, ("_title", title.rectTransform), ("_addSongsButton", addSongs.transform), ("_settings", settings.transform), ("_settingsTitle", settingsTitle.rectTransform), ("_calibrateButton", calibrate.transform),
                ("_calibrateLabel", calibrate.GetComponentInChildren<Text>()), ("_removeButton", remove.transform), ("_playButton", play.transform));
            Wire(ui, ("_layout", layout));
            WireList(layout, "_rows", speed.transform, autoplay.transform, rivalView.transform, notePaths.transform, syncCheck.transform);
            return ui;
        }

        // --- Parts ---

        private RectTransform SongList(GameObject parent)
        {
            GameObject view = Stretch(parent, "SongList");
            var viewRect = (RectTransform)view.transform;
            viewRect.offsetMin = new Vector2(96f, 72f);
            viewRect.offsetMax = new Vector2(-714f, -200f);
            return ScrollView(view, 28f);
        }

        /// <summary>Makes a list that scrolls up and down. Returns the parent for the rows.</summary>
        private static RectTransform ScrollView(GameObject view, float spacing)
        {
            view.AddComponent<RectMask2D>();
            // An invisible image lets a drag between two cards scroll the list.
            view.AddComponent<Image>().color = Color.clear;

            var content = (RectTransform)Rect(view, "Content", TopLeft, Vector2.zero, Vector2.zero).transform;
            content.anchorMax = TopRight;

            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = view.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = (RectTransform)view.transform;
            scroll.content = content;
            return content;
        }

        private GameObject CreateSongCard(string path)
        {
            const float height = 176f;
            var root = new GameObject("ChartButton", typeof(RectTransform));
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(1110f, height);
            // The list sets the height from this value, not from the size of the card.
            root.AddComponent<LayoutElement>().preferredHeight = height;
            var image = root.AddComponent<Image>();
            SetShape(image, _assets.Rounded, DefaultVisualTheme.Surface);
            MakeButton(image);

            Image strip = Shape(root, "SelectedStrip", null, TopLeft, Vector2.zero, new Vector2(10f, 0f), DefaultVisualTheme.Accent);
            strip.rectTransform.anchorMin = Vector2.zero;
            strip.gameObject.SetActive(false);

            FitInside(Label(root, "TitleText", "Title", TopLeft, new Vector2(56f, -38f), new Vector2(760f, 62f), 48, TextAnchor.UpperLeft, DefaultVisualTheme.TextPrimary, bold: true), 24);
            FitInside(Label(root, "ArtistText", "Artist", TopLeft, new Vector2(56f, -104f), new Vector2(760f, 44f), 30, TextAnchor.UpperLeft, DefaultVisualTheme.TextMuted), 18);
            Image tag = Shape(root, "AddedTag", _assets.Rounded, TopLeft, new Vector2(56f, -101f), new Vector2(112f, 42f), DefaultVisualTheme.Divider);
            Label(tag.gameObject, "Text", "Added", Center, Vector2.zero, new Vector2(112f, 42f), 24, TextAnchor.MiddleCenter, DefaultVisualTheme.GradeGreat, bold: true);
            tag.gameObject.SetActive(false);
            Label(root, "DifficultyText", "Level 1", TopRight, new Vector2(-48f, -44f), new Vector2(240f, 44f), 34, TextAnchor.UpperRight, DefaultVisualTheme.Accent, bold: true);
            Label(root, "BestText", "Not played", TopRight, new Vector2(-48f, -104f), new Vector2(240f, 44f), 30, TextAnchor.UpperRight, DefaultVisualTheme.TextMuted);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Beams of light that reflect off the top edge, each one weaker than the one before.</summary>
        private static void Backdrop(GameObject canvas)
        {
            GameObject root = Stretch(canvas, "Backdrop");
            root.transform.SetAsFirstSibling();
            for (int i = 0; i < 6; i++)
            {
                Color color = DefaultVisualTheme.Beam;
                color.a *= 1f - i * 0.15f;
                foreach (float side in new[] { -1f, 1f })
                {
                    Image beam = Shape(root, $"Beam{i}", null, TopCenter, new Vector2(-190f + i * 21f, 0f), new Vector2(3f, 2200f), color);
                    beam.rectTransform.pivot = TopCenter;
                    beam.rectTransform.localRotation = Quaternion.Euler(0f, 0f, side * 41f);
                }
            }
        }

        private (Text value, Slider bar) HpBar(GameObject parent, string name, string label, float y, Color color)
        {
            const float width = 280f;
            Label(parent, $"{name}Label", label, TopRight, new Vector2(-40f, y), new Vector2(width, 44f), 30, TextAnchor.LowerLeft, DefaultVisualTheme.TextMuted);
            Text value = Label(parent, $"{name}HpText", "0", TopRight, new Vector2(-40f, y), new Vector2(width, 44f), 38, TextAnchor.LowerRight, DefaultVisualTheme.TextPrimary, bold: true);

            Image track = Shape(parent, $"{name}HpBar", null, TopRight, new Vector2(-40f, y - 58f), new Vector2(width, 18f), DefaultVisualTheme.Track);
            Image fill = Shape(track.gameObject, "Fill", null, Center, Vector2.zero, Vector2.zero, color);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;

            var bar = track.gameObject.AddComponent<Slider>();
            bar.fillRect = fill.rectTransform;
            bar.transition = Selectable.Transition.None;
            bar.interactable = false;
            bar.value = 1f;
            return (value, bar);
        }

        private Text Count(GameObject panel, string name, float x, Color color)
        {
            Label(panel, $"{name}Label", name, TopLeft, new Vector2(x, -330f), new Vector2(120f, 40f), 28, TextAnchor.UpperLeft, color);
            return Label(panel, $"{name}Text", "0", TopLeft, new Vector2(x, -366f), new Vector2(120f, 60f), 44, TextAnchor.UpperLeft, DefaultVisualTheme.TextPrimary, bold: true);
        }

        private Text Stat(GameObject canvas, string name, string label, float x)
        {
            Label(canvas, $"{name}Label", label, BottomCenter, new Vector2(x, 306f), new Vector2(400f, 40f), 30, TextAnchor.MiddleCenter, DefaultVisualTheme.TextMuted);
            return Label(canvas, $"{name}Text", "--", BottomCenter, new Vector2(x, 226f), new Vector2(400f, 76f), 56, TextAnchor.MiddleCenter, DefaultVisualTheme.TextPrimary, bold: true);
        }

        private GameObject Row(GameObject parent, string name, string label, int index)
        {
            const float height = 96f;
            GameObject row = Rect(parent, name, TopLeft, new Vector2(44f, -110f - index * height), new Vector2(458f, height));
            Label(row, "Label", label, TopLeft, Vector2.zero, new Vector2(260f, height), 32, TextAnchor.MiddleLeft, DefaultVisualTheme.TextMuted);
            Shape(row, "Divider", null, new Vector2(0f, 0f), Vector2.zero, new Vector2(458f, 2f), DefaultVisualTheme.Divider);
            return row;
        }

        private Toggle ToggleRow(GameObject parent, string name, string label, int index)
        {
            Image target = TouchRow(parent, name, label, "Off", index);
            var toggle = target.gameObject.AddComponent<Toggle>();
            toggle.transition = Selectable.Transition.None;
            toggle.targetGraphic = target;
            toggle.isOn = false;
            return toggle;
        }

        /// <summary>A row that goes to the next choice at each tap.</summary>
        private Button ChoiceRow(GameObject parent, string name, string label, string value, int index)
        {
            Image target = TouchRow(parent, name, label, value, index);
            var button = target.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = target;
            return button;
        }

        private Image TouchRow(GameObject parent, string name, string label, string value, int index)
        {
            GameObject row = Row(parent, name, label, index);
            Label(row, "Value", value, TopRight, Vector2.zero, new Vector2(180f, 96f), 32, TextAnchor.MiddleRight, DefaultVisualTheme.TextPrimary, bold: true);
            // An invisible image makes the whole row a touch target.
            var target = row.AddComponent<Image>();
            target.color = Color.clear;
            return target;
        }

        private Button TextButton(GameObject parent, string name, string label, Vector2 anchor, Vector2 position, Vector2 size, bool accent)
        {
            Image image = Shape(parent, name, _assets.Rounded, anchor, position, size, accent ? DefaultVisualTheme.Accent : DefaultVisualTheme.SurfaceSelected);
            image.raycastTarget = true;
            Button button = MakeButton(image);
            Text text = Label(image.gameObject, "Text", label, Center, Vector2.zero, Vector2.zero, 34, TextAnchor.MiddleCenter,
                accent ? DefaultVisualTheme.TextOnAccent : DefaultVisualTheme.TextPrimary, bold: true);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.sizeDelta = new Vector2(-32f, 0f);
            return button;
        }

        // --- Primitives. The anchor is also the pivot, so a position is the distance from that corner. ---

        private static Button MakeButton(Image image)
        {
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            image.gameObject.AddComponent<ButtonScaleEffect>();
            return button;
        }

        private Text Label(GameObject parent, string name, string value, Vector2 anchor, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment, Color color, bool bold = false)
        {
            var text = Rect(parent, name, anchor, position, size).AddComponent<Text>();
            text.text = value;
            text.font = bold ? _assets.Bold : _assets.Regular;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            // A title can come from another person, so it must not change the look of the text.
            text.supportRichText = false;
            return text;
        }

        /// <summary>Makes a long text smaller, and cuts off what does not fit.</summary>
        private static void FitInside(Text text, int minSize)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = minSize;
            text.resizeTextMaxSize = text.fontSize;
            text.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private static Image Shape(GameObject parent, string name, Sprite sprite, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var image = Rect(parent, name, anchor, position, size).AddComponent<Image>();
            SetShape(image, sprite, color);
            image.raycastTarget = false;
            return image;
        }

        private static void SetShape(Image image, Sprite sprite, Color color)
        {
            image.sprite = sprite;
            image.color = color;
            // Without this, Unity stretches the corners of a rounded shape.
            if (sprite != null && sprite.border != Vector4.zero)
                image.type = Image.Type.Sliced;
        }

        private static GameObject Stretch(GameObject parent, string name)
        {
            GameObject go = Rect(parent, name, Center, Vector2.zero, Vector2.zero);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            return go;
        }

        private static GameObject Rect(GameObject parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return go;
        }

        private static void WireList(Object target, string field, params Object[] values)
        {
            using (var so = new SerializedObject(target))
            {
                SerializedProperty list = so.FindProperty(field);
                list.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++)
                    list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];

                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void Wire(Object target, params (string field, Object value)[] references)
        {
            using (var so = new SerializedObject(target))
            {
                foreach ((string field, Object value) in references)
                    so.FindProperty(field).objectReferenceValue = value;

                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
#endif
