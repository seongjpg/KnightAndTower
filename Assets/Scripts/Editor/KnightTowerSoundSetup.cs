#if UNITY_EDITOR
using System;
using System.IO;
using KnightTower.Audio;
using KnightTower.Core;
using KnightTower.Enemies;
using KnightTower.Players;
using KnightTower.Testing;
using KnightTower.Towers;
using KnightTower.UI.Title;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace KnightTower.EditorTools
{
    /// <summary>
    /// 메뉴: Tools > Knight and Tower > 6. 사운드 설정
        ///  - Cue가 없는 효과음만 아래 표(2026-11-23 현재 설정으로 고정)대로 새로 만든다. 이미 있는 Cue는 절대 바꾸지 않는다
        ///  - 표의 음원 파일이 없을 때만 임시 효과음을 합성한다
        ///  - Cue를 적 데이터·보스 패턴·타워·기사에 연결한다(이미 연결된 칸은 유지)
    ///  - 프로젝트에 AudioMixer가 있으면 그룹 이름(Monster/Knight/Tower/UI/BGM)으로 자동 연결
    ///  - 지금 열린 씬의 기사에 PlayerAudio, 타워에 TowerSoundSet을 붙인다
    /// </summary>
    public static class KnightTowerSoundSetup
    {
        const string Root = "Assets/KnightTower";
        const string AudioDir = Root + "/Audio";
        const string ClipDir = AudioDir + "/Placeholder";
        const string CueDir = AudioDir + "/Cues";
        const string ResourcesDir = Root + "/Resources";
        const string DataDir = Root + "/Data/Enemies";
        const string BossDir = Root + "/Data/Boss";

        // 효과음 목록 — 2026-11-23 현재 Cue 설정으로 고정한 값.
        // Cue가 없을 때만 이 값으로 새로 만든다. 이미 있는 Cue는 메뉴를 다시 실행해도 절대 건드리지 않는다.
        // clip: Placeholder 폴더의 파일 이름. 그 파일이 없으면 합성 임시음(Sfx_{id}.wav)을 만들어 대신 쓴다.
        class SfxDef
        {
            public readonly string id, clip; public readonly SoundGroup group;
            public readonly float volume, variance, pitchMin, pitchMax, interval; public readonly int voices; public readonly Func<float[]> synth;
            public SfxDef(string id, string clip, SoundGroup group, float volume, float variance, float pitchMin, float pitchMax, float interval, int voices, Func<float[]> synth)
            {
                this.id = id; this.clip = clip; this.group = group; this.volume = volume; this.variance = variance;
                this.pitchMin = pitchMin; this.pitchMax = pitchMax; this.interval = interval; this.voices = voices; this.synth = synth;
            }
        }

        static readonly SfxDef[] Sounds =
        {
            //          id                        clip(Placeholder/)                  그룹                 볼륨   변동   피치min 피치max 간격   동시
            // 몬스터
            new SfxDef("Goblin_Attack",          "Sfx_Goblin_A_ttack.wav",           SoundGroup.Monster, 0.55f, 0.1f,  0.95f, 1.05f, 0.06f, 3, SfxGoblin),
            new SfxDef("Wolf_Attack",            "Sfx_Wolf_A_ttack.wav",             SoundGroup.Monster, 0.55f, 0.1f,  0.95f, 1.05f, 0.06f, 3, SfxWolf),
            new SfxDef("SkeletonArcher_Attack",  "Sfx_SkeletonArcher_A_ttack.wav",   SoundGroup.Monster, 0.5f,  0.1f,  0.95f, 1.05f, 0.06f, 3, SfxArcher),
            new SfxDef("OrcShield_Attack",       "Sfx_OrcShield_A_ttack.wav",        SoundGroup.Monster, 0.3f,  0.1f,  0.95f, 1.05f, 0.06f, 3, SfxOrc),
            // 보스
            new SfxDef("IronOgre_Attack",        "Sfx_IronOgre_A_ttack.wav",         SoundGroup.Boss,    0.8f,  0.1f,  0.95f, 1.05f, 0f,    2, SfxOgre),
            new SfxDef("Boss_Slam",              "Sfx_Boss_S_lam.wav",               SoundGroup.Boss,    1f,    0.1f,  0.95f, 1.05f, 0f,    1, SfxBossSlam),
            new SfxDef("Boss_Charge",            "Sfx_Boss_C_harge.wav",             SoundGroup.Boss,    0.9f,  0.1f,  0.95f, 1.05f, 0f,    1, SfxBossCharge),
            new SfxDef("Boss_Roar",              "Sfx_Boss_R_oar.wav",               SoundGroup.Boss,    1f,    0.1f,  0.95f, 1.05f, 0f,    1, SfxBossRoar),
            // 기사
            new SfxDef("Knight_BasicAttack",     "Sfx_Knight_B__asicAttack.wav",     SoundGroup.Knight,  0.5f,  0.2f,  1f,    1.3f,  0.1f,  5, SfxKnightBasic),
            new SfxDef("Knight_ShieldRaise",     "Sfx_Knight_S_hieldRaise.wav",      SoundGroup.Knight,  0.75f, 0.1f,  0.95f, 1.05f, 0.03f, 2, SfxShield),
            new SfxDef("Knight_Slam",            "Sfx_Knight_Sl_am.wav",             SoundGroup.Knight,  0.4f,  0.1f,  0.95f, 1.05f, 0.03f, 2, SfxKnightSlam),
            new SfxDef("Knight_EnhancedSlam",    "Sfx_Knight_Sl_am.wav",             SoundGroup.Knight,  0.7f,  0.1f,  0.95f, 1.05f, 0.03f, 2, SfxKnightSlamEnhanced),
            new SfxDef("Knight_Lance",           "Sfx_Knight_L_ance.wav",            SoundGroup.Knight,  0.75f, 0.1f,  0.95f, 1.05f, 0.03f, 2, SfxLance),
            new SfxDef("Knight_EnhancedLance",   "Sfx_Knight_L_ance.wav",            SoundGroup.Knight,  0.85f, 0.1f,  0.95f, 1.05f, 0.03f, 2, SfxLanceEnhanced),
            new SfxDef("Knight_Footstep",        "Sfx_Knight_Footstep.wav",          SoundGroup.Knight,  0.3f,  0.25f, 0.85f, 1.15f, 0.15f, 2, SfxFootstep),
            // 타워
            new SfxDef("Tower_Attack",           "Sfx_Tower_A_ttack.wav",            SoundGroup.Tower,   0.3f,  0.1f,  1.3f,  1.4f,  0.05f, 2, SfxTowerAttack),
            new SfxDef("Tower_RangedBlast",      "Sfx_Tower_RangedBlast.wav",        SoundGroup.Tower,   0.85f, 0.1f,  0.95f, 1.05f, 0f,    2, SfxTowerBlast),
            new SfxDef("Tower_Laser",            "Sfx_Tower_Laser.wav",              SoundGroup.Tower,   0.7f,  0f,    0.7f,  0.7f,  0f,    1, SfxTowerLaser),
            new SfxDef("Tower_PiercingShot",     "Sfx_Tower_A_ttack.wav",            SoundGroup.Tower,   0.7f,  0.1f,  0.5f,  0.6f,  0f,    2, SfxTowerPiercing),
            new SfxDef("Tower_Nova",             "Sfx_Tower_N_ova.wav",              SoundGroup.Tower,   0.85f, 0.1f,  1.3f,  1.4f,  0f,    2, SfxTowerNova),
            // UI·진행 (2026-11-28 추가) — 카드 선택 중(일시정지)에도 들리도록 그룹 UI
            new SfxDef("UI_LevelUp",             "Sfx_UI_LevelUp.wav",               SoundGroup.UI,      0.7f,  0f,    1f,    1f,    0.1f,  1, SfxLevelUp),
            new SfxDef("UI_CardOffer",           "Sfx_UI_CardOffer.wav",             SoundGroup.UI,      0.55f, 0f,    1f,    1f,    0.1f,  1, SfxCardOffer),
            new SfxDef("UI_CardChoose",          "Sfx_UI_CardChoose.wav",            SoundGroup.UI,      0.6f,  0.05f, 0.98f, 1.02f, 0.05f, 2, SfxCardChoose),
            new SfxDef("UI_Victory",             "Sfx_UI_Victory.wav",               SoundGroup.UI,      0.8f,  0f,    1f,    1f,    0f,    1, SfxVictory),
            new SfxDef("UI_Defeat",              "Sfx_UI_Defeat.wav",                SoundGroup.UI,      0.8f,  0f,    1f,    1f,    0f,    1, SfxDefeat),
            // 배경음 (그룹 Bgm, BgmPlayer가 루프 재생. 볼륨만 쓰고 피치·연타 값은 무시)
            new SfxDef("Bgm_Title",              "Bgm_Title.wav",                    SoundGroup.Bgm,     0.5f,  0f,    1f,    1f,    0f,    1, BgmTitle),
            new SfxDef("Bgm_Battle",             "Bgm_Battle.wav",                   SoundGroup.Bgm,     0.45f, 0f,    1f,    1f,    0f,    1, BgmBattle),
            new SfxDef("Bgm_Boss",               "Bgm_Boss.wav",                     SoundGroup.Bgm,     0.5f,  0f,    1f,    1f,    0f,    1, BgmBoss),
        };

        [MenuItem("Tools/Knight and Tower/6. 사운드 설정 (임시 효과음 + 믹서 연결)")]
        public static void Setup()
        {
            foreach (var d in new[] { ClipDir, CueDir, ResourcesDir }) EnsureFolder(d);

            int newClips = 0, newCues = 0;
            foreach (var s in Sounds)
            {
                string cuePath = $"{CueDir}/Sfx_{s.id}.asset";
                if (AssetDatabase.LoadAssetAtPath<SoundCue>(cuePath) != null) continue; // 이미 있는 Cue는 그대로 둔다(고정)

                var clip = ClipFor(s, ref newClips);
                var cue = ScriptableObject.CreateInstance<SoundCue>();
                cue.clips = clip != null ? new[] { clip } : new AudioClip[0];
                cue.group = s.group;
                cue.volume = s.volume;
                cue.volumeVariance = s.variance;
                cue.pitchMin = s.pitchMin;
                cue.pitchMax = s.pitchMax;
                cue.minInterval = s.interval;
                cue.maxVoices = s.voices;
                cue.panByPosition = s.group != SoundGroup.UI && s.group != SoundGroup.Bgm; // 화면 위치와 상관없는 소리
                AssetDatabase.CreateAsset(cue, cuePath);
                newCues++;
            }

            int linked = LinkEnemies() + LinkBossPatterns();
            var tower = LinkTowerSounds();
            var settings = LinkMixer(out string mixerReport);
            int sceneLinks = ApplyToScene();

            AssetDatabase.SaveAssets();
            Debug.Log($"[Sound] 사운드 설정 완료 — 새 Cue {newCues}개(기존 Cue는 유지), 새 임시 효과음 {newClips}개, 데이터 연결 {linked}곳, 씬 연결 {sceneLinks}곳. {mixerReport}");
            Selection.activeObject = settings;
        }

        /// <summary>테스트 씬 배치(2·3번 메뉴) 끝에서도 호출. Cue가 없으면 아무것도 안 한다.</summary>
        public static int ApplyToScene()
        {
            if (Cue("Knight_BasicAttack") == null) return 0;
            int n = 0;
            foreach (var p in FindAll<PlayerController>())
            {
                var audio = p.GetComponent<PlayerAudio>();
                if (audio == null) { audio = Undo.AddComponent<PlayerAudio>(p.gameObject); n++; }
                var so = new SerializedObject(audio);
                SetIfEmpty(so, "basicAttack", Cue("Knight_BasicAttack"));
                SetIfEmpty(so, "shieldRaise", Cue("Knight_ShieldRaise"));
                SetIfEmpty(so, "slam", Cue("Knight_Slam"));
                SetIfEmpty(so, "enhancedSlam", Cue("Knight_EnhancedSlam"));
                SetIfEmpty(so, "lance", Cue("Knight_Lance"));
                SetIfEmpty(so, "enhancedLance", Cue("Knight_EnhancedLance"));
                SetIfEmpty(so, "footstep", Cue("Knight_Footstep"));
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var towerSounds = AssetDatabase.LoadAssetAtPath<TowerSoundSet>($"{AudioDir}/TowerSounds.asset");
            foreach (var t in FindAll<DummyTower>())
            {
                if (t.sounds != null || towerSounds == null) continue;
                Undo.RecordObject(t, "Assign Tower Sounds");
                t.sounds = towerSounds;
                n++;
            }
            // 실제 타워(TowerController)에는 TowerAudio를 붙여 자동 공격·특수능력 소리를 낸다
            foreach (var t in FindAll<TowerController>())
            {
                if (towerSounds == null) break;
                var audio = t.GetComponent<TowerAudio>();
                if (audio == null) { audio = Undo.AddComponent<TowerAudio>(t.gameObject); n++; }
                var so = new SerializedObject(audio);
                SetIfEmpty(so, "sounds", towerSounds);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            // 인게임 진행 사운드(BGM·레벨업·카드·승패): GameManager에 GameAudio
            foreach (var gm in FindAll<GameManager>())
            {
                var audio = gm.GetComponent<GameAudio>();
                if (audio == null) { audio = Undo.AddComponent<GameAudio>(gm.gameObject); n++; }
                var so = new SerializedObject(audio);
                SetIfEmpty(so, "battleBgm", Cue("Bgm_Battle"));
                SetIfEmpty(so, "bossBgm", Cue("Bgm_Boss"));
                SetIfEmpty(so, "levelUp", Cue("UI_LevelUp"));
                SetIfEmpty(so, "cardOffer", Cue("UI_CardOffer"));
                SetIfEmpty(so, "cardChoose", Cue("UI_CardChoose"));
                SetIfEmpty(so, "victory", Cue("UI_Victory"));
                SetIfEmpty(so, "defeat", Cue("UI_Defeat"));
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            // 타이틀 씬: TitleMenu에 SceneBgm
            foreach (var title in FindAll<TitleMenu>())
            {
                var bgm = title.GetComponent<SceneBgm>();
                if (bgm == null) { bgm = Undo.AddComponent<SceneBgm>(title.gameObject); n++; }
                var so = new SerializedObject(bgm);
                SetIfEmpty(so, "bgm", Cue("Bgm_Title"));
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (n > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            return n;
        }

        // ───────────────────────────── 연결 ─────────────────────────────

        static int LinkEnemies()
        {
            int n = 0;
            foreach (var id in new[] { "Goblin", "Wolf", "SkeletonArcher", "OrcShield", "IronOgre" })
            {
                var d = AssetDatabase.LoadAssetAtPath<EnemyData>($"{DataDir}/{id}.asset");
                if (d == null || d.attackSound != null) continue;
                d.attackSound = Cue(id + "_Attack");
                EditorUtility.SetDirty(d);
                n++;
            }
            return n;
        }

        static int LinkBossPatterns()
        {
            int n = 0;
            foreach (var id in new[] { "Boss_Slam", "Boss_Charge", "Boss_Roar" })
            {
                var p = AssetDatabase.LoadAssetAtPath<BossPattern>($"{BossDir}/{id}.asset");
                if (p == null || p.impactSound != null) continue;
                p.impactSound = Cue(id);
                EditorUtility.SetDirty(p);
                n++;
            }
            return n;
        }

        static TowerSoundSet LinkTowerSounds()
        {
            var set = LoadOrCreate<TowerSoundSet>($"{AudioDir}/TowerSounds.asset", out _);
            if (set.attack == null) set.attack = Cue("Tower_Attack");
            if (set.rangedBlast == null) set.rangedBlast = Cue("Tower_RangedBlast");
            if (set.laser == null) set.laser = Cue("Tower_Laser");
            if (set.piercingShot == null) set.piercingShot = Cue("Tower_PiercingShot");
            if (set.nova == null) set.nova = Cue("Tower_Nova");
            EditorUtility.SetDirty(set);
            return set;
        }

        /// <summary>프로젝트의 AudioMixer를 찾아 그룹 이름으로 연결. 이미 연결된 칸은 유지.</summary>
        static SoundSettings LinkMixer(out string report)
        {
            var settings = LoadOrCreate<SoundSettings>($"{ResourcesDir}/SoundSettings.asset", out _);
            if (settings.mixer == null)
            {
                var guids = AssetDatabase.FindAssets("t:AudioMixer");
                if (guids.Length > 0) settings.mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }

            if (settings.mixer == null)
            {
                report = "믹서 없음: Audio Mixer를 만든 뒤 이 메뉴를 다시 실행하면 그룹이 자동 연결됩니다(그 전까지는 믹서 없이 재생).";
                EditorUtility.SetDirty(settings);
                return settings;
            }

            var groups = settings.mixer.FindMatchingGroups(string.Empty);
            int found = 0;
            if (settings.sfxGroup == null) settings.sfxGroup = Find(groups, ref found, "Sfx", "SFX", "Effects", "효과음");
            if (settings.monsterGroup == null) settings.monsterGroup = Find(groups, ref found, "Monster", "몬스터", "Enemy");
            if (settings.bossGroup == null) settings.bossGroup = Find(groups, ref found, "Boss", "보스");
            if (settings.knightGroup == null) settings.knightGroup = Find(groups, ref found, "Knight", "기사", "Player");
            if (settings.towerGroup == null) settings.towerGroup = Find(groups, ref found, "Tower", "타워");
            if (settings.uiGroup == null) settings.uiGroup = Find(groups, ref found, "Setting", "Settings", "UI", "설정");
            if (settings.bgmGroup == null) settings.bgmGroup = Find(groups, ref found, "BGM", "Music");
            EditorUtility.SetDirty(settings);

            string fallback = settings.sfxGroup != null ? "Sfx" : "믹서 없이 출력";
            report = $"믹서 '{settings.mixer.name}' 연결 — Sfx:{Name(settings.sfxGroup)}, Monster:{Name(settings.monsterGroup)}, Boss:{Name(settings.bossGroup)}, " +
                     $"Knight:{Name(settings.knightGroup)}, Tower:{(settings.towerGroup != null ? settings.towerGroup.name : "없음(→" + fallback + ")")}, Setting:{Name(settings.uiGroup)}";
            return settings;
        }

        static string Name(AudioMixerGroup g) => g != null ? g.name : "없음";

        static AudioMixerGroup Find(AudioMixerGroup[] groups, ref int found, params string[] names)
        {
            foreach (var g in groups)
                foreach (var n in names)
                    if (string.Equals(g.name, n, StringComparison.OrdinalIgnoreCase)) { found++; return g; }
            return null;
        }

        // ───────────────────────────── 유틸 ─────────────────────────────

        /// <summary>표에 적힌 음원을 쓰고, 없으면 합성 임시음(Sfx_{id}.wav)을 만들어 쓴다.</summary>
        static AudioClip ClipFor(SfxDef s, ref int newClips)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{ClipDir}/{s.clip}");
            if (clip != null) return clip;

            string synthPath = $"{ClipDir}/Sfx_{s.id}.wav";
            if (!File.Exists(synthPath))
            {
                WriteWav(synthPath, Normalize(s.synth()));
                AssetDatabase.ImportAsset(synthPath);
                newClips++;
            }
            Debug.LogWarning($"[Sound] '{s.clip}'이 없어 임시 합성음 Sfx_{s.id}.wav로 Cue를 만들었습니다.");
            return AssetDatabase.LoadAssetAtPath<AudioClip>(synthPath);
        }

        static SoundCue Cue(string id) => AssetDatabase.LoadAssetAtPath<SoundCue>($"{CueDir}/Sfx_{id}.asset");

        static void SetIfEmpty(SerializedObject so, string prop, Object value)
        {
            var p = so.FindProperty(prop);
            if (p != null && p.objectReferenceValue == null) p.objectReferenceValue = value;
        }

        static T LoadOrCreate<T>(string path, out bool fresh) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) { fresh = false; return a; }
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            fresh = true;
            return a;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static T[] FindAll<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindObjectsByType<T>(FindObjectsSortMode.None);
#else
            return Object.FindObjectsOfType<T>();
#endif
        }

        // ───────────────────────────── 임시 효과음 합성 ─────────────────────────────
        // 실제 음원이 들어오기 전까지 이벤트를 귀로 구분하기 위한 소리. 음질은 목적이 아니다.

        const int Rate = 44100;
        enum Wave { Sine, Square, Saw, Triangle }
        static readonly System.Random rng = new System.Random(7);

        static float[] Buf(float seconds) => new float[(int)(seconds * Rate)];

        /// <summary>노이즈 층. lowpass 0~1(작을수록 둔탁), 시작→끝으로 변할 수 있다.</summary>
        static void Noise(float[] b, float start, float dur, float amp, float lpFrom, float lpTo, float attack, float decay)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            float y = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)Rate, k = n > 1 ? i / (float)(n - 1) : 0f;
                float lp = Mathf.Lerp(lpFrom, lpTo, k);
                y += lp * ((float)rng.NextDouble() * 2f - 1f - y);
                b[s0 + i] += y * amp * Env(t, dur, attack, decay);
            }
        }

        /// <summary>음정 층. f0→f1로 미끄러지며 vibrato(주파수 흔들림)·am(진폭 떨림) 선택.</summary>
        static void Tone(float[] b, float start, float dur, float f0, float f1, float amp, Wave w, float attack, float decay,
            float amHz = 0f, float amDepth = 0f, float vibHz = 0f, float vibDepth = 0f)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            double phase = 0;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)Rate, k = n > 1 ? i / (float)(n - 1) : 0f;
                float f = Mathf.Lerp(f0, f1, k) * (1f + vibDepth * Mathf.Sin(2f * Mathf.PI * vibHz * t));
                phase += f / Rate;
                float p = (float)(phase - Math.Floor(phase));
                float v;
                switch (w)
                {
                    case Wave.Square: v = p < 0.5f ? 1f : -1f; break;
                    case Wave.Saw: v = 2f * p - 1f; break;
                    case Wave.Triangle: v = 4f * Mathf.Abs(p - 0.5f) - 1f; break;
                    default: v = Mathf.Sin(2f * Mathf.PI * p); break;
                }
                float am = 1f - amDepth * 0.5f * (1f + Mathf.Sin(2f * Mathf.PI * amHz * t));
                b[s0 + i] += v * amp * am * Env(t, dur, attack, decay);
            }
        }

        static float Env(float t, float dur, float attack, float decay)
        {
            float a = attack > 0f ? Mathf.Clamp01(t / attack) : 1f;
            float d = decay > 0f ? Mathf.Exp(-t / decay) : 1f;
            float tail = Mathf.Clamp01((dur - t) / 0.015f); // 끝 15ms 페이드(딸깍 방지)
            return a * d * tail;
        }

        static float[] Normalize(float[] b)
        {
            float peak = 0f;
            foreach (var v in b) peak = Mathf.Max(peak, Mathf.Abs(v));
            if (peak > 0f) for (int i = 0; i < b.Length; i++) b[i] = b[i] / peak * 0.9f;
            return b;
        }

        static void WriteWav(string path, float[] samples)
        {
            using (var fs = new FileStream(path, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                int dataBytes = samples.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' });
                w.Write(36 + dataBytes);
                w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' });
                w.Write(dataBytes);
                foreach (var s in samples) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32767f));
            }
        }

        // 몬스터
        static float[] SfxGoblin() { var b = Buf(0.18f); Noise(b, 0, 0.16f, 0.7f, 0.35f, 0.2f, 0.01f, 0.06f); Tone(b, 0, 0.08f, 520, 300, 0.3f, Wave.Square, 0.002f, 0.04f); return b; }
        static float[] SfxWolf() { var b = Buf(0.16f); Tone(b, 0, 0.1f, 700, 250, 0.5f, Wave.Saw, 0.002f, 0.05f); Noise(b, 0, 0.06f, 0.5f, 0.6f, 0.6f, 0.001f, 0.02f); Noise(b, 0.07f, 0.06f, 0.4f, 0.6f, 0.6f, 0.001f, 0.02f); return b; }
        static float[] SfxArcher() { var b = Buf(0.36f); Tone(b, 0, 0.35f, 180, 170, 0.6f, Wave.Triangle, 0.001f, 0.12f, vibHz: 30f, vibDepth: 0.02f); Noise(b, 0, 0.04f, 0.4f, 0.8f, 0.8f, 0.001f, 0.01f); return b; }
        static float[] SfxOrc() { var b = Buf(0.32f); Noise(b, 0, 0.3f, 0.8f, 0.15f, 0.08f, 0.03f, 0.1f); Tone(b, 0.05f, 0.25f, 110, 55, 0.7f, Wave.Sine, 0.005f, 0.1f); return b; }
        static float[] SfxOgre() { var b = Buf(0.42f); Tone(b, 0, 0.4f, 80, 40, 0.9f, Wave.Sine, 0.005f, 0.15f); Noise(b, 0, 0.35f, 0.6f, 0.1f, 0.06f, 0.01f, 0.12f); return b; }
        static float[] SfxBossSlam() { var b = Buf(0.85f); Tone(b, 0, 0.8f, 65, 28, 1f, Wave.Sine, 0.003f, 0.3f); Noise(b, 0, 0.7f, 0.8f, 0.2f, 0.05f, 0.002f, 0.25f); return b; }
        static float[] SfxBossCharge() { var b = Buf(0.75f); Noise(b, 0, 0.7f, 0.7f, 0.05f, 0.4f, 0.2f, 0.5f); Tone(b, 0, 0.7f, 70, 150, 0.5f, Wave.Saw, 0.1f, 0.5f); return b; }
        static float[] SfxBossRoar()
        {
            var b = Buf(1.35f);
            Tone(b, 0, 1.3f, 95, 70, 0.8f, Wave.Saw, 0.15f, 0.9f, amHz: 23f, amDepth: 0.5f);
            Tone(b, 0, 1.3f, 142, 105, 0.4f, Wave.Saw, 0.15f, 0.9f, amHz: 17f, amDepth: 0.4f);
            Noise(b, 0, 1.3f, 0.3f, 0.1f, 0.1f, 0.2f, 0.9f);
            return b;
        }

        // 기사
        static float[] SfxKnightBasic() { var b = Buf(0.16f); Noise(b, 0, 0.14f, 0.8f, 0.5f, 0.2f, 0.02f, 0.05f); return b; }
        static float[] SfxShield()
        {
            var b = Buf(0.5f);
            Tone(b, 0, 0.5f, 520, 520, 0.4f, Wave.Triangle, 0.001f, 0.15f);
            Tone(b, 0, 0.5f, 785, 785, 0.3f, Wave.Sine, 0.001f, 0.12f);
            Tone(b, 0, 0.5f, 1260, 1260, 0.2f, Wave.Sine, 0.001f, 0.08f);
            Noise(b, 0, 0.03f, 0.3f, 0.9f, 0.9f, 0.001f, 0.01f);
            return b;
        }
        static float[] SfxKnightSlam() { var b = Buf(0.36f); Tone(b, 0, 0.35f, 130, 55, 0.9f, Wave.Sine, 0.002f, 0.12f); Noise(b, 0, 0.3f, 0.6f, 0.2f, 0.2f, 0.002f, 0.08f); return b; }
        static float[] SfxKnightSlamEnhanced()
        {
            var b = Buf(0.62f);
            Tone(b, 0, 0.6f, 110, 35, 1f, Wave.Sine, 0.002f, 0.22f);
            Noise(b, 0, 0.55f, 0.8f, 0.3f, 0.08f, 0.002f, 0.18f);
            Tone(b, 0, 0.4f, 600, 600, 0.2f, Wave.Triangle, 0.001f, 0.1f);
            return b;
        }
        static float[] SfxLance() { var b = Buf(0.13f); Noise(b, 0, 0.12f, 0.6f, 0.6f, 0.6f, 0.005f, 0.03f); Tone(b, 0, 0.1f, 950, 420, 0.35f, Wave.Saw, 0.001f, 0.04f); return b; }
        static float[] SfxLanceEnhanced()
        {
            var b = Buf(0.27f);
            Noise(b, 0, 0.25f, 0.7f, 0.7f, 0.3f, 0.005f, 0.08f);
            Tone(b, 0, 0.22f, 1300, 300, 0.45f, Wave.Saw, 0.001f, 0.09f);
            Tone(b, 0, 0.22f, 650, 150, 0.3f, Wave.Square, 0.001f, 0.09f);
            return b;
        }
        static float[] SfxFootstep()
        {
            var b = Buf(0.14f);
            Noise(b, 0, 0.12f, 0.8f, 0.12f, 0.04f, 0.003f, 0.03f);   // 흙 밟는 둔탁한 소리
            Tone(b, 0, 0.08f, 95, 55, 0.5f, Wave.Sine, 0.002f, 0.025f); // 무게감
            Tone(b, 0.01f, 0.05f, 2300, 2200, 0.05f, Wave.Triangle, 0.001f, 0.012f); // 갑옷 살짝 짤랑
            return b;
        }

        // 타워
        static float[] SfxTowerAttack() { var b = Buf(0.09f); Tone(b, 0, 0.08f, 1600, 700, 0.4f, Wave.Triangle, 0.001f, 0.03f); Noise(b, 0, 0.03f, 0.3f, 0.8f, 0.8f, 0.001f, 0.008f); return b; }
        static float[] SfxTowerBlast() { var b = Buf(0.85f); Noise(b, 0, 0.8f, 1f, 0.4f, 0.05f, 0.002f, 0.25f); Tone(b, 0, 0.6f, 90, 35, 0.8f, Wave.Sine, 0.002f, 0.2f); return b; }
        static float[] SfxTowerLaser()
        {
            var b = Buf(2f); // 레이저 지속 2초
            Tone(b, 0, 2f, 880, 860, 0.4f, Wave.Saw, 0.02f, 0f, amHz: 40f, amDepth: 0.3f);
            Tone(b, 0, 2f, 884, 864, 0.3f, Wave.Square, 0.02f, 0f);
            return b;
        }
        static float[] SfxTowerPiercing() { var b = Buf(0.32f); Tone(b, 0, 0.3f, 500, 90, 0.8f, Wave.Square, 0.001f, 0.08f); Noise(b, 0, 0.25f, 0.6f, 0.3f, 0.3f, 0.001f, 0.06f); return b; }
        static float[] SfxTowerNova() { var b = Buf(0.62f); Noise(b, 0, 0.6f, 0.7f, 0.05f, 0.5f, 0.05f, 0.3f); Tone(b, 0, 0.6f, 300, 900, 0.3f, Wave.Sine, 0.05f, 0.3f); return b; }

        // UI (카드 선택 중에도 들리도록 그룹 UI)
        static float[] SfxLevelUp()
        {
            var b = Buf(0.75f);
            int[] notes = { 72, 76, 79, 84 };
            for (int i = 0; i < notes.Length; i++)
            {
                float f = Midi(notes[i]);
                Tone(b, i * 0.08f, 0.45f, f, f, 0.45f, Wave.Square, 0.003f, 0.18f);
                Tone(b, i * 0.08f, 0.45f, f * 2f, f * 2f, 0.15f, Wave.Sine, 0.003f, 0.12f);
            }
            Tone(b, 0.32f, 0.42f, Midi(84), Midi(84), 0.3f, Wave.Triangle, 0.01f, 0.3f, vibHz: 6f, vibDepth: 0.01f);
            return b;
        }
        static float[] SfxCardOffer()
        {
            var b = Buf(0.6f);
            Tone(b, 0, 0.55f, Midi(79), Midi(79), 0.35f, Wave.Triangle, 0.01f, 0.25f);
            Tone(b, 0.07f, 0.5f, Midi(86), Midi(86), 0.3f, Wave.Sine, 0.01f, 0.25f);
            Noise(b, 0, 0.4f, 0.12f, 0.9f, 0.6f, 0.05f, 0.2f);
            return b;
        }
        static float[] SfxCardChoose()
        {
            var b = Buf(0.3f);
            Tone(b, 0, 0.12f, Midi(81), Midi(81), 0.45f, Wave.Square, 0.002f, 0.05f);
            Tone(b, 0.06f, 0.22f, Midi(88), Midi(88), 0.4f, Wave.Square, 0.002f, 0.09f);
            Noise(b, 0, 0.03f, 0.25f, 0.8f, 0.8f, 0.001f, 0.01f);
            return b;
        }
        // 승리·패배 징글 — 타이틀 BGM(D단조 행진곡)과 같은 금관·팀파니 톤
        static void Brass(float[] b, float t, float dur, int n, float amp, float attack = 0.03f, float decay = 1f)
        {
            // 톱니 두 개를 살짝 어긋나게 겹쳐 금관처럼 두껍게
            Tone(b, t, dur, Midi(n), Midi(n), amp, Wave.Saw, attack, decay, vibHz: 5f, vibDepth: 0.003f);
            Tone(b, t, dur, Midi(n) * 1.004f, Midi(n) * 1.004f, amp * 0.7f, Wave.Saw, attack, decay);
            Tone(b, t, dur, Midi(n), Midi(n), amp * 0.5f, Wave.Square, attack, decay);
        }
        static void Timpani(float[] b, float t, int n, float amp, float decay = 0.35f)
        {
            Tone(b, t, decay * 3f, Midi(n) * 1.12f, Midi(n), amp, Wave.Sine, 0.002f, decay);
            Noise(b, t, 0.05f, amp * 0.25f, 0.3f, 0.2f, 0.001f, 0.02f);
        }

        // D장조 팡파르: 셋잇단 "따따따-따안!" → 상행 → 으뜸화음 크게. 약 3.4초
        static float[] SfxVictory()
        {
            var b = Buf(3.4f);
            const float trip = 0.12f;
            for (int i = 0; i < 3; i++) Brass(b, i * trip, trip * 0.85f, 69, 0.32f, 0.005f, 0.08f); // A A A
            Brass(b, 3 * trip, 0.42f, 74, 0.26f, 0.01f, 0.35f);                                       // D
            Timpani(b, 3 * trip, 38, 0.5f);
            float t = 3 * trip + 0.45f;
            int[] run = { 78, 76, 78 };                                                                 // F# E F#
            for (int i = 0; i < run.Length; i++) Brass(b, t + i * 0.13f, 0.12f, run[i], 0.28f, 0.005f, 0.1f);
            t += 3 * 0.13f;
            for (int i = 0; i < 6; i++) Timpani(b, t - 0.3f + i * 0.05f, 38, 0.15f + i * 0.05f, 0.12f);  // 롤
            foreach (int n in new[] { 62, 66, 69, 74, 81 }) Brass(b, t, 2.3f, n, 0.13f, 0.02f, 1.1f);    // D 화음
            Tone(b, t, 2.3f, Midi(38), Midi(38), 0.45f, Wave.Sine, 0.01f, 1.2f);
            Timpani(b, t, 38, 0.8f, 0.6f);
            Noise(b, t, 2.3f, 0.3f, 0.95f, 0.7f, 0.002f, 2.3f * 0.35f);                                  // 심벌
            int[] sparkle = { 86, 90, 93, 98 };
            for (int i = 0; i < sparkle.Length; i++)
                Tone(b, t + 0.05f + i * 0.05f, 0.6f, Midi(sparkle[i]), Midi(sparkle[i]), 0.06f, Wave.Triangle, 0.003f, 0.25f);
            return b;
        }

        // D단조 장송풍: 팀파니 → 금관이 D-C-B♭-A로 내려앉음 → 낮은 Dm이 처지며 사라짐. 약 3.6초
        static float[] SfxDefeat()
        {
            var b = Buf(3.6f);
            Timpani(b, 0f, 26, 0.45f, 0.7f);
            const float step = 0.42f;
            // 2026-11-28: 한 옥타브 낮춤(더 무겁게)
            int[] mel = { 62, 60, 58, 57 };
            int[][] chords = { new[] { 46, 50, 53 }, new[] { 45, 48, 52 }, new[] { 43, 46, 50 }, new[] { 45, 49, 52 } };
            for (int i = 0; i < mel.Length; i++)
            {
                float ti = 0.15f + i * step;
                Brass(b, ti, step * 1.1f, mel[i], 0.26f, 0.03f, 0.5f);
                foreach (int n in chords[i]) Tone(b, ti, step * 1.1f, Midi(n), Midi(n), 0.07f, Wave.Saw, 0.04f, 0.6f);
            }
            float t = 0.15f + 4 * step;
            foreach (int n in new[] { 38, 45, 50, 53 }) Tone(b, t, 1.7f, Midi(n), Midi(n) * 0.995f, 0.11f, Wave.Saw, 0.05f, 0.9f);
            Tone(b, t, 1.7f, Midi(57), Midi(56), 0.12f, Wave.Square, 0.05f, 0.8f);
            Tone(b, t, 1.7f, Midi(38), Midi(38) * 0.99f, 0.4f, Wave.Sine, 0.02f, 1f);
            Timpani(b, t, 26, 0.4f, 0.8f);
            Noise(b, t, 1.6f, 0.08f, 0.15f, 0.08f, 0.3f, 0.8f);                                          // 낮은 바람
            return b;
        }

        // BGM 임시곡 — 마디 수에 딱 맞춰 만들어 루프가 이어진다
        static float Midi(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);

        static void Kick(float[] b, float t, float amp) { Tone(b, t, 0.18f, 120, 45, amp, Wave.Sine, 0.001f, 0.07f); }
        static void Snare(float[] b, float t, float amp) { Noise(b, t, 0.14f, amp, 0.7f, 0.4f, 0.001f, 0.05f); Tone(b, t, 0.08f, 220, 180, amp * 0.4f, Wave.Triangle, 0.001f, 0.03f); }
        static void Hat(float[] b, float t, float amp) { Noise(b, t, 0.04f, amp, 0.95f, 0.95f, 0.001f, 0.012f); }

        /// <summary>코드 진행(근음 MIDI, 단/장조)을 마디마다 하나씩. 베이스 8분, 아르페지오 16분, 드럼, 멜로디(선택).</summary>
        static float[] Song(float bpm, int[] roots, bool[] minor, int repeat, Wave bassWave, float drive, int[] melody)
        {
            float beat = 60f / bpm, bar = beat * 4f;
            int bars = roots.Length * repeat;
            var b = Buf(bar * bars);
            for (int m = 0; m < bars; m++)
            {
                int c = m % roots.Length;
                int root = roots[c];
                int third = root + (minor[c] ? 3 : 4), fifth = root + 7;
                float t0 = m * bar;
                // 베이스 8분음
                for (int i = 0; i < 8; i++)
                {
                    int n = (i == 7 && drive > 0.5f) ? fifth - 12 : root - 12;
                    Tone(b, t0 + i * beat * 0.5f, beat * 0.45f, Midi(n), Midi(n), 0.32f, bassWave, 0.003f, beat * 0.4f);
                }
                // 아르페지오 16분음
                int[] arp = { root + 12, third + 12, fifth + 12, third + 12 };
                for (int i = 0; i < 16; i++)
                {
                    float f = Midi(arp[i % 4]);
                    Tone(b, t0 + i * beat * 0.25f, beat * 0.22f, f, f, 0.1f, Wave.Triangle, 0.002f, beat * 0.15f);
                }
                // 드럼
                for (int i = 0; i < 4; i++)
                {
                    float t = t0 + i * beat;
                    if (i % 2 == 0 || drive > 0.5f) Kick(b, t, 0.7f);
                    if (i % 2 == 1) Snare(b, t, 0.35f + drive * 0.15f);
                    Hat(b, t + beat * 0.5f, 0.12f);
                    if (drive > 0.5f) Hat(b, t, 0.08f);
                }
                // 멜로디: 마디당 4음(4분음), -1은 쉼표
                if (melody != null)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        int n = melody[(m * 4 + i) % melody.Length];
                        if (n < 0) continue;
                        Tone(b, t0 + i * beat, beat * 0.9f, Midi(n), Midi(n), 0.16f, Wave.Square, 0.01f, beat * 0.7f, vibHz: 5.5f, vibDepth: 0.004f);
                    }
                }
            }
            return b;
        }

        static float[] BgmBattle() => Song(132f, new[] { 57, 53, 48, 55 }, new[] { true, false, false, false }, 2, Wave.Square, 0f,
            new[] { 69, 72, 76, 74, 72, -1, 69, 72, 67, 72, 76, 79, 74, -1, 71, 74,
                    69, 72, 76, 81, 79, 77, 76, -1, 72, 76, 79, 76, 74, 71, 67, -1 });
        static float[] BgmBoss() => Song(150f, new[] { 50, 46, 43, 45 }, new[] { true, false, true, false }, 2, Wave.Saw, 1f,
            new[] { 62, -1, 65, 69, 70, 69, 65, -1, 67, 70, 74, 70, 69, -1, 73, 76,
                    74, -1, 72, 70, 69, 65, 62, -1, 67, 65, 63, 62, 61, 64, 69, -1 });
        // 타이틀: 기사가 말 타고 돌격하는 장면 — D단조 138BPM 행진곡. 말발굽 갤럽 베이스, 팀파니, 행진 스네어, 금관 파워코드, 영웅 멜로디
        static float[] BgmTitle()
        {
            float bpm = 138f, beat = 60f / bpm, bar = beat * 4f;
            int[] roots = { 50, 46, 48, 50, 50, 46, 48, 45 }; // Dm Bb C Dm | Dm Bb C A
            bool[] minor = { true, false, false, true, true, false, false, false };
            int[] melody = { 62, 65, 69, 74,  74, 72, 70, 69,  67, 69, 72, 76,  74, -1, 74, -1,
                             74, 76, 77, 74,  77, 76, 74, 70,  72, 74, 76, 79,  76, 73, 69, -1 };
            int bars = roots.Length;
            var b = Buf(bar * bars);
            for (int m = 0; m < bars; m++)
            {
                int root = roots[m], fifth = root + 7;
                float t0 = m * bar;
                // 금관 파워코드: 1·3박 스탭
                for (int bi = 0; bi <= 2; bi += 2)
                    foreach (int n in new[] { root, fifth, root + 12 })
                        Tone(b, t0 + bi * beat, beat * 1.7f, Midi(n), Midi(n), 0.09f, Wave.Saw, 0.02f, beat * 1.2f);
                // 말발굽 갤럽 베이스: 박마다 8분+16분+16분
                for (int i = 0; i < 4; i++)
                {
                    Tone(b, t0 + i * beat, beat * 0.22f, Midi(root - 12), Midi(root - 12), 0.34f, Wave.Saw, 0.002f, beat * 0.15f);
                    Tone(b, t0 + (i + 0.5f) * beat, beat * 0.22f, Midi(root - 12), Midi(root - 12), 0.24f, Wave.Saw, 0.002f, beat * 0.15f);
                    Tone(b, t0 + (i + 0.75f) * beat, beat * 0.22f, Midi(root), Midi(root), 0.24f, Wave.Saw, 0.002f, beat * 0.15f);
                }
                // 팀파니(1·3박) + 킥
                for (int i = 0; i <= 2; i += 2)
                {
                    Tone(b, t0 + i * beat, 0.5f, Midi(root - 24) * 1.15f, Midi(root - 24), 0.6f, Wave.Sine, 0.002f, 0.22f);
                    Tone(b, t0 + i * beat, 0.16f, 120, 45, 0.5f, Wave.Sine, 0.001f, 0.06f);
                }
                // 행진 스네어 2·4박, 4·8마디 끝엔 16분 롤
                Noise(b, t0 + beat, 0.14f, 0.33f, 0.7f, 0.4f, 0.001f, 0.05f);
                Noise(b, t0 + 3f * beat, 0.14f, 0.33f, 0.7f, 0.4f, 0.001f, 0.05f);
                if (m % 4 == 3)
                    for (int r = 0; r < 4; r++)
                        Noise(b, t0 + (3f + r * 0.25f) * beat, 0.1f, 0.16f + r * 0.05f, 0.7f, 0.4f, 0.001f, 0.04f);
                // 하이햇 8분
                for (int i = 0; i < 8; i++) Hat(b, t0 + i * beat * 0.5f, 0.07f);
                // 심벌: 1·5마디 첫 박
                if (m % 4 == 0) Noise(b, t0, 1.4f, 0.16f, 0.9f, 0.6f, 0.002f, 0.5f);
                // 멜로디: 스퀘어 + 한 옥타브 아래 톱니로 두껍게. 다음 칸이 쉼표면 길게 끈다
                for (int i = 0; i < 4; i++)
                {
                    int n = melody[m * 4 + i];
                    if (n < 0) continue;
                    float hold = beat * (i + 1 < 4 && melody[m * 4 + i + 1] < 0 ? 1.9f : 0.95f);
                    Tone(b, t0 + i * beat, hold, Midi(n), Midi(n), 0.15f, Wave.Square, 0.01f, beat * 1.4f, vibHz: 5.5f, vibDepth: 0.004f);
                    Tone(b, t0 + i * beat, hold, Midi(n - 12), Midi(n - 12), 0.08f, Wave.Saw, 0.01f, beat * 1.4f);
                }
            }
            return b;
        }
    }
}
#endif
