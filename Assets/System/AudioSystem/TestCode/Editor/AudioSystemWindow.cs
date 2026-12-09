using global::System.Collections.Generic;
using global::System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.AudioSystem
{
    public sealed class AudioSystemWindow : EditorWindow
    {
        private readonly List<AudioPlaybackSnapshot> snapshots = new List<AudioPlaybackSnapshot>();
        private readonly List<AudioResourceSnapshot> resources = new List<AudioResourceSnapshot>();
        private Label status;
        private Label instances;

        [MenuItem("Tools/Audio System/Debugger and Demo")]
        public static void Open()
        {
            GetWindow<AudioSystemWindow>("Audio System");
        }

        public void CreateGUI()
        {
            rootVisualElement.style.paddingLeft = 12f;
            rootVisualElement.style.paddingRight = 12f;
            rootVisualElement.Add(new Label("Audio System — backend-independent playback"));
            rootVisualElement.Add(new HelpBox("Create the demo scene, enter Play mode, then use the controls below. " +
                "The demo generates its own audio. The debugger also lists other AudioSystemHost instances.", HelpBoxMessageType.Info));
            rootVisualElement.Add(new Button(AudioSystemVerification.CreateDemoScene)
            {
                text = "Create / open demo scene"
            });
            AddAction("Play two identical events", demo => demo.PlayConcurrent());
            AddAction("Spatial sound (right)", demo => demo.PlaySpatial());
            AddAction("Pause last", demo => demo.PauseLast(true));
            AddAction("Resume last", demo => demo.PauseLast(false));
            AddAction("Stop last", demo => demo.StopLast());
            AddAction("Music A", demo => demo.MusicA());
            AddAction("Music B", demo => demo.MusicB());
            AddAction("Stop music", demo => demo.StopMusic());
            AddAction("Speech (2 second speaker cooldown)", demo => demo.Speak());
            Slider master = new Slider("Master volume", 0f, 1f)
            {
                value = 1f
            };
            master.RegisterValueChangedCallback(evt =>
            {
                foreach (AudioSystemHost host in FindObjectsByType<AudioSystemHost>())
                {
                    host.Manager?.SetMasterVolume(evt.newValue);
                }
            });
            rootVisualElement.Add(master);
            rootVisualElement.Add(new Button(() => Debug.Log(AudioSystemVerification.Verify()))
            {
                text = "Run lifecycle verification (Edit mode)"
            });
            status = new Label();
            instances = new Label();
            instances.style.whiteSpace = WhiteSpace.Normal;
            ScrollView scroll = new ScrollView();
            scroll.Add(instances);
            rootVisualElement.Add(status);
            rootVisualElement.Add(scroll);
            rootVisualElement.schedule.Execute(Refresh).Every(200);
        }

        private void AddAction(string title, global::System.Action<AudioSystemDemo> action)
        {
            rootVisualElement.Add(new Button(() =>
            {
                AudioSystemDemo demo = FindAnyObjectByType<AudioSystemDemo>();
                if (Application.isPlaying && demo != null && demo.Manager != null)
                {
                    action(demo);
                }
            })
            {
                text = title
            });
        }

        private void Refresh()
        {
            if (!Application.isPlaying)
            {
                status.text = "Enter Play mode to inspect playback instances.";
                instances.text = string.Empty;
                return;
            }
            StringBuilder text = new StringBuilder();
            foreach (AudioSystemHost host in FindObjectsByType<AudioSystemHost>())
            {
                if (host.Manager == null)
                {
                    continue;
                }
                text.AppendLine(host.name + ": " + host.Manager.ActiveCount + " requests, " +
                    host.Manager.CachedResourceCount + " cached resources");
                host.Manager.GetSnapshots(snapshots);
                foreach (AudioPlaybackSnapshot item in snapshots)
                {
                    text.AppendLine(item.Handle + " | " + item.EventId + " | " + item.Channel + " | " +
                        item.State + " | " + item.Age.ToString("F2") + "s | " + item.DebugName);
                }
                host.Manager.GetResourceSnapshots(resources);
                foreach (AudioResourceSnapshot item in resources)
                {
                    text.AppendLine("Resource " + item.EventId + " | refs=" + item.References +
                        " | loading=" + item.Loading + " | ready=" + item.Ready + " | " + item.Error);
                }
            }
            AudioSystemDemo demo = FindAnyObjectByType<AudioSystemDemo>();
            status.text = demo == null ? "No demo in this scene." : demo.LastResult;
            instances.text = text.ToString();
        }
    }
}
