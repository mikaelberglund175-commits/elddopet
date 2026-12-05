using System.Collections.Generic;
using UnityEngine;

namespace Elddopet
{
    /// <summary>
    /// Boots the whole game from code (no scene setup needed), owns the menu/intro/play/results flow and draws the HUD.
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game I;

        enum State { Menu, Intro, Playing, Results }
        State state = State.Menu;

        Level level;
        LevelInfo current;
        Ambience ambience;
        SpriteRenderer menuBg;

        struct PopupText { public Vector3 world; public string text; public Color col; public float t; }
        readonly List<PopupText> popups = new List<PopupText>();
        readonly List<Rect> uiRects = new List<Rect>();   // screen-space rects (GUI coords) hit this frame
        bool newRecord, hatEarned;
        LevelInfo confirm;   // the chef's challenge asks "are you sure?" first

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("Elddopet");
            DontDestroyOnLoad(go);
            go.AddComponent<Game>();
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.Portrait;
            Input.multiTouchEnabled = false;

            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            else if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            cam.orthographic = true;
            FitCamera(cam);
            cam.transform.position = new Vector3(0, 0, -10);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;

            gameObject.AddComponent<MicInput>();
            gameObject.AddComponent<MotionInput>();
            gameObject.AddComponent<Sfx>();
            ambience = gameObject.AddComponent<Ambience>();
            ShowMenu();
        }

        /// <summary>World is designed for 11.25 x 20 units; on tall phones we show more height instead of cutting the sides.</summary>
        static void FitCamera(Camera cam)
        {
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            cam.orthographicSize = Mathf.Max(10f, 11.25f / aspect / 2f);
        }

        // ------------------------------------------------------------------ flow
        /// <summary>Opens a level; the chef's challenge first warns if the other levels aren't cleared yet.</summary>
        void RequestLevel(LevelInfo li)
        {
            if (li.chef && !LevelInfo.OthersCleared())
            {
                if (state != State.Menu) ShowMenu();
                confirm = li;
                return;
            }
            LoadLevel(li);
        }

        void ShowMenu()
        {
            confirm = null;
            ClearLevel();
            state = State.Menu;
            if (menuBg == null)
            {
                menuBg = Res.Make("bg_4", transform, Vector3.zero, 0);
                var cam = Camera.main;
                float h = cam.orthographicSize * 2f, w = h * cam.aspect;
                menuBg.transform.localScale = Vector3.one * Mathf.Max(w / menuBg.sprite.bounds.size.x, h / menuBg.sprite.bounds.size.y);
            }
            menuBg.gameObject.SetActive(true);
            ambience.Setup(4);
        }

        void LoadLevel(LevelInfo li)
        {
            ClearLevel();
            if (menuBg != null) menuBg.gameObject.SetActive(false);
            current = li;
            var go = new GameObject("Level " + li.id);
            switch (li.id)
            {
                case 1: level = go.AddComponent<KorvLevel>(); break;
                case 2: level = go.AddComponent<BurgerLevel>(); break;
                case 3: level = go.AddComponent<CornLevel>(); break;
                case 4: level = go.AddComponent<CampfireLevel>(); break;
                case 5: level = go.AddComponent<SalmonLevel>(); break;
                case 6: level = go.AddComponent<SkewerLevel>(); break;
                default: level = go.AddComponent<ChefLevel>(); break;
            }
            level.Begin(li);
            ambience.Setup(li.id);
            state = State.Intro;
        }

        void StartPlaying()
        {
            MicInput.I.TouchBlow = false;
            MotionInput.I.Calibrate();
            level.Running = true;
            state = State.Playing;
            Sfx.Play("tick", 0.6f);
        }

        void ClearLevel()
        {
            MicInput.I.TouchBlow = false;
            popups.Clear();
            Sfx.StopAllLoops();
            ambience.Stop();
            if (level != null) Destroy(level.gameObject);
            level = null;
        }

        public void LevelFinished(Level l)
        {
            state = State.Results;
            Sfx.Play("fanfare", 0.7f);
            string bestKey = "best_" + l.info.id, starKey = "stars_" + l.info.id;
            newRecord = l.Score > PlayerPrefs.GetInt(bestKey, 0);
            if (newRecord) PlayerPrefs.SetInt(bestKey, l.Score);
            if (l.Stars > PlayerPrefs.GetInt(starKey, 0)) PlayerPrefs.SetInt(starKey, l.Stars);
            hatEarned = l.info.chef && l.Stars >= 3;
            if (hatEarned) PlayerPrefs.SetInt("chef_hat", 1);
            PlayerPrefs.Save();
        }

        public void Popup(Vector3 world, string text, Color col)
        {
            popups.Add(new PopupText { world = world, text = text, col = col, t = 0f });
        }

        void Update()
        {
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var p = popups[i];
                p.t += Time.deltaTime;
                p.world += Vector3.up * (1.5f * Time.deltaTime);
                if (p.t > 1.4f) popups.RemoveAt(i); else popups[i] = p;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (state == State.Menu && confirm != null) confirm = null;
                else if (state == State.Menu) Application.Quit();
                else ShowMenu();
            }
        }

        /// <summary>True if the screen position (Input coords, origin bottom-left) is over a HUD control.</summary>
        public bool IsOverUI(Vector2 screen)
        {
            var gui = new Vector2(screen.x, Screen.height - screen.y);
            foreach (var r in uiRects) if (r.Contains(gui)) return true;
            return false;
        }

        // ------------------------------------------------------------------ GUI
        float scale;
        float vw, vh;
        GUIStyle sTitle, sBig, sText, sSmall, sButton, sCard, sCenter, sPopup;
        Texture2D texWhite;

        void InitStyles()
        {
            if (sTitle != null) return;
            texWhite = Texture2D.whiteTexture;
            Color cream = new Color(1f, 0.95f, 0.85f);
            sTitle = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            sTitle.normal.textColor = new Color(1f, 0.72f, 0.3f);
            sBig = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            sBig.normal.textColor = cream;
            sText = new GUIStyle(GUI.skin.label) { fontSize = 23, wordWrap = true, alignment = TextAnchor.UpperLeft };
            sText.normal.textColor = cream;
            sCenter = new GUIStyle(sText) { alignment = TextAnchor.MiddleCenter };
            sSmall = new GUIStyle(sText) { fontSize = 18 };
            sButton = new GUIStyle(GUI.skin.button) { fontSize = 28, fontStyle = FontStyle.Bold };
            sButton.normal.textColor = Color.white;
            sButton.hover.textColor = Color.white;
            sCard = new GUIStyle(GUI.skin.button) { fontSize = 24, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(20, 20, 8, 8), wordWrap = true };
            sCard.normal.textColor = cream;
            sCard.hover.textColor = Color.white;
            sPopup = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        void Box(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, texWhite);
            GUI.color = old;
        }

        bool Button(Rect r, string text, GUIStyle style = null)
        {
            RegisterUI(r);
            return GUI.Button(r, text, style ?? sButton);
        }

        void RegisterUI(Rect r) { uiRects.Add(new Rect(r.x * scale, r.y * scale, r.width * scale, r.height * scale)); }

        void Shadow(Rect r, string text, GUIStyle st)
        {
            var c = st.normal.textColor;
            st.normal.textColor = new Color(0, 0, 0, 0.7f * c.a);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, st);
            st.normal.textColor = c;
            GUI.Label(r, text, st);
        }

        void OnGUI()
        {
            InitStyles();
            if (Event.current.type == EventType.Layout) uiRects.Clear();
            scale = Mathf.Min(Screen.width / 540f, Screen.height / 960f);
            vw = Screen.width / scale;
            vh = Screen.height / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            switch (state)
            {
                case State.Menu: DrawMenu(); break;
                case State.Intro: DrawHud(false); DrawIntro(); break;
                case State.Playing: DrawHud(true); break;
                case State.Results: DrawHud(false); DrawResults(); break;
            }
            DrawPopups();
        }

        void DrawMenu()
        {
            Box(new Rect(0, 0, vw, vh), new Color(0, 0, 0, 0.35f));
            bool hasHat = PlayerPrefs.GetInt("chef_hat", 0) == 1;
            Shadow(new Rect(0, 40, vw, 90), "ELDDOPET", sTitle);
            if (hasHat) GUI.DrawTexture(new Rect(vw / 2 + 120, 18, 64, 64), Res.Sprite("chef_hat").texture);
            Shadow(new Rect(0, 125, vw, 40), hasHat ? "Grillchef!" : "Grilla med andan", sCenter);

            bool many = LevelInfo.All.Length > 6;
            float w = Mathf.Min(480f, vw - 40f), x = (vw - w) / 2f, y = 180f, h = many ? 84f : 96f, gap = many ? 9f : 12f;
            GUI.enabled = confirm == null;
            foreach (var li in LevelInfo.All)
            {
                int stars = PlayerPrefs.GetInt("stars_" + li.id, 0);
                int best = PlayerPrefs.GetInt("best_" + li.id, 0);
                string label = $"{li.id}. {li.title}\n<size=17>{li.place} · {li.season}   Rekord {best}</size>";
                sCard.richText = true;
                var cardRect = new Rect(x, y, w, h);
                if (li.chef) Box(new Rect(x - 3, y - 3, w + 6, h + 6), new Color(1f, 0.75f, 0.2f, 0.85f));   // gold frame
                if (Button(cardRect, label, sCard)) { Sfx.Play("tick"); RequestLevel(li); }
                Stars(new Rect(cardRect.xMax - 120, cardRect.y + 12, 100, 30), stars);
                if (li.chef)
                {
                    var old = GUI.color;
                    GUI.color = hasHat ? Color.white : new Color(0.35f, 0.3f, 0.28f, 0.9f);
                    GUI.DrawTexture(new Rect(cardRect.xMax - 160, cardRect.y + 8, 36, 36), Res.Sprite("chef_hat").texture);
                    GUI.color = old;
                }
                y += h + gap;
            }
            GUI.enabled = true;

            string mic = MicInput.I.PermissionDenied ? "Mikrofonen är nekad: använd Blås-knappen."
                : MicInput.I.HasMic ? "Blås: " + new string('|', Mathf.RoundToInt(MicInput.I.Blow * 20)) : "Ingen mikrofon hittad: använd Blås-knappen.";
            GUI.Label(new Rect(x, y + 6, w, 30), mic, sSmall);
            GUI.Label(new Rect(x, vh - 40, w, 30), "Gublijare Production · inga reklamer", sSmall);

            if (confirm != null) DrawConfirm();
        }

        void DrawConfirm()
        {
            Box(new Rect(0, 0, vw, vh), new Color(0, 0, 0, 0.6f));
            float w = Mathf.Min(460f, vw - 40f), x = (vw - w) / 2f, y = vh * 0.3f;
            Box(new Rect(x, y, w, 330), new Color(0.12f, 0.08f, 0.05f, 0.96f));
            Box(new Rect(x, y, w, 4), new Color(1f, 0.75f, 0.2f));
            GUI.DrawTexture(new Rect(vw / 2 - 32, y + 14, 64, 64), Res.Sprite("chef_hat").texture);
            Shadow(new Rect(x, y + 80, w, 44), confirm.title, sBig);
            Para(x + 24, y + 128, w - 48, "Det här är grillchefens utmaning. Du bör klara de andra banorna först.\n\n<b>Är du säker?</b>");
            float bw = (w - 60) / 2f;
            if (Button(new Rect(x + 20, y + 250, bw, 64), "Ja")) { var li = confirm; confirm = null; Sfx.Play("tick"); LoadLevel(li); }
            if (Button(new Rect(x + 40 + bw, y + 250, bw, 64), "Nej")) { confirm = null; Sfx.Play("tick"); }
        }

        void DrawIntro()
        {
            var li = current;
            float w = Mathf.Min(500f, vw - 30f), x = (vw - w) / 2f;
            float y = vh * 0.18f;
            Box(new Rect(x, y, w, 590), new Color(0.08f, 0.06f, 0.05f, 0.88f));
            Shadow(new Rect(x, y + 14, w, 50), li.title, sBig);
            GUI.Label(new Rect(x, y + 64, w, 30), $"{li.place} · {li.season}", sCenter);
            float ty = y + 110;
            ty = Para(x + 24, ty, w - 48, li.goal);
            ty = Para(x + 24, ty + 8, w - 48, "<b>Blås:</b> " + li.blowHint);
            ty = Para(x + 24, ty + 8, w - 48, "<b>Telefonen:</b> " + li.motionHint);
            ty = Para(x + 24, ty + 8, w - 48, "<b>Tryck:</b> " + li.tapHint);
            Para(x + 24, ty + 8, w - 48, "<size=18>Pricken ovanför maten: orange = vänd, grön = klar, röd = bränns.</size>");
            if (Button(new Rect(x + 40, y + 500, w - 80, 70), "Tänd grillen!")) StartPlaying();
        }

        float Para(float x, float y, float w, string text)
        {
            sText.richText = true;
            float h = sText.CalcHeight(new GUIContent(text), w);
            GUI.Label(new Rect(x, y, w, h), text, sText);
            return y + h;
        }

        void DrawHud(bool live)
        {
            if (level == null) return;
            // top bar
            Box(new Rect(0, 0, vw, 70), new Color(0, 0, 0, 0.45f));
            sText.richText = false;
            GUI.Label(new Rect(16, 4, vw * 0.4f, 30), current.title, sSmall);
            int secs = Mathf.CeilToInt(level.TimeLeft);
            var timeStyle = new GUIStyle(sBig) { alignment = TextAnchor.MiddleCenter };
            if (secs <= 10 && live) timeStyle.normal.textColor = ((int)(Time.time * 4) & 1) == 0 ? new Color(1f, 0.4f, 0.3f) : Color.white;
            GUI.Label(new Rect(vw / 2 - 60, 10, 120, 50), $"{secs / 60}:{secs % 60:00}", timeStyle);
            var right = new GUIStyle(sBig) { alignment = TextAnchor.MiddleRight, fontSize = 30 };
            GUI.Label(new Rect(vw - 220, 10, 204, 50), level.Score.ToString(), right);
            if (Button(new Rect(16, 36, 90, 30), "Meny", new GUIStyle(sButton) { fontSize = 16 })) { ShowMenu(); return; }

            // meters on the right edge: blow and heat
            float mx = vw - 44, my = 110, mh = 320;
            Meter(new Rect(mx, my, 26, mh), MicInput.I.Blow, new Color(0.6f, 0.85f, 1f), -1f);
            GUI.Label(new Rect(mx - 20, my + mh + 4, 66, 24), "Blås", new GUIStyle(sSmall) { alignment = TextAnchor.UpperCenter });
            Meter(new Rect(mx - 40, my, 26, mh), level.Heat, Color.Lerp(new Color(1f, 0.55f, 0.1f), new Color(1f, 0.2f, 0.1f), level.Flare), level.FlareLine);
            GUI.Label(new Rect(mx - 60, my + mh + 4, 66, 24), "Värme", new GUIStyle(sSmall) { alignment = TextAnchor.UpperCenter });

            string warn = level.Warning;
            if (live && !string.IsNullOrEmpty(warn))
            {
                var ws = new GUIStyle(sBig);
                ws.normal.textColor = ((int)(Time.time * 5) & 1) == 0 ? new Color(1f, 0.35f, 0.25f) : new Color(1f, 0.85f, 0.4f);
                Shadow(new Rect(0, 80, vw, 50), warn, ws);
            }

            if (!live) return;
            // fallback buttons: hold to blow (no mic), flip / turn (no gyro)
            float by = vh - 110;
            bool needBlowButton = !MicInput.I.HasMic || MicInput.I.PermissionDenied || Application.isEditor;
            if (needBlowButton)
            {
                var r = new Rect(16, by, 140, 90);
                RegisterUI(r);
                Box(r, new Color(0.3f, 0.5f, 0.8f, MicInput.I.TouchBlow ? 0.9f : 0.6f));
                GUI.Label(r, "Håll: Blås", sCenter);
                MicInput.I.TouchBlow = HeldInside(r);
            }
            if (!MotionInput.I.HasGyro || Application.isEditor)
            {
                if (current.id == 2 || current.id == 5 || current.id == 7)
                {
                    if (Button(new Rect(vw - 156, by, 140, 90), "Flippa")) MotionInput.I.TriggerFlick();
                }
                if (current.id == 3 || current.id == 6)
                {
                    if (Button(new Rect(vw - 156, by, 140, 90), "Vrid")) MotionInput.I.AddTwist(55f);
                }
            }
        }

        bool HeldInside(Rect virtualRect)
        {
            var r = new Rect(virtualRect.x * scale, virtualRect.y * scale, virtualRect.width * scale, virtualRect.height * scale);
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled && r.Contains(new Vector2(t.position.x, Screen.height - t.position.y))) return true;
            }
            if (Input.GetMouseButton(0) && Input.touchCount == 0)
            {
                var m = Input.mousePosition;
                if (r.Contains(new Vector2(m.x, Screen.height - m.y))) return true;
            }
            return false;
        }

        void Stars(Rect r, int n)
        {
            float s = Mathf.Min(r.height, r.width / 3f);
            for (int i = 0; i < 3; i++)
            {
                var tex = Res.Sprite(i < n ? "star_on" : "star_off").texture;
                GUI.DrawTexture(new Rect(r.x + i * s * 1.05f, r.y, s, s), tex);
            }
        }

        void Meter(Rect r, float v, Color fill, float line)
        {
            Box(r, new Color(0, 0, 0, 0.55f));
            float h = (r.height - 6) * Mathf.Clamp01(v);
            Box(new Rect(r.x + 3, r.yMax - 3 - h, r.width - 6, h), fill);
            if (line > 0f)
            {
                float ly = r.yMax - 3 - (r.height - 6) * line;
                Box(new Rect(r.x - 4, ly - 1.5f, r.width + 8, 3), new Color(1f, 0.15f, 0.1f));
            }
        }

        void DrawResults()
        {
            float w = Mathf.Min(480f, vw - 30f), x = (vw - w) / 2f, y = vh * 0.22f;
            Box(new Rect(x, y, w, 470), new Color(0.08f, 0.06f, 0.05f, 0.9f));
            Shadow(new Rect(x, y + 16, w, 50), hatEarned ? "Du är Grillchef!" : "Tiden är ute!", sBig);
            if (hatEarned)
            {
                float bob = Mathf.Sin(Time.time * 3f) * 6f;
                GUI.DrawTexture(new Rect(x + w / 2 - 48, y - 100 + bob, 96, 96), Res.Sprite("chef_hat").texture);
            }
            Stars(new Rect(x + w / 2 - 135, y + 72, 270, 84), level.Stars);
            Shadow(new Rect(x, y + 160, w, 50), level.Score + " poäng" + (newRecord ? "  · Nytt rekord!" : ""), sBig);
            GUI.Label(new Rect(x, y + 215, w, 30), $"Serverat {level.Served} · Perfekta {level.Perfects} · Misslyckade {level.Fails}", sCenter);
            GUI.Label(new Rect(x, y + 250, w, 30), $"1 stjärna {current.star1} · 2 stjärnor {current.star2} · 3 stjärnor {current.star3}", new GUIStyle(sCenter) { fontSize = 18 });

            float bw = (w - 60) / 2f;
            if (Button(new Rect(x + 20, y + 300, bw, 64), "Igen")) LoadLevel(current);
            if (Button(new Rect(x + 40 + bw, y + 300, bw, 64), "Meny")) ShowMenu();
            if (current.id < LevelInfo.All.Length && Button(new Rect(x + 20, y + 380, w - 40, 64), "Nästa bana"))
                RequestLevel(LevelInfo.All[current.id]);
        }

        void DrawPopups()
        {
            var cam = Camera.main;
            foreach (var p in popups)
            {
                Vector3 sp = cam.WorldToScreenPoint(p.world);
                float gx = sp.x / scale, gy = (Screen.height - sp.y) / scale;
                var c = p.col;
                c.a = Mathf.Clamp01(1.6f - p.t * 1.1f);
                sPopup.normal.textColor = c;
                float s = 1f + Mathf.Max(0f, 0.25f - p.t) * 1.5f;
                var old = GUI.matrix;
                GUIUtility.ScaleAroundPivot(new Vector2(s, s), new Vector2(gx * scale, gy * scale));
                Shadow(new Rect(gx - 160, gy - 20, 320, 40), p.text, sPopup);
                GUI.matrix = old;
            }
        }
    }
}
