using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace YasudaHaruto.BookValidation.Editor
{
    public static class RuneFeedbackValidation
    {
        private sealed class TraceView : IRuneTraceView, IRuneTraceFeedbackView
        {
            public int Failures;
            public int Completions;
            public float Deviation;


            public void BeginTrace(RuneData rune)
            {
            }

            public void UpdateCurrentStroke(IReadOnlyList<Vector2> points)
            {
            }

            public void EndStroke()
            {
            }

            public void PlaySuccess(RuneTraceResult result)
            {
            }

            public void PlayFailure(RuneTraceResult result) => Failures++;

            public void Clear()
            {
            }

            public void SetTraceDeviation(float value) => Deviation = value;

            public void PlayCompletion() => Completions++;
        }


        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
            Debug.Log("RuneFeedback PASS: " + message);
        }


        public static void Run()
        {
            Vector2 start = new Vector2(0.1f, 0.5f);
            Vector2 end = new Vector2(0.9f, 0.5f);
            var path = new List<Vector2> { start, end };
            var evaluator = new RuneTraceRealtimeEvaluator(path, 0.05f, 0.04f, 0.025f, 0.005f);
            Require(evaluator.Begin(start), "Valid start accepted");
            evaluator.EvaluateSegment(start, new Vector2(0.2f, 0.5f));
            Require(evaluator.NormalizedDeviation < 0.001f, "Exact line stays green");
            evaluator.EvaluateSegment(new Vector2(0.2f, 0.5f), new Vector2(0.3f, 0.525f));
            Require(evaluator.NormalizedDeviation > 0.45f && evaluator.NormalizedDeviation < 0.55f,
                "Half tolerance produces intermediate feedback");
            Require(evaluator.EvaluateSegment(new Vector2(0.3f, 0.525f), new Vector2(0.4f, 0.6f)) == RUNE_REALTIME_RESULT.FAILED,
                "Original distance threshold still fails");
            Require(evaluator.NormalizedDeviation == 1f, "Failed segment turns fully red");

            RuneData rune = ScriptableObject.CreateInstance<RuneData>();
            rune.TraceData.SetStrokes(new List<RuneStrokeData> { new RuneStrokeData(path) });
            var fake = new TraceView();
            var controller = new RuneTraceController(fake);
            try
            {
                controller.BeginTrace(rune);
                controller.BeginStroke(start);
                controller.AddPoint(new Vector2(0.2f, 0.6f));
                Require(fake.Failures == 1 && controller.State == RUNE_TRACE_STATE.FAILED_WAITING_RELEASE,
                    "Failure feedback starts immediately before release");
                controller.EndStroke();
                Require(fake.Failures == 1 && controller.CanBeginStroke,
                    "Release resets attempt without replaying failure");
                Require(!controller.BeginStroke(new Vector2(0.8f, 0.8f)) && fake.Failures == 1,
                    "A touch away from endpoints stays available for page turning");
                controller.EndStroke();
                controller.BeginStroke(start);
                controller.AddPoint(new Vector2(0.2f, 0.5f));
                controller.EndStroke();
                Require(fake.Failures == 2, "Early release shows failure");
                controller.Cancel();
                Require(controller.State == RUNE_TRACE_STATE.INACTIVE, "Cancel ends tracing");
                controller.BeginTrace(rune, MAGIC_AIM_TYPE.NONE);
                controller.BeginStroke(start);
                controller.AddPoint(end);
                Require(controller.State == RUNE_TRACE_STATE.WAITING_CAST_RELEASE && fake.Failures == 2,
                    "Accurate completed rune waits for a cast gesture");
                Require(fake.Completions == 1, "Completion effect fires on full rune completion only");
                int repeatCasts = 0;
                controller.CastConfirmed += _ => repeatCasts++;
                for (int i = 0; i < 2; i++)
                {
                    controller.EndStroke();
                    Require(controller.TryBeginCast(), "Up-only spell accepts a new cast gesture");
                    controller.ConfirmCast(MAGIC_CAST_DIRECTION.CENTER);
                    Require(controller.CanBeginStroke && repeatCasts == i + 1,
                        "Cast immediately enables a fresh trace");
                    if (i == 0)
                    {
                        controller.BeginStroke(start);
                        controller.AddPoint(end);
                    }
                }
                controller.Cancel();
                foreach (bool reverse in new[] { false, true })
                {
                    Vector2 first = reverse ? end : start;
                    Vector2 last = reverse ? start : end;
                    controller.BeginTrace(rune);
                    controller.BeginStroke(first);
                    controller.EndStroke(Vector2.Lerp(first, last, .55f));
                    Require(controller.CanBeginStroke && !controller.IsAwaitingCast, "Half a stroke cannot complete on release");
                    controller.BeginStroke(first);
                    Vector2 nearEnd = Vector2.Lerp(first, last, .93f);
                    controller.AddPoint(nearEnd);
                    Require(controller.State == RUNE_TRACE_STATE.DRAWING, "Near-end grace waits for release");
                    controller.EndStroke(nearEnd);
                    Require(controller.State == RUNE_TRACE_STATE.WAITING_CAST_START,
                        "Near-end release completes the rune in either direction");
                    controller.Cancel();
                }
                CheckGraphics(rune);
                CheckCastGuide(rune, start, end);
                CheckCompletionTiming(start, end);
                CheckThickLineGeometry();
                CheckPageImageBinding();
            }
            finally { UnityEngine.Object.DestroyImmediate(rune); }
            Debug.Log("RuneFeedback COMPLETE");
        }


        private static void CheckCompletionTiming(Vector2 start, Vector2 end)
        {
            Vector2 top = new Vector2(end.x, .9f);
            RuneData rune = ScriptableObject.CreateInstance<RuneData>();
            rune.TraceData.SetStrokes(new List<RuneStrokeData>
            {
                new RuneStrokeData(new[] { start, end }),
                new RuneStrokeData(new[] { top, end })
            });
            var fake = new TraceView();
            var controller = new RuneTraceController(fake);
            try
            {
                controller.BeginTrace(rune);
                controller.BeginStroke(end);
                controller.AddPoint(top);
                Require(fake.Completions == 0, "Completing one stroke does not finish a multi-stroke rune");
                controller.EndStroke();
                Require(!controller.BeginStroke(top), "Completed stroke cannot be counted twice");
                controller.BeginStroke(end);
                controller.AddPoint(start);
                Require(fake.Completions == 1 && controller.State == RUNE_TRACE_STATE.WAITING_CAST_RELEASE,
                    "Last stroke triggers completion effect before finger release");
                controller.AddPoint(end);
                controller.EndStroke();
                Require(fake.Completions == 1 && controller.State == RUNE_TRACE_STATE.WAITING_CAST_START,
                    "Releasing finger does not replay completion effect");
                controller.Cancel();
            }
            finally { UnityEngine.Object.DestroyImmediate(rune); }
        }


        private static void CheckCastGuide(RuneData rune, Vector2 start, Vector2 end)
        {
            var fake = new TraceView();
            var controller = new RuneTraceController(fake);
            int casts = 0;
            float aim = -1;
            controller.AimPositionChanged += value => aim = value;
            MAGIC_CAST_DIRECTION lastDirection = MAGIC_CAST_DIRECTION.NONE;
            controller.CastConfirmed += direction => { casts++; lastDirection = direction; };
            var overlay = new GameObject("Cast Guide Test Overlay", typeof(RectTransform)).AddComponent<RuneCastOverlay>();
            overlay.Configure(controller, () => new Rect(0f, 0f, 800f, 600f),
                new Vector2(0.5f, 0.25f), 0.08f, 0.55f, null);
            var events = new GameObject("Cast Guide Test Events", typeof(UnityEngine.EventSystems.EventSystem));
            var data = new UnityEngine.EventSystems.PointerEventData(events.GetComponent<UnityEngine.EventSystems.EventSystem>())
            {
                button = UnityEngine.EventSystems.PointerEventData.InputButton.Left,
                pointerId = -1
            };
            try
            {
                for (int i = 0; i < 3; i++)
                {
                    controller.BeginTrace(rune);
                    controller.BeginStroke(start);
                    controller.AddPoint(end);
                    Require(controller.State == RUNE_TRACE_STATE.WAITING_CAST_RELEASE,
                        "Rune completion waits for original pointer release");
                    Require(!controller.TryBeginCast(), "Cannot begin aiming before release");
                    controller.ConfirmCast(MAGIC_CAST_DIRECTION.CENTER);
                    Require(casts == i, "Continuing original stroke cannot cast");
                    controller.EndStroke();
                    Require(controller.State == RUNE_TRACE_STATE.WAITING_CAST_START,
                        "Release enters guide wait without failing rune");
                    overlay.gameObject.SetActive(true);
                    data.position = overlay.Center + Vector2.right * overlay.Radius * 2f;
                    overlay.OnPointerDown(data);
                    data.position = overlay.Center;
                    overlay.OnDrag(data);
                    overlay.OnPointerUp(data);
                    Require(controller.State == RUNE_TRACE_STATE.WAITING_CAST_START && casts == i,
                        "Outside press and drag into circle are ignored");
                    overlay.OnPointerDown(data);
                    Require(controller.State == RUNE_TRACE_STATE.CHARGING, "Circle press begins aim");
                    data.position = new Vector2(i * 400f, overlay.Center.y);
                    overlay.OnDrag(data);
                    Require(Mathf.Approximately(aim, i * .5f), "Normalized coordinate at left, center or right edge");
                    data.position = new Vector2(800f * (.22f + i * .28f), 600f * (i == 1 ? .87f : .81f));
                    overlay.OnDrag(data);
                    overlay.OnPointerUp(data);
                    overlay.OnPointerUp(data);
                    Require(casts == i + 1 && (int)lastDirection == i && controller.CanBeginStroke,
                        "Releasing on the selected arrow casts exactly once: " + i);
                }
                controller.BeginTrace(rune);
                controller.BeginStroke(start);
                controller.AddPoint(end);
                controller.EndStroke();
                overlay.gameObject.SetActive(true);
                data.position = overlay.Center;
                overlay.OnPointerDown(data);
                controller.CancelCastGesture();
                Require(controller.State == RUNE_TRACE_STATE.WAITING_CAST_START, "Lost focus can safely retry aiming");
                overlay.Hide();
                overlay.gameObject.SetActive(true);
                overlay.OnPointerDown(data);
                overlay.OnPointerUp(data);
                Require(controller.State == RUNE_TRACE_STATE.WAITING_CAST_START && fake.Failures == 0 && casts == 3,
                    "Releasing at the rune origin allows another attempt");
                controller.Cancel();
                Require(!controller.IsAwaitingCast, "Cancel clears aim wait");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(overlay.gameObject);
                UnityEngine.Object.DestroyImmediate(events);
            }
        }


        private static void CheckGraphics(RuneData rune)
        {
            GameObject root = new GameObject("Feedback Test", typeof(RectTransform), typeof(Canvas));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            RunePageView view = root.AddComponent<RunePageView>();
            GameObject lineObject = new GameObject("Line", typeof(RectTransform), typeof(CanvasRenderer), typeof(RuneLineGraphic));
            lineObject.transform.SetParent(root.transform, false);
            RuneLineGraphic line = lineObject.GetComponent<RuneLineGraphic>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("m_playerGraphic").objectReferenceValue = line;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            RuneFailureOverlay overlay = null;
            RuneCompletionOverlay completion = null;
            try
            {
                view.ConfigureScreenProjection(() => new Rect(100f, 100f, 200f, 160f));
                view.BeginTrace(rune);
                var points = new List<Vector2> { new Vector2(0.1f, 0.5f), new Vector2(0.2f, 0.5f) };
                view.SetTraceDeviation(0f);
                view.UpdateCurrentStroke(points);
                view.SetTraceDeviation(1f);
                points.Add(new Vector2(0.3f, 0.6f));
                view.UpdateCurrentStroke(points);
                CheckMesh(line, false);
                view.EndStroke();
                CheckMesh(line, false);
                view.SetTraceDeviation(0f);
                CheckMesh(line, true);
                view.UpdateCurrentStroke(points);
                view.SetTraceDeviation(1f);
                CheckMesh(line, false);
                view.SetTraceDeviation(0f);
                CheckMesh(line, true);
                view.PlayCompletion();
                completion = UnityEngine.Object.FindFirstObjectByType<RuneCompletionOverlay>();
                Require(completion != null && completion.IsVisible, "Completed player strokes produce an effect");
                RuneLineGraphic echo = completion.GetComponentInChildren<RuneLineGraphic>();
                Require(!echo.raycastTarget && completion.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null,
                    "Completion effect never blocks the release or cast guide");
                typeof(RuneCompletionOverlay).GetMethod("ApplyProgress", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(completion, new object[] { 0.5f });
                Require(echo.rectTransform.localScale.x > 1f && echo.color.a > 0f && echo.color.a < line.color.a,
                    "Completion image expands and becomes transparent");
                typeof(RuneCompletionOverlay).GetMethod("ApplyProgress", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(completion, new object[] { 1f });
                Require(Mathf.Approximately(echo.color.a, 0f), "Completion image fades fully out");
                view.PlayFailure(new RuneTraceResult(0f, 0f, 0, false));
                Require(!completion.IsVisible, "Failure clears completion image");
                overlay = UnityEngine.Object.FindFirstObjectByType<RuneFailureOverlay>();
                Require(overlay != null && overlay.IsVisible, "Failure overlay is visible");
                Canvas canvas = overlay.GetComponent<Canvas>();
                Require(canvas.renderMode == RenderMode.ScreenSpaceOverlay && canvas.sortingOrder > 100,
                    "Failure overlay sits outside book capture on top of screen");
                RectTransform shade = overlay.transform.Find("Screen Shade").GetComponent<RectTransform>();
                Require(shade.anchorMin == Vector2.zero && shade.anchorMax == Vector2.one,
                    "Shade stretches over full screen");
                view.BeginTrace(rune);
                Require(overlay.IsVisible, "Retry does not erase failure animation");
                view.Clear();
                Require(!overlay.IsVisible, "Cancel clears failure overlay");
            }
            finally
            {
                if (overlay != null)
                    UnityEngine.Object.DestroyImmediate(overlay.gameObject);
                if (completion != null)
                    UnityEngine.Object.DestroyImmediate(completion.gameObject);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }


        private static void CheckPageImageBinding()
        {
            foreach (string name in new[] { "PV_Jumon_Fire_L", "PV_Jumon_Close_L", "PV_Jumon_ThrowBall_L" })
            {
                var root = new GameObject("Page Image Binding Test", typeof(RectTransform), typeof(Canvas));
                try
                {
                    var pageObject = new GameObject("Page", typeof(RectTransform), typeof(BookPageView));
                    pageObject.transform.SetParent(root.transform, false);
                    var pageView = pageObject.GetComponent<BookPageView>();
                    var content = new GameObject("PageContent", typeof(RectTransform)).GetComponent<RectTransform>();
                    content.SetParent(pageObject.transform, false);
                    var settings = new SerializedObject(pageView);
                    settings.FindProperty("m_pageContent").objectReferenceValue = content;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                    var page = AssetDatabase.LoadAssetAtPath<BookPageData>("Assets/YasudaHaruto/Data/PageView/Jumon/" + name + ".asset");
                    Require(page != null && page.Images.Count > 0, name + " has a printed rune fixture");
                    pageView.ShowPage(page);
                    var owner = root.AddComponent<YasudaBookViewController>();
                    typeof(YasudaBookViewController).GetField("m_leftPageView", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(owner, pageView);
                    var pages = (List<BookPageData>)typeof(YasudaBookViewController).GetField("m_runtimePages", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(owner);
                    pages.Add(page);
                    Image image = owner.GetCurrentRuneImage(-1);
                    Require(image != null && image.sprite == page.Images[page.Images.Count - 1].Sprite,
                        name + " binds its existing colored rune without duplicating sprite data");
                    Require(owner.GetCurrentRuneImage(0).sprite == page.Images[0].Sprite && owner.GetCurrentRuneImage(999) == null,
                        "Explicit image index and invalid index are handled");
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }
        }


        private static void CheckThickLineGeometry()
        {
            var root = new GameObject("Thick Line Validation", typeof(RectTransform), typeof(RuneLineGraphic));
            try
            {
                var line = root.GetComponent<RuneLineGraphic>();
                line.rectTransform.sizeDelta = new Vector2(400f, 300f);
                line.LineWidth = 28f;
                line.color = Color.green;
                var points = new List<Vector2>
                {
                    new Vector2(0.1f, 0.2f), new Vector2(0.1f, 0.2f),
                    new Vector2(0.5f, 0.8f), new Vector2(0.9f, 0.2f),
                    new Vector2(0.5f, 0.8f), new Vector2(0.5f, 0.2f)
                };
                line.SetCurrentStroke(points);
                CheckMesh(line, true);
                Require(points.Count == 6 && points[1] == points[0], "Rendering preserves raw input samples");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }


        private static void CheckMesh(RuneLineGraphic graphic, bool green)
        {
            using (var helper = new VertexHelper())
            {
                typeof(RuneLineGraphic).GetMethod("OnPopulateMesh", BindingFlags.NonPublic | BindingFlags.Instance,
                    null, new[] { typeof(VertexHelper) }, null)
                    .Invoke(graphic, new object[] { helper });
                UIVertex first = default, vertex = default;
                helper.PopulateUIVertex(ref first, 0);
                bool uniform = true, transparent = false, solid = false;
                for (int i = 0; i < helper.currentVertCount; i++)
                {
                    helper.PopulateUIVertex(ref vertex, i);
                    transparent |= vertex.color.a == 0;
                    solid |= vertex.color.a > 0;
                    uniform &= vertex.color.r == first.color.r && vertex.color.g == first.color.g && vertex.color.b == first.color.b;
                    if (float.IsNaN(vertex.position.x) || float.IsInfinity(vertex.position.x) ||
                        float.IsNaN(vertex.position.y) || float.IsInfinity(vertex.position.y))
                        throw new InvalidOperationException("Non-finite line geometry");
                }
                Require(uniform, "All drawn vertices use the same current RGB color");
                Require(transparent && solid, "Line has a solid core and transparent antialias fringe");
                Require(green ? first.color.g > first.color.r : first.color.r > first.color.g,
                    green ? "Whole drawing returns to green" : "Whole drawing turns red, including completed strokes");
            }
        }
    }
}
