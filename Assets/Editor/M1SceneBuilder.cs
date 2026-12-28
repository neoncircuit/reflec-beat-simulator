#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using ReflecBeatSimulator.Audio;
using ReflecBeatSimulator.Gameplay;
using ReflecBeatSimulator.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ReflecBeatSimulator.EditorTools
{
    /// <summary>
    /// One-shot editor utility that builds the M0/M1 scenes and prefabs from the
    /// canonical scripts. Run via <b>Reflec Beat / Build M1 Scenes</b>.
    /// </summary>
    public static class M1SceneBuilder
    {
        private const string ScenesPath = "Assets/Scenes";
        private const string PrefabsPath = "Assets/Prefabs";
        private const string SpritesPath = "Assets/Sprites";
        private const string MaterialsPath = "Assets/Materials";
        private const string AudioClipPath = "Assets/Audio/PlaceholderBeat.wav";
        private const string RingSpritePath = "Assets/Sprites/NoteRing.png";
        private const string SquareSpritePath = "Assets/Sprites/NoteSquare.png";
        private const string ThinRingSpritePath = "Assets/Sprites/NoteThinRing.png";
        private const string DotMarkSpritePath = "Assets/Sprites/MarkDot.png";
        private const string SquareMarkSpritePath = "Assets/Sprites/MarkSquare.png";
        private const string BarMarkSpritePath = "Assets/Sprites/MarkBar.png";
        private const string TriangleMarkSpritePath = "Assets/Sprites/MarkTriangle.png";
        private const string HitRingSpritePath = "Assets/Sprites/HitRing.png";
        private const string DiscSpritePath = "Assets/Sprites/Disc.png";
        private const string RoundedSpritePath = "Assets/Sprites/Rounded.png";
        private const string RegularFontPath = "Assets/Fonts/Outfit-Regular.ttf";
        private const string BoldFontPath = "Assets/Fonts/Outfit-Bold.ttf";
        private const string RingMaterialPath = "Assets/Materials/NoteRing.mat";

        private static readonly string[] OldPrototypeScripts =
        {
            "Assets/Scripts/NoteData.cs",
            "Assets/Scripts/Note.cs",
            "Assets/Scripts/TargetZone.cs",
            "Assets/Scripts/UIManager.cs",
            "Assets/Scripts/GameController.cs"
        };

        [MenuItem("Reflec Beat/Build M1 Scenes")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("M1SceneBuilder: Cannot build scenes while in Play mode. Exit Play mode and try again.");
                EditorUtility.DisplayDialog("Reflec Beat", "Cannot build scenes while in Play mode.\n\nExit Play mode and run Reflec Beat / Build M1 Scenes again.", "OK");
                return;
            }

            EnsureDirectory(ScenesPath);
            EnsureDirectory(PrefabsPath);
            EnsureDirectory(SpritesPath);
            EnsureDirectory(MaterialsPath);

            // Notes: a bright edge around a dark center. The mark in the center shows the owner and the type.
            var shapes = new NoteShapes
            {
                Round = EnsureSprite(RingSpritePath, 128, point => Annulus(point, 40f, 62f), point => Annulus(point, 0f, 62f)),
                Square = EnsureSprite(SquareSpritePath, 128, point => 1f - RoundedBox(point, 36f, 36f, 12f), point => RoundedBox(point, 58f, 58f, 22f)),
                Thin = EnsureSprite(ThinRingSpritePath, 128, point => Annulus(point, 50f, 62f), point => Annulus(point, 0f, 62f)),
                DotMark = EnsureSprite(DotMarkSpritePath, 128, point => 1f, point => Annulus(point, 0f, 21f)),
                SquareMark = EnsureSprite(SquareMarkSpritePath, 128, point => 1f, point => RoundedBox(point, 19f, 19f, 5f)),
                BarMark = EnsureSprite(BarMarkSpritePath, 128, point => 1f, point => RoundedBox(point, 9f, 31f, 9f)),
                TriangleMark = EnsureSprite(TriangleMarkSpritePath, 128, point => 1f, point => Triangle(point, 17f))
            };
            Sprite hitRingSprite = EnsureSprite(HitRingSpritePath, 128, point => 1f, point => Annulus(point, 52f, 60f));
            Sprite discSprite = EnsureSprite(DiscSpritePath, 256, point => 1f, point => Annulus(point, 0f, 126f));
            Sprite roundedSprite = EnsureSprite(RoundedSpritePath, 32, point => 1f, RoundedSquare, border: 12f);
            if (shapes.HasMissing || hitRingSprite == null || discSprite == null || roundedSprite == null)
            {
                Debug.LogError("M1SceneBuilder: Could not create the sprites. Aborting.");
                return;
            }

            Material ringMaterial = EnsureRingMaterial();
            if (ringMaterial == null)
            {
                Debug.LogError("M1SceneBuilder: Could not create ring material. Aborting.");
                return;
            }

            var ui = new SceneUi(new SceneUi.Assets
            {
                Regular = AssetDatabase.LoadAssetAtPath<Font>(RegularFontPath),
                Bold = AssetDatabase.LoadAssetAtPath<Font>(BoldFontPath),
                Rounded = roundedSprite,
                Disc = discSprite
            });
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioClipPath);
            if (clip == null)
            {
                Debug.LogError($"M1SceneBuilder: Could not find audio clip at {AudioClipPath}");
                return;
            }

            var notePrefabs = CreateNotePrefabs(shapes, discSprite, ringMaterial);
            if (notePrefabs.tap == null)
                return;

            BuildGameplayScene(clip, notePrefabs, hitRingSprite, ringMaterial, ui);
            BuildCalibrationScene(clip, ui);
            BuildChartSelectScene(ui);

            AddScenesToBuildSettings();
            DeleteOldPrototypeScripts();

            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Reflec Beat", "M1 scenes and prefabs built successfully.", "OK");
        }

        private static void EnsureDirectory(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
                AssetDatabase.ImportAsset(path);
            }
        }

        /// <summary>Draws a white shape, saves it as a PNG, and imports it as a sprite.</summary>
        /// <param name="path">Asset path of the PNG.</param>
        /// <param name="size">Width and height in pixels.</param>
        /// <param name="brightness">Brightness, 0 to 1, of a point relative to the center.</param>
        /// <param name="alpha">Opacity, 0 to 1, of a point relative to the center.</param>
        /// <param name="border">Size of the corners that do not stretch.</param>
        private static Sprite EnsureSprite(string path, int size, System.Func<Vector2, float> brightness, System.Func<Vector2, float> alpha, float border = 0f)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 point = new Vector2(x + 0.5f, y + 0.5f) - Vector2.one * (size * 0.5f);
                    float value = Mathf.Lerp(0.07f, 1f, brightness(point));
                    texture.SetPixel(x, y, new Color(value, value, value, Mathf.Clamp01(alpha(point))));
                }
            }

            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = Vector4.one * border;
                importer.alphaIsTransparency = true;
                // Small versions of the circles keep smooth edges.
                importer.mipmapEnabled = border <= 0f;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Opacity of a ring with smooth edges. An inner radius of 0 gives a disc.</summary>
        private static float Annulus(Vector2 point, float inner, float outer)
        {
            float distance = point.magnitude;
            float outside = Mathf.Clamp01(outer - distance + 0.5f);
            return inner <= 0f ? outside : Mathf.Min(outside, Mathf.Clamp01(distance - inner + 0.5f));
        }

        /// <summary>Opacity of a 32-pixel square with 9-pixel round corners.</summary>
        private static float RoundedSquare(Vector2 point)
        {
            return RoundedBox(point, 16f, 16f, 9f);
        }

        /// <summary>Opacity of a box with round corners and smooth edges, from its half width and half height.</summary>
        private static float RoundedBox(Vector2 point, float halfWidth, float halfHeight, float radius)
        {
            var corner = new Vector2(Mathf.Max(0f, Mathf.Abs(point.x) - halfWidth + radius), Mathf.Max(0f, Mathf.Abs(point.y) - halfHeight + radius));
            return Mathf.Clamp01(radius - corner.magnitude + 0.5f);
        }

        /// <summary>Opacity of a triangle that points up, from the distance between its center and its sides.</summary>
        private static float Triangle(Vector2 point, float inner)
        {
            float bottom = -point.y;
            float side = Mathf.Abs(point.x) * 0.8660254f + point.y * 0.5f;
            return Mathf.Clamp01(inner - Mathf.Max(bottom, side) + 0.5f);
        }

        /// <summary>Images for the bodies and the center marks of the notes.</summary>
        private struct NoteShapes
        {
            public Sprite Round;
            public Sprite Square;
            public Sprite Thin;
            public Sprite DotMark;
            public Sprite SquareMark;
            public Sprite BarMark;
            public Sprite TriangleMark;

            public bool HasMissing => Round == null || Square == null || Thin == null || DotMark == null
                || SquareMark == null || BarMark == null || TriangleMark == null;
        }

        private static Material EnsureRingMaterial()
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(RingMaterialPath);
            if (existing != null)
                return existing;

            var material = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(material, RingMaterialPath);
            return material;
        }

        private static (GameObject tap, GameObject longNote, GameObject vertical, GameObject top, GameObject bigBang)
            CreateNotePrefabs(NoteShapes shapes, Sprite trailSprite, Material ringMaterial)
        {
            GameObject tap = CreateSingleNotePrefab("TapNote", shapes.Round, shapes.DotMark, trailSprite, ringMaterial);
            GameObject longNote = CreateSingleNotePrefab("LongNote", shapes.Square, shapes.SquareMark, trailSprite, ringMaterial);
            GameObject vertical = CreateSingleNotePrefab("VerticalNote", shapes.Round, shapes.BarMark, trailSprite, ringMaterial);
            GameObject top = CreateSingleNotePrefab("TopNote", shapes.Thin, shapes.TriangleMark, trailSprite, ringMaterial);
            GameObject bigBang = CreateSingleNotePrefab("BigBangNote", shapes.Round, shapes.DotMark, trailSprite, ringMaterial);

            return (tap, longNote, vertical, top, bigBang);
        }

        private static GameObject CreateSingleNotePrefab(string name, Sprite sprite, Sprite markSprite, Sprite trailSprite, Material material)
        {
            var root = new GameObject(name);
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            // NoteObject sets the colors and the sorting order.
            var mark = new GameObject("Mark").AddComponent<SpriteRenderer>();
            mark.transform.SetParent(root.transform, false);
            mark.sprite = markSprite;
            mark.sharedMaterial = material;

            using (var so = new SerializedObject(root.AddComponent<NoteObject>()))
            {
                so.FindProperty("_mark").objectReferenceValue = mark;
                so.FindProperty("_trailSprite").objectReferenceValue = trailSprite;
                so.FindProperty("_trailMaterial").objectReferenceValue = material;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            string path = $"{PrefabsPath}/{name}.prefab";
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
            Object.DestroyImmediate(root);

            if (!ok)
            {
                Debug.LogError($"M1SceneBuilder: Failed to save {path}.");
                return null;
            }

            return savedPrefab;
        }

        private static void BuildGameplayScene(
            AudioClip clip,
            (GameObject tap, GameObject longNote, GameObject vertical, GameObject top, GameObject bigBang) notePrefabs,
            Sprite hitRingSprite,
            Material ringMaterial,
            SceneUi ui)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);

            CreateMainCamera();
            CreateTransitionManager();
            CreateApplicationBootstrapper();
            AudioSource audioSource = CreateAudioSource(clip);
            PlayfieldRenderer playfield = CreatePlayfield();
            TouchInput touchInput = CreateTouchInput();
            HitFeedbackEffect hitFeedback = CreateHitFeedback(hitRingSprite, ringMaterial);
            GameObject canvas = CreateCanvas("Canvas");
            GameplayUI gameplayUi = ui.CreateGameplay(canvas);
            DuelUI duelUi = ui.CreateDuel(canvas);
            PauseUI pauseUi = ui.CreatePause(canvas);
            ResultsUI resultsUi = ui.CreateResults(canvas);
            CreateGameController(audioSource, clip, playfield, touchInput, notePrefabs, gameplayUi, resultsUi, duelUi, pauseUi, hitFeedback);
            CreateEventSystem();

            if (!EditorSceneManager.SaveScene(scene, $"{ScenesPath}/GameplayScene.unity"))
                Debug.LogWarning("M1SceneBuilder: Failed to save GameplayScene.");
        }

        private static void BuildCalibrationScene(AudioClip clip, SceneUi ui)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);

            CreateMainCamera(menuScene: true);
            CreateTransitionManager();
            CreateApplicationBootstrapper();
            AudioSource audioSource = CreateAudioSource(clip);
            (CalibrationUI calibrationUi, CalibrationBeatMarker marker) = ui.CreateCalibration(CreateCanvas("Canvas"));
            CreateCalibrationController(audioSource, clip, calibrationUi, marker);
            CreateEventSystem();

            if (!EditorSceneManager.SaveScene(scene, $"{ScenesPath}/CalibrationScene.unity"))
                Debug.LogWarning("M1SceneBuilder: Failed to save CalibrationScene.");
        }

        private static void CreateMainCamera(bool menuScene = false)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 0f, -10f);

            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = menuScene
                ? DefaultVisualTheme.MenuBackground
                : DefaultVisualTheme.Background;
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 1000f;

            go.AddComponent<AudioListener>();
        }

        private static void CreateTransitionManager()
        {
            var go = new GameObject("TransitionManager");
            go.AddComponent<TransitionManager>();
        }

        private static void CreateApplicationBootstrapper()
        {
            var go = new GameObject("ApplicationBootstrapper");
            go.AddComponent<ApplicationBootstrapper>();
        }

        private static AudioSource CreateAudioSource(AudioClip clip)
        {
            var go = new GameObject("AudioSource");
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clip;
            return source;
        }

        private static PlayfieldRenderer CreatePlayfield()
        {
            var go = new GameObject("Playfield");
            var playfield = go.AddComponent<PlayfieldRenderer>();
            using (var so = new SerializedObject(playfield))
            {
                so.FindProperty("_judgmentLineY").floatValue = -3.4f;
                so.FindProperty("_spawnY").floatValue = 5f;
                so.ApplyModifiedProperties();
            }
            return playfield;
        }

        private static TouchInput CreateTouchInput()
        {
            var go = new GameObject("TouchInput");
            return go.AddComponent<TouchInput>();
        }

        private static HitFeedbackEffect CreateHitFeedback(Sprite ringSprite, Material ringMaterial)
        {
            var go = new GameObject("HitFeedbackEffect");
            var effect = go.AddComponent<HitFeedbackEffect>();

            using (var so = new SerializedObject(effect))
            {
                so.FindProperty("_ringSprite").objectReferenceValue = ringSprite;
                so.FindProperty("_ringMaterial").objectReferenceValue = ringMaterial;
                so.ApplyModifiedProperties();
            }

            return effect;
        }

        private static void CreateGameController(
            AudioSource audioSource,
            AudioClip clip,
            PlayfieldRenderer playfield,
            TouchInput touchInput,
            (GameObject tap, GameObject longNote, GameObject vertical, GameObject top, GameObject bigBang) notePrefabs,
            GameplayUI gameplayUi,
            ResultsUI resultsUi,
            DuelUI duelUi,
            PauseUI pauseUi,
            HitFeedbackEffect hitFeedback)
        {
            var go = new GameObject("GameController");
            var controller = go.AddComponent<GameController>();

            using (var so = new SerializedObject(controller))
            {
                so.FindProperty("_audioSource").objectReferenceValue = audioSource;
                so.FindProperty("_audioClip").objectReferenceValue = clip;
                so.FindProperty("_playfield").objectReferenceValue = playfield;
                so.FindProperty("_touchInput").objectReferenceValue = touchInput;
                so.FindProperty("_tapNotePrefab").objectReferenceValue = notePrefabs.tap;
                so.FindProperty("_longNotePrefab").objectReferenceValue = notePrefabs.longNote;
                so.FindProperty("_verticalNotePrefab").objectReferenceValue = notePrefabs.vertical;
                so.FindProperty("_topNotePrefab").objectReferenceValue = notePrefabs.top;
                so.FindProperty("_bigBangNotePrefab").objectReferenceValue = notePrefabs.bigBang;
                so.FindProperty("_gameplayUI").objectReferenceValue = gameplayUi;
                so.FindProperty("_resultsUI").objectReferenceValue = resultsUi;
                so.FindProperty("_duelUI").objectReferenceValue = duelUi;
                so.FindProperty("_pauseUI").objectReferenceValue = pauseUi;
                so.FindProperty("_hitFeedback").objectReferenceValue = hitFeedback;
                so.ApplyModifiedProperties();
            }
        }

        private static void BuildChartSelectScene(SceneUi sceneUi)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);

            CreateMainCamera(menuScene: true);
            CreateTransitionManager();
            CreateApplicationBootstrapper();

            GameObject canvas = CreateCanvas("Canvas");
            ChartSelectUI ui = sceneUi.CreateChartSelect(canvas, $"{PrefabsPath}/ChartButton.prefab");
            AddSongsUI addSongsUi = sceneUi.CreateAddSongs(canvas);

            var controllerGo = new GameObject("ChartSelectController");
            var controller = controllerGo.AddComponent<ChartSelectController>();
            using (var so = new SerializedObject(controller))
            {
                so.FindProperty("_ui").objectReferenceValue = ui;
                so.ApplyModifiedProperties();
            }

            var addSongs = new GameObject("AddSongsController").AddComponent<AddSongsController>();
            using (var so = new SerializedObject(addSongs))
            {
                so.FindProperty("_menu").objectReferenceValue = ui;
                so.FindProperty("_ui").objectReferenceValue = addSongsUi;
                so.FindProperty("_songList").objectReferenceValue = controller;
                so.ApplyModifiedProperties();
            }

            var bootstrapperGo = new GameObject("ContentBootstrapper");
            bootstrapperGo.AddComponent<ContentBootstrapper>();

            CreateEventSystem();

            if (!EditorSceneManager.SaveScene(scene, $"{ScenesPath}/ChartSelectScene.unity"))
                Debug.LogWarning("M1SceneBuilder: Failed to save ChartSelectScene.");
        }

        private static void CreateCalibrationController(
            AudioSource audioSource,
            AudioClip clip,
            CalibrationUI ui,
            CalibrationBeatMarker marker)
        {
            var go = new GameObject("CalibrationController");
            var controller = go.AddComponent<CalibrationController>();

            using (var so = new SerializedObject(controller))
            {
                so.FindProperty("_audioSource").objectReferenceValue = audioSource;
                so.FindProperty("_tickClip").objectReferenceValue = clip;
                so.FindProperty("_ui").objectReferenceValue = ui;
                so.FindProperty("_beatMarker").objectReferenceValue = marker;
                so.ApplyModifiedProperties();
            }
        }

        private static GameObject CreateCanvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        private static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        private static void AddScenesToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene($"{ScenesPath}/CalibrationScene.unity", true),
                new EditorBuildSettingsScene($"{ScenesPath}/ChartSelectScene.unity", true),
                new EditorBuildSettingsScene($"{ScenesPath}/GameplayScene.unity", true)
            };

            // Preserve any other existing scenes, e.g. from the user.
            string[] managedPaths =
            {
                $"{ScenesPath}/CalibrationScene.unity",
                $"{ScenesPath}/ChartSelectScene.unity",
                $"{ScenesPath}/GameplayScene.unity"
            };

            foreach (var existing in EditorBuildSettings.scenes)
            {
                string normalizedExisting = existing.path.Replace('\\', '/');
                bool isManaged = false;
                foreach (string managed in managedPaths)
                {
                    if (normalizedExisting == managed)
                    {
                        isManaged = true;
                        break;
                    }
                }

                if (!isManaged)
                    scenes.Add(existing);
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void DeleteOldPrototypeScripts()
        {
            foreach (string path in OldPrototypeScripts)
            {
                if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
                {
                    if (!AssetDatabase.DeleteAsset(path))
                        Debug.LogWarning($"M1SceneBuilder: Failed to delete {path}");
                }
            }
        }
    }
}
#endif
