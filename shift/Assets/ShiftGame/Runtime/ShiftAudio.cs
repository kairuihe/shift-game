using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftGame
{
    public enum ShiftSound { Switch,Jump,Swing,Hit,Shot,Hurt,Coin,Ability,Checkpoint,Rewind,Upgrade,Deny,Menu,Defeat,Warning,Victory,ChargeStart,ChargeReady,HeavyRelease,EnemyRush }
    public sealed class ShiftAudio : MonoBehaviour
    {
        static ShiftAudio instance;
        AudioSource effects;
        readonly Dictionary<ShiftSound,AudioClip> clips=new Dictionary<ShiftSound,AudioClip>();
        void Awake()
        {
            instance=this;effects=gameObject.AddComponent<AudioSource>();effects.spatialBlend=0;effects.volume=.27f;
            foreach(ShiftSound sound in Enum.GetValues(typeof(ShiftSound)))clips[sound]=Make(sound);
        }
        public static void Play(ShiftSound sound)
        {if(instance&&instance.effects&&instance.clips.TryGetValue(sound,out var clip))instance.effects.PlayOneShot(clip,sound==ShiftSound.Warning?.28f:sound==ShiftSound.Coin?.45f:1f);}
        static AudioClip Make(ShiftSound sound)
        {
            float duration=sound==ShiftSound.Victory?1.25f:sound==ShiftSound.Rewind?.65f:sound==ShiftSound.Checkpoint?.45f:sound==ShiftSound.ChargeReady?.32f:sound==ShiftSound.HeavyRelease?.36f:.17f;
            int sampleRate=22050;int length=(int)(duration*sampleRate);float[] samples=new float[length];
            float frequency=sound==ShiftSound.Coin?1150:sound==ShiftSound.Jump?380:sound==ShiftSound.Hurt?125:sound==ShiftSound.Hit?190:sound==ShiftSound.Deny?145:sound==ShiftSound.Warning?260:sound==ShiftSound.Ability?640:sound==ShiftSound.ChargeReady?1046:sound==ShiftSound.ChargeStart?320:sound==ShiftSound.HeavyRelease?95:sound==ShiftSound.EnemyRush?160:520;
            for(int i=0;i<length;i++)
            {
                float t=i/(float)sampleRate,p=t/duration;
                float f=frequency;
                if(sound==ShiftSound.Victory){int step=Mathf.Min(5,(int)(p*6));f=new[]{523f,659f,784f,1046f,784f,1046f}[step];}
                else if(sound==ShiftSound.Checkpoint||sound==ShiftSound.Upgrade)f=frequency*(p<.33f?1:p<.66f?1.25f:1.5f);
                else if(sound==ShiftSound.Rewind)f=1100-900*p;
                else if(sound==ShiftSound.Switch||sound==ShiftSound.Jump||sound==ShiftSound.Ability||sound==ShiftSound.ChargeStart)f=frequency*(1+p*.6f);
                else if(sound==ShiftSound.ChargeReady)f=frequency*(p<.5f?1:1.5f);
                else if(sound==ShiftSound.HeavyRelease||sound==ShiftSound.EnemyRush)f=frequency*(1.8f-p);
                float tone=Mathf.Sin(2*Mathf.PI*f*t)+.22f*Mathf.Sin(2*Mathf.PI*f*2*t);
                if(sound==ShiftSound.Swing||sound==ShiftSound.Hit||sound==ShiftSound.Defeat||sound==ShiftSound.HeavyRelease)tone=.5f*tone+.35f*Mathf.Sin(i*12.9898f+Mathf.Sin(i*.13f)*45f);
                float envelope=Mathf.Min(1,t/.008f)*Mathf.Pow(1-p,1.6f);
                samples[i]=tone*envelope*.3f;
            }
            var clip=AudioClip.Create("SHIFT "+sound,length,1,sampleRate,false);clip.SetData(samples,0);return clip;
        }
        void OnDestroy(){if(instance==this)instance=null;}
    }
}
