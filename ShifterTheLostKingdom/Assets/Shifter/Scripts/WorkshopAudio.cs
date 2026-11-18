using System.Collections.Generic;
using UnityEngine;

namespace ShifterGame
{
    public sealed class WorkshopAudio : MonoBehaviour
    {
        readonly Dictionary<string,AudioClip> clips = new Dictionary<string,AudioClip>();
        readonly AudioSource[] voices = new AudioSource[12];
        AudioSource music;
        int cursor;

        void Awake()
        {
            foreach (var clip in Resources.LoadAll<AudioClip>("Shifter/Sound")) clips[clip.name] = clip;
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.volume = ShifterSession.Music * .40f;
            music.ignoreListenerPause = true;
            music.clip = clips["embers"];
            music.Play();
            for (int i = 0; i < voices.Length; i++)
            {
                var obj = new GameObject("Workshop sound");
                obj.transform.parent = transform;
                voices[i] = obj.AddComponent<AudioSource>();
                voices[i].spatialBlend = .48f;
                voices[i].minDistance = 19f;
                voices[i].maxDistance = 55f;
                voices[i].dopplerLevel = 0;
            }
        }
        void Update()
        {
            music.volume = ShifterSession.Music * .40f;
            AudioListener.volume = ShifterSession.Master;
        }
        public void Cue(string key, Vector3 where)
        {
            if (!clips.TryGetValue(key, out var clip))
            {
                if (key.Contains("stone") || key.Contains("lock") || key.Contains("push")) clip = clips["stone"];
                else if (key.Contains("grow") || key.Contains("vine")) clip = clips["grow"];
                else clip = clips["sigil"];
            }
            var source = voices[cursor];
            cursor = (cursor + 1) % voices.Length;
            source.transform.position = where;
            source.volume = ShifterSession.Effects * .63f;
            source.pitch = Random.Range(.96f,1.04f);
            source.clip = clip;
            source.Play();
        }
    }
}
