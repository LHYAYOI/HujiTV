using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YasudaHaruto.BookValidation.Editor
{
    [InitializeOnLoad]
    public static class RuneSpellValidation
    {
        private const string Running = "Yasuda.RuneSpellValidation";
        private const string Report = "Temp/RuneSpellValidation/runtime-result.txt";
        private static int s_step, s_spread, s_castCount, s_traceRenderCount;
        private static double s_next, s_deadline;
        private static BookGameController s_game;
        private static RuneTraceController s_controller;
        private static RunePageView s_view;
        private static RuneSpellEffect s_effect;
        private static RuneCastOverlay s_overlay;
        private static RuneData s_rune;
        private static RuneSpellSettings s_settings;
        private static Vector2 s_home, s_pointer;
        private static MAGIC_CAST_DIRECTION s_lastDirection;


        static RuneSpellValidation()
        {
            const string request = "Temp/RuneSpellValidation/runtime-request";
            if (File.Exists(request))
                EditorApplication.delayCall += () =>
            {
                File.Delete(request);
                Run();
            };
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Running, false))
                    return;
                if (state == PlayModeStateChange.EnteredPlayMode)
                {
                    s_step = s_castCount = 0;
                    s_game = null;
                    s_next = EditorApplication.timeSinceStartup + 2;
                    s_deadline = EditorApplication.timeSinceStartup + 90;
                    EditorApplication.update += Tick;
                }
                else if (state == PlayModeStateChange.EnteredEditMode)
                {
                    EditorApplication.update -= Tick;
                    SessionState.SetBool(Running, false);
                    s_game = null;
                    s_view = null;
                    s_effect = null;
                    s_overlay = null;
                }
            };
        }


        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode first.");
            Directory.CreateDirectory("Temp/RuneSpellValidation");
            File.WriteAllText(Report, "Current scene; input handlers exercised with synthetic pointer events.\n");
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }


        private static object Get(object target, string name) => target.GetType()
            .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);

        private static void Require(bool value, string message)
        {
            if (!value)
                throw new InvalidOperationException(message);
            File.AppendAllText(Report, "PASS: " + message + "\n");
        }

        private static void Capture(string name) => ScreenCapture.CaptureScreenshot("Temp/RuneSpellValidation/" + name + ".png");

        private static void OnCast(MAGIC_CAST_DIRECTION direction)
        {
            s_castCount++;
            s_lastDirection = direction;
        }


        private static void CheckPalette()
        {
            var texture = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            var colors = new Color[64];
            for (int i = 0; i < colors.Length; i++)
                colors[i] = i < 32 ? Color.white : new Color(0.05f, 0.4f, 1f, 1f);
            texture.SetPixels(colors);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 8, 8), Vector2.one * 0.5f);
            var go = new GameObject("Rune Palette Test", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            try
            {
                var image = go.GetComponent<Image>();
                image.sprite = sprite;
                Color color = RuneSpellPalette.Sample(image, Color.magenta);
                Require(color.b > 0.8f && color.r < 0.2f && color.g > 0.2f,
                    "Color is sampled from non-readable rune pixels while ignoring white paper");
            }
            finally { UnityEngine.Object.Destroy(go); UnityEngine.Object.Destroy(sprite); UnityEngine.Object.Destroy(texture); }
        }


        private static void Complete(MAGIC_AIM_TYPE type = MAGIC_AIM_TYPE.THREE_DIRECTIONS)
        {
            s_controller.BeginTrace(s_rune, type);
            foreach (var stroke in s_rune.TraceData.Strokes)
            {
                s_controller.BeginStroke(stroke.Points[0]);
                for (int i = 1; i < stroke.Points.Count; i++)
                    s_controller.AddPoint(stroke.Points[i]);
                if (s_controller.State == RUNE_TRACE_STATE.WAITING_RELEASE)
                    s_controller.EndStroke();
            }
            Require(s_controller.State == RUNE_TRACE_STATE.WAITING_CAST_RELEASE, "Completed trace waits for original finger release");
            s_effect = s_view.SpellEffect;
            Require(s_effect != null && s_effect.IsVisible && !s_effect.IsReady, "Completed player strokes begin moving to the cast origin");
            s_effect.enabled = false; // Deterministic phase advancement, actual uGUI rendering remains active.
        }


        private static PointerEventData Pointer(Vector2 point) => new PointerEventData(EventSystem.current)
        {
            pointerId = 17,
            button = PointerEventData.InputButton.Left,
            position = point
        };


        private static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < s_next)
                return;
            try
            {
                if (EditorApplication.timeSinceStartup > s_deadline)
                    throw new TimeoutException("Rune spell validation timed out.");
                if (s_game != null && !s_game.BookView.IsReady)
                    return;
                s_next = EditorApplication.timeSinceStartup + 0.35;
                switch (s_step++)
                {
                    case 0:
                        CheckPalette();
                        s_game = UnityEngine.Object.FindFirstObjectByType<BookGameController>();
                        Require(s_game != null && s_game.IsInitialized, "Book initialized");
                        s_spread = -1;
                        for (int i = 0; i < s_game.Pages.Count; i++)
                        {
                            var page = s_game.Pages[i].Data;
                            if (page.Interaction != null && page.Interaction.RuneData != null && page.Action != null &&
                                page.Action.MagicData != null && page.Action.MagicData.AimType == MAGIC_AIM_TYPE.THREE_DIRECTIONS)
                            {
                                if (s_spread < 0 || page.Action.MagicData.MagicType != MAGIC_TYPE.NONE)
                                {
                                    s_spread = i + 1;
                                    s_rune = page.Interaction.RuneData;
                                }
                                if (page.Action.MagicData.MagicType != MAGIC_TYPE.NONE)
                                    break;
                            }
                        }
                        Require(s_spread > 0, "Found a directional rune in the current inventory");
                        var bootstrap = UnityEngine.Object.FindFirstObjectByType<BookGameBootstrap>();
                        s_controller = (RuneTraceController)Get(bootstrap, "m_runeTraceController");
                        s_view = (RunePageView)Get(bootstrap, "m_runeTraceView");
                        var input = (BookGameDragInput)Get(bootstrap, "m_gameDragInput");
                        s_settings = (RuneSpellSettings)Get(input, "m_spellSettings");
                        UnityEngine.Object.FindFirstObjectByType<BookObstacleController>().SetConnected(true);
                        s_controller.CastConfirmed += OnCast;
                        Require(s_game.BookView.OpenBook(s_spread), "Open directional spread");
                        break;
                    case 1:
                        s_controller.BeginTrace(s_rune);
                        s_next = EditorApplication.timeSinceStartup + 2;
                        break;
                    case 2:
                        s_traceRenderCount = s_game.BookView.FlipView.RenderCount;
                        var captured = (RuneLineGraphic)Get(s_view, "m_playerGraphic");
                        int dirties = 0;
                        UnityEngine.Events.UnityAction dirty = () => dirties++;
                        captured.RegisterDirtyVerticesCallback(dirty);
                        for (int sample = 0; sample < 20; sample++)
                        {
                            s_view.SetTraceDeviation(sample / 20f);
                            s_view.UpdateCurrentStroke(new[] { new Vector2(0.2f, 0.2f),
                                new Vector2(0.3f + sample * 0.01f, 0.7f) });
                        }
                        captured.UnregisterDirtyVerticesCallback(dirty);
                        Require(dirties == 0, "Tracing and deviation color never dirty the captured player graphic");
                        var separate = (RuneLineGraphic)Get(s_view, "m_traceGraphic");
                        Require(separate != null && !separate.raycastTarget &&
                            separate.GetComponentInParent<Canvas>().renderMode == RenderMode.ScreenSpaceOverlay,
                            "Handwriting uses an independent non-interactive screen Canvas");
                        using (var mesh = new VertexHelper())
                        {
                            var populate = typeof(RuneLineGraphic).GetMethod("OnPopulateMesh",
                                BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                            populate.Invoke(captured, new object[] { mesh });
                            Require(mesh.currentVertCount == 0, "Captured page contains no handwritten geometry");
                            populate.Invoke(separate, new object[] { mesh });
                            Require(mesh.currentVertCount > 0, "Separate Canvas contains visible handwritten geometry");
                        }
                        Capture("00-trace-overlay");
                        s_next = EditorApplication.timeSinceStartup + 1;
                        break;
                    case 3:
                        Require(s_game.BookView.FlipView.RenderCount == s_traceRenderCount,
                            "Tracing does not increase book RenderCount across rendered frames");
                        s_view.ConfigureTraceOverlay(() => false);
                        s_view.SendMessage("LateUpdate");
                        Require(!((Canvas)Get(s_view, "m_traceCanvas")).enabled,
                            "Unavailable or turning book hides the screen line");
                        s_view.ConfigureTraceOverlay(() => s_game.BookView.IsReady && !s_game.BookView.IsClosed);
                        s_view.PlayFailure(default);
                        Require(!(bool)Get(s_view, "m_hasTrace"), "Failure clears the separate trace");
                        s_view.UpdateCurrentStroke(new[] { Vector2.zero, Vector2.one });
                        s_controller.Cancel();
                        Require(!(bool)Get(s_view, "m_hasTrace"), "Cancel/page exit clears the separate trace");
                        break;
                    case 4:
                        Complete();
                        Require(!(bool)Get(s_view, "m_hasTrace"), "Completion clears separate trace before cast presentation");
                        Require(s_effect.GetComponentInChildren<RuneLineGraphic>().enabled, "Moving rune uses the handwritten stroke geometry");
                        var player = (RuneLineGraphic)Get(s_view, "m_playerGraphic");
                        using (var mesh = new VertexHelper())
                        {
                            typeof(RuneLineGraphic).GetMethod("OnPopulateMesh", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                                .Invoke(player, new object[] { mesh });
                            Require(mesh.currentVertCount == 0, "Original drawing is cleared after copying the line");
                        }
                        Require(s_game.GetCurrentRuneImage() != null, "Printed colored rune remains intact");
                        Capture("01-dissolve");
                        break;
                    case 5:
                        s_controller.EndStroke();
                        Require(!s_controller.TryBeginCast(), "Cannot aim before the rune arrives");
                        Vector2 gatherStart = s_effect.Center;
                        s_effect.Advance(s_settings.FloatDuration * 0.8f);
                        var trace = s_effect.GetComponentInChildren<RuneLineGraphic>();
                        Require(trace.enabled && trace.rectTransform.localScale.x < 1f &&
                            s_effect.Center != gatherStart, "Handwritten line moves and shrinks as a single shape");
                        Capture("02-float");
                        break;
                    case 6:
                        s_effect.Advance(s_settings.FloatDuration + s_settings.GatherDuration);
                        Require(s_effect.IsReady && s_view.IsCastReady, "Gather finishes and unlocks aiming");
                        Require(s_effect.GetComponentInChildren<RuneLineGraphic>().enabled &&
                            s_effect.GetComponentInChildren<RawImage>() == null,
                            "Ready state keeps the handwritten rune until it is grabbed");
                        s_overlay = UnityEngine.Object.FindFirstObjectByType<RuneCastOverlay>();
                        Require(s_overlay != null, "Spotlight and input overlay active");

                        s_home = s_effect.Center;
                        Capture("03-ready");
                        break;
                    case 7:
                        var surface = s_overlay.GetComponentInChildren<RuneCastGuideGraphic>();
                        Require(surface && surface.color.a > 0.5f && surface.raycastTarget &&
                            surface.material.IsKeywordEnabled("RUNE_VIGNETTE") &&
                            s_overlay.GetComponentsInChildren<Image>().Length == 0,
                            "Aim dims the background without direction arrows");
                        var book = UnityEngine.Object.FindFirstObjectByType<BookGameDragInput>().GetBookScreenRect().Value;
                        float aim = -1f;
                        int aimUpdates = 0;
                        void OnAim(float value) { aim = value; aimUpdates++; }
                        s_controller.AimPositionChanged += OnAim;
                        s_pointer = new Vector2(book.xMin + book.width * .25f, s_home.y);
                        try
                        {
                            s_overlay.OnPointerDown(Pointer(s_home));
                            s_effect.Advance(.09f);
                            var bullet = s_effect.GetComponentInChildren<RawImage>();
                            Require(bullet != null && bullet.color.a > 0f && bullet.color.a < 1f &&
                                Vector2.Distance(s_effect.Center, s_home) < .1f,
                                "Touch alone begins the spell transition at the rune position");
                            s_effect.Advance(.09f);
                            Require(Mathf.Approximately(bullet.color.a, 1f) &&
                                !s_effect.GetComponentInChildren<RuneLineGraphic>().enabled,
                                "Holding still completes the transition before release");
                            s_overlay.OnDrag(Pointer(s_pointer + Vector2.up * book.height * .2f));
                            s_effect.Advance(.2f);
                            Require(Vector2.Distance(s_effect.Center, s_pointer + Vector2.up * book.height * .2f) < .1f &&
                                bullet.isActiveAndEnabled, "Spell follows upward and horizontal drag");
                            int updatesBeforeVerticalDrag = aimUpdates;
                            s_pointer -= Vector2.up * book.height * .2f;
                            s_overlay.OnDrag(Pointer(s_pointer));
                            s_effect.Advance(.2f);
                            Require(Vector2.Distance(s_effect.Center, s_pointer) < .1f &&
                                Mathf.Approximately(aim, .25f) && aimUpdates == updatesBeforeVerticalDrag,
                                "Spell follows downward drag while transmitted X aim stays at .25");
                        }
                        finally { s_controller.AimPositionChanged -= OnAim; }
                        break;
                    case 8:
                        Capture("04-aim");
                        break;
                    case 9:
                        s_overlay.OnPointerUp(Pointer(s_pointer));
                        Require(s_effect.IsFlying && s_castCount == 1 && s_lastDirection == MAGIC_CAST_DIRECTION.LEFT &&
                            Vector2.Distance((Vector2)Get(s_effect, "m_launchStart"), s_pointer) < .1f,
                            "Release fires once in the X direction from the dragged rune");
                        Require(!s_overlay.gameObject.activeSelf, "Input surface closes on release");
                        Capture("05-flight");
                        break;
                    case 10:
                        s_effect.Advance(s_settings.FlightDuration);
                        Require(!s_effect.IsVisible, "Flight clears the visual at the end");
                        Complete();
                        s_controller.EndStroke();
                        s_effect.Advance(s_settings.FloatDuration + s_settings.GatherDuration + 0.01f);
                        s_overlay.gameObject.SetActive(true);
                        s_overlay.OnPointerDown(Pointer(s_overlay.Center));
                        s_overlay.OnDrag(Pointer(s_overlay.Center + Vector2.up * Screen.height * 0.3f));
                        s_effect.Advance(.2f);
                        typeof(RuneCastOverlay).GetMethod("OnApplicationFocus", BindingFlags.Instance | BindingFlags.NonPublic)
                            .Invoke(s_overlay, new object[] { false });
                        Require(s_controller.State == RUNE_TRACE_STATE.WAITING_CAST_START && s_effect.IsReady,
                            "Lost focus cancels the held gesture without firing");
                        Require(s_effect.GetComponentInChildren<RuneLineGraphic>().enabled &&
                            s_effect.GetComponentInChildren<RawImage>() == null,
                            "Cancel restores the handwritten rune and hides the spell");
                        s_controller.SetInputAvailable(false);
                        Require(!s_effect.IsVisible && s_controller.State == RUNE_TRACE_STATE.WAITING_STROKE,
                            "Connection or fourth-slot input block clears pending spell");
                        s_controller.SetInputAvailable(true);
                        s_controller.BeginTrace(s_rune);
                        var firstPoint = s_rune.TraceData.Strokes[0].Points[0];
                        s_controller.BeginStroke(firstPoint);
                        s_controller.AddPoint(firstPoint + new Vector2(2f, 2f));
                        Require(s_controller.State == RUNE_TRACE_STATE.FAILED_WAITING_RELEASE,
                            "Invalid stroke fails before the original finger is lifted");
                        using (var failedMesh = new VertexHelper())
                        {
                            var drawing = (RuneLineGraphic)Get(s_view, "m_playerGraphic");
                            typeof(RuneLineGraphic).GetMethod("OnPopulateMesh", BindingFlags.NonPublic |
                                BindingFlags.Instance | BindingFlags.DeclaredOnly).Invoke(drawing, new object[] { failedMesh });
                            Require(failedMesh.currentVertCount == 0, "Failed handwriting is cleared while the pointer is still held");
                        }
                        Capture("06-failed-while-held");
                        break;
                    case 11:
                        s_controller.EndStroke();
                        Complete(MAGIC_AIM_TYPE.NONE);
                        Require(s_controller.State == RUNE_TRACE_STATE.WAITING_CAST_RELEASE,
                            "Spells without aiming wait instead of casting immediately");
                        s_controller.EndStroke();
                        s_effect.Advance(s_settings.FloatDuration + s_settings.GatherDuration + 0.01f);
                        s_overlay.gameObject.SetActive(true);
                        s_overlay.OnPointerDown(Pointer(s_overlay.Center));
                        int before = s_castCount;
                        s_overlay.OnPointerUp(Pointer(s_overlay.Center));
                        s_overlay.OnPointerUp(Pointer(s_overlay.Center));
                        Require(s_castCount == before + 1 && s_lastDirection == MAGIC_CAST_DIRECTION.NONE,
                            "Touch and release a non-directional rune exactly once");
                        CheckInstantCast();
                        File.AppendAllText(Report, "RuneSpell COMPLETE\n");
                        Finish();
                        break;
                }
            }
            catch (Exception exception)
            {
                File.AppendAllText(Report, "FAIL: " + exception + "\n");
                Debug.LogException(exception);
                Finish();
            }
        }


        private static void CheckInstantCast()
        {
            var magic = ScriptableObject.CreateInstance<MagicData>();
            try
            {
                var serialized = new SerializedObject(magic);
                serialized.FindProperty("m_castType").intValue = (int)MAGIC_CAST_TYPE.INSTANT;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Require(magic.CastType == MAGIC_CAST_TYPE.INSTANT, "MagicData exposes the configured cast type");
                s_effect.Play(s_rune.TraceData.Strokes, new Rect(0f, 0f, 100f, 100f),
                    () => new Rect(0f, 0f, Screen.width, Screen.height), () => new Vector2(0.5f, 0.39f),
                    s_settings, Color.white, 2f, 45f, magic);
                s_effect.Advance(s_settings.FloatDuration + s_settings.GatherDuration + 0.01f);
                Vector2 home = s_effect.Center;
                s_effect.SetDrag(Vector2.up * 200f);
                s_effect.Advance(0.2f);
                Require(Get(s_effect, "m_preview") == null && (s_effect.Center - home).sqrMagnitude < 0.01f,
                    "Instant cast keeps the rune in place without a bullet preview");
                s_effect.Launch(MAGIC_CAST_DIRECTION.CENTER);
                s_view.BeginTrace(s_rune);
                Require(s_effect.IsActivating && !s_effect.IsFlying, "Instant activation survives the trace reset without flying");
                s_effect.Advance(0.1f);
                Require((s_effect.Center - home).sqrMagnitude < 0.01f, "Instant activation stays at its origin");
                s_effect.Advance(0.2f);
                Require(!s_effect.IsVisible, "Instant activation finishes and hides");
            }
            finally { UnityEngine.Object.Destroy(magic); }
        }

        private static void Finish()
        {
            EditorApplication.update -= Tick;
            if (s_controller != null)
                s_controller.CastConfirmed -= OnCast;
            EditorApplication.ExitPlaymode();
        }
    }
}
