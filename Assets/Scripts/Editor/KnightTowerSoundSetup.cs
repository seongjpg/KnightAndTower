#if UNITY_EDITOR
using System;
using System.IO;
using KnightTower.Audio;
using KnightTower.Enemies;
using KnightTower.Players;
using KnightTower.Testing;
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
    }
}
#endif
