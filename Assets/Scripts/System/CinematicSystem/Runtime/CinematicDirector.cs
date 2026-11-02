using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.CinematicSystem
{
    [ExecuteAlways]
    public sealed class CinematicDirector : MonoBehaviour
    {
        public string PerformanceId = "performance";
        public CinematicSequence Sequence;
        public List<CinematicBinding> Bindings = new List<CinematicBinding>();
        [Tooltip("Controllers/Animator/CameraDirector that would overwrite sampled transforms.")]
        public Behaviour[] SuspendDuringPreview = new Behaviour[0];
        private readonly Dictionary<Transform, Pose> originals = new Dictionary<Transform, Pose>();
        private readonly Dictionary<Behaviour, bool> enabledStates = new Dictionary<Behaviour, bool>();
        private CinematicSequence workingCopy;
        private CinematicSequence copiedSource;

        public float TimeSeconds { get; private set; }
        public bool IsPreviewing { get; private set; }
        public bool IsPlaying { get; private set; }
        public event Action Changed;

        public CinematicSequence EditableSequence
        {
            get
            {
                if (!Application.isPlaying || Sequence == null)
                {
                    return Sequence;
                }
                if (workingCopy == null || copiedSource != Sequence)
                {
                    EndPreview();
                    if (workingCopy != null)
                    {
                        Destroy(workingCopy);
                    }
                    workingCopy = Instantiate(Sequence);
                    workingCopy.name = Sequence.name + " (runtime working copy)";
                    workingCopy.hideFlags = HideFlags.DontSave;
                    copiedSource = Sequence;
                }
                return workingCopy;
            }
        }

        public Transform GetTarget(string id)
        {
            CinematicBinding binding = Bindings.Find(item => item != null && item.Id == id);
            return binding == null ? null : binding.Target;
        }

        public bool ValidateBindings(out string error)
        {
            CinematicSequence sequence = EditableSequence;
            error = "Assign a sequence first.";
            if (sequence == null || !sequence.TryValidate(out error))
            {
                return false;
            }
            HashSet<string> ids = new HashSet<string>();
            HashSet<Transform> targets = new HashSet<Transform>();
            foreach (CinematicBinding binding in Bindings)
            {
                if (binding == null || string.IsNullOrWhiteSpace(binding.Id) || !ids.Add(binding.Id))
                {
                    error = "Scene binding IDs must be unique and nonempty.";
                    return false;
                }
            }
            foreach (PoseTrack track in sequence.Tracks)
            {
                Transform target = GetTarget(track.BindingId);
                if (target == null || !targets.Add(target))
                {
                    error = "Missing or multiply driven target: " + track.BindingId;
                    return false;
                }
            }
            return true;
        }

        public void BeginPreview()
        {
            if (IsPreviewing)
            {
                return;
            }
            if (!ValidateBindings(out string error))
            {
                throw new InvalidOperationException(error);
            }
            originals.Clear();
            enabledStates.Clear();
            foreach (PoseTrack track in EditableSequence.Tracks)
            {
                Transform target = GetTarget(track.BindingId);
                originals.Add(target, new Pose(target.position, target.rotation));
            }
            IsPreviewing = true;
            foreach (Behaviour behaviour in SuspendDuringPreview)
            {
                if (behaviour != null && behaviour != this && !enabledStates.ContainsKey(behaviour))
                {
                    enabledStates.Add(behaviour, behaviour.enabled);
                    behaviour.enabled = false;
                }
            }
        }

        public void Seek(float seconds)
        {
            if (!CinematicSequence.IsFinite(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }
            BeginPreview();
            TimeSeconds = Mathf.Clamp(seconds, 0f, EditableSequence.Duration);
            List<PoseTrack> orderedTracks = new List<PoseTrack>(EditableSequence.Tracks);
            orderedTracks.Sort((left, right) => Depth(GetTarget(left.BindingId)).CompareTo(Depth(GetTarget(right.BindingId))));
            foreach (PoseTrack track in orderedTracks)
            {
                Transform target = GetTarget(track.BindingId);
                if (target == null)
                {
                    EndPreview();
                    throw new InvalidOperationException("Target was removed: " + track.BindingId);
                }
                if (track.Evaluate(TimeSeconds, out Pose pose))
                {
                    target.SetPositionAndRotation(pose.position, pose.rotation);
                }
            }
            Changed?.Invoke();
        }

        public void Play()
        {
            BeginPreview();
            if (TimeSeconds >= EditableSequence.Duration)
            {
                Seek(0f);
            }
            IsPlaying = true;
            Changed?.Invoke();
        }

        public void Pause()
        {
            IsPlaying = false;
            Changed?.Invoke();
        }

        public void Tick(float deltaTime)
        {
            if (!IsPlaying)
            {
                return;
            }
            Seek(TimeSeconds + Mathf.Max(0f, deltaTime));
            if (TimeSeconds >= EditableSequence.Duration)
            {
                Pause();
            }
        }

        public PoseKeyframe RecordKey(string bindingId)
        {
            BeginPreview();
            PoseTrack track = EditableSequence.Tracks.Find(item => item.BindingId == bindingId);
            Transform target = GetTarget(bindingId);
            if (track == null || target == null)
            {
                throw new InvalidOperationException("Select a bound track before recording.");
            }
            PoseKeyframe key = track.Record(TimeSeconds, target);
            Changed?.Invoke();
            return key;
        }

        public void SetTargetPose(string bindingId, Vector3 position, Vector3 eulerAngles)
        {
            if (!CinematicSequence.IsFinite(position) || !CinematicSequence.IsFinite(eulerAngles))
            {
                throw new ArgumentOutOfRangeException(nameof(position));
            }
            BeginPreview();
            Pause();
            Transform target = GetTarget(bindingId);
            if (target == null)
            {
                throw new InvalidOperationException("Missing target: " + bindingId);
            }
            target.SetPositionAndRotation(position, Quaternion.Euler(eulerAngles));
            Changed?.Invoke();
        }

        public void EndPreview()
        {
            IsPlaying = false;
            if (!IsPreviewing)
            {
                return;
            }
            IsPreviewing = false;
            // Restore parents before children so world-space snapshots remain exact.
            List<Transform> targets = new List<Transform>(originals.Keys);
            targets.Sort((left, right) => Depth(left).CompareTo(Depth(right)));
            foreach (Transform target in targets)
            {
                if (target != null)
                {
                    Pose pose = originals[target];
                    target.SetPositionAndRotation(pose.position, pose.rotation);
                }
            }
            foreach (KeyValuePair<Behaviour, bool> entry in enabledStates)
            {
                if (entry.Key != null)
                {
                    entry.Key.enabled = entry.Value;
                }
            }
            originals.Clear();
            enabledStates.Clear();
            Changed?.Invoke();
        }

        public void NotifyChanged()
        {
            Changed?.Invoke();
        }

        private static int Depth(Transform target)
        {
            int depth = 0;
            while (target != null)
            {
                depth++;
                target = target.parent;
            }
            return depth;
        }

        private void Update()
        {
            if (Application.isPlaying)
            {
                try
                {
                    Tick(Time.unscaledDeltaTime);
                }
                catch (Exception exception)
                {
                    EndPreview();
                    Debug.LogException(exception, this);
                }
            }
        }

        private void OnDisable()
        {
            EndPreview();
        }

        private void OnDestroy()
        {
            EndPreview();
            if (workingCopy != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(workingCopy);
                }
                else
                {
                    DestroyImmediate(workingCopy);
                }
            }
        }
    }
}
