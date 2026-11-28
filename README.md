<div align="center">
  <img src="docs/images/hero.png" alt="Weather Tool" width="100%">
</div>

<h1 align="center">Weather Tool</h1>

<p align="center">
  <b>Windows 桌面天气工作台</b><br>
  多城市工作区 · 7 天 / 24 小时预报 · 空气质量与预警 · 双城对比 · TXT / Excel / 离线 HTML 导出
</p>

<p align="center">
  <a href="https://github.com/LeeSky520/WeatherTool/actions/workflows/build.yml"><img alt="Build" src="https://github.com/LeeSky520/WeatherTool/actions/workflows/build.yml/badge.svg"></a>
  <a href="https://leesky520.github.io/WeatherTool/"><img alt="Website" src="https://img.shields.io/badge/website-在线主页-1F7A6B"></a>
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D4?logo=windows&logoColor=white">
  <img alt=".NET" src="https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet&logoColor=white">
  <img alt="License" src="https://img.shields.io/badge/license-AGPL--3.0-1F7A6B">
  <a href="https://github.com/LeeSky520/WeatherTool/releases"><img alt="Release" src="https://img.shields.io/github/v/release/LeeSky520/WeatherTool?label=release&color=1F7A6B"></a>
  <a href="https://github.com/LeeSky520/WeatherTool/commits/master"><img alt="Last commit" src="https://img.shields.io/github/last-commit/LeeSky520/WeatherTool?color=1F7A6B"></a>
</p>

---

## 简介

**Weather Tool** 是一个原生 Windows 桌面天气工具：把常看的城市放进同一个工作区，一次查询、一眼对比，然后把结果导出成可以直接发出去的 TXT、Excel 或**独立的离线 HTML 报告**。

它不做账号体系、不上传你的数据、不展示广告，只有一个 EXE 和一份本地缓存。天气与行政区数据统一来自 [UAPI](https://uapis.cn)，API Key 由 Windows DPAPI 加密后保存在当前用户目录。

- **一次看多城**：工作区最多保存 100 个城市，支持批量查询。
- **数据不拼凑**：只展示接口真实返回的字段，缺失值显示 `—`，不补零、不造数、不混入旧天气源。
- **报告能离线**：导出的 HTML 自带样式、温度走势图和双城对比，双击即可在任意浏览器打开。

## 界面速览

<table>
  <tr>
    <td width="50%"><img src="docs/images/app-overview.png" alt="概览"></td>
    <td width="50%"><img src="docs/images/app-forecast.png" alt="未来预报"></td>
  </tr>
  <tr>
    <td align="center"><sub><b>概览</b>：当前天气、体感、湿度、气压与接口字段映射</sub></td>
    <td align="center"><sub><b>未来预报</b>：逐日 7 天 + 逐小时 24 小时</sub></td>
  </tr>
  <tr>
    <td colspan="2"><img src="docs/images/app-compare.png" alt="双城对比"></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><sub><b>双城对比</b>：并排指标 + 自动计算差值，时区与更新时间分别标注</sub></td>
  </tr>
</table>

## 功能特性

| 模块 | 说明 |
| --- | --- |
| 🏙️ 多城市工作区 | 最多保存 100 个城市，勾选后批量查询；不勾选则查询全部 |
| 🔎 城市检索 | 支持中文 / 英文城市名，可按 ISO 两位国家码（`CN`、`JP`、`US`…）筛选 |
| 🇯🇵 地名纠错 | 选择日本时把「大板」纠正为「大阪」，其他国家同名地名不受影响 |
| 🌤️ 实时概览 | 天气、温度、体感、湿度、风向风力、降水、云量、气压、能见度、紫外线 |
| 📅 未来预报 | 最多 7 天逐日预报 + 最多 24 小时逐小时预报，含日出日落、降水概率 |
| 🌫️ 空气质量 | AQI、等级、PM2.5、PM10、O₃、NO₂、SO₂、CO 等按接口返回展示 |
| ⚠️ 预警与生活指数 | 气象预警、18 项生活指数、分钟级降水等可选字段 |
| ⚖️ 双城对比 | 两城并排对照，自动计算 `B - A` 差值，并标注数据时间与 UTC 偏移 |
| 📤 三种导出 | TXT 摘要、Excel 多工作表、独立离线 HTML 报告（带温度走势图） |
| 💾 本地缓存 | 城市与上次查询结果保存在 `%LOCALAPPDATA%\WeatherTool\state.json`，断网也能查看历史快照 |
| 🔐 密钥加密 | API Key 通过 Windows DPAPI 按当前用户加密，不写入源码、EXE、ZIP 或任何导出报告 |

## 快速开始

### 1. 下载

前往 [**Releases**](https://github.com/LeeSky520/WeatherTool/releases) 下载最新的 `WeatherTool-v1.0.0.zip`，解压到任意目录。

```
WeatherTool-v1.0.0/
├── WeatherTool.exe
├── WeatherTool.exe.config
├── README.txt
└── LICENSE
```

> Release 页面另附 `SHA256SUMS.txt`，可用 `certutil -hashfile WeatherTool.exe SHA256` 校验下载是否完整。

双击 `WeatherTool.exe` 即可运行。

> **系统要求**：Windows 10 / 11，.NET Framework 4.8（Windows 10 1903 及以上默认自带）。
> 程序未做代码签名，首次运行可能出现「Windows 已保护你的电脑」提示，点击「更多信息 → 仍要运行」即可。

### 2. 配置 API Key

首次使用请在 [UAPI 控制台](https://uapis.cn) 获取 API Key，然后点击主界面右上角的 **「API 设置」** 粘贴保存。

- Key 通过 Windows DPAPI 加密后保存在 `%LOCALAPPDATA%\WeatherTool\uapi-key.bin`，只有当前 Windows 用户能解密。
- 复制程序到另一台电脑时需要重新配置 Key。
- 若 Key 泄露，请立即在 UAPI 控制台撤销并更换。

### 3. 第一次查询

1. 在左侧输入城市名（如 `北京`、`Osaka`），点击 **搜索**。
2. 从结果中选择**准确的国家 / 地区**，点击 **+ 添加到工作区**。
3. 勾选要查询的城市，点击 **查询选中城市**。
4. 点击城市行查看概览，或切换到「未来预报 / 双城对比 / 空气·预警·生活指数」标签页。

> 提示：`回车` 可直接触发搜索；国内城市优先走行政区编码查询，结果更准确。

## 使用指南

### 城市与工作区

- 工作区上限 **100** 个城市，超出时请先清空不再关注的城市。
- 「清空工作区」只删除城市与缓存，**不会删除 API Key**。
- 同一城市存在多个同名结果时，请依据国家 / 地区 / 坐标选择。

### 双城对比

在「双城对比」页选择城市 A 与城市 B，点击 **刷新对比**：

- 逐项并排展示天气、风向风力、AQI、温度、体感、湿度、降水等；
- 自动计算 `B - A` 差值（不可相减的指标显示 `—`）；
- 分别标注两城的数据更新时间与时区，避免把不同时刻的数据当成同一时刻比较。

### 导出

勾选一个城市导出单城，勾选多个城市导出多城，全部不勾选时导出工作区内所有已有报告；**恰好两城**时自动附带双城对比。

| 格式 | 内容 | 适用场景 |
| --- | --- | --- |
| **TXT** | 天气摘要 + 完整预报 + 接口附加详情 | 聊天软件、日志留存 |
| **Excel (XLSX)** | 当前天气、7 天、24 小时、双城对比、UTC 逐小时对齐、完整详情、说明 | 二次统计、汇报 |
| **HTML** | 独立离线报告：概览卡片、双城对比表、24 小时温度走势图、可展开详情 | 发给同事 / 存档 |

<div align="center">
  <img src="docs/images/report.png" alt="HTML 报告示例" width="88%"><br>
  <sub>导出的离线 HTML 报告：双城对比 + 24 小时温度走势，无需联网即可打开</sub>
</div>

## 数据来源与口径

天气与行政区查询统一使用 **UAPI**：

| 接口 | 地址 |
| --- | --- |
| 天气（当前 / 预报 / 逐小时 / 空气质量 / 预警 / 生活指数） | `https://uapis.cn/api/v1/misc/weather` |
| 行政区检索 | `https://uapis.cn/api/v1/misc/district` |

- 认证方式：`Authorization: Bearer <API Key>`，密钥只发送到 `uapis.cn`，不会出现在 URL 或日志里。
- 免费额度、调用频率与服务条款以 UAPI 官方账户规则为准，本程序不承诺无限免费。
- 接口未返回的指标一律显示 `—` 或留空，**不会补零、造数，也不会混入其他天气源**。
- 接口可能返回「11 分钟前发布」这类相对时间，程序保留原文，不把查询时间冒充为观测时间。
- 国内未带时区的小时预报按 `UTC+08:00` 转换；国际预报仅在时间带明确偏移时做 UTC 对齐。
- 与中央气象台等平台可能存在站点、地区、更新时间与统计口径差异，切换数据源不保证数值完全一致。
- 历史缓存均标注为**非实时**，切换数据源后旧的天气缓存不会参与显示和导出。

## 从源码构建

### 环境

- Windows 10 / 11
- .NET Framework 4.8
- 任选其一：
  - **无需安装 SDK**：使用 Windows 自带的 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`
  - **使用 .NET SDK**（6.0+）：`dotnet build WeatherTool.csproj -c Release`

### 构建与测试

```powershell
# 编译主程序（输出 WeatherTool.updated.exe）
powershell -ExecutionPolicy Bypass -File .\build.ps1

# 编译离线回归测试
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Test
.\tests\WeatherTool.Tests.exe          # 离线回归
.\tests\WeatherTool.Tests.exe --live   # 调用 UAPI 的联机验证（需要本机 Key）
```

> `build.ps1` 输出文件名 `WeatherTool.updated.exe` 是为了避免覆盖正在运行的旧 `WeatherTool.exe`。

### 项目结构

```
WeatherTool/
├── src/
│   ├── Program.cs          # 入口
│   ├── AppForm.cs          # 主窗口：检索、工作区、标签页、交互
│   ├── WeatherApi.cs       # UAPI 客户端：行政区 / 天气请求、缓存与状态
│   ├── Models.cs           # 数据模型与字段映射
│   ├── Exports.cs          # TXT / Excel / HTML 报告生成
│   ├── ApiSettings.cs      # API Key 设置窗口（DPAPI 加密）
│   └── LayoutSettings.cs   # 窗口布局与分栏记忆
├── tests/                  # 离线回归测试与接口快照
├── examples/               # 导出样例（TXT / XLSX / HTML）
├── docs/images/            # README 截图
├── build.ps1               # 免 SDK 构建脚本
├── app.manifest            # DPI 感知与执行级别声明
└── WeatherTool.csproj
```

## 隐私与安全

- **无遥测、无统计、无广告**：程序只在你主动查询时访问 `uapis.cn`。
- **本地优先**：城市列表、缓存、窗口布局都保存在本机 `%LOCALAPPDATA%\WeatherTool\`。
- **密钥隔离**：API Key 使用 Windows DPAPI（当前用户作用域）加密，导出文件与源码中都不包含密钥。
- **明文风险**：`state.json` 中的天气数据为明文，便于排查问题；其中不含 API Key。

安全问题的报告方式请见 [SECURITY.md](SECURITY.md)。

## 常见问题

<details>
<summary><b>提示「Windows 已保护你的电脑」怎么办？</b></summary>

程序未购买代码签名证书。确认文件来自本仓库的 Releases 后，点击「更多信息 → 仍要运行」。如果你不放心，可以按上面的步骤从源码自行构建。
</details>

<details>
<summary><b>返回 401 / 403？</b></summary>

检查 API Key 是否填写正确、是否已在 UAPI 控制台启用、账户额度是否用尽。
</details>

<details>
<summary><b>返回 429？</b></summary>

触发了 UAPI 的频率或额度限制，请稍后再试，或在控制台查看当前套餐。
</details>

<details>
<summary><b>为什么部分指标显示 `—`？</b></summary>

UAPI 未返回该字段（不同地区、不同套餐支持的可选字段不同）。程序坚持「没数据就不显示数字」。
</details>

<details>
<summary><b>城市状态显示「历史缓存」？</b></summary>

当前无法联网或请求失败，正在展示上一次成功查询的快照。重新查询成功后状态会变回「已更新」。
</details>

<details>
<summary><b>换电脑后 Key 不见了？</b></summary>

DPAPI 加密与 Windows 用户绑定，复制程序不会带走 Key。请在新电脑上重新点击「API 设置」。
</details>

## 贡献

欢迎提交 Issue 与 Pull Request。开始之前请阅读 [CONTRIBUTING.md](CONTRIBUTING.md) 与 [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md)。

- 🐛 [报告 Bug](https://github.com/LeeSky520/WeatherTool/issues/new?template=bug_report.yml)
- 💡 [提出建议](https://github.com/LeeSky520/WeatherTool/issues/new?template=feature_request.yml)
- 🔐 安全问题请走私密渠道，见 [SECURITY.md](SECURITY.md)

## 许可证

本项目基于 [GNU Affero General Public License v3.0](LICENSE) 发布，版权归 LeeSky520 所有，完整声明见 [NOTICE](NOTICE)。

你可以自由使用、修改和分发本软件，但分发衍生作品（包括以网络服务形式提供）时必须同样以 AGPL-3.0 开放源代码，并保留版权与许可声明。

## 致谢

- 天气与行政区数据：[UAPI](https://uapis.cn)
- 界面与图表：Windows Forms、System.Drawing
- 感谢所有提交 Issue、反馈问题的使用者

---

<details>
<summary><b>English</b></summary>

**Weather Tool** is a native Windows desktop weather workbench built with WinForms on .NET Framework 4.8. It keeps up to 100 cities in one workspace, batch-queries current conditions, 7-day and 24-hour forecasts, air quality, warnings and life indices from [UAPI](https://uapis.cn), compares two cities side by side, and exports TXT, Excel or a standalone offline HTML report with a temperature chart. The API key is encrypted per Windows user with DPAPI; there is no telemetry and no data leaves your machine except the requests you trigger. Licensed under AGPL-3.0.

</details>
