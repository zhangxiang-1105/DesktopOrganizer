# 内置封面图库设计

## 目标

在收纳夹右键菜单的“编辑封面”下方增加“选择封面”，提供四张用户指定图片作为内置封面。

## 资源包装

- 四张原图复制到 `DesktopOrganizer/Assets/Covers`，使用稳定英文文件名。
- `Build-App.ps1` 通过 C# 编译器 `/resource` 参数将图片嵌入 `DesktopOrganizer.exe`。
- 安装器继续只分发 EXE 和核心 DLL，内置封面不会因安装目录文件被误删而失效。

## 选择窗口

- 新增 `CoverGalleryWindow`，以 2×2 网格显示四张缩略图。
- 单击缩略图即选择并关闭窗口；取消或直接关闭窗口不修改当前封面。
- 图片以 `UniformToFill` 显示，保持窗口尺寸一致。

## 应用封面

- `OrganizerService` 从程序集资源流复制选中图片到 `%LocalAppData%\\DesktopOrganizer\\covers`，随后沿用现有封面路径持久化与渲染。
- “编辑封面”继续选择任意本地图片；“选择封面”只显示四张内置图片。

## 验证

- 构建测试确认 EXE 含四个指定资源名。
- 应用构建、核心测试、安装器检查及 NSIS 打包必须通过。
