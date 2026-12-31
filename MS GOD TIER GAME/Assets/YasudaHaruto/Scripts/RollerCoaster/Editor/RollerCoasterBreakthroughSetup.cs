using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto.RollerCoaster.Editor
{
    /// <summary>現在の配置を保って終端直線を延ばし、3枚の破壊板と交差のニアミスを組み込む。</summary>
    internal static class RollerCoasterBreakthroughSetup
    {
        private const string Folder = "Assets/YasudaHaruto/Data/RollerCoaster/Breakthrough";
        [MenuItem("Tools/YasudaHaruto/Roller Coaster/Apply Breakthrough Finale")]
        internal static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("編集モードで実行してください。");
            var ride = UnityEngine.Object.FindFirstObjectByType<RollerCoasterTrialRide>();
            if (ride == null || ride.gameObject.scene.path != RollerCoasterCourseBuilder.ScenePath)
                throw new InvalidOperationException("RollerCoaster Sceneが必要です。");
            EditorSceneManager.SaveScene(ride.gameObject.scene, "Assets/YasudaHaruto/Backups~/Before-breakthrough-scene-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity", true);
            var story = ride.GetComponent<RollerCoasterStoryboard>();
            var sequence = ride.GetComponent<RollerCoasterBreakthroughSequence>();
            if (sequence == null) sequence = ride.gameObject.AddComponent<RollerCoasterBreakthroughSequence>();
            RailSplineMeshGenerator.EnsureFolder(Folder);
            if (sequence.StraightExtension < 29.9f) ExtendStraight(ride, story);
            foreach (var actor in story.Actors.Where(a => a.Kind == RollerCoasterStoryboard.ACTOR_KIND.CROSSING))
            {
                actor.ReverseCrossing = actor.Section == 10;
                actor.Route.name = actor.ReverseCrossing ? "10 Crossing Left To Right" : "09 Crossing Right To Left";
                TuneClearance(ride, story, actor);
            }
            var sparks = ride.GetComponent<RollerCoasterBrakeSparks>();
            if (sparks != null) { sparks.enabled = false; EditorUtility.SetDirty(sparks); }
            ConfigureCamera(ride);
            BuildBoards(ride, story, sequence);
            EditorUtility.SetDirty(story);
            EditorUtility.SetDirty(sequence);
            RollerCoasterStoryboardBuilder.RebuildDuctEnclosure();
            EditorSceneManager.MarkSceneDirty(ride.gameObject.scene);
            EditorSceneManager.SaveScene(ride.gameObject.scene);
            AssetDatabase.SaveAssets();
        }

        private static void ExtendStraight(RollerCoasterTrialRide ride, RollerCoasterStoryboard story)
        {
            var course = ride.Course;
            var original = new Spline(course.Spline.Spline);
            float oldLength = course.Spline.CalculateLength();
            var markers = story.Markers.Select(t => SplineUtility.ConvertIndexUnit(original, t, PathIndexUnit.Normalized, PathIndexUnit.Knot)).ToArray();
            float fall = SplineUtility.ConvertIndexUnit(original, story.FallEnd, PathIndexUnit.Normalized, PathIndexUnit.Knot);
            var data = new SerializedObject(story);
            var oldCurve = data.FindProperty("m_speeds").animationCurveValue;
            var spline = course.Spline.Spline;
            int edge = course.FallStartKnot;
            Vector3 forward = ((Vector3)spline[edge].Position - (Vector3)spline[edge - 1].Position);
            forward.y = 0;
            forward.Normalize();
            Vector3 shift = forward * 30f;
            for (int i = edge; i < spline.Count; i++)
            {
                var knot = spline[i];
                knot.Position += (Unity.Mathematics.float3)shift;
                spline.SetKnot(i, knot);
            }
            // 前区間の接線を変えず、最後の長い直線側の接線だけを進行方向へ揃える。
            var approach = spline[edge - 1];
            approach.TangentOut = Quaternion.Inverse(approach.Rotation) * forward * 6f;
            approach.TangentIn = -((Vector3)approach.TangentOut).normalized * ((Vector3)approach.TangentIn).magnitude;
            spline.SetKnot(edge - 1, approach);
            var lip = spline[edge];
            lip.TangentIn = Quaternion.Inverse(lip.Rotation) * -forward * 8f;
            spline.SetKnot(edge, lip);
            float Remap(float t) => SplineUtility.ConvertIndexUnit(spline,
                SplineUtility.ConvertIndexUnit(original, t, PathIndexUnit.Normalized, PathIndexUnit.Knot), PathIndexUnit.Knot, PathIndexUnit.Normalized);
            float[] newMarkers = markers.Select(k => SplineUtility.ConvertIndexUnit(spline, k, PathIndexUnit.Knot, PathIndexUnit.Normalized)).ToArray();
            float newFall = SplineUtility.ConvertIndexUnit(spline, fall, PathIndexUnit.Knot, PathIndexUnit.Normalized);
            float newLength = course.Spline.CalculateLength();
            var keys = oldCurve.keys;
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i].time = Remap(keys[i].time);
                keys[i].inTangent *= newLength / oldLength;
                keys[i].outTangent *= newLength / oldLength;
            }
            foreach (var actor in story.Actors) actor.Meeting = Remap(actor.Meeting);
            story.Configure(ride, newMarkers, newFall, new AnimationCurve(keys), story.Actors, story.Ceilings);
            var table = new RailDistanceTable(course.Spline);
            RollerCoasterCourseBuilder.SetRange(course.BeforeFall, 0, table.DistanceAtParameter(newMarkers[10]));
            RollerCoasterCourseBuilder.SetRange(course.AfterFall,
                table.DistanceAtParameter(RollerCoasterCourseBuilder.KnotParameter(spline, course.FallEndKnot + 1)), 0);
            RailSplineMeshGenerator.Generate(course.BeforeFall);
            RailSplineMeshGenerator.Generate(course.AfterFall);
            var catchRail = course.transform.Find("Image Course 1-11/11 Landing Catch Rail");
            catchRail.position += course.Spline.transform.TransformVector(shift);
            EditorUtility.SetDirty(course.Spline);
            EditorUtility.SetDirty(course.BeforeFall);
            EditorUtility.SetDirty(course.AfterFall);
            Directory.CreateDirectory("Temp/RollerCoasterStoryboard");
            File.WriteAllText("Temp/RollerCoasterStoryboard/straight-extension.txt", $"Course length {oldLength:F3} -> {newLength:F3}m; lip shifted by 30m.\n");
        }


        [MenuItem("Tools/YasudaHaruto/Roller Coaster/Refine Smooth Camera And Full Boards")]
        internal static void RefineCameraAndBoards()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("編集モードで実行してください。");
            var ride = UnityEngine.Object.FindFirstObjectByType<RollerCoasterTrialRide>();
            if (ride == null || ride.gameObject.scene.path != RollerCoasterCourseBuilder.ScenePath)
                throw new InvalidOperationException("RollerCoaster Sceneが必要です。");
            EditorSceneManager.SaveScene(ride.gameObject.scene, "Assets/YasudaHaruto/Backups~/Before-full-boards-scene-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity", true);
            ConfigureCamera(ride);
            BuildBoards(ride, ride.GetComponent<RollerCoasterStoryboard>(), ride.GetComponent<RollerCoasterBreakthroughSequence>());
            EditorUtility.SetDirty(ride.GetComponent<RollerCoasterBreakthroughSequence>());
            EditorSceneManager.MarkSceneDirty(ride.gameObject.scene);
            EditorSceneManager.SaveScene(ride.gameObject.scene);
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureCamera(RollerCoasterTrialRide ride)
        {
            var data = new SerializedObject(ride.GetComponent<RollerCoasterCameraMotion>());
            data.FindProperty("m_curveCameraMode").enumValueIndex = (int)RollerCoasterCameraMotion.CURVE_CAMERA_MODE.DELAYED_ROLL;
            data.FindProperty("m_bankDelaySeconds").floatValue = .55f;
            data.FindProperty("m_bankMaxDegreesPerSecond").floatValue = 45f;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void RefineImpactAndCrossings()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("編集モードで実行してください。");
            var story = UnityEngine.Object.FindFirstObjectByType<RollerCoasterStoryboard>();
            if (story == null || story.gameObject.scene.path != RollerCoasterCourseBuilder.ScenePath)
                throw new InvalidOperationException("RollerCoaster Sceneが必要です。");
            EditorSceneManager.SaveScene(story.gameObject.scene, "Assets/YasudaHaruto/Backups~/Before-impact-timing-scene-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity", true);
            var ride = story.GetComponent<RollerCoasterTrialRide>();
            foreach (var actor in story.Actors.Where(a => a.Kind == RollerCoasterStoryboard.ACTOR_KIND.CROSSING))
                TuneClearance(ride, story, actor);
            EditorUtility.SetDirty(story);
            EditorSceneManager.MarkSceneDirty(story.gameObject.scene);
            EditorSceneManager.SaveScene(story.gameObject.scene);
        }

        internal static void SmoothEntranceAndStrengthenFall()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("編集モードで実行してください。");
            var story = UnityEngine.Object.FindFirstObjectByType<RollerCoasterStoryboard>();
            if (story == null || story.gameObject.scene.path != RollerCoasterCourseBuilder.ScenePath)
                throw new InvalidOperationException("RollerCoaster Sceneが必要です。");
            EditorSceneManager.SaveScene(story.gameObject.scene, "Assets/YasudaHaruto/Backups~/Before-entry-tangent-scene-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity", true);
            var ride = story.GetComponent<RollerCoasterTrialRide>();
            var course = ride.Course;
            var original = new Spline(course.Spline.Spline);
            float oldLength = course.Spline.CalculateLength();
            var data = new SerializedObject(story);
            var oldCurve = data.FindProperty("m_speeds").animationCurveValue;
            var spline = course.Spline.Spline;
            int entryIndex = course.FallStartKnot - 1;
            var entry = spline[entryIndex];
            float oldAngle = Vector3.Angle(-(Vector3)entry.TangentIn, entry.TangentOut);
            // 直線側だけでなくカーブ側のハンドルも揃え、入口の方向の段差をなくす。
            spline.SetTangentMode(entryIndex, TangentMode.Broken);
            entry.TangentIn = -((Vector3)entry.TangentOut).normalized * ((Vector3)entry.TangentIn).magnitude;
            spline.SetKnot(entryIndex, entry);
            float Remap(float t) => SplineUtility.ConvertIndexUnit(spline,
                SplineUtility.ConvertIndexUnit(original, t, PathIndexUnit.Normalized, PathIndexUnit.Knot), PathIndexUnit.Knot, PathIndexUnit.Normalized);
            float newLength = course.Spline.CalculateLength();
            var keys = oldCurve.keys;
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i].time = Remap(keys[i].time);
                keys[i].inTangent *= newLength / oldLength;
                keys[i].outTangent *= newLength / oldLength;
            }
            var curve = new AnimationCurve(keys) { preWrapMode = oldCurve.preWrapMode, postWrapMode = oldCurve.postWrapMode };
            float[] markers = story.Markers.Select(Remap).ToArray();
            float fall = Remap(story.FallEnd);
            foreach (var actor in story.Actors) actor.Meeting = Remap(actor.Meeting);
            story.Configure(ride, markers, fall, curve, story.Actors, story.Ceilings);
            var table = new RailDistanceTable(course.Spline);
            RollerCoasterCourseBuilder.SetRange(course.BeforeFall, 0, table.DistanceAtParameter(markers[10]));
            RollerCoasterCourseBuilder.SetRange(course.AfterFall,
                table.DistanceAtParameter(RollerCoasterCourseBuilder.KnotParameter(spline, course.FallEndKnot + 1)), 0);
            RailSplineMeshGenerator.Generate(course.BeforeFall);
            RailSplineMeshGenerator.Generate(course.AfterFall);
            foreach (var actor in story.Actors.Where(a => a.Kind == RollerCoasterStoryboard.ACTOR_KIND.CROSSING))
                TuneClearance(ride, story, actor);
            var camera = new SerializedObject(ride.GetComponent<RollerCoasterCameraMotion>());
            camera.FindProperty("m_airborneStrength").floatValue = .5f;
            camera.FindProperty("m_fallVerticalScale").floatValue = 1.8f;
            camera.FindProperty("m_fallShakeDegrees").floatValue = 1.8f;
            camera.FindProperty("m_landingPitch").floatValue = 8f;
            camera.FindProperty("m_landingYaw").floatValue = 1.4f;
            camera.FindProperty("m_landingRoll").floatValue = 2.2f;
            camera.FindProperty("m_landingDuration").floatValue = .7f;
            camera.FindProperty("m_landingSinkMeters").floatValue = .3f;
            camera.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(course.Spline);
            EditorUtility.SetDirty(course.BeforeFall);
            EditorUtility.SetDirty(course.AfterFall);
            EditorUtility.SetDirty(story);
            RollerCoasterStoryboardBuilder.RebuildDuctEnclosure();
            Directory.CreateDirectory("Temp/RollerCoasterStoryboard");
            File.WriteAllText("Temp/RollerCoasterStoryboard/entry-smoothing.txt", $"Entry handle angle {oldAngle:F4} -> {Vector3.Angle(-(Vector3)entry.TangentIn, entry.TangentOut):F4} degrees.\n");
        }

        private static void TuneClearance(RollerCoasterTrialRide ride, RollerCoasterStoryboard story, RollerCoasterStoryboard.ACTOR actor)
        {
            Bounds Measure(Transform t)
            {
                var bounds = RollerCoasterCartClearance.Measure(t);
                bounds.center = Vector3.Scale(bounds.center, t.lossyScale);
                bounds.size = Vector3.Scale(bounds.size, t.lossyScale);
                return bounds;
            }
            var player = Measure(ride.Cart.transform);
            var other = Measure(actor.Cart);
            float Gap(float lead)
            {
                actor.CrossingLeadMeters = lead;
                float result = float.PositiveInfinity;
                for (float delta = -12f; delta < 10f; delta += .01f)
                {
                    float progress = actor.Meeting + delta / story.Length;
                    actor.Route.Evaluate(0, story.CrossingParameterAt(actor, delta), out var p, out var tangent, out var up);
                    if (actor.ReverseCrossing) tangent = -tangent;
                    result = Mathf.Min(result, RollerCoasterCartClearance.Gap(player, ride.Course.Spline.EvaluatePosition(0, progress), story.RotationAt(progress),
                        other, p, Quaternion.LookRotation(tangent, up)));
                }
                return result;
            }
            float low = 2f, high = 8f;
            if (Gap(high) < .05f) throw new InvalidOperationException("交差車の安全な先行距離を確保できません。");
            for (int i = 0; i < 14; i++)
            {
                float middle = (low + high) * .5f;
                if (Gap(middle) >= .05f) high = middle; else low = middle;
            }
            actor.CrossingLeadMeters = high;
        }

        internal static void BuildBoards(RollerCoasterTrialRide ride, RollerCoasterStoryboard story, RollerCoasterBreakthroughSequence sequence)
        {
            const string folder = "Assets/YasudaHaruto/Data/RollerCoaster/KeepOut/";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "keepout_wall.fbx");
            var material = AssetDatabase.LoadAssetAtPath<Material>(folder + "Keep Out.mat");
            var meshes = model.GetComponentsInChildren<MeshFilter>(true);
            var courseRoot = ride.Course.transform.Find("Image Course 1-11");
            var old = courseRoot.Find("11 Breakthrough Barriers");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var group = new GameObject("11 Breakthrough Barriers").transform;
            group.SetParent(courseRoot, false);
            var boards = new List<RollerCoasterBreakthroughSequence.Barrier>();

            // The artist exported three intact signs and six pivoted debris meshes in one FBX.
            // Each encounter displays one sign. Both ends of the transfer use these same mesh references.
            foreach (float distance in new[] { 30f, 20f, 10f })
            {
                int variant = boards.Count + 1;
                var root = new GameObject("Keep Out " + variant).transform;
                root.SetParent(group, false);
                ride.Course.Spline.Evaluate(0, story.Markers[10] - distance / story.Length, out var point, out var forward, out var up);
                root.SetPositionAndRotation(point, Quaternion.LookRotation(forward, up));

                Transform AddMesh(MeshFilter source)
                {
                    const float scale = 1.55f;
                    var part = new GameObject(source.name, typeof(MeshFilter), typeof(MeshRenderer));
                    part.transform.SetParent(root, false);
                    var facing = Quaternion.Euler(0, 180, 0);
                    part.transform.localPosition = Vector3.down * .75f + facing * (model.transform.InverseTransformPoint(source.transform.position) * scale);
                    part.transform.localRotation = facing * Quaternion.Inverse(model.transform.rotation) * source.transform.rotation;
                    part.transform.localScale = source.transform.lossyScale * scale;
                    part.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                    part.GetComponent<MeshRenderer>().sharedMaterial = material;
                    return part.transform;
                }

                var intact = AddMesh(meshes.Single(mesh => mesh.name == "keepout_wall" + variant));
                var fragments = meshes.Where(mesh => mesh.name.StartsWith("fragment_", StringComparison.Ordinal)).Select(AddMesh).ToArray();
                foreach (var piece in fragments) piece.gameObject.SetActive(false);
                boards.Add(new RollerCoasterBreakthroughSequence.Barrier {
                    Root = root, MetersBeforeEdge = distance, IntactVisual = intact.gameObject, Fragments = fragments
                });
            }
            sequence.Configure(boards.ToArray(), 30f);
            EditorUtility.SetDirty(sequence);
        }
    }
}
