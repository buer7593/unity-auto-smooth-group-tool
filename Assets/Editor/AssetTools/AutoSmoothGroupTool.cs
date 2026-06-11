using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public sealed class AutoSmoothGroupTool : EditorWindow
{
    private const string WindowTitle = "自动光滑组";
    private const float DefaultSmoothingAngle = 60f;

    private float smoothingAngle = DefaultSmoothingAngle;
    private bool recursive = true;
    private bool calculateTangents = true;
    private bool dryRun;
    private Vector2 scroll;
    private readonly List<string> previewPaths = new List<string>();
    private string previewMessage;

    [InitializeOnLoadMethod]
    private static void OnEditorLoaded()
    {
        Debug.Log("[AutoSmoothGroupTool] 已加载，菜单位置: Tools/Xx工具箱/自动写光滑组");
    }

    [MenuItem("Tools/Xx工具箱/自动写光滑组")]
    public static void Open()
    {
        var window = GetWindow<AutoSmoothGroupTool>(WindowTitle);
        window.minSize = new Vector2(460f, 300f);
        window.RefreshPreview();
        window.Show();
    }

    [MenuItem("Assets/开发人员常用/自动写光滑组", true)]
    private static bool ValidateApplyFromAssets()
    {
        return CollectSelectedModelPaths(true).Count > 0;
    }

    [MenuItem("Assets/开发人员常用/自动写光滑组")]
    private static void ApplyFromAssets()
    {
        var paths = CollectSelectedModelPaths(true);
        ApplyImportSettings(paths, DefaultSmoothingAngle, true, false);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("给选中的模型自动设置平滑法线", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Unity 没有直接写入 DCC 光滑组编号的通用接口。这个工具会把模型导入设置改为 Calculate Normals，并用夹角控制硬边/软边，渲染效果等同于自动光滑组。可以选 Project 里的模型/文件夹，也可以直接选 Scene 或 Hierarchy 里的模型对象。",
            MessageType.Info);

        EditorGUI.BeginChangeCheck();
        smoothingAngle = EditorGUILayout.Slider("平滑角度", smoothingAngle, 0f, 180f);
        recursive = EditorGUILayout.ToggleLeft("选中文件夹时递归处理模型", recursive);
        calculateTangents = EditorGUILayout.ToggleLeft("同时重新计算切线", calculateTangents);
        dryRun = EditorGUILayout.ToggleLeft("只预览，不修改导入设置", dryRun);

        if (EditorGUI.EndChangeCheck())
        {
            RefreshPreview();
        }

        EditorGUILayout.Space(8f);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("刷新预览", GUILayout.Height(28f)))
            {
                RefreshPreview();
            }

            using (new EditorGUI.DisabledScope(previewPaths.Count == 0))
            {
                if (GUILayout.Button(dryRun ? "输出预览日志" : "应用到选中模型", GUILayout.Height(28f)))
                {
                    ApplyImportSettings(previewPaths, smoothingAngle, calculateTangents, dryRun);
                    RefreshPreview();
                }
            }
        }

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("将处理的模型", previewPaths.Count.ToString());

        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (var path in previewPaths)
        {
            EditorGUILayout.LabelField(path);
        }

        if (previewPaths.Count == 0)
        {
            EditorGUILayout.HelpBox(previewMessage, MessageType.Warning);
        }

        EditorGUILayout.EndScrollView();
    }

    private void OnSelectionChange()
    {
        RefreshPreview();
        Repaint();
    }

    private void RefreshPreview()
    {
        previewPaths.Clear();
        previewPaths.AddRange(CollectSelectedModelPaths(recursive));
        previewMessage = BuildPreviewMessage();
    }

    private static string BuildPreviewMessage()
    {
        if (Selection.gameObjects.Length > 0)
        {
            return "当前选中的场景对象没有找到可回写导入设置的 FBX/OBJ 等模型资产。请确认它使用的是 Project 中导入的模型 Mesh，而不是运行时生成 Mesh 或 Prefab 内嵌 Mesh。";
        }

        return "请选择 FBX、OBJ、DAE、3DS、DXF、Blend 模型文件、包含模型的文件夹，或场景/Hierarchy 中带 MeshFilter、SkinnedMeshRenderer 的对象。";
    }

    private static List<string> CollectSelectedModelPaths(bool recursiveSearch)
    {
        var result = new List<string>();
        var seen = new HashSet<string>();
        var selectedPaths = Selection.assetGUIDs;

        foreach (var guid in selectedPaths)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path))
            {
                continue;
            }

            if (AssetDatabase.IsValidFolder(path))
            {
                if (!recursiveSearch)
                {
                    continue;
                }

                var guids = AssetDatabase.FindAssets("t:Model", new[] { path });
                foreach (var modelGuid in guids)
                {
                    AddIfModelPath(AssetDatabase.GUIDToAssetPath(modelGuid), result, seen);
                }
            }
            else
            {
                AddIfModelPath(path, result, seen);
            }
        }

        foreach (var selectedObject in Selection.gameObjects)
        {
            AddModelPathsFromGameObject(selectedObject, result, seen);
        }

        result.Sort();
        return result;
    }

    private static void AddModelPathsFromGameObject(GameObject gameObject, List<string> result, HashSet<string> seen)
    {
        if (gameObject == null)
        {
            return;
        }

        var filters = gameObject.GetComponentsInChildren<MeshFilter>(true);
        foreach (var filter in filters)
        {
            AddModelPathFromMesh(filter.sharedMesh, result, seen);
        }

        var skinnedRenderers = gameObject.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (var renderer in skinnedRenderers)
        {
            AddModelPathFromMesh(renderer.sharedMesh, result, seen);
        }
    }

    private static void AddModelPathFromMesh(Mesh mesh, List<string> result, HashSet<string> seen)
    {
        if (mesh == null)
        {
            return;
        }

        var path = AssetDatabase.GetAssetPath(mesh);
        AddIfModelPath(path, result, seen);
    }

    private static void AddIfModelPath(string path, List<string> result, HashSet<string> seen)
    {
        if (string.IsNullOrEmpty(path) || !IsSupportedModelPath(path) || !seen.Add(path))
        {
            return;
        }

        result.Add(path);
    }

    private static bool IsSupportedModelPath(string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();
        switch (extension)
        {
            case ".fbx":
            case ".obj":
            case ".dae":
            case ".3ds":
            case ".dxf":
            case ".blend":
                return true;
            default:
                return false;
        }
    }

    private static void ApplyImportSettings(IReadOnlyList<string> paths, float angle, bool recalculateTangents, bool previewOnly)
    {
        if (paths == null || paths.Count == 0)
        {
            Debug.LogWarning("[AutoSmoothGroupTool] 没有找到可处理的模型。");
            return;
        }

        var changedCount = 0;
        try
        {
            AssetDatabase.StartAssetEditing();

            for (var i = 0; i < paths.Count; i++)
            {
                var path = paths[i];
                EditorUtility.DisplayProgressBar(WindowTitle, path, (float)i / paths.Count);

                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    continue;
                }

                if (previewOnly)
                {
                    Debug.LogFormat("[AutoSmoothGroupTool] 预览: {0} -> Calculate Normals, angle={1}, tangents={2}", path, angle, recalculateTangents);
                    continue;
                }

                Undo.RecordObject(importer, WindowTitle);
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
                importer.normalSmoothingAngle = Mathf.Clamp(angle, 0f, 180f);
                importer.importTangents = recalculateTangents
                    ? ModelImporterTangents.CalculateMikk
                    : ModelImporterTangents.Import;

                importer.SaveAndReimport();
                changedCount++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            EditorUtility.ClearProgressBar();
        }

        var message = previewOnly
            ? string.Format("预览完成，共 {0} 个模型。", paths.Count)
            : string.Format("自动光滑组完成，共处理 {0} 个模型。", changedCount);
        Debug.Log("[AutoSmoothGroupTool] " + message);
        EditorUtility.DisplayDialog(WindowTitle, message, "OK");
    }
}
