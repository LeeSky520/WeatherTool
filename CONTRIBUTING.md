# 贡献指南

感谢你愿意改进 Weather Tool！无论是报告 Bug、完善文档，还是提交代码，都很有价值。

## 行为准则

参与本项目即表示你同意遵守 [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md)。

## 报告问题

请优先使用 Issue 模板：

- 🐛 [Bug 报告](https://github.com/LeeSky520/WeatherTool/issues/new?template=bug_report.yml)
- 💡 [功能建议](https://github.com/LeeSky520/WeatherTool/issues/new?template=feature_request.yml)

提交前请先搜索是否已有同类 Issue。报告中请包含：

1. Windows 版本与 .NET Framework 版本；
2. 复现步骤（查询的城市、国家筛选、点击了哪些按钮）；
3. 期望结果与实际结果；
4. 「日志 / 说明」标签页中的相关日志（**请先删除 API Key 等敏感信息**）；
5. 如涉及界面问题，附截图。

> ⚠️ **不要**在 Issue 中粘贴真实的 API Key。安全相关的问题请按 [SECURITY.md](SECURITY.md) 私下报告。

## 开发环境

| 项目 | 要求 |
| --- | --- |
| 操作系统 | Windows 10 / 11 |
| 运行时 | .NET Framework 4.8 |
| 语言版本 | C# 7.3（`LangVersion` 固定为 7.3，避免使用更高版本语法） |
| UI 框架 | Windows Forms（不使用 WPF / 第三方 UI 库） |
| 依赖 | 仅使用 .NET Framework 自带程序集，**不引入 NuGet 包** |

### 构建

```powershell
# 方式一：Windows 自带编译器（无需安装 SDK）
powershell -ExecutionPolicy Bypass -File .\build.ps1

# 方式二：.NET SDK
dotnet build WeatherTool.csproj -c Release
```

### 测试

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Test
.\tests\WeatherTool.Tests.exe
```

`tests\WeatherTool.Tests.exe` 默认跑**离线**回归；加 `--live` 才会调用 UAPI（读取本机已保存的 Key），请避免在 CI 中运行。

新增解析逻辑时，请优先补充离线用例：`tests/` 下已有 `uapi-openapi.json` 与 `uapi-shenyang-public.json` 等接口快照可复用。

## 代码约定

- **保持零第三方依赖**：新增功能尽量用 BCL 完成。
- **不做数据猜测**：接口未返回的字段保持 `null` / `—`，不要补零或估算。
- **网络与 UI 分离**：请求放在后台线程，UI 线程只做展示，避免界面卡死。
- **异常可读**：错误信息面向用户，写清「发生了什么 + 怎么办」（如 401/403/429 的处理建议）。
- **不改动用户隐私**：不新增遥测、不上传任何本地数据。
- **保持 C# 7.3 兼容**：不使用 `record`、`init`、文件级命名空间等新语法。
- 缩进 4 空格，UTF-8 编码，保持现有文件风格。

## 提交 Pull Request

1. Fork 本仓库并从 `master` 切出特性分支：`git checkout -b feat/your-feature`。
2. 保证 `build.ps1` 与离线测试全部通过。
3. 提交信息建议使用约定式前缀：`feat:`、`fix:`、`docs:`、`refactor:`、`test:`、`chore:`。
4. 在 PR 描述中说明：改了什么、为什么改、如何验证（附截图更佳）。
5. 若是界面改动，请同时提供 100% 与 125% 缩放下的截图。

## 文档

- `README.md`：面向使用者的说明与截图。
- `README.txt`：随 Release 分发的纯文本说明，保持与功能同步。
- `docs/images/`：README 使用的截图，建议宽度 ≥ 1400px。

## 许可证

提交代码即表示你同意以 [AGPL-3.0](LICENSE) 授权你的贡献。
