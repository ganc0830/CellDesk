# 格算 · CellDesk

独立 Windows 离线表格软件，C# / .NET 8 WPF，适合预算、清单和小型数值计算。

## 功能与边界

- 单工作表 A—Z、200 行，支持中文、数字、公式及数字/百分比/金额显示。
- 算术、单元格/范围引用，SUM、AVERAGE、MIN、MAX、COUNT、ABS、ROUND。
- 公式栏、矩形复制粘贴、选择区统计、撤销重做和预算示例。
- 本软件 JSON 工作簿保存/打开，UTF-8 CSV 导入与计算值导出。
- 自动恢复与备份；应用内路径输入、确认与错误提示。

双击单元格或 F2 编辑，Enter 写入，Esc 取消。Ctrl+C/V 复制值与粘贴，Ctrl+Z/Y 撤销重做，Shift+方向键扩选。
公式如 `=B2*C2`、`=SUM(D2:D4)`；单引号开头保留文字。
粘贴公式不自动平移相对地址。CSV 不保存公式或显示格式，CSV 中的公式文本不会自动求值。

没有 XLSX、多工作表、图表、云协作、宏、脚本和网络函数，不是完整 Excel 兼容实现。
内部使用 double；每格最多4096字符、文件10MB、依赖128层、解析64层，计算有访问预算。
自动恢复仅保存当前表，打开其他表前应将需要保留的内容保存为独立副本。撤销最多30步，重启不保留。

## 下载与运行

从 [Releases](https://github.com/ganc0830/CellDesk/releases) 下载 Windows x64 ZIP，解压运行 `CellDesk.exe`。
需要 [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)，不是自包含单文件。
EXE/DLL 使用发布者证书签名，本机验证有效；其他电脑信任和安全提示可能不同。

数据默认 `%LOCALAPPDATA%/CellDesk/data`，进程环境变量 `CELLDESK_DATA` 可指定目录。
不自动迁移开发版数据；发布包不包含个人工作簿。

## 从源码构建与自检

Windows 与 .NET 8 SDK：

```powershell
dotnet publish src/CellDesk.csproj -c Release -r win-x64 --self-contained false -o publish
$report = Join-Path $PWD 'self-tests.txt'
$process = Start-Process ./publish/CellDesk.exe -ArgumentList @('--self-test', ('"' + $report + '"')) -Wait -PassThru
if ($process.ExitCode -ne 0) { throw 'Self-tests failed' }
Get-Content $report
```

构建无需私人证书，默认未签名。自检数据和审计文件位于系统临时目录 CellDesk-tests 的独立子目录。

## 验证范围

1.0.1 仅修改可移植数据/自检路径及版本号，界面和算法沿用 1.0。
64 项检查覆盖公式、循环/边界、CSV、存档恢复及300组固定种子算术。
1.0 已在本机实测公式依赖重算、复制粘贴、撤销重做、JSON/CSV、自定义窗口和双击启动；1.0.1 未重新完整 GUI 回归。
未验证全新 Windows、所有 DPI 或外部表格兼容性。

源码与 GC 图标为本项目自有内容。仓库未附加开源许可证，公开可见不等于授予额外再许可权。
