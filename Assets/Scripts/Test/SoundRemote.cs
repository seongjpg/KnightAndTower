using System.Collections.Generic;
using KnightTower.Audio;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace KnightTower.Testing
{
    /// <summary>
    /// [테스트용] 사운드 리모컨. 프로젝트의 모든 SoundCue를 인게임에서 바로 재생해 본다.
    /// - 씬에 놓을 필요 없음: 에디터(또는 Development Build)에서 Play하면 스스로 생긴다
    /// - ` (숫자 1 왼쪽 키): 열기/닫기. F1~F12는 UpgradeTestDriver가 플레이어 카드로 씀 (좌하단 버튼으로도 가능)
    /// - SoundPlayer를 그대로 거쳐 재생하므로 믹서 그룹·연타 제한·좌우 패닝이 실제 게임과 같다
    /// - 볼륨·피치 슬라이더는 에셋 값을 직접 바꾼다(에디터에서는 Play를 멈춰도 남는다)
    /// </summary>
    public class SoundRemote : MonoBehaviour
    {
        const float RefHeight = 720f;
        const float PanelWidth = 470f;

        readonly List<SoundCue> cues = new List<SoundCue>();
        readonly List<AudioSource> pauseIgnored = new List<AudioSource>();
        readonly Dictionary<SoundCue, string> results = new Dictionary<SoundCue, string>();

        bool isOpen;
        bool pauseWhileOpen = true;
        bool showTuning;
        float pan;              // -1 왼쪽 ~ 1 오른쪽
        int burstCount = 5;     // 연타 테스트 횟수
        float burstGap = 0.05f;
        SoundGroup? groupFilter;
        Vector2 scroll;

        SoundCue repeatCue;
        float repeatInterval = 1f;
        float repeatTimer;

        SoundCue burstCue;
        int burstLeft;
        float burstTimer;

        GUIStyle smallLabel;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (FindObjectOfType<SoundRemote>() != null) return;
            var go = new GameObject("[SoundRemote]");
            DontDestroyOnLoad(go);
            go.AddComponent<SoundRemote>();
        }
#endif

        void Awake()
        {
            LoadCues();
        }

        void OnDisable()
        {
            if (GamePause.IsPausedBy(this)) GamePause.Pop(this);
            RestorePauseIgnored(true);
        }

        void LoadCues()
        {
            cues.Clear();
#if UNITY_EDITOR
            foreach (string guid in AssetDatabase.FindAssets("t:SoundCue"))
            {
                var cue = AssetDatabase.LoadAssetAtPath<SoundCue>(AssetDatabase.GUIDToAssetPath(guid));
                if (cue != null) cues.Add(cue);
            }
#else
            // 빌드에서는 이미 메모리에 올라온(씬·데이터가 참조 중인) Cue만 보인다
            cues.AddRange(Resources.FindObjectsOfTypeAll<SoundCue>());
#endif
            cues.Sort((a, b) =>
            {
                int byGroup = a.group.CompareTo(b.group);
                return byGroup != 0 ? byGroup : string.CompareOrdinal(a.name, b.name);
            });
        }

        void Update()
        {
            if (TogglePressed()) SetOpen(!isOpen);

            float dt = Time.unscaledDeltaTime;

            if (repeatCue != null)
            {
                repeatTimer -= dt;
                if (repeatTimer <= 0f)
                {
                    repeatTimer = repeatInterval;
                    PlayCue(repeatCue);
                }
            }

            if (burstCue != null && burstLeft > 0)
            {
                burstTimer -= dt;
                if (burstTimer <= 0f)
                {
                    burstTimer = burstGap;
                    burstLeft--;
                    PlayCue(burstCue);
                    if (burstLeft <= 0) burstCue = null;
                }
            }

            RestorePauseIgnored(false);
        }

        void SetOpen(bool open)
        {
            isOpen = open;
            if (open && pauseWhileOpen) GamePause.Push(this);
            else if (GamePause.IsPausedBy(this)) GamePause.Pop(this);

            if (!open)
            {
                repeatCue = null;
                burstCue = null;
            }
        }

        // 리모컨이 게임을 멈춘 동안에도 들리게 하되, 다 재생된 소리는 원래대로 되돌린다(풀에서 게임 소리로 재사용되므로)
        void RestorePauseIgnored(bool all)
        {
            for (int i = pauseIgnored.Count - 1; i >= 0; i--)
            {
                var src = pauseIgnored[i];
                if (src == null) { pauseIgnored.RemoveAt(i); continue; }
                if (!all && src.isPlaying) continue;
                src.ignoreListenerPause = false;
                pauseIgnored.RemoveAt(i);
            }
        }

        void PlayCue(SoundCue cue)
        {
            if (cue == null) return;

            if (SoundPlayer.Muted) { results[cue] = "음소거 상태(SoundPlayer.Muted)"; return; }
            if (!cue.HasClip) { results[cue] = "클립 없음"; return; }

            // 배경음은 BgmPlayer로(루프·크로스페이드). 다시 누르면 정지
            if (cue.group == SoundGroup.Bgm)
            {
                if (BgmPlayer.Current == cue) { BgmPlayer.Stop(0.5f); results[cue] = "정지"; }
                else { BgmPlayer.Play(cue, 0.5f); results[cue] = "재생 중 (다시 누르면 정지)"; }
                return;
            }

            AudioSource src = SoundPlayer.Play(cue, PanPosition());
            if (src == null)
            {
                results[cue] = "걸러짐 (minInterval / maxVoices)";
                return;
            }

            if (AudioListener.pause)
            {
                src.ignoreListenerPause = true;
                pauseIgnored.Add(src);
            }

            results[cue] = $"{src.clip.name}  vol {src.volume:0.00}  pitch {src.pitch:0.00}  pan {src.panStereo:0.00}";
        }

        Vector2 PanPosition()
        {
            var cam = Camera.main;
            if (cam == null) return Vector2.zero;
            Vector2 center = cam.transform.position;
            float halfWidth = cam.orthographic ? cam.orthographicSize * cam.aspect : 5f;
            return center + new Vector2(pan * halfWidth, 0f);
        }

        static bool TogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.backquoteKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.BackQuote);
#endif
        }

        // ───────────────────────── GUI ─────────────────────────

        void OnGUI()
        {
            float scale = Mathf.Max(0.5f, Screen.height / RefHeight);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float screenW = Screen.width / scale;
            float screenH = Screen.height / scale;

            if (smallLabel == null)
            {
                smallLabel = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = false };
                smallLabel.normal.textColor = new Color(0.75f, 0.9f, 1f);
            }

            if (!isOpen)
            {
                if (GUI.Button(new Rect(8f, screenH - 34f, 130f, 26f), "사운드 리모컨 (`)")) SetOpen(true);
                return;
            }

            var area = new Rect(8f, 8f, Mathf.Min(PanelWidth, screenW - 16f), screenH - 16f);
            GUI.Box(area, GUIContent.none);
            GUI.Box(area, GUIContent.none); // 두 번 그려 배경을 진하게
            GUILayout.BeginArea(new Rect(area.x + 8f, area.y + 6f, area.width - 16f, area.height - 12f));

            DrawHeader();
            DrawOptions();
            DrawFilter();

            scroll = GUILayout.BeginScrollView(scroll);
            SoundGroup? lastGroup = null;
            foreach (var cue in cues)
            {
                if (cue == null) continue;
                if (groupFilter.HasValue && cue.group != groupFilter.Value) continue;
                if (lastGroup != cue.group)
                {
                    lastGroup = cue.group;
                    GUILayout.Space(4f);
                    GUILayout.Label($"■ {cue.group}");
                }
                DrawCue(cue);
            }
            GUILayout.EndScrollView();

            GUILayout.EndArea();
        }

        void DrawHeader()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"사운드 리모컨 — Cue {cues.Count}개");
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("새로고침", GUILayout.Width(70f))) LoadCues();
            if (GUILayout.Button("전부 정지", GUILayout.Width(70f)))
            {
                repeatCue = null;
                burstCue = null;
                SoundPlayer.StopAll();
                BgmPlayer.Stop(0.3f);
            }
            if (GUILayout.Button("닫기", GUILayout.Width(50f))) SetOpen(false);
            GUILayout.EndHorizontal();
        }

        void DrawOptions()
        {
            GUILayout.BeginHorizontal();
            bool newPause = GUILayout.Toggle(pauseWhileOpen, " 여는 동안 게임 멈춤");
            if (newPause != pauseWhileOpen)
            {
                pauseWhileOpen = newPause;
                if (pauseWhileOpen) GamePause.Push(this);
                else if (GamePause.IsPausedBy(this)) GamePause.Pop(this);
            }
            showTuning = GUILayout.Toggle(showTuning, " 볼륨·피치 조절");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"좌우 위치 {pan:+0.0;-0.0;0}", GUILayout.Width(95f));
            pan = GUILayout.HorizontalSlider(pan, -1f, 1f);
            if (GUILayout.Button("가운데", GUILayout.Width(55f))) pan = 0f;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"반복 간격 {repeatInterval:0.0}s", GUILayout.Width(95f));
            repeatInterval = Mathf.Round(GUILayout.HorizontalSlider(repeatInterval, 0.1f, 3f) * 10f) / 10f;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"연타 {burstCount}회 / {burstGap:0.00}s", GUILayout.Width(95f));
            burstCount = Mathf.RoundToInt(GUILayout.HorizontalSlider(burstCount, 2f, 20f));
            burstGap = Mathf.Round(GUILayout.HorizontalSlider(burstGap, 0f, 0.3f) * 100f) / 100f;
            GUILayout.EndHorizontal();
        }

        void DrawFilter()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(!groupFilter.HasValue, "전체", "Button")) groupFilter = null;
            foreach (SoundGroup g in System.Enum.GetValues(typeof(SoundGroup)))
            {
                bool on = groupFilter.HasValue && groupFilter.Value == g;
                if (GUILayout.Toggle(on, g.ToString(), "Button") && !on) groupFilter = g;
            }
            GUILayout.EndHorizontal();
        }

        void DrawCue(SoundCue cue)
        {
            GUILayout.BeginHorizontal();
            string label = cue.name.StartsWith("Sfx_") ? cue.name.Substring(4) : cue.name;
            if (!cue.HasClip) label += "  (클립 없음)";
            if (GUILayout.Button(label, GUILayout.ExpandWidth(true))) PlayCue(cue);

            bool repeating = repeatCue == cue;
            if (GUILayout.Toggle(repeating, "반복", "Button", GUILayout.Width(44f)) != repeating)
            {
                repeatCue = repeating ? null : cue;
                repeatTimer = 0f;
            }

            if (GUILayout.Button("연타", GUILayout.Width(44f)))
            {
                burstCue = cue;
                burstLeft = burstCount;
                burstTimer = 0f;
            }

#if UNITY_EDITOR
            if (GUILayout.Button("선택", GUILayout.Width(40f)))
            {
                Selection.activeObject = cue;
                EditorGUIUtility.PingObject(cue);
            }
#endif
            GUILayout.EndHorizontal();

            if (results.TryGetValue(cue, out string info)) GUILayout.Label("   " + info, smallLabel);

            if (showTuning) DrawTuning(cue);
        }

        void DrawTuning(SoundCue cue)
        {
            float volume = Slider("   볼륨", cue.volume, 0f, 1f);
            float pitchMin = Slider("   피치 최소", cue.pitchMin, 0.5f, 2f);
            float pitchMax = Slider("   피치 최대", cue.pitchMax, 0.5f, 2f);

            if (Mathf.Approximately(volume, cue.volume) && Mathf.Approximately(pitchMin, cue.pitchMin) && Mathf.Approximately(pitchMax, cue.pitchMax)) return;

#if UNITY_EDITOR
            Undo.RecordObject(cue, "Sound Remote Tune");
#endif
            cue.volume = volume;
            cue.pitchMin = pitchMin;
            cue.pitchMax = pitchMax;
#if UNITY_EDITOR
            EditorUtility.SetDirty(cue);
#endif
        }

        static float Slider(string label, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label} {value:0.00}", GUILayout.Width(120f));
            float v = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.EndHorizontal();
            return Mathf.Round(v * 100f) / 100f;
        }
    }
}
