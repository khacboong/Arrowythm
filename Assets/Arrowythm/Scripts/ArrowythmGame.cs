// The one component in the scene. It passes keys and time to the game and puts its picture on screen.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Arrowythm
{
    public class ArrowythmGame : MonoBehaviour
    {
        static readonly (UnityEngine.InputSystem.Key from, Key to)[] KEYS =
        {
            (UnityEngine.InputSystem.Key.UpArrow, Key.Up), (UnityEngine.InputSystem.Key.W, Key.W), (UnityEngine.InputSystem.Key.DownArrow, Key.Down),
            (UnityEngine.InputSystem.Key.S, Key.S), (UnityEngine.InputSystem.Key.LeftArrow, Key.Left), (UnityEngine.InputSystem.Key.A, Key.A),
            (UnityEngine.InputSystem.Key.RightArrow, Key.Right), (UnityEngine.InputSystem.Key.D, Key.D), (UnityEngine.InputSystem.Key.Z, Key.Z),
            (UnityEngine.InputSystem.Key.Enter, Key.Enter), (UnityEngine.InputSystem.Key.Space, Key.Space), (UnityEngine.InputSystem.Key.X, Key.X),
            (UnityEngine.InputSystem.Key.Escape, Key.Esc), (UnityEngine.InputSystem.Key.F, Key.F), (UnityEngine.InputSystem.Key.Tab, Key.Tab),
            (UnityEngine.InputSystem.Key.M, Key.M), (UnityEngine.InputSystem.Key.I, Key.I), (UnityEngine.InputSystem.Key.N, Key.N),
            (UnityEngine.InputSystem.Key.Backspace, Key.Erase),
        };

        /// <summary>The game that is running, for tests and other scripts.</summary>
        public Game Current { get; set; }
        public UnitySound Audio => sound;

        UnitySound sound;
        readonly PadInput pads = new PadInput();
        Texture2D picture;

        void Start()
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 120;
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            sound = new UnitySound(this);
            string support = Path.Combine(home, "Library", "Application Support");
            // the first time, progress comes over from when the game was called Strontythm, or from the Python version
            Current = new Game(sound, Path.Combine(Application.persistentDataPath, "save.json"),
                Path.Combine(support, Application.companyName, "Strontythm", "save.json"),
                Path.Combine(support, "Arrowythm", "save.json"), Path.Combine(support, "Strontythm", "save.json"))
            {
                onQuit = Quit,
                onOpen = Application.OpenURL,
                onCopy = words => GUIUtility.systemCopyBuffer = words,
                onFullscreen = () => Screen.fullScreen = !Screen.fullScreen,
            };
            BuildScreen();
            typist = Keyboard.current;
            if (typist != null) typist.onTextInput += Current.TypeChar;
        }

        Keyboard typist;

        void BuildScreen()
        {
            picture = new Texture2D(Px.W, Px.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var canvas = new GameObject("Screen", typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Layer("Border", canvas.transform).color = Color.black;
            var image = Layer("Picture", canvas.transform);
            image.texture = picture;
            image.uvRect = new Rect(0, 1, 1, -1);        // the game counts rows from the top, Unity from the bottom
            var fit = image.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = Px.W / (float)Px.H;
        }

        static RawImage Layer(string name, Transform parent)
        {
            var image = new GameObject(name, typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(parent, false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            image.raycastTarget = false;
            return image;
        }

        void Update()
        {
            var board = Keyboard.current;
            if (board != null)
                foreach (var (from, to) in KEYS)
                {
                    var key = board[from];
                    if (key.wasReleasedThisFrame && key.isPressed) Current.KeyUp(to);
                    if (key.wasPressedThisFrame) { Current.pad = null; Current.KeyDown(to); }
                    // letting go is missed when another window takes the keys, and a key stuck down would shut the mouse out
                    if (key.isPressed) down.Add(from); else if (down.Remove(from)) Current.KeyUp(to);
                }
            pads.Read(Current);
            ReadMouse();
            sound.Tick();
            Current.Update(Math.Min(0.05, Time.unscaledDeltaTime));
            Current.Draw();
            picture.SetPixelData(Current.screen.px, 0);
            picture.Apply(false);
        }

        readonly HashSet<UnityEngine.InputSystem.Key> down = new HashSet<UnityEngine.InputSystem.Key>();
        CursorLockMode asked;
        float askNext;
        int settle;                                      // locking the cursor moves it, so the first frames do not count

        /// <summary>It is hidden in a match only. While arrows fly it is also held in the middle, so it can
        /// turn for ever without reaching an edge.</summary>
        void ReadMouse()
        {
            bool turning = Current.Turning && Application.isFocused;
            Cursor.visible = !Current.HideMouse || !Application.isFocused;
            var want = turning ? CursorLockMode.Locked : CursorLockMode.None;
            var mouse = Mouse.current;
            if (mouse == null) { Cursor.lockState = want; return; }
            // Holding the cursor can be refused, for one after Esc in the editor. Keep asking now and then, but
            // never throw the mouse's movement away while waiting: that left the shield dead for the whole turn.
            if (want != asked) { Cursor.lockState = asked = want; settle = 2; askNext = Time.unscaledTime + 0.5f; }
            else if (Cursor.lockState != want && (Time.unscaledTime > askNext || mouse.leftButton.wasPressedThisFrame)) { Cursor.lockState = want; settle = Mathf.Max(settle, 1); askNext = Time.unscaledTime + 0.5f; }
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0 && Time.unscaledTime > wheelNext) { Current.Wheel(wheel > 0 ? -1 : 1); wheelNext = Time.unscaledTime + 0.04f; }
            var move = mouse.delta.ReadValue();
            if (!turning)
            {
                // the picture is fitted into the window with black bars around it
                var at = mouse.position.ReadValue();
                float k = Mathf.Min(Screen.width / (float)Px.W, Screen.height / (float)Px.H);
                double x = (at.x - (Screen.width - Px.W * k) / 2) / k, y = (Screen.height - at.y - (Screen.height - Px.H * k) / 2) / k;
                if (move != Vector2.zero && !Current.HideMouse) Current.PointAt(x, y);
                if (mouse.leftButton.wasPressedThisFrame) Current.Click(x, y);
                if (mouse.rightButton.wasPressedThisFrame) Current.RightClick(x, y);
            }
            if (!mouse.leftButton.isPressed) Current.LetGo();
            if (!turning || settle-- > 0) return;
            settle = 0;
            if (move != Vector2.zero) Current.MouseMove(move.x, -move.y);
        }
        float wheelNext;

        void OnApplicationFocus(bool focused) { if (!focused) Current?.LostFocus(); }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnDestroy()
        {
            if (typist != null && Current != null) typist.onTextInput -= Current.TypeChar;
            Current?.net.Close();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (picture != null) Destroy(picture);
        }
    }
}
