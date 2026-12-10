using UnityEngine;

namespace TopDownGame.Audio
{
    public enum AudioBus
    {
        Music,
        Ambient,
        Sfx,
        Ui
    }

    /// <summary>Defines a sound and its playback limits without consuming gameplay's random sequence.</summary>
    [CreateAssetMenu(menuName = "Top Down Game/Audio Cue", fileName = "AudioCue")]
    public sealed class AudioCue : ScriptableObject
    {
        private static readonly System.Random Variation = new System.Random();
        [SerializeField] private AudioClip[] clips;
        [SerializeField] private AudioBus bus = AudioBus.Sfx;
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField] private Vector2 pitchRange = new Vector2(0.96f, 1.04f);
        [SerializeField, Min(1)] private int maxConcurrent = 3;
        [SerializeField] private bool spatial = true;
        [SerializeField, Min(0f)] private float minimumDistance = 1.5f;
        [SerializeField, Min(0.1f)] private float maximumDistance = 14f;

        public AudioBus Bus => bus;
        public float Volume => volume;
        public int MaxConcurrent => maxConcurrent;
        public bool Spatial => spatial && bus != AudioBus.Music && bus != AudioBus.Ui;
        public float MinimumDistance => minimumDistance;
        public float MaximumDistance => Mathf.Max(minimumDistance, maximumDistance);
        public bool HasPlayableClip => clips != null && System.Array.Exists(clips, clip => clip != null);
        public float RandomPitch => Mathf.Lerp(pitchRange.x, pitchRange.y, (float)Variation.NextDouble());
        public AudioClip RandomClip
        {
            get
            {
                if (clips == null) return null;
                int count = 0;
                foreach (AudioClip clip in clips) if (clip != null) count++;
                if (count == 0) return null;
                int selected = Variation.Next(count);
                foreach (AudioClip clip in clips)
                    if (clip != null && selected-- == 0) return clip;
                return null;
            }
        }
    }
}
