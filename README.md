# OpenSSH 服务开关

OpenSSH-Toggle 是一个轻量的 Windows 图形工具，用一个开关管理本机 Windows OpenSSH Server（`sshd`）的运行状态与开机自启。**服务启停和开机自启是两个独立选项**，界面不会把“停止服务”误做成一并禁用开机启动。

开发者：RainyNight · 许可证：[MIT](LICENSE)

![OpenSSH 服务开关：服务已停止，开机自启已关闭](assets/preview-stopped.png)

![OpenSSH 服务开关：服务运行中，开机自启已关闭](assets/preview-running.png)

## 功能

- **主按钮开启/关闭服务**：读取到 `sshd` 已停止时显示绿色“开启服务”，运行中时显示红色“关闭服务”。开启会启动服务并确认其进入 `Running`；关闭只停止服务并确认其进入 `Stopped`。
- **独立的开机自启开关**：开启后把 `sshd` 的启动类型设为自动（`Automatic`），关闭后设为手动（`Manual`）。操作时服务正在运行或已经停止都保持当前运行状态，切换自启不会顺带启动或停止 SSH。
- **状态实时可见**：显示运行中、已停止、正在启动、正在停止等状态，每 1.5 秒读取一次系统状态；操作进行中暂时锁定按钮和开关，避免并发修改。
- **明确的异常状态**：未安装 `sshd` 时显示“未安装”，缺少权限或读取失败时显示对应提示，不会假装切换成功。

> 本工具只是 Windows 服务的图形前端，不会安装 OpenSSH Server，也不会修改 `sshd_config`、用户账号、密钥、防火墙规则或端口。开启服务意味着本机 SSH 服务按现有配置监听，请自行确认账号认证和防火墙安全。

## 系统要求

- Windows 10 / 11。
- 已安装并注册名为 `sshd` 的 Windows OpenSSH Server 服务。可在“设置 → 系统 → 可选功能”中安装 OpenSSH 服务器；本文不自动完成该安装。
- 修改服务与 `HKLM\SYSTEM\CurrentControlSet\Services\sshd` 需要管理员权限。程序清单声明 `requireAdministrator`，启动时会请求 UAC 提权。
- 运行不需要 .NET SDK；系统自带的 .NET Framework 4.x 即可。

## 使用

1. 运行构建产物 `dist\OpenSshToggle.exe`，在 UAC 提示中允许管理员权限。程序不会常驻托盘，也没有后台服务或额外驱动。
2. 查看顶部状态卡：绿色“运行中”或灰色“已停止”。
3. 点击主按钮开启或关闭 `sshd`，等待状态卡刷新为最终结果。失败时会弹出系统错误信息。
4. 用底部“开机自启”开关独立控制 Windows 启动时是否自动启动 `sshd`。它只更改启动类型，不会立即启动已经停止的服务。
5. 直接关闭窗口即可；关闭界面不会自动停止或启动 SSH 服务。

主界面不显示版本号，可在可执行文件的“属性 → 详细信息”里查看产品版本；本项目当前为 **1.4.2**，文件版本为 `1.4.2.0`，开发者为 RainyNight。

## 构建

在仓库根目录执行：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

脚本仅使用 Windows 自带的 .NET Framework 4.x `csc.exe` 和 `System.Drawing`、`System.Windows.Forms`、`System.ServiceProcess`，不需要 Visual Studio、NuGet 或第三方依赖。默认输出：

```text
dist\OpenSshToggle.exe
```

要把编译结果另存到指定文件位置，可传入 `-Destination`（不会默认写入桌面）：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Destination C:\Tools\OpenSshToggle.exe
```

发布程序未做数字签名，Windows SmartScreen 可能提示未知发布者。图标、清单和版本信息均已包含在可执行文件中，运行时不依赖仓库里的图片或脚本。

## 自动化测试

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\test.ps1
```

测试先用 `build.ps1` 编译正式程序，再在临时目录编译并运行 `tools\SmokeTests.cs`，结束后删除临时文件。覆盖内容包括：

- 版本、产品名、开发者与版权元数据；
- `IsAutoStart` 对系统启动类型 0/1/2/3/4 的映射；
- 服务状态文本映射及关键操作入口存在性；
- 窗口尺寸、标题、初始只读/禁用状态、1.5 秒轮询间隔和卡片结构。

> **安全说明：**以上自动化测试不会调用 `EnableService`、`DisableService`、`SetAutoStart` 或 `RunSc`，不会启动/停止真实 SSH 服务，也不会修改注册表启动类型。真实服务操作需要管理员权限和已安装的 `sshd`，请在测试机上人工验证：分别在“运行中/已停止”状态切换开机自启、开启/关闭服务，确认网络 22 端口监听状态随之变化。仓库不包含会未经确认直接改写本机服务状态的危险自测脚本。

## 项目结构

```text
src/
  Program.cs           WinForms 界面、自绘控件、状态读取、sshd 启停与 sc.exe 调用
  app.manifest         管理员权限、DPI 感知和 Windows 公共控件清单
assets/
  app.ico              应用图标
  preview-stopped.png  已停止状态预览
  preview-running.png  运行中状态预览
tools/
  SmokeTests.cs        无副作用的冒烟与规则测试
build.ps1              编译脚本，可选用 -Destination 输出到其他位置
test.ps1               编译正式程序并运行安全测试
LICENSE                MIT 许可证
```

## 实现说明

- 运行状态由 `System.ServiceProcess.ServiceController` 读取；启停调用 Windows 服务控制管理器。
- 启动类型通过 `sc.exe config sshd start= auto|demand` 修改，并回读注册表 `Start` 值确认；`2` 为自动，`3` 为手动。若发现旧配置把服务保留为 `4`（Disabled），主按钮会先恢复为 `demand` 再启动，以便服务可以运行。
- 界面采用 C# 5 兼容语法和手工 DPI 缩放，目标框架为 .NET Framework 4.x，`AnyCPU` 编译为无控制台窗口的 `winexe`。

## 版本

- **1.4.2**：首次以 MIT 许可证开源；统一开发者/版权元数据；整理为标准源码项目与无副作用测试脚本；构建不再默认覆盖桌面文件。
- **1.4.1**：作为原始单文件工具的最后版本，支持固定的启停与开机自启独立控制、实时状态读取和错误提示。

## 贡献

欢迎提交 Issue 和 Pull Request。提交前请运行 `test.ps1`；涉及真实服务操作的修改请附 Windows 版本、OpenSSH Server 版本、执行前后的 `Get-Service sshd` 状态与最小复现步骤。请勿在 Issue 日志中公开密码、私钥、公网 IP 或不希望公开的本机用户名。参与贡献即视为按 MIT 许可证授权。

## 许可证

本项目采用 [MIT License](LICENSE)，Copyright © 2026 RainyNight。
