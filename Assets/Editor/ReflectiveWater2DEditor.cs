using EchoAfterlight.Visuals.Water;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
[CustomEditor(typeof(ReflectiveWater2D)), CanEditMultipleObjects]
public sealed class ReflectiveWater2DEditor : Editor
{
    private const float MinimumDimension = 0.1f;
    private static readonly HashSet<ReflectiveWater2D> PendingGeometry = new();
    private static bool delayCallScheduled;
    private static bool isFlushingGeometry;

    static ReflectiveWater2DEditor()
    {
        ReflectiveWater2D.EditorGeometryRefreshRequested -= QueueGeometryRefresh;
        ReflectiveWater2D.EditorGeometryRefreshRequested += QueueGeometryRefresh;
        AssemblyReloadEvents.beforeAssemblyReload -= BeforeAssemblyReload;
        AssemblyReloadEvents.beforeAssemblyReload += BeforeAssemblyReload;
    }

    private void OnEnable()
    {
        QueueGeometryRefreshForTargets();
    }

    public override void OnInspectorGUI()
    {
        if (DrawDefaultInspector())
            QueueGeometryRefreshForTargets();

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "Scene handles: cyan = left/right width, blue = bottom depth, white = explicit surface level. " +
            "The root Transform stays fixed and colliders are not changed.", MessageType.Info);
    }

    private void OnSceneGUI()
    {
        ReflectiveWater2D water = (ReflectiveWater2D)target;
        Transform root = water.transform;
        float left = water.HorizontalOffset - water.Width * 0.5f;
        float right = water.HorizontalOffset + water.Width * 0.5f;
        float top = water.SurfaceLevelOffset;
        float bottom = top - water.VisibleHeight;
        float handleSize = HandleUtility.GetHandleSize(root.TransformPoint(new Vector3(water.HorizontalOffset, top, 0f))) * 0.075f;

        Matrix4x4 previousMatrix = Handles.matrix;
        Handles.matrix = root.localToWorldMatrix;

        EditorGUI.BeginChangeCheck();
        Handles.color = new Color(0.25f, 0.85f, 1f, 1f);
        Vector3 movedLeft = Handles.Slider(new Vector3(left, (top + bottom) * 0.5f, 0f), Vector3.left, handleSize, Handles.CubeHandleCap, 0f);
        if (EditorGUI.EndChangeCheck())
        {
            float newLeft = Mathf.Min(movedLeft.x, right - MinimumDimension);
            ApplyGeometry(water, right - newLeft, water.VisibleHeight, (newLeft + right) * 0.5f, top);
        }

        EditorGUI.BeginChangeCheck();
        Handles.color = new Color(0.25f, 0.85f, 1f, 1f);
        Vector3 movedRight = Handles.Slider(new Vector3(right, (top + bottom) * 0.5f, 0f), Vector3.right, handleSize, Handles.CubeHandleCap, 0f);
        if (EditorGUI.EndChangeCheck())
        {
            float newRight = Mathf.Max(movedRight.x, left + MinimumDimension);
            ApplyGeometry(water, newRight - left, water.VisibleHeight, (left + newRight) * 0.5f, top);
        }

        EditorGUI.BeginChangeCheck();
        Handles.color = new Color(0.18f, 0.52f, 1f, 1f);
        Vector3 movedBottom = Handles.Slider(new Vector3(water.HorizontalOffset, bottom, 0f), Vector3.down, handleSize, Handles.CubeHandleCap, 0f);
        if (EditorGUI.EndChangeCheck())
        {
            float newBottom = Mathf.Min(movedBottom.y, top - MinimumDimension);
            ApplyGeometry(water, water.Width, top - newBottom, water.HorizontalOffset, top);
        }

        EditorGUI.BeginChangeCheck();
        Handles.color = Color.white;
        Vector3 movedTop = Handles.Slider(new Vector3(water.HorizontalOffset, top, 0f), Vector3.up, handleSize, Handles.SphereHandleCap, 0f);
        if (EditorGUI.EndChangeCheck())
            ApplyGeometry(water, water.Width, water.VisibleHeight, water.HorizontalOffset, movedTop.y);

        Handles.color = new Color(0.25f, 0.85f, 1f, 0.8f);
        Handles.DrawLine(new Vector3(left, top, 0f), new Vector3(right, top, 0f));
        Handles.DrawDottedLine(new Vector3(left, bottom, 0f), new Vector3(right, bottom, 0f), 4f);
        Handles.DrawDottedLine(new Vector3(left, bottom, 0f), new Vector3(left, top, 0f), 4f);
        Handles.DrawDottedLine(new Vector3(right, bottom, 0f), new Vector3(right, top, 0f), 4f);
        Handles.matrix = previousMatrix;
    }

    private static void ApplyGeometry(ReflectiveWater2D water, float width, float height, float horizontalOffset, float surfaceLevelOffset)
    {
        Object[] undoTargets = water.ReflectionDisplay != null
            ? new Object[] { water, water.ReflectionDisplay, water.ReflectionDisplay.transform }
            : new Object[] { water };
        Undo.RecordObjects(undoTargets, "Resize Reflective Water 2D");
        water.SetEditorGeometry(width, height, horizontalOffset, surfaceLevelOffset);
        PrefabUtility.RecordPrefabInstancePropertyModifications(water);
        EditorUtility.SetDirty(water);
        QueueGeometryRefresh(water);
    }

    private void QueueGeometryRefreshForTargets()
    {
        foreach (Object inspectedTarget in targets)
        {
            if (inspectedTarget is ReflectiveWater2D water)
                QueueGeometryRefresh(water);
        }
    }

    private static void QueueGeometryRefresh(ReflectiveWater2D water)
    {
        if (water == null || isFlushingGeometry)
            return;

        PendingGeometry.Add(water);
        ScheduleDelayCall();
    }

    private static void ScheduleDelayCall()
    {
        if (delayCallScheduled)
            return;

        delayCallScheduled = true;
        EditorApplication.delayCall += FlushPendingGeometry;
    }

    private static void FlushPendingGeometry()
    {
        delayCallScheduled = false;
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            PendingGeometry.Clear();
            return;
        }

        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            ScheduleDelayCall();
            return;
        }

        ReflectiveWater2D[] pending = new ReflectiveWater2D[PendingGeometry.Count];
        PendingGeometry.CopyTo(pending);
        PendingGeometry.Clear();

        isFlushingGeometry = true;
        try
        {
            foreach (ReflectiveWater2D water in pending)
            {
                if (water == null)
                    continue;

                SpriteRenderer display = water.ReflectionDisplay;
                bool changed = water.ApplyPendingGeometry();
                if (!changed || display == null)
                    continue;

                PrefabUtility.RecordPrefabInstancePropertyModifications(display);
                PrefabUtility.RecordPrefabInstancePropertyModifications(display.transform);
                EditorUtility.SetDirty(display);
                EditorUtility.SetDirty(display.transform);
            }
        }
        finally
        {
            isFlushingGeometry = false;
        }

        SceneView.RepaintAll();
    }

    private static void BeforeAssemblyReload()
    {
        EditorApplication.delayCall -= FlushPendingGeometry;
        delayCallScheduled = false;
        isFlushingGeometry = false;
        PendingGeometry.Clear();
        ReflectiveWater2D.EditorGeometryRefreshRequested -= QueueGeometryRefresh;
        AssemblyReloadEvents.beforeAssemblyReload -= BeforeAssemblyReload;
    }
}
