# Unity 自动光滑组工具

Unity Editor 工具，用于批量调整模型导入设置，自动重计算平滑法线，改善模型边缘过硬、表面不顺滑的问题。

## 功能

- 支持 Project 面板选择 FBX、OBJ、DAE、3DS、DXF、Blend 模型文件。
- 支持选择文件夹后递归查找模型资产。
- 支持 Scene / Hierarchy 中选中带 `MeshFilter` 或 `SkinnedMeshRenderer` 的对象，并反查源模型资产。
- 支持设置平滑角度，范围 `0-180`，默认 `60`。
- 支持同时重新计算切线。
- 支持只预览、不修改导入设置。

## 安装

把本仓库中的文件复制到目标 Unity 工程：

```text
Assets/Editor/AssetTools/AutoSmoothGroupTool.cs
Assets/Editor/AssetTools/AutoSmoothGroupTool.cs.meta
```

如果目标工程没有 `Assets/Editor/AssetTools`，直接创建即可。

## 菜单入口

Unity 编译完成后，在顶部菜单打开：

```text
Tools -> Xx工具箱 -> 自动写光滑组
```

Project 面板右键也保留入口：

```text
Assets -> 开发人员常用 -> 自动写光滑组
```

## 使用流程

1. 在 Project 面板选择模型文件或模型文件夹，或在 Scene / Hierarchy 中选择模型对象。
2. 打开 `Tools -> Xx工具箱 -> 自动写光滑组`。
3. 点击 `刷新预览`，确认“将处理的模型”数量大于 0。
4. 设置平滑角度，默认 `60`。
5. 按需勾选 `同时重新计算切线` 或 `只预览，不修改导入设置`。
6. 点击 `应用到选中模型`。

## 实现说明

Unity 没有像 3ds Max、Maya、Blender 中直接写入光滑组编号的通用接口。本工具通过修改模型导入设置实现等效效果：

```csharp
importer.importNormals = ModelImporterNormals.Calculate;
importer.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
importer.normalSmoothingAngle = Mathf.Clamp(angle, 0f, 180f);
importer.importTangents = recalculateTangents
    ? ModelImporterTangents.CalculateMikk
    : ModelImporterTangents.Import;
```

最后调用 `SaveAndReimport()` 重新导入模型。

## 注意事项

- 工具会修改模型资产的导入设置，并触发重新导入。
- 如果多个场景对象共用同一个 FBX / OBJ，应用后这些对象都会受到影响。
- 如果场景对象使用的是运行时生成 Mesh 或 Prefab 内嵌 Mesh，可能无法反查到可回写导入设置的源模型资产。

## 目录

```text
Assets/Editor/AssetTools/AutoSmoothGroupTool.cs
Assets/Editor/AssetTools/AutoSmoothGroupTool.cs.meta
docs/流程图/流程图.html
docs/流程图/流程图.png
安装说明.md
README.md
```
