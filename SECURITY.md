# 安全策略

## 支持的版本

| 版本 | 支持状态 |
| --- | --- |
| 1.0.x（最新 Release） | ✅ 接收安全更新 |
| 更早的构建 / 自行修改的版本 | ❌ 请先升级到最新 Release |

## 报告安全问题

**请不要通过公开 Issue 报告安全漏洞。**

请使用 GitHub 的私密报告渠道：

👉 [Report a vulnerability](https://github.com/LeeSky520/WeatherTool/security/advisories/new)

或在仓库的 **Security → Advisories** 页面新建草稿安全公告。如果无法使用该渠道，可发送邮件至 `1801440779@qq.com`，标题注明 `[WeatherTool Security]`。

报告中请尽量包含：

- 受影响的版本（Release 标签或提交哈希）；
- 复现步骤与影响范围（例如：密钥泄露、任意文件写入、远程代码执行）；
- 若可能，提供最小复现或 PoC。

我们会在 **7 天内**确认收到，并在修复发布后致谢（如你愿意署名）。

## 安全设计说明

- **API Key 存储**：通过 Windows DPAPI（`ProtectedData`，当前用户作用域）加密后写入 `%LOCALAPPDATA%\WeatherTool\uapi-key.bin`。密文只能由同一 Windows 用户在同一台机器上解密。
- **传输**：仅使用 HTTPS 与 `uapis.cn` 通信；密钥放在 `Authorization: Bearer` 请求头，不写入 URL，也不会进入日志。
- **导出文件**：TXT / Excel / HTML 报告中**不包含** API Key。
- **本地数据**：`state.json` 保存城市列表与天气缓存（明文），不含凭据；如需彻底清除，删除 `%LOCALAPPDATA%\WeatherTool\` 目录即可。
- **无遥测**：程序不收集、不上传任何使用数据。

## 用户注意事项

- 只从本仓库的 **Releases** 下载可执行文件；第三方转发的 EXE 可能被篡改。
- 程序未做代码签名，Windows SmartScreen 可能提示「未知发布者」。如不放心，请按 README 从源码自行构建。
- API Key 视同密码：不要截图、不要提交到仓库、不要粘贴到 Issue。若怀疑泄露，请立即在 UAPI 控制台撤销并重新生成。
- 不要把 `%LOCALAPPDATA%\WeatherTool\uapi-key.bin` 复制给他人或上传到网盘。
