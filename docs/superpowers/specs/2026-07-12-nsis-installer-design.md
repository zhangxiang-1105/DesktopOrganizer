# Desktop Organizer NSIS 安装器设计

## 目标

将现有 IExpress 自解压安装包替换为标准 NSIS 安装向导。安装向导使用用户提供的校园晚霞照片作为背景，并允许用户在安装时选择程序目录。

## 范围

- 保持产品名称为 `Desktop Organizer`，并在中文文案中使用“桌面收纳夹”。
- 默认安装目录为当前用户的 `%LocalAppData%\\DesktopOrganizer`，用户可通过“浏览”按钮改为任意可写目录。
- 将 `DesktopOrganizer.exe`、`DesktopOrganizer.Core.dll` 与安装所需文件复制到选定目录。
- 创建开始菜单中的程序和卸载快捷方式，并在 Windows 已安装应用列表注册卸载项。
- 安装前关闭正在运行的 `DesktopOrganizer.exe`；卸载时删除程序与开始菜单项，但保留 `organizer.db`。
- 生成的安装包仍输出到 `dist\\DesktopOrganizer-v1.0.0-Setup.exe`。

## 界面与资源

- 使用 NSIS Modern UI 2 的欢迎页、目录选择页、安装进度页和完成页。
- 欢迎页显示 `installer-assets\\welcome.bmp`：由给定 JPG 按 164x314 像素的 NSIS 欢迎页尺寸裁切/缩放生成。安装器文字保持高对比度，避免遮住主要画面。
- 目录页使用 NSIS 原生路径输入框与“浏览…”按钮，保证键盘操作与路径验证行为符合普通 Windows 安装器预期。
- 安装器图标沿用现有 `DesktopOrganizer\\Assets\\AnhuiUniversity.ico`。

## 构建结构

- 新增 `install\\DesktopOrganizer.nsi`，负责安装、卸载、快捷方式和注册表逻辑。
- 新增 `install\\installer-assets\\welcome.bmp`，作为安装向导图片资源。
- `build\\Build-Installer.ps1` 先构建应用，再调用 `makensis.exe` 编译 `.nsi`；未找到 NSIS 时给出明确安装提示。
- 不再使用临时 SED 文件、IExpress 或 `Install.ps1` / `Uninstall.ps1` 作为安装运行时逻辑。

## 错误处理与升级

- 安装失败时由 NSIS 停止并返回非零退出码；构建脚本将该失败向上传递。
- 目录不可写、空间不足或文件复制失败时，由 NSIS 显示错误，不注册不完整的安装。
- 重装到相同目录时覆盖程序文件，不触碰 `organizer.db`。
- 卸载仅删除已知程序文件和卸载程序；用户数据数据库保留。

## 验证

- 运行核心测试和应用构建。
- 运行安装器构建，确认输出 EXE 生成。
- 静态检查 NSIS 脚本含目录选择页、欢迎图、开始菜单项、卸载注册表和数据保留逻辑。
- 在本机以交互方式启动安装器，检查欢迎页背景、路径浏览与安装流程。
