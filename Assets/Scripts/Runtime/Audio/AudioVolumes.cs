using System;
using UnityEngine;

namespace MotionCommotion
{
    public static class AudioVolumes
    {
        private const string MasterKey = "MotionCommotion.Audio.Master";
        private const string MusicKey = "MotionCommotion.Audio.Music";
        private const string EffectsKey = "MotionCommotion.Audio.SoundEffects";
        public static event Action Changed;

        public static float Master => Read(MasterKey, 1);
        public static float Music => Read(MusicKey, .5f);
        public static float SoundEffects => Read(EffectsKey, 1);

        public static void SetMaster(float value) => Write(MasterKey, value, Master);
        public static void SetMusic(float value) => Write(MusicKey, value, Music);
        public static void SetSoundEffects(float value) => Write(EffectsKey, value, SoundEffects);

        public static float Gain(AudioCategory category)
        {
            switch (category)
            {
            case AudioCategory.Music:
                return Master * Music;
            case AudioCategory.SoundEffects:
                return Master * SoundEffects;
            default:
                throw new ArgumentOutOfRangeException(nameof(category));
            }
        }

        private static float Normalize(float value, float fallback) => float.IsNaN(value) ||
                float.IsInfinity(value)
            ? fallback
            : Mathf.Clamp01(value);
        private static float Read(string key,
                                  float fallback) => Normalize(PlayerPrefs.GetFloat(key, fallback), fallback);
        private static void Write(string key, float value, float previous)
        {
            value = Normalize(value, previous);
            if (value == previous)
                return;
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSubscriptions() => Changed = null;
    }
}
