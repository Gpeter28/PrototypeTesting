using Peter28.System.CameraSystem;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Peter28.System.DialogueSystem
{
    public static class DialogueDemoBuilder
    {
        public const string Root = "Assets/Scripts/System/DialogueSystem/TestCode";
        public const string ScenePath = Root + "/DialogueDemo.unity";
        private static TMP_FontAsset font;

        [MenuItem("Peter28/Dialogue/Create Demo")]
        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                Debug.Log("Dialogue demo already exists: " + ScenePath);
                return;
            }
            Scene previous = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                Build();
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
            Debug.Log("Created dialogue demo: " + ScenePath);
        }

        private static void Build()
        {
            font = GetDemoFont();
            GameObject cameraObject = new GameObject("Dialogue Camera", typeof(Camera), typeof(AudioListener), typeof(CameraDirector));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 4f, -9f), Quaternion.Euler(17f, 0f, 0f));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.06f, 0.09f);
            GameObject lightObject = new GameObject("Key Light", typeof(Light));
            lightObject.GetComponent<Light>().type = LightType.Directional;
            lightObject.GetComponent<Light>().intensity = 2f;
            lightObject.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            CreatePrimitive("Stage", PrimitiveType.Cube, new Vector3(0f, -0.25f, 1f), new Vector3(14f, 0.5f, 10f), new Color(0.12f, 0.18f, 0.23f));
            GameObject player = CreatePrimitive("Player - WASD", PrimitiveType.Capsule, new Vector3(-2f, 1f, 0f), Vector3.one, new Color(0.16f, 0.55f, 0.8f));
            DialogueDemoPlayer playerInput = player.AddComponent<DialogueDemoPlayer>();
            GameObject actorObject = new GameObject("Guide Actor", typeof(DialogueActor), typeof(Animator));
            actorObject.transform.position = new Vector3(2f, 1f, 1f);
            GameObject visual = CreatePrimitive("Visual", PrimitiveType.Capsule, Vector3.zero, Vector3.one, new Color(0.92f, 0.58f, 0.2f));
            visual.transform.SetParent(actorObject.transform, false);
            DialogueActor actor = actorObject.GetComponent<DialogueActor>();
            actor.ActorId = "guide";
            actor.Animator = actorObject.GetComponent<Animator>();
            actor.Animator.runtimeAnimatorController = CreateAnimator();
            DialogueMarker actorMarker = CreateMarker("guide-end", new Vector3(0f, 1f, 1f), Quaternion.Euler(0f, 180f, 0f));
            DialogueMarker cameraMarker = CreateMarker("close-up", new Vector3(-2f, 2.5f, -5f), Quaternion.Euler(12f, 18f, -3f));

            GameObject eventSystem = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
            eventSystem.GetComponent<UnityEngine.EventSystems.EventSystem>().sendNavigationEvents = false;
#if ENABLE_INPUT_SYSTEM
            eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
            GameObject canvasObject = new GameObject("Dialogue Canvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            UnityEngine.UI.CanvasScaler scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            DialogueView view = BuildView(canvasObject.transform);
            PrefabUtility.SaveAsPrefabAsset(view.gameObject, Root + "/DialogueView.prefab");

            GameObject system = new GameObject("Dialogue System", typeof(DialogueRunner), typeof(DialogueInputLock), typeof(DialogueKeyboardInput), typeof(DialogueSetup), typeof(DialogueDemo));
            DialogueRunner runner = system.GetComponent<DialogueRunner>();
            DialogueInputLock inputLock = system.GetComponent<DialogueInputLock>();
            inputLock.GameplayBehaviours = new Behaviour[]
            {
                playerInput
            };
            DialogueSetup setup = system.GetComponent<DialogueSetup>();
            setup.Runner = runner;
            setup.View = view;
            setup.InputLock = inputLock;
            setup.Camera = cameraObject.GetComponent<CameraDirector>();
            setup.Actors = new DialogueActor[]
            {
                actor
            };
            setup.Markers = new DialogueMarker[]
            {
                actorMarker,
                cameraMarker
            };
            system.GetComponent<DialogueKeyboardInput>().Runner = runner;
            DialogueDemo demo = system.GetComponent<DialogueDemo>();
            demo.Runner = runner;
            demo.Actor = actor;
            demo.Direct = CreateDirect();
            demo.Cinematic = CreateCinematic();
            RectTransform header = Rect("Demo Controls", canvasObject.transform, new Vector2(0.04f, 0.77f), new Vector2(0.65f, 0.97f));
            Label("Title", header, "对话系统 / DIALOGUE LAB", 38f, new Vector2(0f, 0.65f), Vector2.one);
            demo.Status = Label("Status", header, "WASD 移动蓝色角色", 23f, new Vector2(0f, 0.39f), new Vector2(1f, 0.67f));
            UnityEngine.UI.Button direct = Button("Direct", header, "直接对话", new Vector2(0f, 0f), new Vector2(0.25f, 0.32f));
            UnityEngine.UI.Button cinematic = Button("Cinematic", header, "演出对话", new Vector2(0.28f, 0f), new Vector2(0.53f, 0.32f));
            UnityEngine.UI.Button cancel = Button("Cancel", header, "中断 / 恢复", new Vector2(0.56f, 0f), new Vector2(0.83f, 0.32f));
            UnityEventTools.AddPersistentListener(direct.onClick, demo.PlayDirect);
            UnityEventTools.AddPersistentListener(cinematic.onClick, demo.PlayCinematic);
            UnityEventTools.AddPersistentListener(cancel.onClick, demo.Cancel);
        }

        private static DialogueView BuildView(Transform parent)
        {
            RectTransform root = Rect("Dialogue View", parent, Vector2.zero, Vector2.one);
            DialogueView view = root.gameObject.AddComponent<DialogueView>();
            view.Visibility = root.gameObject.AddComponent<CanvasGroup>();
            view.Visibility.alpha = 0f;
            view.Visibility.blocksRaycasts = false;
            RectTransform bottom = Rect("Subtitle Panel", root, new Vector2(0.04f, 0.035f), new Vector2(0.96f, 0.255f));
            Background(bottom, new Color(0.025f, 0.05f, 0.08f, 0.96f));
            view.Speaker = Label("Speaker", bottom, "", 30f, new Vector2(0.025f, 0.68f), new Vector2(0.85f, 0.94f));
            view.Speaker.color = new Color(0.58f, 0.84f, 0.79f);
            view.Subtitle = Label("Subtitle", bottom, "", 30f, new Vector2(0.025f, 0.27f), new Vector2(0.95f, 0.7f));
            view.Hint = Label("Hint", bottom, "", 20f, new Vector2(0.025f, 0.04f), new Vector2(0.8f, 0.24f));
            view.Hint.color = new Color(0.58f, 0.65f, 0.72f);
            view.ContinueButton = Button("Continue", bottom, "继续 →", new Vector2(0.86f, 0.04f), new Vector2(0.975f, 0.26f));
            RectTransform scroll = Rect("Choices", root, new Vector2(0.63f, 0.28f), new Vector2(0.96f, 0.63f));
            Background(scroll, new Color(0.025f, 0.05f, 0.08f, 0.8f));
            view.ChoicesScroll = scroll.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            RectTransform viewport = Rect("Viewport", scroll, Vector2.zero, Vector2.one);
            viewport.offsetMin = new Vector2(8f, 8f);
            viewport.offsetMax = new Vector2(-8f, -8f);
            Background(viewport, Color.white);
            viewport.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
            RectTransform content = Rect("Content", viewport, new Vector2(0f, 1f), Vector2.one);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            UnityEngine.UI.VerticalLayoutGroup layout = content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            UnityEngine.UI.ContentSizeFitter fitter = content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            view.ChoicesScroll.viewport = viewport;
            view.ChoicesScroll.content = content;
            view.ChoicesScroll.horizontal = false;
            view.ChoicesScroll.vertical = true;
            view.ChoicesScroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            view.ChoicesScroll.scrollSensitivity = 45f;
            view.ChoiceTemplate = Button("Choice Template", content, "选项", Vector2.zero, Vector2.one);
            UnityEngine.UI.LayoutElement element = view.ChoiceTemplate.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            element.minHeight = 66f;
            element.preferredHeight = 66f;
            view.ChoiceTemplate.gameObject.SetActive(false);
            return view;
        }

        private static AnimatorController CreateAnimator()
        {
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(Root + "/Guide.controller");
            AnimationClip idle = new AnimationClip
            {
                name = "Idle"
            };
            idle.SetCurve("Visual", typeof(Transform), "localEulerAnglesRaw.z", AnimationCurve.Constant(0f, 1f, 0f));
            AssetDatabase.CreateAsset(idle, Root + "/Idle.anim");
            AnimationClip greet = new AnimationClip
            {
                name = "Greet"
            };
            greet.SetCurve("Visual", typeof(Transform), "localEulerAnglesRaw.z", new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.3f, -18f), new Keyframe(0.6f, 18f), new Keyframe(0.9f, -12f), new Keyframe(1.2f, 0f)));
            AssetDatabase.CreateAsset(greet, Root + "/Greet.anim");
            AnimatorState idleState = controller.layers[0].stateMachine.AddState("Idle");
            idleState.motion = idle;
            controller.layers[0].stateMachine.defaultState = idleState;
            AnimatorState greetState = controller.layers[0].stateMachine.AddState("Greet");
            greetState.motion = greet;
            AnimatorStateTransition transition = greetState.AddTransition(idleState);
            transition.hasExitTime = true;
            transition.exitTime = 1f;
            transition.duration = 0.1f;
            return controller;
        }

        private static TMP_FontAsset GetDemoFont()
        {
            string path = Root + "/DialogueChinese SDF.asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path) == null)
            {
                AssetDatabase.CopyAsset("Assets/SwarmDemo/Art/DemoChinese SDF.asset", path);
            }
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        }

        public static void UseLocalFont()
        {
            TMP_FontAsset localFont = GetDemoFont();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                throw new global::System.InvalidOperationException("Open DialogueDemo first.");
            }
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    text.font = localFont;
                }
            }
            GameObject prefab = PrefabUtility.LoadPrefabContents(Root + "/DialogueView.prefab");
            try
            {
                foreach (TMP_Text text in prefab.GetComponentsInChildren<TMP_Text>(true))
                {
                    text.font = localFont;
                }
                PrefabUtility.SaveAsPrefabAsset(prefab, Root + "/DialogueView.prefab");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static DialogueDefinition CreateDirect()
        {
            DialogueDefinition dialogue = ScriptableObject.CreateInstance<DialogueDefinition>();
            dialogue.Nodes.Add(new DialogueNode
            {
                Id = "start",
                Speaker = "引导员",
                Text = "这是一段直接对话。此时 WASD 无法移动玩家。继续查看右侧的可滚动选项。",
                Next = "choices"
            });
            DialogueNode choices = new DialogueNode
            {
                Id = "choices",
                Speaker = "引导员",
                Text = "使用上下方向键、W/S 或鼠标滚轮浏览。每个选项都有独立的后续节点。"
            };
            for (int i = 1; i <= 12; i++)
            {
                choices.Choices.Add(new DialogueChoice
                {
                    Text = "话题 " + i.ToString("00") + " · 查看分支内容",
                    Next = "answer-" + i
                });
                dialogue.Nodes.Add(new DialogueNode
                {
                    Id = "answer-" + i,
                    Speaker = "引导员",
                    Text = "你选择了第 " + i + " 个话题。继续将结束对话，并恢复玩家操作。"
                });
            }
            dialogue.Nodes.Add(choices);
            AssetDatabase.CreateAsset(dialogue, Root + "/DirectDialogue.asset");
            return dialogue;
        }

        private static DialogueDefinition CreateCinematic()
        {
            MoveActorAction move = SaveAction<MoveActorAction>("MoveGuide");
            move.ActorId = "guide";
            move.MarkerId = "guide-end";
            move.Duration = 2f;
            MoveCameraAction camera = SaveAction<MoveCameraAction>("MoveCamera");
            camera.MarkerId = "close-up";
            camera.Duration = 2f;
            CameraParametersAction lens = SaveAction<CameraParametersAction>("ChangeLens");
            lens.Parameters = new CameraParameters
            {
                FieldOfView = 42f,
                NearClip = 0.15f,
                FarClip = 500f,
                OrthographicSize = 5f
            };
            lens.Duration = 2f;
            ParallelDialogueAction parallel = SaveAction<ParallelDialogueAction>("OpeningPerformance");
            parallel.Actions.Add(move);
            parallel.Actions.Add(camera);
            parallel.Actions.Add(lens);
            AnimateActorAction animate = SaveAction<AnimateActorAction>("GreetGuide");
            animate.ActorId = "guide";
            animate.StateName = "Base Layer.Greet";
            animate.Duration = 1.4f;
            DialogueDefinition dialogue = ScriptableObject.CreateInstance<DialogueDefinition>();
            dialogue.Mode = DialogueMode.Cinematic;
            DialogueNode opening = new DialogueNode
            {
                Id = "start",
                Speaker = "引导员",
                Text = "我正在走向舞台中央；摄像机同时移动、偏转并拉近镜头。",
                Next = "greet"
            };
            opening.Actions.Add(parallel);
            dialogue.Nodes.Add(opening);
            DialogueNode greet = new DialogueNode
            {
                Id = "greet",
                Speaker = "引导员",
                Text = "现在播放角色动作。演出完成后可继续；结束时摄像机与玩家输入将恢复。"
            };
            greet.Actions.Add(animate);
            dialogue.Nodes.Add(greet);
            AssetDatabase.CreateAsset(dialogue, Root + "/CinematicDialogue.asset");
            foreach (DialogueAction action in new DialogueAction[]
            {
                move,
                camera,
                lens,
                parallel,
                animate
            })
            {
                EditorUtility.SetDirty(action);
            }
            return dialogue;
        }

        private static T SaveAction<T>(string name) where T : DialogueAction
        {
            T action = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(action, Root + "/" + name + ".asset");
            return action;
        }

        private static DialogueMarker CreateMarker(string id, Vector3 position, Quaternion rotation)
        {
            DialogueMarker marker = new GameObject(id, typeof(DialogueMarker)).GetComponent<DialogueMarker>();
            marker.MarkerId = id;
            marker.transform.SetPositionAndRotation(position, rotation);
            return marker;
        }

        private static GameObject CreatePrimitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
        {
            GameObject item = GameObject.CreatePrimitive(type);
            item.name = name;
            item.transform.position = position;
            item.transform.localScale = scale;
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = color;
            AssetDatabase.CreateAsset(material, Root + "/" + name.Replace(" ", "") + ".mat");
            item.GetComponent<Renderer>().sharedMaterial = material;
            return item;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static void Background(RectTransform rect, Color color)
        {
            rect.gameObject.AddComponent<UnityEngine.UI.Image>().color = color;
        }

        private static TMP_Text Label(string name, Transform parent, string value, float size, Vector2 min, Vector2 max)
        {
            RectTransform rect = Rect(name, parent, min, max);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = new Color(0.91f, 0.94f, 0.96f);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.raycastTarget = false;
            return text;
        }

        private static UnityEngine.UI.Button Button(string name, Transform parent, string label, Vector2 min, Vector2 max)
        {
            RectTransform rect = Rect(name, parent, min, max);
            Background(rect, new Color(0.08f, 0.13f, 0.19f, 0.96f));
            UnityEngine.UI.Button button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = rect.GetComponent<UnityEngine.UI.Image>();
            button.navigation = new UnityEngine.UI.Navigation
            {
                mode = UnityEngine.UI.Navigation.Mode.None
            };
            Label("Label", rect, label, 25f, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));
            return button;
        }
    }
}
