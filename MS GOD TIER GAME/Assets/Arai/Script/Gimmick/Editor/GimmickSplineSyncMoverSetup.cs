using System.Collections.Generic;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

/// <summary>
/// 今開いているシーンに GimmickSplineSyncMover (空飛ぶ本) 一式を作るメニュー。
/// シーンに SplineController2 があればそのレールを使い、無ければテスト用レールとトロッコも作る。
/// </summary>
public static class GimmickSplineSyncMoverSetup
{
    private const string BOOK_MODEL_PATH = "Assets/hatake/book/model/book/book_mdl.fbx";

    [MenuItem("Tools/Arai/Create Flying Book (Spline Sync)")]
    private static void Create()
    {
        Undo.SetCurrentGroupName("Create Flying Book");
        int group = Undo.GetCurrentGroup();

        // ―― レール ――
        SplineController2 rail = Object.FindFirstObjectByType<SplineController2>();
        if (rail == null)
        {
            rail = CreateTestRail();
            CreateTestCart(rail);
        }

        // ―― 本の道 (レールの横から弧を描いてトロッコの前に来る) ――
        Vector3 railStart = rail.Spline.EvaluatePosition(0.0f);
        var pathGo = new GameObject("BookPath");
        Undo.RegisterCreatedObjectUndo(pathGo, "Create BookPath");
        var path = pathGo.AddComponent<SplineContainer>();
        path.Spline = SplineFactory.CreateCatmullRom(new List<float3>
        {
            (float3)(railStart + new Vector3( 8.0f, 4.0f,  8.0f)),
            (float3)(railStart + new Vector3( 5.0f, 5.0f, 14.0f)),
            (float3)(railStart + new Vector3( 1.0f, 3.0f, 18.0f)),
            (float3)(railStart + new Vector3( 0.0f, 1.5f, 22.0f)),
        });

        // ―― 本 (BookRoot = 動かす親 / BookModel = FlyObject で揺らす子) ――
        var root = new GameObject("BookRoot");
        Undo.RegisterCreatedObjectUndo(root, "Create BookRoot");

        GameObject model;
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(BOOK_MODEL_PATH);
        if (fbx != null)
        {
            model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.name = "BookModel";
        }
        else
        {
            model = GameObject.CreatePrimitive(PrimitiveType.Cube);
            model.name = "BookModel";
            model.transform.localScale = new Vector3(0.6f, 0.1f, 0.8f);
        }
        Undo.RegisterCreatedObjectUndo(model, "Create BookModel");
        model.transform.SetParent(root.transform, false);
        Undo.AddComponent<FlyObject>(model);

        // ―― ギミック (レールの子) ――
        var gimmickGo = new GameObject("FlyBookGimmick");
        Undo.RegisterCreatedObjectUndo(gimmickGo, "Create FlyBookGimmick");
        gimmickGo.transform.SetParent(rail.transform, false);
        var gimmick = gimmickGo.AddComponent<GimmickSplineSyncMover>();

        var so = new SerializedObject(gimmick);
        so.FindProperty("m_gimmickPoint").floatValue = 5.0f;
        so.FindProperty("m_target").objectReferenceValue = root.transform;
        so.FindProperty("m_path").objectReferenceValue = path;

        // 同期ポイント: 本の道の点ごとに (x = レール 5m 間隔, y = その点までの道の距離)
        var points = so.FindProperty("m_syncPoints");
        float pathLength = path.CalculateLength();
        points.arraySize = path.Spline.Count;
        for (int i = 0; i < path.Spline.Count; i++)
        {
            float y = path.Spline.CurveToSplineT(i) * pathLength;
            points.GetArrayElementAtIndex(i).vector2Value = new Vector2(5.0f + 5.0f * i, y);
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        Undo.CollapseUndoOperations(group);
        Selection.activeGameObject = gimmickGo;
        EditorGUIUtility.PingObject(gimmickGo);
    }

    private static SplineController2 CreateTestRail()
    {
        var go = new GameObject("TestRail");
        Undo.RegisterCreatedObjectUndo(go, "Create TestRail");

        var container = go.AddComponent<SplineContainer>();
        container.Spline = SplineFactory.CreateCatmullRom(new List<float3>
        {
            new float3(0, 0,  0),
            new float3(0, 0, 10),
            new float3(2, 0, 20),
            new float3(0, 0, 30),
        });

        var controller = go.AddComponent<SplineController2>();
        var so = new SerializedObject(controller);
        so.FindProperty("m_spline").objectReferenceValue = container;
        so.ApplyModifiedPropertiesWithoutUndo();
        return controller;
    }

    private static void CreateTestCart(SplineController2 rail)
    {
        var cart = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cart.name = "TestCart";
        cart.transform.localScale = new Vector3(1.0f, 0.6f, 1.5f);
        Undo.RegisterCreatedObjectUndo(cart, "Create TestCart");

        var controller = cart.AddComponent<CartController>();
        var so = new SerializedObject(controller);
        so.FindProperty("m_spline").objectReferenceValue = rail.Spline;
        so.FindProperty("m_speed").floatValue = 3.0f;
        so.FindProperty("m_rotationSpeed").floatValue = 10.0f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
