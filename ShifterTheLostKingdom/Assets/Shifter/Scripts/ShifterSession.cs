using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

namespace ShifterGame
{
    public enum ScreenState { Title, Playing, Wheel, Pause, Settings, Defeat, Complete, Chapters, Prologue }

    [Serializable]
    public class WorkshopSave
    {
        public int version = 4;
        public int aftermath;
        public bool prologueRead;
        public int mechanisms;
        public int flags;
        public int form;
        public float[] health;
        public float[] cooldown;
        public bool completed;
        public bool Valid => ((version == 1 && flags < 64) || ((version >= 2 && version <= 4) && flags < 8192))
            && form >= 0 && form < 5 && flags >= 0
            && health != null && health.Length == 5 && cooldown != null && cooldown.Length == 5;
    }

    [DefaultExecutionOrder(-100)]
    public sealed class ShifterSession : MonoBehaviour
    {
        public static ShifterSession I { get; private set; }
        public ShifterPlayer Player;
        public ShifterPlayer PlayerPrefab;
        public ShifterLevel Level;
        public ScreenState ScreenMode { get; private set; }
        public bool Playing => ScreenMode == ScreenState.Playing;
        public bool HasSigil { get; private set; }
        public string Message { get; private set; }
        public int WheelChoice;
        public static float Master = 0.82f, Effects = 0.85f, Music = 0.38f;
        public const string TutorialScene = "EmberWorkshop";
        public const string CampaignScene = "CrownAqueduct";
        public static readonly string[] ChapterScenes = { TutorialScene, CampaignScene, "MistHarbor", "BlackCrownObservatory", "EmberfallMine", "ThornGlasshouse", "DrownedArchive", "DawnThrone" };
        public static readonly string[] ChapterNames = { "Ember Workshop", "Crown Aqueduct", "Mist Harbor", "Black Crown Observatory", "Emberfall Mine", "Thorn Glasshouse", "Drowned Archive", "Dawn Throne" };
        static readonly string[] SaveKeys = { SaveKey, CampaignKey, "shifter.mist-harbor.v1", "shifter.black-crown.v1", "shifter.emberfall-mine.v1", "shifter.thorn-glasshouse.v1", "shifter.drowned-archive.v1", "shifter.dawn-throne.v1" };
        public static int LastChapter => ChapterScenes.Length-1;
        bool prologueRead, revisitingPrologue;
        public int Chapter => Mathf.Max(0, Array.IndexOf(ChapterScenes, gameObject.scene.name));
        public bool IsCampaign => Chapter != 0;
        public int UnlockedChapter { get; private set; } = 1;
        public int ContinueChapter { get; private set; } = 1;
        public void ShowChapters() => SetScreen(ScreenState.Chapters);
        public void CloseChapters() => SetScreen(ScreenState.Title);
        public bool CanContinue { get; private set; }
        public bool CanContinueCampaign { get; private set; }
        public ScreenState SettingsReturn { get; private set; }
        public float MessageUntil { get; private set; }
        const string SaveKey = "emberworkshop.tutorial.v1";
        const string CampaignKey = "shifter.crown-aqueduct.v1";
        const string UnlockedKey = "shifter.story.unlocked";
        const string CurrentKey = "shifter.story.current";
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern string ReadBrowserProgress(string key);
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void WriteBrowserProgress(string key, string value);
#endif
        enum Arrival { Title, New, Continue, Retry }
        static Arrival next;
        WorkshopAudio sound;
        Camera view;
        float supportedHeight, cameraGroundHeight, landmarkFraming, standardViewSize;
        // Pitch down from the horizontal while keeping north at the top of the screen.
        public static readonly Vector3 CameraOffset = Quaternion.Euler(29f, 0f, 0f) * (Vector3.back * 21.13f);
        public Camera View => view;

        void Awake()
        {
            I = this;
            Master = PlayerPrefs.GetFloat("workshop.master", Master);
            Effects = PlayerPrefs.GetFloat("workshop.effects", Effects);
            Music = PlayerPrefs.GetFloat("workshop.music", Music);
            AudioListener.volume = Master;
            Time.timeScale = 1f;
#if UNITY_WEBGL && !UNITY_EDITOR
            // Let the browser present each frame with requestAnimationFrame.
            Application.targetFrameRate = -1;
#else
            Application.targetFrameRate = QualitySettings.vSyncCount > 0 ? -1 : 60;
#endif
            Level = GetComponentInChildren<ShifterLevel>(true);
            view = GetComponentInChildren<Camera>(true);
            standardViewSize = view.orthographicSize;
            sound = gameObject.AddComponent<WorkshopAudio>();
            gameObject.AddComponent<WorkshopUI>();
        }

        void Start()
        {
            var arrival = next;
            next = Arrival.Title;
            if (arrival == Arrival.Title)
            {
                if (IsCampaign)
                    arrival = Arrival.New;
                else
                {
                    CanContinue = ReadSave(0) != null;
                    UnlockedChapter = ReadChapterNumber(UnlockedKey, 1);
                    for (int i=1; i<=LastChapter; i++)
                    {
                        var checkpoint = ReadSave(i);
                        if (checkpoint != null)
                            UnlockedChapter = Mathf.Max(UnlockedChapter, checkpoint.completed ? Mathf.Min(i+1, LastChapter) : i);
                    }
                    ContinueChapter = Mathf.Clamp(ReadChapterNumber(CurrentKey, UnlockedChapter), 1, UnlockedChapter);
                    if (ReadSave(ContinueChapter)?.completed == true && ContinueChapter<UnlockedChapter) ContinueChapter++;
                    var chapter = ReadSave(ContinueChapter);
                    CanContinueCampaign = chapter != null && !chapter.completed;
                    SetScreen(ScreenState.Title);
                    return;
                }
            }
            var saved = arrival == Arrival.New ? null : ReadSave(Chapter);
            if (IsCampaign && saved != null && saved.completed && arrival == Arrival.Continue)
            {
                arrival = Arrival.New;
                saved = null;
            }
            HasSigil = IsCampaign || (saved != null && (saved.flags & 1) != 0);
            Level.Build();
            Player = Instantiate(PlayerPrefab,transform);
            Player.name = "Apprentice";
            int restored = saved?.flags ?? 0;
            if (Chapter==1 && saved!=null && saved.version<3 && (restored&7)==7) restored |= 256;
            Level.RestoreCheckpoint(restored);
            if (Chapter==1) Level.RestoreCrownDials(saved?.mechanisms ?? 0);
            else if (Chapter>1) Level.RestoreSequelMechanisms(saved?.mechanisms ?? 0);
            Player.Warp(saved == null || saved.flags == 0 ? Level.Spawn : Level.CheckpointSpawn);
            if (saved != null)
            {
                Player.SelectForm(saved.form);
                for (int i = 0; i < 5; i++)
                {
                    Player.Health[i] = arrival == Arrival.Retry ? ShifterPlayer.MaxHealth[i]
                        : Mathf.Clamp(saved.health[i], 1f, ShifterPlayer.MaxHealth[i]);
                    Player.ReadyAt[i] = Time.time + (arrival == Arrival.Retry ? 0 : saved.cooldown[i]);
                }
            }
            if(Chapter>=1 && Chapter<=3 && saved!=null && saved.aftermath!=0)
                Level.RestoreAnnex(saved.aftermath);
            prologueRead=saved!=null && saved.prologueRead;
            MoveCamera(true);
            SetScreen(IsCampaign && !prologueRead ? ScreenState.Prologue : ScreenState.Playing);
            if (saved==null) Save(false);
        }

        public void ReadPrologueAgain()
        {
            revisitingPrologue=true;
            SetScreen(ScreenState.Prologue);
        }
        public void LeavePrologue()
        {
            if(ScreenMode!=ScreenState.Prologue)return;
            if(revisitingPrologue){revisitingPrologue=false;SetScreen(ScreenState.Pause);return;}
            prologueRead=true;
            SetScreen(ScreenState.Playing);
            Save(false);
        }

        public void StartTutorial(bool resume) => Reload(TutorialScene, resume ? Arrival.Continue : Arrival.New);
        public void StartCampaign(bool resume) => StartChapter(1,resume);
        public void StartChapter(int number,bool resume)
        {
            if (number<1 || number>=ChapterScenes.Length) return;
            WriteChapterNumber(CurrentKey, number);
            PlayerPrefs.Save();
            Reload(ChapterScenes[number],resume ? Arrival.Continue : Arrival.New);
        }
        public void RecoverChapter(int number)
        {
            if (number <= UnlockedChapter || number > LastChapter) return;
            WriteChapterNumber(UnlockedKey, Mathf.Max(number, ReadChapterNumber(UnlockedKey, 1)));
            StartChapter(number, true);
        }
        public void AdvanceChapter()
        {
            if (Chapter<LastChapter) StartChapter(Chapter+1,true);
            else ToTitle();
        }
        public void Retry() => Reload(gameObject.scene.name, Arrival.Retry);
        public void ToTitle() => Reload(TutorialScene, Arrival.Title);
        void Reload(string scene, Arrival destination)
        {
            next = destination;
            SetScreen(ScreenState.Title);
            SceneManager.LoadScene(scene);
        }

        public void GainSigil() { HasSigil = true; }
        public void OpenWheel()
        {
            if (!Playing || !HasSigil) return;
            WheelChoice = Player.Form;
            SetScreen(ScreenState.Wheel);
        }
        public void Choose(int index)
        {
            if (ScreenMode != ScreenState.Wheel) return;
            Player.SelectForm(index);
            SetScreen(ScreenState.Playing);
        }
        public void Pause() { if (Playing) SetScreen(ScreenState.Pause); }
        public void Resume() => SetScreen(ScreenState.Playing);
        public void Settings()
        {
            SettingsReturn = ScreenMode;
            SetScreen(ScreenState.Settings);
        }
        public void CloseSettings()
        {
            PlayerPrefs.SetFloat("workshop.master", Master);
            PlayerPrefs.SetFloat("workshop.effects", Effects);
            PlayerPrefs.SetFloat("workshop.music", Music);
            PlayerPrefs.Save();
            SetScreen(SettingsReturn);
        }
        public void Die() { if (Playing) { Cue("down", Player.transform.position); SetScreen(ScreenState.Defeat); } }
        public void Finish()
        {
            if (!Playing) return;
            if(Chapter>=1 && Chapter<=3 && !Level.AnnexActive)
            {
                Level.RestoreAnnex(1);
                MoveCamera(true);
                Checkpoint();
                return;
            }
            if (IsCampaign)
            {
                int nextChapter = Mathf.Min(LastChapter, Chapter+1);
                WriteChapterNumber(UnlockedKey, Mathf.Max(ReadChapterNumber(UnlockedKey, 1), nextChapter));
                WriteChapterNumber(CurrentKey, nextChapter);
            }
            Save(true);
            Cue("finish", Player.transform.position);
            SetScreen(ScreenState.Complete);
        }
        public void Checkpoint() { if (Player) { Save(false); if (!IsCampaign) Notice("Checkpoint saved"); } }
        public void Notice(string message) { Message = message; MessageUntil = Time.unscaledTime + Mathf.Clamp(message.Length / 17f, 2.8f, 8f); }
        public void Narrate(string words) { Message=words; MessageUntil=Time.unscaledTime+Mathf.Max(7f, words.Length / 17f); }
        public void Cue(string key, Vector3 pos) { if (sound) sound.Cue(key, pos); }
        void Save(bool complete)
        {
            var data = new WorkshopSave
            {
                aftermath=Level.AnnexSave, prologueRead=prologueRead,
                mechanisms = Chapter==1 ? Level.CrownDialSave : Chapter>1 ? Level.SequelMechanismSave : 0,
                flags = Level.SaveFlags, form = Player.Form, completed = complete,
                health = (float[])Player.Health.Clone(), cooldown = new float[5]
            };
            for (int i = 0; i < 5; i++) data.cooldown[i] = Mathf.Max(0, Player.ReadyAt[i] - Time.time);
            string json = JsonUtility.ToJson(data);
            PlayerPrefs.SetString(SaveKeys[Chapter], json);
#if UNITY_WEBGL && !UNITY_EDITOR
            WriteBrowserProgress(SaveKeys[Chapter], json);
#endif
            PlayerPrefs.Save();
        }
        static int ReadChapterNumber(string key, int fallback)
        {
            int local = Mathf.Clamp(PlayerPrefs.GetInt(key, fallback), 1, LastChapter);
#if UNITY_WEBGL && !UNITY_EDITOR
            if (int.TryParse(ReadBrowserProgress(key), out int shared) && shared >= 1 && shared <= LastChapter)
                return key == UnlockedKey ? Mathf.Max(local, shared) : shared;
            if (PlayerPrefs.HasKey(key)) WriteBrowserProgress(key, local.ToString());
#endif
            return local;
        }
        static void WriteChapterNumber(string key, int number)
        {
            PlayerPrefs.SetInt(key, number);
#if UNITY_WEBGL && !UNITY_EDITOR
            WriteBrowserProgress(key, number.ToString());
#endif
        }
        static WorkshopSave ReadSave(int chapter)
        {
            string key = SaveKeys[chapter];
#if UNITY_WEBGL && !UNITY_EDITOR
            var shared = ParseSave(chapter, ReadBrowserProgress(key));
            if (shared != null) return shared;
#endif
            string json = PlayerPrefs.GetString(key, "");
            var local = ParseSave(chapter, json);
#if UNITY_WEBGL && !UNITY_EDITOR
            if (local != null) WriteBrowserProgress(key, json);
#endif
            return local;
        }
        static WorkshopSave ParseSave(int chapter, string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var data = JsonUtility.FromJson<WorkshopSave>(json);
                return data != null && data.Valid && (chapter==0 || data.flags < (chapter==1 ? 1024 : chapter<=3 ? 128 : 256)) ? data : null;
            }
            catch (ArgumentException) { return null; }
        }
        void SetScreen(ScreenState state)
        {
            if (Player && state != ScreenState.Playing) Player.CancelAttack();
            ScreenMode = state;
            Time.timeScale = Playing ? 1f : 0f;
            AudioListener.pause = state == ScreenState.Pause || state == ScreenState.Wheel || state == ScreenState.Settings;
            Cursor.visible = true;
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if(ScreenMode==ScreenState.Prologue && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)){LeavePrologue();return;}
            if (ScreenMode == ScreenState.Title && k.enterKey.wasPressedThisFrame) { StartChapter(ContinueChapter,CanContinueCampaign); return; }
            if (ScreenMode==ScreenState.Chapters && k.escapeKey.wasPressedThisFrame) { CloseChapters(); return; }
            if (ScreenMode == ScreenState.Wheel)
            {
                if (k.escapeKey.wasPressedThisFrame) { Resume(); return; }
                if (k.leftArrowKey.wasPressedThisFrame) WheelChoice = (WheelChoice + 4) % 5;
                if (k.rightArrowKey.wasPressedThisFrame) WheelChoice = (WheelChoice + 1) % 5;
                if (k.digit1Key.wasPressedThisFrame) Choose(0);
                else if (k.digit2Key.wasPressedThisFrame) Choose(1);
                else if (k.digit3Key.wasPressedThisFrame) Choose(2);
                else if (k.digit4Key.wasPressedThisFrame) Choose(3);
                else if (k.digit5Key.wasPressedThisFrame) Choose(4);
                else if (k.enterKey.wasPressedThisFrame ||
                         (!k.leftShiftKey.isPressed && !k.rightShiftKey.isPressed)) Choose(WheelChoice);
            }
            else if (k.escapeKey.wasPressedThisFrame)
            {
                if (Playing) Pause();
                else if (ScreenMode == ScreenState.Pause) Resume();
                else if (ScreenMode == ScreenState.Settings) CloseSettings();
            }
        }
        void LateUpdate() { if (Playing && Player) MoveCamera(false); }
        void MoveCamera(bool snap)
        {
            Vector3 focus = Player.transform.position;
            // Track the player's final planar position for this frame. Jumps stay relative to the floor.
            if (snap || Player.OnLadder || Player.Body.isGrounded)
                supportedHeight = Mathf.Max(0f, focus.y);

            float targetHeight = supportedHeight * .48f;
            cameraGroundHeight = snap ? targetHeight : Mathf.Lerp(cameraGroundHeight, targetHeight, 1f - Mathf.Exp(-9f * Time.deltaTime));
            focus.y = cameraGroundHeight;
            float reveal = Level.AnnexActive ? 0f : Level.LandmarkFraming(focus.z);
            landmarkFraming = snap ? reveal : Mathf.Lerp(landmarkFraming, reveal, 1f - Mathf.Exp(-4f * Time.deltaTime));
            focus.x *= 1f - .62f * landmarkFraming;
            focus += new Vector3(0f,3.8f,6.7f) * landmarkFraming;
            view.orthographicSize = standardViewSize + 2.8f * landmarkFraming;
            view.transform.position = focus + CameraOffset * (1f + .24f * landmarkFraming);
            if (snap) view.transform.rotation = Quaternion.LookRotation(-CameraOffset, Vector3.up);
        }
        void OnDestroy()
        {
            if (I == this) { I = null; Time.timeScale = 1; AudioListener.pause = false; }
        }
    }

    public static class ShifterAssets
    {
        public static GameObject Model(string name, Transform parent)
        {
            var prefab = Resources.Load<GameObject>("Shifter/Models/" + name);
            if (!prefab) { Debug.LogError("Missing workshop model " + name); return null; }
            var model = UnityEngine.Object.Instantiate(prefab, parent, false);
            model.name = name;
            return model;
        }
    }
}
