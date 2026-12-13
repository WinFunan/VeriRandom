# DownStream_Change.md — VeriRandom 相对上游 SecRandom 的改动台账

> **这份文件是本分支的强制维护项。**
>
> 本仓库是 [SECTL/SecRandom](https://github.com/SECTL/SecRandom) 的开源分支（VeriRandom）。相对上游的每一处**行为、文件、资源、CI、法务文档**改动都必须登记在这里，否则下一次同步上游时会被静默覆盖或产生难以定位的冲突。
>
> **规则：任何一次改动，只要它新增/重命名/删除了文件，或改变了上游已有文件的行为与文案，就必须在同一个改动里更新本文件。** 未登记的改动视为未完成。

---

## 0. 使用与同步方式

- 上游 remote：`https://github.com/SECTL/SecRandom.git`
- 本仓库：`https://github.com/WinFunan/VeriRandom.git`
- 同步时先看本文件「§8 上游同步注意」，再执行 upstream merge/rebase，并逐条确认本文件登记的内容仍然存在。
- 本文件按「改动主题」而非「提交顺序」组织；新增改动请追加到对应主题，并在文件顶部的「变更索引」中同步。

### 变更索引

| # | 主题 | 影响范围 | 与上游冲突风险 |
|---|------|----------|----------------|
| 1 | 品牌与显示名称改为 VeriRandom | 程序集元数据、窗口标题、移动端清单、CI bundle 名、本地化资源、README | 低（多为文案） |
| 2 | 分支声明、CLA 与治理文档 | README / About / CONTRIBUTING / CLA / PR 模板 / `ChangeLog.md` 自有更新日志 | 低 |
| 3 | NIST Beacon 熵源与 Up/Own 双链证明 | 新增验证路径、配置项、自有证明文件格式 | **高**（动了证明链路与落盘格式） |
| 4 | 遥测与在线状态默认关闭 + SECTL 披露 | 隐私配置默认值、OOBE 法务页、隐私设置页 | 中 |
| 5 | 自动更新禁用（保留能力） | Core 常量、更新调度/入口、更新设置页 | 中 |
| 6 | CI 与构建修复 | `build_publish.yml`、Android 版本号、密钥脚本 | **高**（同一文件多处改） |
| 7 | TSA 时间戳改为可显式关闭 + 沃通隐私提示 | 验证设置页、时间戳客户端、OOBE 隐私政策提示 | 中高（改了验证链路的网络行为开关） |
| 8 | 新增「自有参考链（Own）」补充声明 | 新增 `*.ownproof.json`、自有链头、完整性报告字段 | **高**（新增落盘格式） |
| 9 | 跨境数据传输闸门 + 抽取上传改为无默认二选一 | 新增枚举/配置、OOBE 与设置页、6 类 SECTL 出网路径、`SectlAuthService`/`SectlHeartbeatService`/`PlatformVersionReportService` 构造函数 | **高**（改动了所有出境路径的开关语义，并与上游的令牌轮换重写叠加） |
| 10 | 「仅 TOTP」单一验证：先禁用，现放开并在启用时明确提示 | `GlobalConstants` 默认值、`SecurityService`/`SecurityCredentialStore`、安全设置页与验证对话框、桌面启动参数 | 中（改了安全验证的判定条件与提示） |
| 11 | 自有标识改名 | 包名、URI、可执行名、安装包标记、安装器、单实例名、macOS/Linux 路径；收尾需改写 §7 禁止改名表 | **高**（改动产品身份与全部兼容契约） |
| 12 | 桌面资源覆盖加载器健壮性修复 | `OverlayAssetLoader`、桌面 `Program` 启动资源诊断 | 中（修的是启动期字体加载失败） |
| 13 | 普通模式证明可信度评分 | 新增 Core 评分器与测试、验证设置页新增评估区块 | 中（新增功能，不动既有证明格式） |
| 14 | 强化文件完整性校验：分离签名 | 新增 Core 签名/摘要与测试、`SecuritySettingsConfig.ConfigIntegrityMode` | 中（新增能力，默认仍为本地指纹） |

---

## 1. 品牌与显示名称：对外 VeriRandom、对内 SecRandom

**意图**：用户可见的产品名统一为 VeriRandom；产品身份类标识（包名、URI、可执行名、安装目录等）同样自有，边界见 §7。

**新增文件**：无

**修改文件**：

| 文件 | 改动 |
|------|------|
| `AssemblyInfo.cs` | `AssemblyTitle` / `AssemblyProduct` → `VeriRandom` |
| `SecRandom/App.axaml` | macOS `NativeMenuItem Header` → `VeriRandom` |
| `SecRandom/App.axaml.cs` | 主窗口 / 设置窗口 / 闪抽窗口 `Title`、启动失败文案、启动日志行 → `VeriRandom` |
| `SecRandom/Views/MainView.axaml` | `Header` 与标题 `TextBlock` |
| `SecRandom/Views/SettingsView.axaml` | 标题栏 `TextBlock` |
| `SecRandom/Views/FloatingWindow.axaml` | `Title` |
| `SecRandom/Services/ViewEngine/DesktopViewHostProvider.cs` | 默认窗口 `Title` |
| `SecRandom/Services/Desktop/TaskBarIconService.cs` | 托盘 `ToolTipText` |
| `SecRandom/Services/Desktop/DesktopIntegrationService.cs` | macOS URL handler 的 `CFBundleName`、`CFBundleURLName`；Linux autostart `.desktop` 的 `Name=` |
| `SecRandom/Services/CrashRecovery/CrashRecoveryRuntime.cs` | 崩溃报告标题 |
| `SecRandom.Core/Services/SingleInstance/SingleInstanceService.cs` | IPC 未就绪提示文案 |
| `SecRandom/Services/Updates/UpdateNotificationService.cs` | 更新通知标题（Windows toast / macOS / Linux） |
| `SecRandom.Android/Properties/AndroidManifest.xml` | `android:label` |
| `SecRandom.Android/SecRandom.Android.csproj` | `ApplicationTitle` |
| `SecRandom.Android/Storage/SecRandomDocumentsProvider.cs` | 根名称与标签兜底 |
| `SecRandom.iOS/SecRandom.iOS.csproj` | `ApplicationTitle` |
| `SecRandom.iOS/Info.plist` | `CFBundleDisplayName`、`CFBundleName`、相机用途说明 |
| `SecRandom.Launcher/Program.cs` | 控制台错误文案 |
| `.github/workflows/build_publish.yml` | macOS bundle 的 `CFBundleName`/`CFBundleDisplayName` 与 iOS 断言 |
| `SecRandom/Langs/**/Resources*.resx` | 产品名文案（Common / CrashRecovery / FirstRunOobe / Mobile / SettingsView / Notification / Plugins·Overview） |
| `README.md`、`resources/README_EN.md`、`resources/README_JA.md` | 标题、徽章仓库、下载/社区/贡献者分段（见 §2） |

**注意**：§7 把标识分成两类——**产品身份类**已改为自有（包名、`verirandom://`、`VeriRandom.Desktop.exe`、`VeriRandom.package.json`、`.VeriRandom.safety.key`、单实例名、安装目录等），而 **`SecRandom Sync`、`SecRandom4Ci`、`fair.sectl.cn`/`sectl.cn`、插件市场索引、上游仓库链接**属于上游服务或外部契约，必须保持 `SecRandom`。

---

## 2. 分支声明、CLA 与治理文档

**意图**：明确本产品是 SecRandom 的分支，不是 SecRandom 本身；并为贡献建立许可授权机制。

**新增文件**：

| 文件 | 说明 |
|------|------|
| `CLA.md` | 贡献者许可协议（**简体中文为权威版**），v1.0，生效日期 2026-10-02，适用中国法律、湖南省宁乡市人民法院 |
| `resources/CLA_EN.md` | 英文参考译文（声明以中文为准） |
| `resources/CLA_JA.md` | 日文参考译文（声明以中文为准） |
| `.github/pull_request_template.md` | PR 模板，自动带入中英双语 CLA 签署声明 |
| `ChangeLog.md` | 本仓库**自有**的、面向用户的更新日志（只追加、按版本发布时间组织）。与上游 `CHANGELOG/`（随上游同步带来的核心日志）和 `DownStream_Change.md`（分歧工程台账）构成三文件边界：发版写 `ChangeLog.md`，分歧必须已登记在本文件；只出现在 `ChangeLog.md` 而未登记本文件 = 未完成的改动 |

**修改文件**：

| 文件 | 改动 |
|------|------|
| `README.md` / `resources/README_EN.md` / `resources/README_JA.md` | 标题改 VeriRandom；加入 `> [!IMPORTANT]` 分支声明；徽章/下载/社区/贡献者拆分为「本仓库」与「上游」两段；移除 Star History；版权改为 WinFunan + SECTL |
| `SecRandom/Views/SettingsPages/About/AboutSettingsPage.axaml` | `S_App` 头部改 VeriRandom；新增 `S_App_ForkNotice` 行 |
| `SecRandom/Langs/SettingsPages/About/Resources{,.en-US,.ja-JP}.resx` + `Resources.Designer.cs` | 新增 `S_App_ForkNotice` / `M_App_ForkNotice` |
| `CONTRIBUTING.md` / `resources/CONTRIBUTING_EN.md` / `resources/CONTRIBUTING_JA.md` | 标题与正文改 VeriRandom；加入 CLA 小节与签署语；Issue 与 clone 指向本仓库；保留 `upstream` remote 说明 |
| `SecRandom/Views/SettingsPages/About/AboutSettingsPage.axaml(.cs)` + `Langs/SettingsPages/About/Resources{,.en-US,.ja-JP}.resx` + Designer | About 页按当前 README 重组：原 `S_Author`（上游作者/组织/爱发电/哔哩哔哩）整块改为**默认折叠**（`IsExpanded="False"`）并补上 README 的「对上游仓库支持与社区」入口（QQ 群 833875216、QQ 频道、邮箱、官方文档、DeepWiki、上游贡献指南），首行加入范围说明；在原位置新增 `S_Community`（本分支自己的 QQ 群 768421833、邮箱、哔哩哔哩、Issue、贡献指南，全部指向本仓库）。横幅改为本分支自有文件名 `verirandom-banner-{cn,en,ja}.png`（缺失时 `BannerSource` 为 `null`，界面显示带说明的占位框；补资源后自动替换，无需改代码），社区图片同样先放占位。**同时移除贡献者头像的外链预加载**（原实现按接口返回的 `avatar_url` 逐张下载 GitHub CDN 图片并渲染，属供应链面），改为本地 `FluentIcon`，整行保留为跳转到该贡献者 GitHub 主页的链接；`GitHubContributor` 随之去掉 `Avatar`/`AvatarUrl`/`LoadAvatarAsync` 与 `INotifyPropertyChanged`；贡献者抽屉改为**同时拉取本仓库与上游**两个仓库的贡献者，按 GitHub 登录名合并、提交数相加后排序，说明文案同步更新 |

**CLA 的边界（必须保持）**：
- 只约束**签署它的贡献者**的新贡献，不能追溯既有贡献。
- **不能**改变上游 GPLv3 代码的许可证；整体分发仍须满足 GPLv3。
- 调整出站许可前必须提前 ≥30 天公示。
- About 页的作者/组织/鸣谢署名行仍指向上游，属于署名性质，**不要**改成 VeriRandom。

---

## 3. NIST Beacon 熵源与 Up/Own 双链证明

**意图**：在普通模式引入「外部信标熵源」开关，用已发布的 NIST Beacon 脉冲派生抽取种子，使主持人无法注入自定义熵；同一脉冲内用从 0 开始、公差为 1 的序号保证不重复取样。
证明改为**双链双文件**：Up（上游兼容，不含信标）与 Own（自有参考声明）。

**Up 链（`*.srproof.json`，上游兼容）**：
- **不再包含信标字段**。`DrawProof.Beacon` 仅保留读取旧文件的能力，写盘时由 `DrawProofExportService.Save` 置空（`proof with { Beacon = null }`），`WitnessClient.AttestAsync` 也继续在提交体内置空，保证提交/回执/签名摘要的字节形态与上游一致。
- 信标校验改走**预设**：`BeaconPulsePeriodPolicy.Match(stampedAt, pulseTimeStamp, periodSeconds)` 用 TSA 令牌的时间确定周期，接受「当周期脉冲」或「容差内的上一周期脉冲」（`TolerancePeriods = 1`，另有 60 秒时钟偏移容差）；脉冲由权威端点重新抓取，再按同一 KDF 重新派生种子。

**Own 链（`*.ownproof.json`，与 Up 同目录同基名）**：
- **仅在启用信标熵时**写入；它是补充来源，**不提供**额外密码学可信度，也**不参与**公平性判定。
- 每个节点含：所依赖的 Up 节点（`Up.ChainIndex` / `Up.ChainHash`，另存 `Up.ProofHash` 供声明）、信标 `PulseIndex`、同脉冲内的种子递增因子 `Beacon.Sequence`、完整已签名脉冲副本、自身链位置，以及**自身 RFC 3161 令牌**。
- 节点哈希 `OwnProofChainStore.ComputeSelfHash` 覆盖 `(index, prevHash, Up.ChainIndex, Up.ChainHash, PulseIndex, Sequence)`，因此不能被事后改指向另一次抽取。
- **令牌顺序**：Own 的 TSA 令牌**先于** Up 链的令牌申请（`DrawProofAttestationService.TimestampOwnProofAsync` 是队列条目的第一阶段），用于说明参考节点不是「抽取完成、Up 已被盖章之后」补加的。
- 复核要求：同一脉冲的 `Sequence` **从 0 开始、公差为 1、单调递增**；结果只作为 `ProofIntegrityReport.OwnReference` 参考声明，`IsHealthy` **不**受其影响。

**新增文件**：

| 文件 | 说明 |
|------|------|
| `SecRandom.Core/Models/Verification/BeaconPulse.cs` | 脉冲 DTO |
| `SecRandom.Core/Services/Verification/BeaconSeedDerivation.cs` | 纯函数种子派生 `SHA256("SecRandomBeacon/v1" ‖ pulseIndex ‖ chainIndex ‖ outputValue ‖ sequence)` |
| `SecRandom.Core/Services/Verification/BeaconSequencePolicy.cs` | 每脉冲序号策略（新脉冲从 0，同脉冲 +1，拒绝回退/同索引异值） |
| `SecRandom.Core/Services/Verification/BeaconEndpointPolicy.cs` | 端点校验（默认官方 NIST v2，远程必须 HTTPS） |
| `SecRandom.Core/Services/Verification/BeaconPulsePeriodPolicy.cs` | 周期预设：按 TSA 时间判定脉冲属当周期/容差内上一周期/超出容差 |
| `SecRandom.Shared/Models/Verification/OwnProof.cs` | Own 合约：`OwnProof` / `OwnProofUpReference` / `OwnProofChain` |
| `SecRandom/Services/Verification/OwnProofChainStore.cs` | 自有参考链头（`data/proofs/own-chain-head.json`）与节点哈希 |
| `SecRandom/Services/Verification/OwnProofExportService.cs` | `OwnProofPaths`（同名基名换扩展名）+ Own 文件读写、孤儿清理、移除登记 |
| `SecRandom/Services/Verification/BeaconContracts.cs` | `INistBeaconClient`、`BeaconSeedReservation`、`BeaconEntropyException` |
| `SecRandom/Services/Verification/NistBeaconClient.cs` | 脉冲抓取与形状校验 |
| `SecRandom/Services/Verification/BeaconEntropyProvider.cs` | 序号锚点持久化（`data/proofs/beacon-state.json`，原子替换 + 信号量） |
| `SecRandom.Core.Tests/BeaconEntropyTests.cs` | 派生/序号/端点/客户端/Provider 测试 |

**修改文件**：

| 文件 | 改动 |
|------|------|
| `SecRandom.Shared/Models/Verification/DrawProof.cs` | 新增可选 `Beacon` 字段与 `DrawProofBeacon`；**不进入** `ComputeAttestedProofHash` |
| `SecRandom.Core/Models/SubConfigs/General/VerificationSettingsConfig.cs` | 新增 `BeaconEntropyEnabled`、`BeaconEndpoint` |
| `SecRandom/Services/Verification/VerificationDrawCoordinator.cs` | 普通模式且开关开启时改用信标种子，并把信标元数据写入证明 |
| `SecRandom/Services/Verification/WitnessClient.cs` | 提交给服务端前剥离 `beacon` 字段，保持请求结构不变 |
| `SecRandom/App.axaml.cs` | 注册 `INistBeaconClient` 具名 HttpClient 与 `BeaconEntropyProvider` 单例 |
| `SecRandom/Views/SettingsPages/General/VerificationSettingsPage.axaml(.cs)` | 开关、端点输入、拉取信标按钮与状态 |
| `SecRandom/Langs/SettingsPages/General/Verification/Resources{,.en-US,.ja-JP}.resx` + Designer | 新增 9 个键 |
| `SecRandom.Core.Tests/PluginDrawServiceTests.cs` | 注册信标桩，满足新构造参数 |

**必须保持的约束**：种子只由信标派生（不掺本地随机/时钟/输入哈希）；信标不可用时**抽取失败**，绝不回退本地种子；序号在返回种子前先落盘。

---

## 4. 遥测与在线状态默认关闭 + SECTL 披露

**意图**：本分支默认不上报；凡暴露开关处均说明数据流向 SecRandom/SECTL；并单独披露 SECTL 是独立主体。

**修改文件**：

| 文件 | 改动 |
|------|------|
| `SecRandom.Core/Models/SubConfigs/General/PrivacySettingsConfig.cs` | `SentryTelemetryEnabled` 默认 `false`、`OnlineStatusMode` 默认 `Off`（遗留配置仍按原值迁移） |
| `SecRandom.Core/Models/SubConfigs/General/BasicSettingsConfig.cs` | 新增 `AcceptedSecRandomServicesVersion` |
| `SecRandom/Services/FirstRun/FirstRunOobeService.cs` | 新增 `CurrentSecRandomServicesVersion = 1`；`Complete(bool secRandomServicesAccepted)` 仅在勾选时记录该版本；**不**再把该版本纳入 `IsPrivacyPolicyOnlyRequired()`（该确认改为可选、按需补签） |
| `SecRandom/ViewModels/FirstRunOobeViewModel.cs` | 新增 `AcceptedSecRandomServices` / `IsSecRandomServicesRequired`；**不**纳入 `CanContinue` / `FinishAsync`（可选项不阻塞流程）；完成后按勾选状态传递给 `Complete(...)` |
| `SecRandom/Views/FirstRunOobeWindow.axaml` | 隐私页新增数据流向提示；法务页新增 SECTL 披露折叠区（条款 + 免责声明 + SecRandom 隐私政策）；新增加粗「（可选）」说明与非必选勾选 |
| `SecRandom/Views/FirstRunOobeWindow.axaml.cs` | 监听隐私开关：启用遥测/在线状态时强制走 SECTL 补签弹窗，拒绝则回退开关 |
| `SecRandom/Langs/FirstRunOobe/Resources{,.en-US,.ja-JP}.resx` + Designer | 政策改为默认关闭并注明数据流向；新增 `SecRandomPrivacyPolicy`（含 v3.0.0 前置说明）、`C_SecRandomServicesTitle/Clause/Disclaimer/Accept`、`C_SecRandomServicesOptionalNote`、`C_SecRandomServicesAcceptOptional`；`C_PrivacyEncouragement` → `C_PrivacyDataDestination`；`C_LegalDescription` 改默认关闭 |
| `SecRandom/Langs/SettingsPages/General/Privacy/Resources{,.en-US,.ja-JP}.resx` | 两条说明追加「数据将被发送给 SecRandom 与 SECTL」 |
| `SecRandom/Views/SettingsPages/General/PrivacySettingsPage.axaml.cs` | 监听隐私开关：启用遥测/在线状态时强制走 SECTL 补签弹窗，拒绝则回退开关 |
| `SecRandom/Langs/SettingsPages/General/Verification/Resources{,.en-US,.ja-JP}.resx` + Designer | 重写 `M_ModeConfirmFormal`（上游说明 + 标点调整 + 注释）；新增 `M_ModeConfirmFormalNoticeTitle` / `Notice` / `Warning`（加粗）与 `C_ModeConfirmSecRandomServices` |
| `SecRandom/Views/SettingsPages/General/VerificationSettingsPage.axaml.cs` | 正式公证确认弹窗改为分段渲染（正文 + 加粗「注意」+ 正文 + 加粗结论）；当尚未补签时在同一弹窗内追加 SECTL 条款/免责声明与**必选**勾选，两项都勾选才可切换；确认按钮由 `ConfirmDialogGate` 强制 5 秒后才可点击 |

**新增文件**：

| 文件 | 说明 |
|------|------|
| `SecRandom/Services/Consent/SecRandomServicesConsent.cs` | SECTL 在线服务确认的共享实现：`IsRequired` / `MarkAccepted` / `AppendDisclosure` / `EnsureAsync`（二级弹窗，不能静默通过，确认按钮 5 秒后才可点击） |
| `SecRandom/Helpers/ConfirmDialogGate.cs` | 强制阅读门：`MinimumDisplay = 5s`，确认按钮在最短显示时间结束且所有必选勾选完成前保持禁用；正式公证切换弹窗与该 SECTL 补签弹窗都用它，调用方不得缩短该时长 |

**行为**：
- OOBE 中该确认**可选**，勾选才记录版本；未勾选则保持未接受。
- 触发**强制补签**的两个时机：切换到「正式公证」模式；启用 Sentry 遥测或在线状态（≠ Off）。两处都通过同一个二级确认弹窗完成，拒绝则回退对应操作。
- 涉密弹窗的确认按钮受 `ConfirmDialogGate` 约束：弹窗显示满 5 秒且必选勾选全部完成后才可点击，避免瞬时反射式确认；切换回普通模式的同一弹窗也适用。
- 中文文案按项目规范去掉了中文句号 `。`（改为 `；` 或分句）；如需保留原文标点属上游同步时需注意的差异。

**连带影响**：`OnlineStatusMode == Off` 同时关闭 `PlatformUsageReportService`（使用统计）。

---

## 5. 自动更新禁用（保留能力）

**意图**：更新发现仍指向上游 `SECTL/SecRandom` 的元数据与清单，本分支绝不能拉取上游二进制；因此默认关闭更新，等本仓库自建服务后再开启。

**修改文件**：

| 文件 | 改动 |
|------|------|
| `SecRandom.Core/GlobalConstants.cs` | 新增 `UpdatesEnabled = false`（唯一开关） |
| `SecRandom/Services/Updates/UpdateScheduler.cs` | 禁用时直接返回（hosted service 仍注册） |
| `SecRandom/Services/Updates/UpdateCenterService.cs` | 新增 `UpdatesDisabled()` 守卫；四个入口 no-op；`CanCheck`/`CanDownloadAndInstall`/`CanApplyUpdate`/新增 `IsSupported` 反映禁用态 |
| `SecRandom/Views/SettingsPages/Update/UpdateSettingsPage.axaml` | 强制检查项绑定 `IsSupported` |
| `SecRandom/Langs/SettingsPages/Update/Resources{,.en-US,.ja-JP}.resx` + Designer | 新增 `M_UpdatesDisabled` |

**恢复方式**：把 `GlobalConstants.UpdatesEnabled` 改回 `true`，并把 `UpdateCenterService`（及移动端 `MobileUpdateService`，当前未注册）的 `Repository` / 元数据 URL / 镜像前缀 / 清单文件名换成本仓库，同时用自建私钥签新清单。

---

## 6. CI 与构建修复

**意图**：让无 tag 的新 fork 也能跑通构建；Android 尚无签名密钥时可降级；PluginSDK 版本主号与 API 主号保持一致。

**新增文件**：

| 文件 | 说明 |
|------|------|
| `scripts/generate-android-keystore.ps1` | 生成本仓库自有 Android 发布密钥并打印需要配置的四个 secret。**keytool 调用必须把 stderr 并进宿主输出**：Java 工具把提示写到 stderr，而脚本开头是 `$ErrorActionPreference='Stop'`，stderr 会被转成终止性 `NativeCommandError`，且**中断发生在密钥写盘之前**——每次运行都会失败且不留产物。workflow 里的两步 keytool 校验本来就用 `2>&1`，此处与之保持一致，不得"简化"掉。**默认输出目录必须锚定在仓库根**（`Split-Path -Parent $PSScriptRoot` 再拼 `artifacts/android-keystore`），不能用相对路径——以管理员身份按绝对路径调用时当前目录是 `C:\Windows\System32`，相对默认值会被解析成 `C:\Windows\System32\artifacts` 并因权限被拒 |

**修改文件**：

| 文件 | 改动 |
|------|------|
| `.github/workflows/build_publish.yml` | ① 四处 `Get Latest Tag` / `Get Version` 增加无 tag 兜底（`try/catch` / `|| true`，回退 `git tag --sort=-v:refname`，再回退**主号取自 `PluginApiVersions.Current`** 的 `<major>.0.0-dev`）；② Android 四个签名 secret 缺失时改为告警 + debug 签名，产出 `-android-<arch>-unsigned.apk` 并跳过 keystore/证书校验（secret 齐全时严格校验不变）；③ `Combine Artifacts` 过滤 `-unsigned.apk`，避免 debug 签名包进入 release 与清单；④ 三个第三方 action 由浮动主标签改为 **commit SHA 绑定**（见下） |
| `SecRandom.Android/SecRandom.Android.csproj` | `ApplicationDisplayVersion` 优先取 `$(Version)`，仅在为空/`1.0` 时回退 `$(GitTag)`（与 iOS 一致） |

**第三方 action 必须 SHA 绑定，不得回退成 `@v1`**：`@v1` 这类浮动主标签可以在不通知使用方的情况下被重指向，而 `ncipollo/release-action` 正是发布 job 里**创建 GitHub Release 并上传全部产物**的那一步，一旦被替换就是供应链入口。绑定写法为 `uses: <owner>/<repo>@<40 位 commit sha> # <原标签>`，保留尾注释是为了让 Dependabot 仍能识别版本并提出升级 PR。当前已绑定 `ncipollo/release-action`、`NuGet/login`、`maxim-lobanov/setup-xcode`。

**必须区分附注标签与轻量标签**：`v1` 是哪种标签决定该钉哪个 SHA。附注标签的 `refs/tags/v1` 是**标签对象**，直接钉它 GitHub Actions 会在解析阶段失败；必须钉 `refs/tags/v1^{}` 的 deref commit。当前 `ncipollo/release-action` 的 `v1` 是轻量标签（两者同一 SHA），`NuGet/login` 与 `maxim-lobanov/setup-xcode` 的 `v1` 是附注标签，已按 deref commit 绑定。核对方式：`git ls-remote --tags https://github.com/<owner>/<repo>`，出现 `^{}` 行即为附注标签。

**`actions/*` 仍保持主标签**：`actions/checkout`、`setup-dotnet`、`upload-artifact`、`download-artifact`、`setup-java` 以及 `github/codeql-action/*` 均为 GitHub 官方维护，未做 SHA 绑定，以免在上游频繁改动这些行时制造无谓冲突。

**注意**：`build_publish.yml` 与上游差异最大，且上游也在频繁改这个文件，冲突概率最高。

---

## 7. 标识归属：哪些已改为自有、哪些必须保持 SecRandom

本分支与上游 SecRandom **同机共存**，因此产品身份类标识必须自有；而**代码级内部标识**（命名空间、项目名等）保持 `SecRandom` 不变，它们不是产品身份，改名只会制造无谓的合并冲突。

### 7.1 已改为自有标识（不得回退为 SecRandom）

| 类别 | 现值 |
|---|---|
| Android/iOS 包名 | `com.yeyixiao.verirandom` |
| URI 协议（主） | `verirandom://` |
| URI 协议（兼容，默认关闭） | `secrandom://`（可选注册，见 §14） |
| Windows 协议注册表 | `Software\Classes\verirandom` |
| macOS bundle id / 启动项 | `com.yeyixiao.verirandom` / `com.yeyixiao.verirandom.plist` |
| Linux 包名与桌面项 | `verirandom` / `verirandom.desktop` / `/usr/lib/verirandom` / `/usr/bin/verirandom` |
| 桌面可执行 | `VeriRandom.Desktop.exe`（项目名仍为 `SecRandom.Desktop`，靠 `<AssemblyName>` 改名） |
| 便携版启动器 | `VeriRandomLauncher.exe` / `VeriRandomLauncher` |
| 安装包标记 | `VeriRandom.package.json` 且 `product: "VeriRandom"`（由 `SecRandom.Launcher` 与 `UpdateCenterService.Product` 校验） |
| 更新清单 | `VeriRandom-update-manifest.json` / `.sig` |
| 单实例 Mutex / Pipe | `VeriRandom_SingleInstance_VeriRandom_7D5E4C21` / `VeriRandom_IPC_…` |
| USB 绑定标记 | `.VeriRandom.safety.key` |
| 数据根目录 | `LocalApplicationData/VeriRandom/data` |
| 便携版环境变量 | `VERIRANDOM_PACKAGE_ROOT` |
| 安装器 | 自有 `AppId`、`DefaultDirName={autopf|localappdata}\WinFunan\VeriRandom` |
| 程序集 `<Company>` | `WinFunan` |

### 7.2 必须保持 `SecRandom`（代码级内部标识，不是产品身份）

- 命名空间、程序集/项目/文件夹名、`InternalsVisibleTo("SecRandom")`
- `avares://SecRandom/...` 资源 URI、MSBuild 属性 `SecRandomPlatform`
- 证明文件格式：`.srproof.json`、`SecRandomProof/...` 与 `SecRandomBeacon/v1` 域分隔符
- 上游服务与外部契约（本分支只是消费方，改名即失效）：`SecRandom Sync`、`SecRandom4Ci` ClassIsland 插件、`fair.sectl.cn` / `sectl.cn` 端点、插件市场索引位于 `SECTL/SecRandom-PluginIndex` 且其 `product` 字段为 `SecRandom`（`PluginCatalog.Product` / `PluginMarketService` 据此校验）
- 上游仓库链接 `github.com/SECTL/SecRandom`、About 页作者/组织/鸣谢署名行

**判断准则**：标识是否出现在**本程序自己的安装/注册/出网身份**里？是 → 必须自有；只是**编译期或与上游服务对接的名字**？是 → 保持 `SecRandom`。

---

## 8. 上游同步注意事项

1. **先读本文件**，再 merge/rebase 上游。
2. 高冲突文件：`build_publish.yml`、`SecRandom/App.axaml.cs`、`PrivacySettingsConfig.cs`、`UpdateCenterService.cs`、`VerificationDrawCoordinator.cs`、`WitnessClient.cs`、`FirstRunOobeViewModel.cs`、`FirstRunOobeWindow.axaml`、各 `Resources*.resx`。
   已记录的高冲突面：`SecRandom/Services/Verification/DrawProofExportService.cs`（上游给 `RemoveProofsOverStorageLimit` 加了 `protectedPath`，与自有参考证明的成对删除同处一个方法）、`SecRandom/Services/Verification/ProofChainStore.cs`（`RecordRemovedIndices` 的「只能跨连续前缀推进」收紧）、`SecRandom/Services/Auth/SectlAuthService.cs`（上游重写为「单次使用的轮换刷新令牌 + 单飞刷新 + 跨进程锁 `sectl-auth.lock`」，构造函数新增 `SectlTokenStore` 与 `ILogger`，与我们的 `MainConfigHandler` 出境闸门参数叠加）、`SecRandom/Services/Auth/SectlTokenStore.cs`（上游新增），以及三个构造 `SectlAuthService` 的测试文件（`SectlAuthServiceTests`、`SectlCloudStorageClientTests`、`CloudBackupServiceTests`）。
   合并口径：**两侧都要保留**——上游的令牌轮换/链规则与本分支的 `MainConfigHandler` + `SectlTrafficPolicy` 出境闸门必须同时存在于构造函数与调用点。
   AGENTS 类文件同样属于高冲突面：`SecRandom.Core/AGENTS.md`、`SecRandom/AGENTS.md`、`SecRandom/Views/SettingsPages/AGENTS.md` 由上游同步更新；本分支的补充段落需逐条确认仍然存在，尤其 §3（双链）、§4（隐私默认）、§10（TSA 开关）、§12（跨境闸门）。
3. 上游若新增/改动隐私政策或 OOBE 版本，需同步更新 `SecRandomPrivacyPolicy` 的「引用自 SecRandom vX.Y.Z」前置说明与 `CurrentPrivacyPolicyVersion`。
4. 上游若改动 `PluginApiVersions.Current` 主号，CI 回退版本会自动跟随；无需修改工作流。
5. 上游若重新启用/调整更新通道，需重新评估 `GlobalConstants.UpdatesEnabled` 的取值与端点替换。
6. 同步后必须回归验证：构建（含 Android 无签名降级路径）、OOBE 全流程（含新增勾选）、抽取证明链路（含 Beacon 开关）。

---

## 9. 记录维护

- 新增改动：追加到对应主题，并在「§0 变更索引」表格更新范围/风险。
- 与 `ChangeLog.md` 的分工：本文件是**面向工程的分歧台账**（改了什么文件、为什么必须活下来），`ChangeLog.md` 是**面向用户的发版日志**（按版本发布时间、只追加）。发版时两边都要有：`ChangeLog.md` 写用户可见效果，本文件登记分歧与实现边界。上游同步带来的核心日志进 `CHANGELOG/`，不要写进本文件，也不要写进 `ChangeLog.md`。
- 新增主题：在 §1–§12 之后追加一节，并更新索引。
- 删除或回退某改动：保留条目并标注「已回退（日期/原因）」，不要直接删除历史。
- 此后每次改动请**就地更新**，不要依赖事后重建。

---

## 10. TSA 时间戳改为可显式关闭 + 沃通去标识化提示

**意图**：时间戳默认开启，但用户可以显式关闭（不再强制静默进行）；关闭时必须说明与信标周期锚定的耦合；并在自有隐私政策中加粗披露「为获取 RFC 3161 时间戳会把去标识化信息发送给沃通及其时间戳服务」。

**修改文件**：

| 文件 | 改动 |
|------|------|
| `SecRandom.Core/Models/SubConfigs/General/VerificationSettingsConfig.cs` | 新增 `TimestampAuthorityEnabled`，默认 `true` |
| `SecRandom/Services/Verification/TimestampAuthorityClient.cs` | `IsEnabled` 改为读取该设置；被禁用时 `TimestampAsync` 直接抛出不执行网络请求；类注释同步 |
| `SecRandom/Views/SettingsPages/General/VerificationSettingsPage.axaml` | 新增 `S_TimestampAuthority` 开关行（`TimestampAuthorityToggle`） |
| `SecRandom/Views/SettingsPages/General/VerificationSettingsPage.axaml.cs` | 关闭时弹出耦合提示弹窗（`C_TimestampDisableTitle` / `C_TimestampDisableBody` / `C_TimestampDisableConfirm`），必须勾选并 `ConfirmDialogGate` 满 5 秒才可确认；拒绝则回退开关 |
| `SecRandom/Langs/SettingsPages/General/Verification/Resources{,.en-US,.ja-JP}.resx` + Designer | 新增上述 5 个键 |
| `SecRandom/Views/FirstRunOobeWindow.axaml` | 隐私政策后新增**加粗** `C_TimestampPrivacyNotice` |
| `SecRandom/Langs/FirstRunOobe/Resources{,.en-US,.ja-JP}.resx` + Designer | 新增 `C_TimestampPrivacyNotice` |

**行为**：
- 关闭 TSA 后两条链都不再申请时间戳；信标匹配失去周期锚定，只能按 Own 记录的 `PulseIndex` 回溯脉冲。
- 关闭动作必须经过弹窗确认，不能静默生效。

---

## 11. 抽取证明双链落盘（Up / Own）

**意图**：把「上传排除信标」改为双证明文件，Up 面向上游服务器兼容，Own 作为自有补充声明并用于说明「可以使用信标验证」。

**新增文件**：

| 文件 | 说明 |
|------|------|
| `SecRandom.Shared/Models/Verification/OwnProof.cs` | Own 合约（`OwnProof` / `OwnProofUpReference` / `OwnProofChain`，`FormatId = "verirandom-own-proof/v1"`） |
| `SecRandom.Core/Services/Verification/BeaconPulsePeriodPolicy.cs` | 周期预设（当周期 / 容差内上一周期 / 超出容差 / 无法判定） |
| `SecRandom/Services/Verification/OwnProofChainStore.cs` | `OwnProofChainStore`（`data/proofs/own-chain-head.json`，域分隔 `SecRandomProof/v3/own-chain`）+ `OwnChainHead` |
| `SecRandom/Services/Verification/OwnProofExportService.cs` | `OwnProofPaths` + Own 文件读写、`RemoveOrphans`、`RecordRemoved` |

**修改文件**：

| 文件 | 改动 |
|------|------|
| `SecRandom/Services/Verification/DrawProofExportService.cs` | `Save(..., DrawProofBeacon?)` 写盘时置空 `Beacon`；启用信标时写同基名 `*.ownproof.json`；`DrawProofExportResult` 新增 `OwnPath`；保留/超限清理同时删除并登记 Own 兄弟文件 |
| `SecRandom/Services/Verification/VerificationDrawCoordinator.cs` | `CreateProof` 不再写入 `Beacon`；信标经 `VerificationDrawOutcome.Beacon` 单独传递，由 `Publish` 交给导出服务 |
| `SecRandom/Services/Verification/DrawProofAttestationService.cs` | 新增 `TimestampOwnProofAsync` 作为队列条目**第一阶段**（早于回执与 Up 时间戳）；失败只记录 `_lastError` 并继续上游提交；构造注入 `OwnProofExportService` |
| `SecRandom/Services/Verification/ProofIntegrityVerifier.cs` | 新增 `VerifyOwnReference`，报告节点哈希与「从 0、公差 1」序号，输出 `ProofIntegrityReport.OwnReference`；**不参与** `IsHealthy` |
| `SecRandom/App.axaml.cs` | 注册 `OwnProofChainStore`、`OwnProofExportService`（同步注册到 `ProofChainTests` / `DrawProofAttestationQueueTests` 的测试容器） |
| `SecRandom.Shared/Models/Verification/DrawProof.cs` | `DrawProofBeacon` 新增 `cipherSuite`（默认 `-1` 表示未记录；校验方必须**拒绝**未知套件，而不是假定一种）与 `beaconSources`（每个贡献种子的信标源一条稳定标识；当前恒为一条，为后续**信标混杂**预留形状，使校验方始终知道该拿哪家权威的证书验签）。二者**只影响 Own 参考节点**，Up 链字节形态与上游兼容不变 |
| `SecRandom.Core/Models/Verification/BeaconPulse.cs` | 新增 `CipherSuite`（尾随默认参数，不破坏既有构造调用）。此前 `NistBeaconClient` 解析了 `cipherSuite` 却没有传出，导致验签所需的规范字节序无法拼出 |

**行为与边界**：
- Up 链字节形态与上游一致（已置空信标），提交 `fair.sectl.cn` 与 TSA 的字段集不变。
- Own **仅**在启用信标熵时写入；它是参考声明，不提供额外密码学可信度，也不参与公平性判定。
- Own 的 TSA 令牌先于 Up 申请，用于说明参考节点不是事后补加。
- Own 导出失败**不得**影响已完成的抽取（`DrawProofExportService.Save` 内捕获并告警）。

**链判决的用户可见性**：服务端在每次抽取回执里返回的链锚点判决（`chain.status`）**每次新抽取都会更新一次**。本分支把它从「计数摘要里的一段文字」提升为**独立、加粗、告警色**的提示（`ProofChainAlertText`），因为 `behind` 是「本地链被删过或倒退过」唯一的外部信号，埋在摘要里太容易被忽略。它**不做持久化**（`ChainAlertCount` 仍是进程内计数，重启归零），也不参与证据评分。

**信标脉冲验签尚未实现**：需要按 `cipherSuite` 拼出权威机构的规范字节序、按 `certificateId` 取证书，并决定信任锚点。本分支已先补齐缺失的 `cipherSuite` 与来源标识，**落地验签时不必再改 Own 格式**；但已写出的旧 Own 节点缺 `cipherSuite`，只能判定为「无法验签」而不是「验签失败」。

**信标来源默认列表（`BeaconSourceCatalog`）**：内置两个可选来源，**同一时刻只有一个生效**（种子派生只取单一来源的脉冲，所以是二选一而不是混合）。两者都自带验签材料，因为「从网络取来却不校验」等于只信任应答的中继：

| 来源 | period | genesis | 验签材料 |
|---|---|---|---|
| `nist-beacon-v2` | 60s | — | **无法内置公钥**：叶子证书按 `certificateId` 约每半年轮换，签发者是公共 WebPKI 的 DigiCert，不是 NIST 自有 CA。因此内置的是**身份约束** `CN=engine.beacon.nist.gov` |
| `drand-quicknet` | **3s** | 1692803367 | **必须内置** BLS 链公钥（96 字节）+ 链哈希；链公钥对该链永久不变，内置它才能阻止恶意中继用自己的密钥应答 |

选 quicknet 的理由是算术上的：`60 / 3 = 20` 整除，且 `1692803367 = 3 × 564267789` 余数为 0，所以它的轮次网格与整分同相，每个 NIST 窗口正好 20 轮、每个 10 秒桶 3 轮。它还是 `bls-unchained-g1-rfc9380`（**unchained**）——任意单轮只需链公钥即可独立验证，历史验证无需重放整条链，这正是「事后拉历史脉冲」需要的前提。

**尚未接线**：来源选择目前只是 Core 目录（含 `RoundAt` / `RoundTime` 换算），还没有配置字段、设置页选项、三语文案，也还没有 drand 客户端。`RoundAt`/`RoundTime` 只对 drand 来源有效，NIST 的 `period` 在 API 上以**毫秒**返回（60000），目录里统一为秒，接线时必须换算。

**参考链展示**：设置页现同时展示参考链（Own）的节点数、已时间戳数、链头与保留底线，并在 `IsIntact` 为假时单列「被篡改 / 序号异常」。**它刻意不参与 `IsHealthy`，因此不得因为 Up 链健康就在展示上被吞掉**——`FormatIntegrityReport` 必须保留这个独立分支。

---

## 12. 跨境数据传输闸门 + 抽取上传改为无默认二选一

**意图**：SECTL 的服务器位于中华人民共和国境外（当前节点位于德国巴伐利亚邦阿多特多夫，具体地址见 SECTL 官方披露），因此把所有可能向 SECTL 发送数据的路径收敛到**一个**「跨境数据传输须知」闸门下；同时把原本不可关闭、默认开启的「普通模式抽取后自动向 SECTL 申请签名」改为**没有任何默认值**的主动二选一。

**判定口径（必须保持）**：
- `IsEgressAllowed` 要求**同时**满足两项确认：上游的 SECTL 线上服务政策（`AcceptedSecRandomServicesVersion`）与本分支的跨境数据传输须知（`AcceptedCrossBorderTransferVersion`）。任一项未接受 → 登录、心跳、云备份、在线状态、使用统计、版本使用量、抽取上传全部停用。
- `AttestationUploadMode.Unset` 表示「还没问过用户」，**必须当作不上传**处理。
- 绝不能用 `OnlineStatusMode` 代表「是否允许访问 SECTL」：上游的 `PlatformVersionReportService` **刻意不受** `OnlineStatusMode` 约束，必须显式走本闸门。
- 本闸门不得拦截 NIST Beacon（`NistBeaconClient` 访问的是 NIST，不是 SECTL）。
- 补签入口 `SectlTrafficPolicy.EnsureTransferAcceptedAsync` **先**收上游线上服务政策确认，**再**收跨境须知；任一被拒绝则闸门保持关闭。

**新增文件**：

| 文件 | 说明 |
|------|------|
| `SecRandom.Core/Enums/Configs/AttestationUploadMode.cs` | `Unset = 0` / `Enabled = 1` / `Disabled = 2`，无默认值 |
| `SecRandom/Services/Consent/SectlTrafficPolicy.cs` | 唯一出境闸门：`IsTransferNoticeAccepted` / `IsEgressAllowed` / `IsAttestationUploadAllowed` / `MarkTransferNoticeAccepted` / `EnsureTransferAcceptedAsync`（二级弹窗 + `ConfirmDialogGate` 5 秒） |

**修改文件**：

| 文件 | 改动 |
|------|------|
| `SecRandom.Core/Models/SubConfigs/General/BasicSettingsConfig.cs` | 新增 `AcceptedCrossBorderTransferVersion`（版本化；**不**纳入 `IsPrivacyPolicyOnlyRequired()`，属可选、按需补签） |
| `SecRandom.Core/Models/SubConfigs/General/VerificationSettingsConfig.cs` | 新增 `AttestationUpload`（默认 `Unset`） |
| `SecRandom/Services/FirstRun/FirstRunOobeService.cs` | 新增 `CurrentCrossBorderTransferVersion = 1`；`Complete(...)` 改为接收跨境接受标记与抽取上传选择 |
| `SecRandom/ViewModels/FirstRunOobeViewModel.cs` | 新增 `AcceptedCrossBorderTransfer` / `AttestationUpload`；完成后传入 `Complete(...)` |
| `SecRandom/Services/Verification/DrawProofAttestationService.cs` | `IsEnabled` 追加 `SectlTrafficPolicy.IsAttestationUploadAllowed` |
| `SecRandom/Services/PlatformVersionReportService.cs` | 构造注入 `MainConfigHandler`；上报前显式检查出境闸门 |
| `SecRandom/Services/PlatformUsageReportService.cs` | `IsReportingDisabled()` 追加出境闸门 |
| `SecRandom/Services/OnlineStatusService.cs` | `ResolvePolicy()` 在未同意跨境时强制降级为 `Off` |
| `SecRandom/Services/Auth/SectlAuthService.cs` | 构造注入 `MainConfigHandler`；`SignInAsync` 与 `SendAuthorizedAsync`（受权请求边界，覆盖登录/云备份/用户信息）未同意跨境时直接拒绝 |
| `SecRandom/Services/Auth/SectlHeartbeatService.cs` | 构造注入 `MainConfigHandler`；未同意跨境时跳过一次心跳 |
| `SecRandom/Langs/FirstRunOobe/Resources{,.en-US,.ja-JP}.resx` + Designer | 新增 10 个键：`C_CrossBorderTitle/Body/OptionalNote/Accept/AcceptRequired/Confirm`、`C_AttestationTitle/Body`、`O_AttestationOn/Off` |
| `SecRandom.Core.Tests/DrawProofAttestationQueueTests.cs`、`SectlAuthServiceTests.cs`、`CloudBackupServiceTests.cs`、`SectlCloudStorageClientTests.cs`、`PlatformVersionReportServiceTests.cs` | 测试构造处补齐新构造参数，并在测试配置中显式同意跨境（这些测试验证的是「已启用」路径） |

**行为**：
- 未同意跨境须知时：抽取上传、在线状态、使用统计、版本使用量、SECTL 账号登录与其心跳、账号云备份全部停用；拒绝是**可选**路径，不是 OOBE 阻塞项。
- 补签统一走 `SectlTrafficPolicy.EnsureTransferAcceptedAsync`（必选勾选 + 5 秒最短显示）。
- 抽取上传除跨境外还需要 `AttestationUpload == Enabled`，`Unset` 一律不上传。

**已收口**：`SectlAuthService.RefreshCoreAsync` 现在先查 `SectlTrafficPolicy.IsEgressAllowed`，未同意跨境须知时**不发出任何请求**（连 refresh token 也不送到令牌端点），返回可重试的 `cross_border_not_accepted`；并**刻意不清除本地令牌**——撤回同意不应销毁账号会话，重新同意后仍可继续轮换。`AnnouncementService.GetAsync` 同样先判闸门，未同意时直接返回空列表而非向 Appwrite 网关发请求（公告是可选内容，静默留空）。`SectlHeartbeatService` 本就有同一闸门。`PlatformVersionReportService` 仍是**已记录在案**的唯一例外，上述路径都不属于例外。

**补签就地完成**：未同意出境须知时，`S_AttestationUpload` 的单选组会置灰，同时在**该组外面**出现说明与「立即同意」按钮——补签入口必须放在被禁用的组之外，否则会跟着一起禁用。出境需要**两个**同意（上游在线服务须知与本分支跨境须知），按钮按顺序补齐缺失的那个（对话框由各自的策略负责），成功后**就地刷新**并立即解锁，因此不必离开页面重进。本节的出境闸门相关事项至此全部收口。

---


**界面（已落地）**：
- OOBE 轮播新增隐私页之后的独立第 3 页「跨境数据传输须知」：`StepCount` 由 8 改为 9，`IsCrossBorderStep => SelectedStep == 2`，页序为 欢迎(0) → 法务/隐私(1) → **跨境须知(2)** → 数据导入(3) → … → 完成(8)。
- 该页含：须知正文（含 SECTL 节点属地/IP）、**加粗**的可选说明、非必选勾选（`AcceptedCrossBorderTransfer`），以及**无默认**的抽取上传单选对（`AttestationUploadEnabledChoice` / `AttestationUploadDisabledChoice`，两个 `RadioButton` 同组，未选择时两个都未选中；未勾选跨境时单选对置灰）。
- `CanContinue` 与 `FinishAsync` 都要求 `AttestationUpload != Unset`（仅在全量设置流程中；`IsPrivacyPolicyOnly` 路径不受影响）。
- 隐私设置页新增跨境须知行（标题/说明复用 OOBE 资源 `C_CrossBorderTitle` / `C_CrossBorderOptionalNote`，**不复制法律文本**）与 `CrossBorderTransferAccept_OnClick` 补签入口，供首次设置时跳过的安装事后补签。
- 「抽取验证」设置页新增 `S_AttestationUpload` 行，供**已过首次设置的用户事后改选**提交/不提交；控件用 `x:Name` 直接读写（`RefreshAttestationUpload` / `AttestationUpload_OnClick`），不依赖 `INotifyPropertyChanged`，选项文案复用 OOBE 的 `O_AttestationOn` / `O_AttestationOff`。

## 13. 「仅 TOTP」单一验证：先禁用，现放开并在启用时明确提示

**当前决定**：允许 TOTP 单独解锁。TOTP 验证码要脱离主密码校验，就只能保留明文种子副本 `data/config/security/totp-standalone.json`（见 §4 与 AGENTS 的安全条目），而这份可读种子意味着「仅 TOTP」**只是界面层的限制**：能读到该文件的人可以直接算出验证码。本分支一度因此彻底禁用这条路径；现在改为放开，但把代价说清楚，而不是让用户以为它等同于密码：

- 安全页 TOTP 条目描述（`S_Totp_D`）常驻写明「关闭『全部已选验证方式均需验证』后可单独解锁，但这只是界面层的限制」
- 组合**刚成立**时弹一次 `M_TotpStandaloneNotice`（「仅界面逻辑限制，攻击者可轻易获得解锁因子」）：在「任意已选验证方式」模式下新建 TOTP、选中 TOTP、或关掉「全部已选验证方式均需验证」
- 验证对话框在 TOTP 可单独通过的每次解锁里都重复这句（行内提示，不再多弹一个窗）

**新增文件**：

| 文件 | 说明 |
|------|------|
| `SecRandom.Core.Tests/TestStandaloneTotpOptIn.cs` | `[ModuleInitializer]` 调用 `GlobalConstants.EnableStandaloneTotpVerification()`；安全测试本来就在验证「已启用」路径，显式开启让测试**不依赖**生产默认值（本版默认为开，关掉策略时测试仍能跑到这条路径） |

**修改文件**：

| 文件 | 改动 |
|------|------|
| `SecRandom.Core/GlobalConstants.cs` | `AllowStandaloneTotpVerification` 默认值 `IsDevelopment` → `true`；`EnableStandaloneTotpVerification()` 与 `--allow-standalone-totp` 保留为显式放宽钩子，改回 `false` 即恢复旧行为且无需改任何调用点 |
| `SecRandom.Desktop/Program.cs` | 仍调用 `EnableStandaloneTotpVerificationIfRequested(args)`（与 `PluginManager.SetStartupArguments` 并列），在默认已开时是幂等操作 |
| `SecRandom/Services/Security/SecurityCredentialStore.cs` | `LoadStandaloneTotp()` 仍以该常量为前置条件：关闭策略时**直接返回 `null`**，遗留副本不再被读取 |
| `SecRandom/Services/Security/SecurityService.cs` | `totpPassed` 仍以该常量为前置条件；凭据保存时未允许（或模式不成立）则 `DeleteStandaloneTotp()`，保持「新种子 / 旧副本」同步 |
| `SecRandom/Views/SettingsPages/General/SecuritySettingsPage.axaml.cs` | `IsStandaloneTotpCapable()` 判断组合是否成立；`AnnounceNewlyAllowedStandaloneTotpAsync()` 只在**刚变成可用**时弹一次提示，避免每次开设置页都弹 |
| `SecRandom/Services/Security/SecurityVerificationWindow.cs` | 验证对话框在 TOTP 可单独通过时行内重复提示 |
| `SecRandom/Langs/SettingsPages/Security/` | 三语新增 `M_TotpStandaloneNoticeTitle` / `M_TotpStandaloneNotice` / `C_Acknowledge`，并扩写 `S_Totp_D` |

**行为**：
- 「任意已选方式」模式下，TOTP 现在**能单独通过**：凭据保存时写入免密副本，验证时不需要先解信封。不带密码且验证码错误的尝试仍走既有「免密尝试」分支并计入失败次数，对验证码暴破的限制不变。
- 切回「全部已选验证方式均需验证」、移除密码或移除 TOTP 时，副本仍会被删除。
- 把 `AllowStandaloneTotpVerification` 改回 `false` 会立刻恢复旧行为（副本被忽略并在下次保存时清除），页面提示也会随之消失——提示只在策略允许时才有意义。

**为什么仍然保留副本目录的加固**：`data/config/security/` 依然是 owner-only 目录且排除出全部导出、云备份与 Android DocumentsProvider，所以「能读到它的人」是**本机同一用户或已取得其权限的攻击者**，而不是备份、云端或第三方应用。

---

## 14. 自有标识改名：由「保持 SecRandom」改为「VeriRandom 自有标识」

**意图**：把 §7「内部标识保持 SecRandom」改为自有标识。该约定原本以「不与上游生态冲突」为前提；本产品的定位是**与上游 SecRandom 在同一台机器上共存**，共存意味着包名、URI、可执行名、安装目录、单实例名必须是自有标识，否则会与上游互相抢占或覆盖。§7 的禁止改名表随之整体改写。

**已确定的标识**（域名使用 `yeyixiao.com` 的反写；品牌显示名沿用 `WinFunan`）：

| 项 | 旧值 | 新值 |
|---|---|---|
| Android/iOS 包名 | `cn.sectl.secrandom.mobile` | `com.yeyixiao.verirandom` |
| ContentProvider authority | 派生 | 自动跟随包名 |
| URI 主标识 | `secrandom://` | `verirandom://` |
| URI 兼容选项 | — | 额外注册 `secrandom://`，**默认关闭**，开启时弹窗警告 + 免责 |
| Windows 协议注册表 | `Software\Classes\secrandom` | `Software\Classes\verirandom`（兼容开启时才另加 `secrandom`） |
| 协议显示串 | `URL:SecRandom Protocol` | `URL:VeriRandom Protocol` |
| 桌面可执行 | `SecRandom.Desktop.exe` | `VeriRandom.Desktop.exe` |
| 启动器 | `SecRandomLauncher.exe` | `VeriRandomLauncher.exe` |
| 安装包标记 | `SecRandom.package.json` / `product:"SecRandom"` | `VeriRandom.package.json` / `product:"VeriRandom"`（必须与 Launcher、`UpdateCenterService.Product` 同步） |
| 单实例 Mutex / Pipe | `SecRandom_SingleInstance_SecRandom_3F2A1B0E` / `SecRandom_IPC_…` | `VeriRandom_SingleInstance_…` / `VeriRandom_IPC_…`（新 ID） |
| 自启动 Run 值名 | 产品名 | `VeriRandom` |
| macOS / Linux | `SecRandom.app`、`/usr/lib/secrandom` | `VeriRandom.app`、`/usr/lib/verirandom` |
| csproj `<Company>` | `SECTL` | `WinFunan` |

**不存在的项（已核实，无需处理）**：COM CLSID（唯一 COM 用法是调用系统的 `tabtip.exe`，不属于本产品）、硬编码监听端口（OAuth 回环使用 `TcpListener(Loopback, 0)` 临时端口）、特殊指定窗口类名、托盘唯一标识 GUID（仅有 `ToolTipText`，已是 VeriRandom）。

**已改文件**：

| 文件 | 改动 |
|------|------|
| `SecRandom.Android/SecRandom.Android.csproj`、`SecRandom.iOS/SecRandom.iOS.csproj` | `ApplicationId` → `com.yeyixiao.verirandom`（ContentProvider authority 派生自包名，自动跟随） |
| `SecRandom/Services/Desktop/DesktopIntegrationService.cs` | 主协议 `verirandom`、兼容协议 `secrandom`、`ActiveProtocolSchemes`（兼容开关控制）、Windows/macOS/Linux 三端按 scheme 列表注册与反注册、macOS bundle id/启动项/URL handler 处理器名、Linux 桌面项文件名 |
| `SecRandom.Core/Services/Ipc/ProtocolRequestParser.cs` | 新增 `ProtocolScheme` / `LegacyProtocolScheme` / `IsSupportedScheme`：主协议与兼容协议**都接受**（注册与否由 OS 决定，解析层接受两者是无成本的） |
| `SecRandom.Core/Models/SubConfigs/General/BasicSettingsConfig.cs` | 新增 `LegacyUrlProtocol`（默认 `false`） |
| `SecRandom/Views/SettingsPages/General/BasicSettingsPage.axaml(.cs)` | 新增兼容协议行 + `ConfirmLegacyUrlProtocolAsync` 警告弹窗（必选勾选 + `ConfirmDialogGate` 5 秒）；沿用该页既有的 `SettingsOnPropertyChanged` → `TrySetUrlProtocol` 应用/回滚模式，失败只回滚兼容项 |
| `SecRandom/Langs/SettingsPages/General/Basic/Resources{,.en-US,.ja-JP}.resx` + Designer | 新增 5 个键；`S_Behavior_UrlProtocol_D` 的描述改为主协议 `verirandom://` |
| `SecRandom.Core/Services/SingleInstance/SingleInstanceService.cs` | `VeriRandom_SingleInstance_VeriRandom_7D5E4C21` / `VeriRandom_IPC_…` |
| `SecRandom.Launcher/SecRandom.Launcher.csproj`、`SecRandom.Desktop/SecRandom.Desktop.csproj` | `<AssemblyName>` → `VeriRandomLauncher` / `VeriRandom.Desktop`（项目与文件夹名保持 `SecRandom.*`） |
| `SecRandom.Shared/Utils.cs` | 包标记文件名、数据根目录 `LocalApplicationData/VeriRandom/data`、环境变量 `VERIRANDOM_PACKAGE_ROOT`、写探针临时名 |
| `SecRandom.Launcher/Program.cs` | 包标记文件名、`product` 比对值、环境变量名、错误文案 |
| `SecRandom/Services/Updates/UpdateCenterService.cs`、`SecRandom/Services/Mobile/MobileUpdateService.cs` | 包标记与更新清单文件名、`Product`、`Repository` 与 `metadata.yaml` 指向本仓库（更新仍由 `GlobalConstants.UpdatesEnabled = false` 关闭） |
| `SecRandom.Platforms.{Abstractions,Windows,Linux,MacOs}` 的绑定标记 + `SecRandom.Core.Tests/SecurityServiceTests.cs` | 标记文件 `.VeriRandom.safety.key` |
| `Setup.iss` | `MyAppName`/`MyAppPublisher`/`MyAppURL`/`MyAppExeName` → VeriRandom；**自有 `AppId`**（不得与上游共用：共用 AppId 会让 Inno 把两者当成同一产品而互相覆盖或卸载）；`DefaultDirName` → `{autopf}`/`{localappdata}` 下 `WinFunan\VeriRandom`；`OutputBaseFilename` → `VeriRandom-Setup`；`[Code]` 的 As-is 免责声明（英文 ASCII，避免 .iss 编码歧义），声明与 SECTL 无关、非 SecRandom 本身、共存时可能争夺同一系统级注册（`secrandom://` 只能有一个持有者）、由此产生的接口不兼容由用户自行承担 |
| `.github/workflows/build_publish.yml` | 可执行名/包标记/`product`/便携版启动器/更新清单/dist 产物名/Android APK 与 iOS IPA 资产名/发布名/发布任务的产物名正则/Linux 包名与桌面项与图标安装名/macOS bundle id/ISCC 输出名前缀 `/FVeriRandom-…`（`/F` 覆盖 .iss 的 `OutputBaseFilename`，两处必须同时改） |
| `AGENTS.md` §7 与本文 §7 | 由「禁止改名」改写为「标识归属」：产品身份类自有、代码级内部标识保持 `SecRandom` |
| `SecRandom/Langs/FirstRunOobe/Resources{,.en-US,.ja-JP}.resx` | `C_ExternalIntegrationDescription` 改为主协议 `verirandom://` |

**刻意保留与后续核对**：
1. `SecRandomDocumentsProvider` 的文档树 `RootId` 仍为 `secrandom`——Android 内容提供程序内部节点 ID，不是产品身份，**刻意保留**，不是待办。
2. `ChangeLog.md` 与 README 的下载/协议说明在正式发版时同步核对（README 目前未提及协议标识）；这是发版动作，不是当前缺口。
3. CI 产物名与发布任务正则的一致性以完整 CI 跑通为准。

---

## 15. 桌面资源覆盖加载器的健壮性修复

**症状**：启动或退出时崩溃，堆栈落在首次显示窗口的排版阶段，异常为 `Could not create glyphTypeface. Font family: FluentSystemIcons-Resizable (key: avares://secrandom/Assets/Fonts/)`。

**成因（已确认）**：桌面头**刻意不内嵌** `Assets`，全部依赖 `OverlayAssetLoader` 把 `avares://SecRandom/Assets/...` 映射到可执行文件旁的物理目录；映射一旦落空就没有可用的回退，直接表现为首个字形测量时的 `Could not create glyphTypeface`。其中 `IsHandledAvaresUri` 用 **`StringComparison.Ordinal`** 比较 `uri.Authority` 与 `Assembly.GetName().Name`，而送进来的 authority 大小写**不由本程序保证**。

**为什么上游 beta 没暴露**：同一缺陷只在一条路径上出现——**安装版**送进来的 authority 是小写 `secrandom`（比对落空 → 必崩），而**便携版**恰好保留了 `SecRandom`（比对命中 → 正常）。上游 `v3.0.0-beta.1` 与便携版都走命中路径，所以一直未被发现。

**验证**：改为 `OrdinalIgnoreCase` 后的构建运行成功。

**修改文件**：

| 文件 | 改动 |
|------|------|
| `SecRandom/OverlayAssetLoader.cs` | `IsHandledAvaresUri` 的 authority 比较改为 `OrdinalIgnoreCase`，消除「大小写不中 → 静默回退 → 字体/图片加载失败」这一整类故障 |
| `SecRandom.Desktop/Program.cs` | `BindAssetLoader` 在绑定前检查物理 `Assets/Fonts` 是否存在，缺失时通过 `Trace` 与 `stderr` 明确报出「资源根不完整」并指出目录，避免故障只以字型异常的形式出现 |

**说明**：本节的修复与 §14 的标识改名无关（改名刻意保留了 `avares://SecRandom/...`）。

**同批修复：无 tag 时版本号被工具输出污染**

`AssemblyInfo.cs` 把 `GitInfo.Tag` 直接拼进 `AssemblyInformationalVersion`，而无 tag 仓库里 GitInfo 生成器会把 `git describe` 的 **stderr** 当成 Tag，于是版本号变成 `vfatal: No names found, cannot describe anything.`。危害不止崩溃报告：`producer_version` 变成非版本串后，导入闸门可能**拒绝本构建自己导出的归档**。

| 文件 | 改动 |
|------|------|
| `SecRandom.Core/GlobalConstants.cs` | `ReadMetadata` 新增 `LooksLikeVersionTag`：Tag 必须是「数字 `MAJOR.MINOR`」形态，否则回退到 `v3.0.0-dev`（主号需与 `PluginApiVersions.Current` 保持一致）；同时把「无 informational version」时的旧占位 `v0.0.0.0` 也改为该回退值，因为主号 `0` 与本构建写出的归档主号不符。提交哈希仍照常保留 |
| `SecRandom.Core.Tests/GlobalConstantsTests.cs` | 原 `AssemblyWithoutInformationalVersionKeepsThePlaceholder` 改为断言新回退值；新增 `TaglessGitDescribeOutputIsNotAdoptedAsTheVersion` 覆盖「工具输出不得被采纳为版本」这一回归 |


## 16. 普通模式证明可信度评分（本分支新增）

**意图**：给普通模式的证明加一个**可解释的可信度**判断——由用户选择「您所信任的来源方」，程序从满分开始，按「有哪些证据真的能支撑」扣分。它是一份**证据覆盖度**报告，不是密码学强度结论。

**评分规则（`ProofTrustScorer`，Core 纯函数）**：

| 规则 | 行为 |
|---|---|
| 来源方缺失 | 每个被勾选的来源方权重 **25**，分数 = 已获支持权重 / 已选权重 × 100（归一化，故只选一个且成立时也是 100） |
| 链自身完整性不通过 | **直接置零**（自证不成立则无从评分），其余证据不再计入 |
| 脉冲时效 | 交给 **`BeaconPulsePeriodPolicy`**（唯一规范，链校验器用的是同一份）判定：同周期不扣分；上一周期内（容忍 1 个周期）**减半**（`PreviousPeriodFactor = 0.5`）；超出容忍**扣四分之三**（`BeyondToleranceFactor = 0.25`） |
| 脉冲**晚于**时间戳超过策略的 60 秒时钟偏移 | 判为超出容忍——未来脉冲不可能是本次抽取的种子来源。**不得**回退成「只比绝对秒数」：那会把未来脉冲当成完全正常 |
| 脉冲时效的夹逼 | 结果始终夹逼到 `[0, 100]`，**不会为负**；档位以 `ProofTrustPulseTier` 返回（SamePeriod / PreviousPeriod / BeyondTolerance） |
| 社会见证 | 由用户提供「记忆中大致抽取时间」与「时间置信度」；高/中/低分别断言 5 分钟 / 30 分钟 / 2 小时的窗口，误差在窗口内**不扣分**；超出后按 `(误差−窗口)/窗口` 线性衰减，最多扣光该因子 |

**设计与边界**：
- 四个来源方**等权**，刻意不把密码学锚点排在人的记忆之上（那会变成密码学强度主张）。
- **每个证据都按其方向内可实现的最高规格校验，而不是只判断「存在」**：链交给 `ProofIntegrityVerifier`——它是唯一能发现断链、超出链头、以及未记入删除台账的缺口的实现，读的是已持久化的 `chain-head.json`，因此**不需要新增任何持久化**；时间戳必须 `TimestampAuthorityClient.Validate` 通过（验不过的 token 不构成证据）；回执必须经 `WitnessClient.TryValidateStoredReceipt` 校验**服务端签名 + 与本证明的绑定**（签名只证明「发过某个回执」，绑定比对不可省）。
- **打分器不判断是否存在被移除的链尾。** 链判定只覆盖**仍然存在**的证明：因保留期或存储上限被正常删除的旧证明，由 `chain-head.json` 的删除台账与 `RetainedFromIndex` 底线解释，属正常保留行为而非篡改。这条必须保持——否则按期清理证明会被误报成链断，评分与完整性报告都会失真。
- Core **不产出面向用户的文案**：因子结果以 `ProofTrustFactorState`（Satisfied/Missing/PartiallySatisfied/NotAssessed）+ 数值返回，由调用方本地化。
- 评估取**最新一份** `.srproof.json`：链位置、回执、时间戳来自 Up 文件，脉冲来自**参考兄弟文件**（`*.ownproof.json`）。**离线只是当前实现方式，不是约束**——凡证据只能对着权威机构确认的方向，允许联网取（例如信标脉冲的签名验证要取 NIST 对应 `certificateId` 的证书）；时间戳的**可信时间**由 `TimestampAuthorityClient.Validate` 校验后取得（验签 + 摘要绑定 + 证书链）。

**新增文件**：

| 文件 | 说明 |
|------|------|
| `SecRandom.Core/Services/Verification/ProofTrustScorer.cs` | `ProofTrustSource` / `WitnessTimeConfidence` / `ProofTrustFactorState` / `ProofTrustInput` / `ProofTrustFactor` / `ProofTrustReport` / `ProofTrustScorer` |
| `SecRandom.Core.Tests/ProofTrustScorerTests.cs` | 16 个用例：满分、链断置零、缺因子按比例扣、只选一个的归一化、不选来源为 0、上一周期（90 秒）减半、**110 秒边界仍属容忍**、超过容忍扣四分之三、**未来脉冲（晚于时间戳 10 分钟）判为超出容忍**、**仅略新（晚 30 秒）仍属同周期**、减半/扣分不为负、同周期不罚、社会见证窗口内不扣 / 窗口外衰减 / 严重偏离不扣、未填时间视为缺因子 |

**修改文件**：`SecRandom/Views/SettingsPages/General/VerificationSettingsPage.axaml(.cs)`（新增 `S_ProofTrust` 区块：四个来源方勾选、日期+时间输入、置信度下拉、评估按钮与结果文本；`AssessProofTrust_OnClick` 组装输入并格式化结果，其四项证据改为**校验后**传入而非仅判存在）、`SecRandom/Services/Verification/WitnessClient.cs`（新增 `internal static TryValidateStoredReceipt`，把 `AttestAsync` 的绑定比对复用于「重新校验已存储回执」）、`SecRandom.Core/Services/Verification/ProofTrustScorer.cs`（脉冲档委托给 `BeaconPulsePeriodPolicy`，并删除此前重复的 `MaximumPulseAge` 上限）、`SecRandom/Langs/SettingsPages/General/Verification/Resources{,.en-US,.ja-JP}.resx` + Designer（新增 21 个键）。

**成员名已证实**：`DatePicker.SelectedDate` 与 `TimePicker.SelectedTime` 是 Avalonia 12 的正确成员名，已由既有用例互证——上游带进来的 `HistoryManagementSettingsPage` 用 `DatePicker.SelectedDate`，`TimerView.axaml` 绑定 `TimePicker.SelectedTime`。不要改名。

---

## 17. 强化文件完整性校验：分离签名

**意图**：现有本地指纹存放在凭据信封的**明文部分**，代码注释自己写明「能改凭据文件的人也能改这份指纹」，因此只能发现误改、不能防本地攻击者。本节的分离签名把**签发能力搬离抽取机**：私钥只存在于主持人自己的可信设备，抽取机只携带公钥，因此它能验证策略但永远无法自行签发。

**必须遵守的设计决定（不得回退）**：
- **签名私钥绝不由用户密码派生，必须随机生成。** 密码是低熵的：若私钥由它确定性派生，任何拿到「公钥 + 一条签名」的人都能离线穷举密码（对每个候选密码派生公钥去比对），签名会变成密码破解的验证器；且改密码会让已部署到抽取机的历史签名全部失效。密码/口令只在**私钥落盘时用于加密保护**，不参与密钥本身。`ConfigSignatureTests.ThePrivateKeyIsNeverDerivedFromAUserPassword` 锁住这一点。
- **Argon2id 是口令 KDF，不是签名方案**；PKCS#8 是容器格式不是算法。实际形态：私钥 PKCS#8、公钥 SPKI、算法 **ECDSA P-256 + SHA-256**——复用本仓库既有的加密栈（`WitnessClient` 已用 `ECDsa` + `ImportSubjectPublicKeyInfo` + `DSASignatureFormat.Rfc3279DerSequence`），不引入新依赖。
- **签名对象是策略子集的规范化摘要，不是整份 `settings.json`。** 该文件含大量运行期可变字段（窗口尺寸/最大化、最近使用列表、计时器预设、主题色等），抽取机正常使用就会改写它们；若覆盖这些，签名会在第一次普通交互后失效，功能反而不可用。
- **公钥不做持久化钉住**（按当前决定）。指纹比对因此是**唯一**的防替换手段，界面必须显著展示简短摘要并明确要求与可信设备逐字核对；文案不得暗示比实际更强的保护——本地攻击者若同时替换公钥与签名，程序无法自行察觉。

**新增文件**：

| 文件 | 说明 |
|------|------|
| `SecRandom.Core/Enums/Configs/ConfigIntegrityMode.cs` | `Off` / `LocalFingerprint` / `SignedPolicy`；放在叶子命名空间以避免 `Core.Models` 与 `Core.Services` 相互依赖 |
| `SecRandom.Core/Services/Security/ConfigSignature.cs` | `ConfigSignatureDocument`（formatVersion / algorithm / scope / publicKey / digest / signature / signedAtUtc / signerLabel）与 `CreateKeyPair` / `ComputeDigest` / `Sign` / `Verify` / `Fingerprint` / `IsDocumentWellFormed`；签名按**摘要原值**进行（`SignHash`），不再二次哈希 |
| `SecRandom.Core/Services/Security/ConfigPolicyDigest.cs` | 覆盖范围：`general.securitySettings`（**排除完整性字段自身**：`SettingsIntegrityCheckEnabled` / `SettingsIntegrityAction` / `SettingsIntegrityRestoreSource` / `ConfigIntegrityMode`）、`general.verification`、`general.privacySettings`、`linkageSettings`、`fairDrawSettings`、`moreSettings.lotteryEnabled`；`ScopeId = "verirandom-config-policy/v1"`，覆盖字段集变化必须同步改该 id；投影递归**按成员名排序**，因此调整声明顺序不算策略变化 |
| `SecRandom.Core.Tests/ConfigSignatureTests.cs` | 8 个用例：只对原摘要成立、篡改摘要被拒、**换密钥对不能冒充签发者**、翻转签名位被拒、畸形输入返回 false 而不抛、指纹稳定且与密钥绑定、文档格式校验（错误算法/版本/空 scope 被拒）、两次生成必须互相独立 |
| `SecRandom.Core.Tests/ConfigPolicyDigestTests.cs` | 5 个用例（含 1 个 6 分支 Theory）：确定性；改动范围内设置必变；**改动运行期状态（窗口几何、计时器预设、默认名单、主题色）必须不变**；**改动完整性检查自身必须不变**；端到端微缩流程（宿主签名 → 抽取机重建摘要验签通过 → 抽取机改策略后验签失败） |
| `SecRandom/Services/Security/ConfigPolicySignatureService.cs` | 读写部署文档 `data/config/config-policy.json`：`Verify()`（模式未开→NotConfigured；文档缺失/不可读/scope 不符→DocumentMissing/DocumentMalformed；摘要不符→SignatureInvalid；通过→Verified 并给出签名者与公钥指纹）、`Sign(privateKey, signerLabel)`（**私钥以参数传入，本类不持有**，原子写入）、`ReadDocument()`；文档只含公钥与签名，因此可安全随备份分发 |
| `SecRandom.Core/Services/Security/ConfigSignature.cs` 增加 `PublicKeyFromPrivateKey` | 主持人粘贴既有私钥时能派生公钥，无需重新生成密钥对 |

**启动闸门**：`SecRandom/App.axaml.cs` 的既有设置完整性闸门扩展为「本地指纹 **或** 分离签名」——本地指纹无异常时再校验签名，失败则复用同一套处理（`SettingsIntegrityAction.AutoRestore` 走自动恢复，否则走需要安全密码的确认闸门），并写入启动诊断。DI 注册 `ConfigPolicySignatureService`。

**设置页 UI**：`SecRandom/Views/SettingsPages/General/SecuritySettingsPage.axaml(.cs)` 的「防篡改」区块新增 `S_SignedPolicy` 分组——三选一模式下拉、公钥简短指纹**显著展示**（`SelectableTextBlock` + 加粗的逐字核对提示 + 状态行）、签名者标签、私钥粘贴框，以及「生成新密钥对」「签发当前配置」两个按钮。两条约定必须保持：
- **模式切换走既有的安全授权链路**（`ApplySecuritySettingsUpdateAsync`），与本地指纹、恢复来源共用同一条密码闸门，不得直接落盘；
- **生成密钥对**使用随机 `ECDsa` P-256（`ConfigSignature.CreateKeyPair`），私钥只经**剪贴板**交给用户带走，本机既不落盘也不存入任何字段；剪贴板不可用时宁可不生成，避免造出一个用户无法带走的私钥。**签发**经 `AuthorizeAsync(ChangeSecuritySettings)`：未启用安全保护时不弹窗，启用后按已选因子校验，被拒时保留输入框内容。

**新增文案**：`SecRandom/Langs/SettingsPages/Security/` 三语各新增 20 键（`S_SignedPolicy`、`S_SignedPolicy_D`、`O_SignedPolicy_{Off,LocalFingerprint,Signed}`、`C_SignedPolicy_{Fingerprint,VerifyHint,Generate,PrivateKey,Signer,Sign}`、`M_SignedPolicy_Status_{NotConfigured,DocumentMissing,DocumentMalformed,SignatureInvalid,Verified}`、`M_SignedPolicy_{KeyGenerated,Signed,SignFailed,ClipboardUnavailable}`）。注意该页的强类型访问器在手写 partial `Resources.Security.cs`（`=> Text(nameof(...))` 风格）而**不在 `Resources.Designer.cs`**，新增键必须加到前者，否则 XAML 的 `{x:Static}` 解析不到。

**已知缺口**：Core 用例、服务层、启动闸门与设置页 UI 已由 CI 编译验证；指纹核对仍是**人工**比对，按当前决定不做持久化钉住，因此本地攻击者同时替换公钥与签名时程序无法自行察觉。

**修改文件**：`SecRandom.Core/Models/SubConfigs/SecuritySettingsConfig.cs` 新增 `ConfigIntegrityMode`（默认 `LocalFingerprint`，保持既有行为不变）；`SecRandom/App.axaml.cs` 扩展启动闸门并注册服务；`SecRandom/Views/SettingsPages/General/SecuritySettingsPage.axaml(.cs)` 与 `SecRandom/Langs/SettingsPages/Security/` 承载设置页 UI 与文案。

---

## 18. 双抽取预承诺协议（服务端对接文档）

**意图**：为「双抽取」预承诺模式提供**服务端对接规格**。客户端向自建服务端索取一个 nonce，服务端当场生成并**先落盘再响应**，同时在响应里**点名**一个**尚未发布**的脉冲来源（NIST v2 或 drand quicknet，二选一）；客户端随后对该承诺申请 TSA，等该脉冲发布后以其为唯一未来熵导出种子。目的是让「用了某个承诺却不说」在外部**可被发现**。

**新增文件**：

| 文件 | 说明 |
|------|------|
| `docs/dual-draw-server-integration.md` | 服务端对接文档（协议 v1）：目的与信任边界、术语、时序、承诺记录模型、六个端点、规范哈希（`inputDigest` / `commitmentHash` / 响应签名投影）、两种脉冲来源的身份格式与内置验签材料、哈希链与公开归档要求、**强制对账流程**、客户端会做的校验、**第三方（接收方）验证的两层模型**（单件离线可验证 + 拉取该身份全量历史逐条对账）、错误与边界情形、安全运维要求、与客户端既有字段的对应，以及已确认的设计决定清单 |

**必须保留的设计决定**：
- **承诺必须覆盖抽取输入**（`rosterDigest` + 人数 + 抽样模式 + 算法配置档），不能只承诺 nonce。脉冲一发布种子即确定，若此时名单与规则尚未被承诺，操作者可以在**所有校验都通过**的情况下挑名单来操纵结果。
- **`nonce` 必须来自 CSPRNG 且 ≥256 位**，不得用计数器或时间戳；签发必须**先落盘再响应**，存储层不得存在 UPDATE/DELETE 路径。
- **客户端把 nonce 混入种子的那一步是确定性 KDF，不是随机数发生器**——文档必须这样写。否则实现者很可能真的调用随机数发生器，种子将不可复现，整套重放验证失效。
- **指派脉冲必须点名到具体身份**（drand 用 `chainHash` + `round`，NIST 用 `chainIndex` + `pulseIndex` + `timeStamp`），且 `publishedAt` 严格晚于 `issuedAtUtc`。签发后不得改派，指派脉冲缺席时也**不得静默换源**。
- **定期上传 GitHub 不构成防篡改**：记录必须哈希链化，链头需在第二处可见。公开归档是冗余的第二份记录，**信任根是客户端持有的预抽取 TSA 令牌**——正因如此服务端响应必须自带签名，使归档自证。
- **对账流程必须强制并留书面结论**：未消费承诺是「用了又不说」的唯一可见信号，差额无人追查等同于没有这项要求。
- **预承诺记录不得放进既有 Own 链**：`OwnProofChainStore` 的不变式（每节点对应一个 Up 序号、序号从 0 公差 1、`ComputeSelfHash` 的覆盖字段）会被「一个 Up 序号对两个 Own 节点」破坏。**Up 链保持不变**，上游兼容性不受影响。
- **信任边界必须写进宣传口径**：只在「抽取者 ≠ 服务端运营者」时对抗抽取者；同一人自建自抽时它只是自我背书，且协议不证明名单真实或完整。

**设计状态**：文档末节的六项取舍**已全部确认采纳**（承诺输入范围、哈希链、强制对账、脉冲余量、默认来源、预承诺独立存储），实现时必须满足。

---

## 19. 发布元数据与版本标签

**意图**：`metadata.yaml` 是更新客户端「频道 → 发布标签」的解析来源，因此它必须与本分支的**产品名与发布标签**一致，否则客户端会直接拒绝整份元数据。

**必须保持的两条**：
- **`product` 必须是 `VeriRandom`。** `UpdateCenterService` 的 `Product = "VeriRandom"` 会与这份元数据做**精确匹配**（不相等即抛异常）。因此本仓库的 `metadata.yaml` 永远不能是 `product: SecRandom`——那是上游的值，会让本分支自己的元数据被自己的客户端拒绝。`MobileUpdateService` 目前仍指向上游仓库的 `metadata.yaml`，与桌面端的指向不一致，属遗留项。
- **`channels.<频道>.tag` 必须与发布标签完全相等。** `scripts/validate-release-metadata.ps1` 在每次手动发布前做这道闸门，而发布任务检出的正是该标签，所以修正必须落在被标签指向的那个提交里。

**修改文件**：

| 文件 | 改动 |
|------|------|
| `metadata.yaml` | `product` 改为 `VeriRandom`（**必需**，见上）；`repository` / `manifest.file_name` / `manifest.signature_file_name` / `public_key_id` 改为本分支自有值，与客户端实际使用的仓库常量、清单文件名和内置验证公钥保持一致。客户端**只读取** `schema_version` / `product` / `channels`，其余字段为说明性质 |
| `.github/workflows/build_publish.yml` | 第三方 action 固定到 commit SHA（见 §6） |
| `scripts/gen-release-note.ps1` | 发布说明**优先取本仓库的 `ChangeLog.md`** 中该标签的章节，`CHANGELOG/` 只作回退。`CHANGELOG/` 是上游的树，直接读它会把**上游的发布说明与横幅**（含 `appwrite.sectl.cn` 图片与上游链接）当作本分支的发布说明发布出去，而描述的却是本分支没有的功能。下载表的镜像列也改为本分支自己的镜像前缀 `ghproxy.sectl.cn`，不再指向 `stk.sectl.cn/SecRandom` |
| `SecRandom/Services/Mobile/MobileUpdateService.cs` | `Repository` 与 `MetadataUri` 改为本分支（`WinFunan/VeriRandom`），此前移动端仍指向上游仓库与上游元数据，与桌面端 `UpdateCenterService` 不一致 |

**发布标签的三个注意点**：
1. 本分支与上游共用 `vX.Y.Z` 标签体系，因此**移动一个已存在的标签前必须确认它尚未发布过产物**；标签一旦被推送并有人据此构建，移动它就会让同一版本号对应两份不同的构建。
2. `scripts/validate-release-metadata.ps1` 只接受 `-alpha.N` / `-beta.N` 或无连字符的稳定标签，所以**不能用 `-fork.N` 这类后缀**走发布闸门——尽管 `ChangeLog.md` 的维护约定允许该后缀区分多次修订。两者冲突时**以发布闸门为准**。
3. 无 tag 的检出会被 `GlobalConstants.ReadMetadata` 回退成主号取自 `PluginApiVersions.Current` 的 `<major>.0.0-dev`（见 §15），因此发布前必须让标签落在被构建的那个提交上。

---

## 20. 品牌图标与首启引导的社区入口

**意图**：本分支的产品图标与社区入口必须是自有的，不能再显示上游 SecRandom/SECTL 的图标与链接。

**图标母版**：仓库根目录的 `logo.jpg`（529×529、`Format24bppRgb`）是全部软件图标的**唯一母版**，由 PowerShell + `System.Drawing` 离线派生，不依赖任何外部转换工具。

| 目标 | 尺寸 | 说明 |
|------|------|------|
| `SecRandom/Assets/AppLogo.png` | 512×512 | 托盘、窗口与界面内 logo 的源图。原为 128×128；所有引用处都显式指定宽高，放大不改变布局，且 HiDPI 下更清晰 |
| `SecRandom/Assets/AppLogo.ico` | 16/24/32/48/64/128/256 共 7 档 | `System.Drawing` 的 `Icon.Save` 只能写单一尺寸，故按 ICO 容器格式**手写多尺寸**（PNG 压缩条目，Vista 起支持），保证资源管理器与任务栏取到清晰档位 |
| `SecRandom.Android/Icon.png` | 512×512 | `AndroidManifest.xml` 的 `android:icon="@drawable/Icon"` 指向它 |
| `resources/secrandom-icon-paper.png` | **256×256** | 同时供 README 与 Linux 包使用；Linux 会把它装到 `usr/share/icons/hicolor/**256x256**/apps/verirandom.png`，原来 128×128 与目标目录声明不符，属顺带修正 |
| `SecRandom.iOS/.../AppIcon.appiconset/Icon-*.png` | 逐个沿用**原有像素尺寸** | 共 15 个（含 `-ipad` 变体），尺寸取自原文件，避免与 `Contents.json` 不一致 |

**圆角与 alpha**：母版是 JPEG 且**无 alpha 通道**，所以圆角必须在派生时切出来——桌面与 Android 那套用「反相路径（外方框 + 内圆角，`FillMode.Alternate` 只剩四角）+ `CompositingMode.SourceCopy`」把四角替换成透明，比例 **22.37%**（macOS 图标比例，可调），因此它们是 `Format32bppArgb` 且四角透明。**iOS 的 AppIcon 必须保持方形且不透明**：iOS 会自行套用圆角遮罩，带 alpha 的 AppIcon 也不被接受，所以那 15 个文件**不参与圆角处理**，脚本改动它们即为错误。

**修改文件**：

| 文件 | 改动 |
|------|------|
| `SecRandom/Views/SettingsPages/About/AboutSettingsPage.axaml` | 版权区新增一行 `Copyright (c) 2025-<年> WinFunan`，位于原 SECTL 版权行**之上**。两行放进同一个 `StackPanel`——`FASettingsExpanderItem` 只接受单个内容子元素 |
| `SecRandom/Views/FirstRunOobeWindow.axaml` | 首启引导结束页的链接由上游站点、上游作者 B 站与爱发电、上游 QQ 群，换成本分支社区入口：QQ 群、邮箱、哔哩哔哩、Issue、贡献指南（与关于页 `S_Community` 分组一致）。**上游链接不再出现在该页** |
| `SecRandom/Langs/FirstRunOobe/Resources{,.en-US,.ja-JP}.resx` + `Resources.Designer.cs` | 新增 5 个 `C_Community*` 键与访问器。注意该页 Designer 是**传统 ResX 生成风格**（`ResourceManager.GetString`），不是 `Verification` 页的 `Get(nameof(...))` 风格，插入时必须匹配对应形态 |

**保留未改**：`xmlns:sr="http://secrandom.sectl.cn/schemas/xaml/core"` 是**代码级内部标识**（见 §7），保持 `secrandom.sectl.cn` 不变；上游的 `C_SectlWebsite` / `C_Documentation` / `C_AuthorBilibili` / `C_Sponsor` / `C_Community` 五个键**保留未删**（只是不再被该页引用），避免误删仍被别处引用的键。

---

## 21. 上游 v3.1.5 同步（合并 `6782f5fa`）与冲突处置

**意图**：把上游 v3.1.5（集控节点、移动端云备份、安全设置移出 `settings.json`、移动端 OAuth、iOS 独立工作流）同步进来，同时**保住本分支的每一条分歧**。这是一次大合并：**35 个冲突 + 354 项非冲突改动**。

| 类别 | 冲突数 | 处置 |
|------|--------|------|
| `.resx` | 23 | 取两侧并集，逐文件验证「键集 = 双方并集、无重复键、XML 合法、无标记」 |
| 测试调用点 | 3 | `SectlAuthService` 构造签名取两侧并集。**实际有 9 处调用，其中 6 处在上游新增的测试文件里仍是 5 参调用——没有冲突标记，桌面发布任务又不编译测试工程，所以首轮 CI 也看不到**（见下） |
| `SectlAuthService.cs` | 2 | 构造函数**同时**保留 `configHandler`（我方出境闸门）与 `redirectBrokerFactory`（上游移动端回调）；`SignInAsync` 保留我方闸门，丢弃上游删掉的 `port`/`redirectUri` 两行 |
| `SecuritySettingsPage.axaml.cs` | 1 | using 取并集 |
| `THIRD-PARTY-NOTICES.md` | 1 | 上游版详尽许可分析 + 保留我方 `## SecRandom` 上游署名段 |
| `scripts/gen-release-note.ps1` | 1 | **互补合并**：我方「优先取 `ChangeLog.md`」+ 上游「去掉正文已有下载表」，形成三级回退（我方 ChangeLog → 上游 body → 上游 CHANGELOG → 占位）。不得回退成只读 `CHANGELOG/`——那是上游的树，会把上游发布说明与横幅当作本分支的 |
| 三份 AGENTS | 6 | 以上游为基础 + 补回我方独有条目。`VeriRandomLauncher` 等**产品身份类标识不得**被上游版本取代（上游那行与之只差一个词，机械合并会静默改回） |
| `build_publish.yml` | 1 | 上游把 `build_ios` job 整体移入独立的 `build_ios.yml`，故删除我方那个 job；`publish` 头部改为声明本分支禁用 iOS |

**本分支的新决定（属分歧，必须保留）**：**iOS 构建禁用**。`.github/workflows/build_ios.yml` 改名为 **`build_ios.yml.disabled`**（文件改名即失活，保留便于恢复，与仓库既有 `Build.yml.bak` 同一做法）；该文件内的 `maxim-lobanov/setup-xcode` 一并改为 SHA 绑定，使 AGENTS 中「第三方 action 已绑定」的说法为真。上游的 IPA 回填路径（`validate_release` 派发 + `backfill_release`）**有意不接入**；`build_ios` job 删除后，`publish` 的 `needs`/`if` **不得**再引用 `build_ios`。

**必须记住的三个坑（本次合并亲历）**：
- **上游把 `SecuritySettingsConfig` 移出 `MainConfigModel`**（移入加密的 `data/config/security/settings.json`，经 `SecuritySettingsStore`）。这**不会产生冲突标记**，却会让本分支 §17 的代码编译失败。已改为：`ConfigPolicyDigest.Compute(model, securitySettings, rosterDigest)` 显式接收安全设置；`ConfigPolicySignatureService` 注入 `SecuritySettingsStore`。**每次同步上游都要优先复查这一点**。
- **给某个类型的构造函数加参数时，上游新增的测试文件会静默编译失败**。本分支把 `MainConfigHandler configHandler` 插进 `SectlAuthService` 的主构造函数（第 5 位、`IAuthRedirectBrokerFactory` 之前），而上游 v3.1.5 新增的 `ControlNodeEnrollmentChannelTests`、`NodeEnrollmentTests`、`MobileRemoteDrawTests` 仍按 5 参调用——**没有冲突标记**，且桌面发布任务不编译测试工程，连首轮 CI 也照不出来。**结论：改完任何构造签名后，必须全仓检索该类型的全部构造点逐个核对参数个数，不能只信冲突列表。**
- 同一处还触发了 **CS0051**：`ConfigPolicySignatureService`（我方 §17 的 `public` 服务）持有上游的 `internal` 类型 `SecuritySettingsStore`，`public` 类的构造函数不能暴露更不可见的参数类型。已把它改为 `internal sealed class`，与其三个同类（`SecurityService`、`SettingsIntegrityService`、`SettingsIntegrityRecoveryService`）保持一致——它只在应用程序集内被 `IAppHost` 解析，改 internal 不涉及任何上游分歧。
- **取 git 里的文件内容绝不能走 PowerShell 管道**：`& git show ":2:路径"` 会让输出经控制台代码页处理，CJK 被替换成 `?`，写回即污染文件。必须用 `cmd /c 'git show ... > 文件'` 或 .NET 文件 API。失败特征是「纯 ASCII 文件全部通过、CJK 文件成片失败」。
- **CJK 不得写进 `.ps1` 字面量**（本次在文档合并脚本里又犯了一次）。中文只应作为从文件读出的数据出现。

**已知缺口**：
1. `build_publish.yml` 的 `validate_release` 仍保留上游的 iOS 派发步骤（`actions: write` 权限 + `Trigger the iOS build` + `gh workflow run build_ios.yml` + 告警兜底）。工作流已改名，因此它**每次发布都会走到那条 `::warning::`**（不会失败），建议连该步骤与那行权限一起删除。
2. 三份 AGENTS 用机械规则合并（上游为基础 + 补回我方独有条目），有 **13 处**「按同一项处理、取了上游版本」需人工复核是否吞掉了分支特有事实。
3. OOBE 步骤编号不自洽：`FirstRunOobeViewModel.IsCrossBorderStep` 判 `SelectedStep == 2`，而上游把顺序改为 8 页（`StepCount => 9` 两侧共有因而**没有冲突标记**），需对着 `FirstRunOobeWindow.axaml` 的实际页面顺序核对。
4. 本次合并（约 390 项）已由 CI 编译验证；运行时行为仍需按上面的条目在真机逐项核对。

---

## 22. 分离签名的指纹徽标（§17 的可见性补充）

**变更**：分离签名生效时，除安全设置页之外，**抽签主界面（`main.rollCall`）也显示签名公钥指纹**。

**为什么**：指纹是逐字核对签名者身份的唯一手段，只在设置页显示意味着日常抽签的人看不到「本机抽取到底由谁签发」。徽标内容是 `已锁定 · 指纹 <32 位大写十六进制>`，悬停显示签名者与签发时间。

**实现要点（都要保留）**：
- 只区分「未启用（不显示）」与「已验证（显示指纹）」两态：验签失败的策略在启动闸门（`App.OnFrameworkInitializationCompleted`）就被拦下，到不了抽签界面。
- 徽标放在 `RollCallPage.axaml` 根 `Grid` 第 1 列左上角，**不放进** `RollCallControlPanelTemplate`：那个面板会随 `MoreSettings.RollCallControlPanelPosition` 左右换边，里面每个控件还有各自的显隐开关，放进去的徽标会跟着跳边。
- `ConfigPolicySignatureService` 新增 `PolicyChanged` 事件：安全设置保存时（完整性模式住在那里）或签发文档时触发。抽签页 ViewModel 比「操作员去签发」早得多就建好了，只靠构造时取一次或只在导航时刷新，都会让操作员在设置页启用签名后回到抽签界面看到旧状态。事件的 `add`/`remove` accessor 只在第一个订阅者到来时挂上存储的 `Saved`，最后一个订阅者离开时摘掉。
- 事件可能来自非 UI 线程（设置存储也会被后台路径保存），所以 ViewModel 用 `Dispatcher.UIThread.Post` 回到 UI 线程再改属性。
- 文案键 `C_SignedPolicyBadgeFormat` / `C_SignedPolicyBadgeTipFormat` 放在 `Langs/MainPages/RollCall/`（中英日三语齐备），经该页 `Resources.Designer.cs` 的手写属性暴露。该 designer 是签入的自动生成文件，IDE 重新生成时会从 resx 恢复这两个属性，所以手写是自愈的。
- 目前只挂在点名页；`LotteryPage` 结构相同，需要时把同一块 `StackPanel` 加进它的根 `Grid` 并在 `LotteryPageViewModel` 加同一组属性即可（文案键可直接复用 `Langs/MainPages/RollCall` 的）。

---

## 23. 分离签名覆盖名单（§17 的接线）

**变更**：`ConfigPolicySignatureService` 现在真的把**名单摘要**喂给 `ConfigPolicyDigest.Compute`（`Sign()` 与 `Verify()` 两个调用点都补上第三个参数）。此前该参数一直省略，`RosterPolicyDigest` 因此写好了却零引用。服务新增第四个构造参数 `IProfileCatalogManager`（只经 DI 构造，全仓无手工构造点）。

**覆盖什么**：只有**身份映射**——学生的学号/姓名/分组/性别/停用，奖品的编号与名称。**不含**奖品权重与库存，也不含学生权重（学生记录根本没有权重字段）。由 `SecuritySettingsConfig.ConfigIntegrityIncludeRosters` 控制，**默认关闭**：打开意味着任何一次增删改名都会让签名失效，那必须是显式选择。

**「要不要覆盖名单」这件事本身由 `rosters` 键的存在来记录**，而不是由开关字段记录（`ConfigPolicyDigest.Compute` 只在 `rosterDigest` 非空时写入该键）。由此：
- 打开覆盖会改变摘要 → 旧签名立刻失效。这正是要的：不能靠关掉开关悄悄缩小范围
- 名单为空时 `RosterPolicyDigest.Combine([])` 仍返回真实摘要，所以「开着但还没有名单」与「关着」不会长得一样
- 因此 `ConfigIntegrityIncludeRosters` 被加进 `SelfReferentialFieldNames`：**必须**排除在投影之外，否则开启后这个开关会被自己的策略锁住，操作员再也翻不回来（与完整性模式、篡改动作、恢复源同一类自指字段）

**还没做（下一步，别丢）**：
1. 安全设置页缺一个「覆盖名单」开关与三语文案，现在只能改配置文件才能打开——这就是之前登记的「`IncludeRosters` UI 开关」缺口
2. 名单被覆盖后**列表页的编辑不会被锁**（`ConfigPolicyLock` 只锁设置页控件）。这是有意的：锁只是防误操作的示能，真正的强制是摘要不符时由启动闸门拦下。但设置页文案必须写明「改动名单会让签名失效、需要重新签发」
3. `RosterPolicyDigest` 经 `IProfileCatalogManager.Load*` 读名单，而该方法在**数据需要规范化时会顺手写回**（补 RecordId、应用排序）。规范化幂等且确定，所以第一次之后不再写盘、两侧摘要也一致；但若将来把摘要算进抽取热路径，这一点会被放大

---

## 24. 闪抽：焦点回落选项 + 信标预取（已侦察，待实现）

**需求（用户指定）**：（1）为闪抽及其快捷键调用途径增加选项——在调用前记录当时的前台/活动窗口，闪抽窗口关闭后把焦点还回去；（2）在闪抽动画切换时提前 0.5~1 秒异步拉取信标，以减少网络表观延迟。

**侦察结论：两处与直觉不同，动手前必须先看**

- **「丢弃式」预取是有害的**。`BeaconEntropyProvider.ReserveAsync`（`SecRandom/Services/Verification/BeaconEntropyProvider.cs:44-85`）在**返回种子之前就把 `data/proofs/beacon-state.json` 落盘**，因此一次没被用掉的预取会**消耗一个脉冲序号并留下一个可见的证明缺口**（该行为被 `SecRandom.Core.Tests/BeaconEntropyTests.cs:120-132` 钉住）。所以预取必须把 `BeaconSeedReservation` **交给抽取复用**，绝不能在抽时再调一次。`_gate` 是 `SemaphoreSlim(1,1)`：串行但**不合并**，第二次调用会等完再占一个新序号。
- **它今天已经基本被动画盖住了**。信标在 `VerificationDrawCoordinator.cs:180` 被 await，而承载它的 `verificationDrawTask` 是在 `QuickDrawPageViewModel.cs:246` 创建的——滚动动画在 `:233` 就已发起、`:253` 开始预览，同一轮 UI 内并发。也就是说**内置通知动画开着时，网络延迟已经被动画掩盖**。真正还能抢回来的只有两段空档：`await BeginClassIslandAnimationAsync`（`:238`，ClassIsland IPC，可能很慢）之前，以及 `showBuiltInNotificationAnimation == false`（`:231/:244`，`skipPreview: true`，**根本没有动画**）这条路径——后者收益最大。
- **焦点回落没有单一入口**：开窗入口是 `App.ShowQuickDrawWindowAsync()`（`SecRandom/App.axaml.cs:2646`），但 **IPC 路径绕开了它**（`Services/Ipc/ProtocolCommandRouter.cs:436`）；而六条路径最终都汇到 `QuickDrawPageViewModel.StartAuthorizedTriggeredDrawAsync()`（`ViewModels/MainPages/QuickDrawPageViewModel.cs:191`）。
- **抓焦点必须早于密码弹窗**：`App.axaml.cs:2646` 里的 `AuthorizeTriggeredDrawAsync()` 在 `:2656`；`ProtectQuickDrawStart` 开着时会弹 `SecurityVerificationWindow`，而 `App.GetRootWindow()`（`:167-186`）自身会 `floatingRoot.Activate()` ⇒ 弹窗之后再抓，抓到的是**我们自己的窗口**。

**实现要点（按此写，别改顺序）**

1. 平台能力必须**有状态**，不能塞进 `IWindowFeatureService`（那是无状态开关契约，只有"目标句柄 + 布尔"两个输入，表达不了"记住另一个窗口、稍后把它提到前台"）。照 `IRemovableStorageCatalog` 的形状做：`SecRandom.Platforms.Abstractions/` 新增接口（如 `PlatformWindowHandle? Capture()` / `bool TryRestore(PlatformWindowHandle)`）+ `IPlatformServiceRoot` 上加一个属性 + `SecRandom.Platforms/PlatformServiceCollectionExtensions.cs:15-21` 一行注册 + `SecRandom.Platforms` 里的 Unsupported 桩 + Windows/Linux/macOS 各一实现 + `SecRandom/Mobile/MobilePlatformServiceRoot.cs` 空实现。
   **必须一次全做完**：只加接口或只加 root 属性会让 5 个 root 全部编译不过，不存在"安全的中间态"。
2. Windows 实现用 `GetForegroundWindow` + `SetForegroundWindow`——全仓目前**零命中**，是全新原生代码（`SecRandom.Desktop/UiAccessStartup.cs` 不做前台窗口操作，它只复制提升后的令牌并设 `TokenUIAccess`）。`SetForegroundWindow` 受 Windows 前台锁限制，要在**我们还持有前台时**调用（`Closed` 处理器内、窗口真正销毁前），并跳过 `App.IsStopping`；外部通知路径（`App.axaml.cs:2664-2671`）**根本没有窗口**，不能回落。
3. 落点：捕获 → `ShowQuickDrawWindowAsync` 顶部（`App.axaml.cs:2646`，**必须早于 `:2656`**）+ `ProtocolCommandRouter.HandleQuickDrawAsync`（`:436`）；回落 → 扩展现有唯一的 `Closed` 处理器（`App.axaml.cs:2725-2729`，那里已经清空 `_quickDrawWindow`/`_quickDrawNotificationSettings`）。
4. 选项放**浮动窗口设置页**（`settings.personalized.floatingWindow` / `FloatingWindowSettingsConfig`），照 `S_Interaction_Draggable` 行写（XAML `Views/SettingsPages/Personalized/FloatingWindowSettingsPage.axaml:117-124`；代码后置**没有逐字段接线**，靠 `Settings.PropertyChanged → ConfigHandler.Save()`，`OnLoaded`/`OnUnloaded` 订阅）。该页 i18n 目录是 `SecRandom/Langs/SettingsPages/FloatingWindow/`（三语齐备）。
   ⚠️ 新增的公开属性会**同时被集控读写**（`ControlSettingsCatalog.cs:74` 的反射映射）：若不允许远程改，必须加进 `ControlSettingsCatalog.cs:143` 的 `ReadOnlyPaths`，并在 `ControlSettingsLabels` 的 `floating_window` 映射里补文案。
5. 信标预取：把 `ReserveAsync` 提到 `await BeginClassIslandAnimationAsync` 之前并发等待，把得到的 `BeaconSeedReservation` 传进抽取路径**复用**；不要新增第二次 `ReserveAsync`（见上）。无动画路径（`skipPreview`）优先。

**可选更省方案（未采纳，待用户拍板）**：`WindowFeatures.NoActivate` 已声明且 Windows 已实现（`Platforms.Windows/WindowsWindowFeatureService.cs`），但**全仓无人请求**；闪抽窗口也没设 `ShowActivated`（`App.axaml.cs:2692`，只有浮动窗设了 `ShowActivated="False"`）。若改成"永不抢焦点"，就完全不需要原生焦点代码——代价是闪抽窗口不再接收键盘输入，且要在 `:2602/:2633/:2676` 去掉 `Activate()`。

---

## 25. 闪抽焦点回落 + 信标预取（已实现，落地 §24 的两个需求）

**两个开关都默认关闭、都做进了 UI**：

| 开关 | 位置 | 配置字段 |
|------|------|----------|
| 闪抽结束后归还焦点 | 浮动窗口设置页 · 交互组（`S_Interaction_RestoreFocusAfterQuickDraw`） | `FloatingWindowSettingsConfig.RestoreFocusAfterQuickDraw` |
| 抽签前预取信标脉冲 | 抽取验证页 · 信标组（`S_BeaconPrefetch`） | `VerificationSettingsConfig.BeaconPrefetchEnabled` |

**焦点回落**：新增平台能力 `IForegroundWindowService`（`Platforms.Abstractions`：`IsSupported` / `Capture()` / `TryRestore()`）。它**必须**是有状态契约，不能塞进 `IWindowFeatureService`——后者是"给一个句柄套一个布尔属性"的无状态开关，表达不了"记住另一个窗口、稍后再送给它"。Windows 实现是 `Platforms.Windows/WindowsForegroundWindowService.cs`（`GetForegroundWindow`/`SetForegroundWindow`，**本分支首次出现的原生前台窗口代码**）；Linux/macOS/桩/移动端一律返回 `SecRandom.Platforms.UnsupportedForegroundWindowService.Instance` 并因此报告 `IsSupported=false`（按 `Platforms.Abstractions/AGENTS.md`"不实现就不许声称支持"），这些平台上开关**不生效**，页面描述已写明"目前仅 Windows 支持"。

接线落在 `App.ShowQuickDrawWindowAsync` 顶部与 `GetOrCreateQuickDrawWindow` 里唯一的 `Closed` 处理器：
- 捕获**必须早于** `AuthorizeTriggeredDrawAsync`——`ProtectQuickDrawStart` 会弹验证窗，而 `App.GetRootWindow` 自身会 `Activate()` 浮动窗，晚于此处的捕获会记到我们自己的窗口
- 回落放在 `Closed` 里，因为 `SetForegroundWindow` 一旦失去前台就会被拒；应用正在退出时不碰别人的窗口（**注意写法**：`IsStopping` 是**实例**成员，而承载它的辅助方法与 `Closed` 处理器都是 `static`，所以必须写成 `Current is { } app && !app.IsStopping`——直接写 `IsStopping` 就是 CS0120。这条 CI 报错最初正是它，由 PR #2 修正）
- 拒绝授权与"外部通知"两条路径会清空捕获（后者根本没有窗口可回落）
- **IPC/集控路径不走 `ShowQuickDrawWindowAsync`，因此不参与这个开关**

**信标预取**：`BeaconEntropyProvider` 新增 `Prefetch()`，**只取脉冲、不占序号**，并把结果连同**当时的端点**一起缓存；`ReserveAsync` 改走 `TakePrefetchedPulseAsync`：端点没变就用缓存（取缓存失败则安静地重新获取），端点变了就丢弃——否则换过端点后会把旧端点的脉冲当作新端点的记录进证明。本次实现**修正了 §24 的原始设想**：那里担心"预取会消耗序号并留下证明缺口"，实际上序号只在 `ReserveAsync` 内落盘，所以只预取脉冲完全无副作用；剩下的代价只有"脉冲跨周期后评分减半"，可以接受。调用点同样在 `ShowQuickDrawWindowAsync` 顶部（比绘制任务早，把 ClassIsland IPC 与开窗耗时也一起盖住）。

⚠️ **`ConfigPolicyDigest.ScopeId` 已从 `verirandom-config-policy/v2` 升到 `v3`**：`BeaconPrefetchEnabled` 落在被策略整棵投影的 `General.Verification` 子树里，覆盖字段集变了就必须换 id（该文件的显式要求）。后果是**任何已签发的旧策略文档都会变成 `DocumentMalformed`**，进而触发启动完整性闸门——本次尚未发布，重新签发即可；将来再有"往被覆盖子树里加字段"的改动，务必一起升 id 并提前告知使用方。

**未做**：§24 末尾的"永不抢焦点"替代方案仍未采纳。另外顺带查清——`FloatingWindowSettingsConfig.DoNotStealFocus` 是**死设置**：只有 `ControlSettingsLabels` 的标签映射、`SettingsSearchService` 的搜索 id 与 designer 引用它，**没有任何页面绑定、也没有任何运行时代码读它**。本次没有动它。

**⚠️ 一个必须记住的编译边界（本轮第一次 CI 就栽在这里）**：让抽签页显示指纹时，最初把 `ConfigPolicySignatureService` 当作 `RollCallPageViewModel` 的**构造参数**——它是 `internal`，而那个 ViewModel 是 `public`（手机壳与 XAML 都用它），于是 `CS0051`。这与 §21 里那条正好相反：那次能收窄的是**我方**类型，这次消费者是**上游的 public VM，收窄不了**，所以正确做法是**不把它当参数**，改在构造时用 `IAppHost.TryGetService<ConfigPolicySignatureService>()` 静态解析（`ConfigPolicyLock` 早就这么做）。附带好处是保持了"取不到就不显示徽标"的可选语义。**不要把它改回构造注入**——那会重新引入 CS0051，而且编译器只在拥有该 public 成员的程序集里报出来。

---

## 26. 发布说明不再带下载链接表

**变更**：`scripts/gen-release-note.ps1` 不再生成「下载链接」表（原本每个资产两列：GitHub 与 `https://ghproxy.sectl.cn/...` 镜像 ✗）。SHA256 表保留，说明改为「请在下方 **Assets** 中下载文件；下载后请核对 SHA256」。

**为什么**：本分支还没有搭建任何中转/镜像服务，那一列是**死链**；而 GitHub Release 页面本身就在 Assets 里列出全部产物，自造一张链接表只会让用户以为存在第二条下载路径。

**注意**：
- 发布说明是在**标签处**生成的（`build_publish.yml` 的 `Generate Release Note` 步骤执行 `./scripts/gen-release-note.ps1`），所以这类改动**必须活在被打标签的提交里**，否则发出去的仍是旧说明
- 脚本仍保留「从正文里剥掉一张自带下载表」的逻辑（`**下载链接**` 标记），这样万一 `$BodyPath` 带着旧表也不会重复
- `metadata.yaml` 的 `github_mirror.prefix` 仍是 `https://ghproxy.sectl.cn/`——那是给**更新客户端**解析元数据用的另一条路径，本次没有改动；中转服务不存在时客户端的镜像尝试会失败并回退到 GitHub（客户端既有行为）
- iOS 回填路径（`scripts/ReleaseManifest/Update-ReleaseManifest.ps1`）在本分支**已禁用**，本次没有动它；已确认它**不**造镜像链接（该目录脚本里没有任何 `ghproxy` / `下载链接` / `releases/download` 引用）
- 顺带修掉两个真实缺陷：
  1. 脚本原先用 `Get-Content "./ChangeLog.md"` 切行，而本仓库自己的文件是 **LF-only**、上游的是 CRLF；在 **Windows PowerShell 5.1** 下 `Get-Content` 会把多处 LF 断行并成长行，**两个 bullet 因此被并成一行**（产物里肉眼看不见）。现改为 `Get-Content -Raw` + 显式按 `\r\n|\n|\r` 切分，两种 PowerShell 都正确。已用"受控迷你样本 + 真实 ChangeLog"各跑一遍验证：源 10 个 bullet → 产物 10 个 ✓
  2. 该脚本**必须带 BOM** 保存：它是本仓库唯一含中文字面量的 `.ps1`（其它脚本都是纯 ASCII，所以都没有 BOM），而 5.1 会把无 BOM 脚本按 ANSI 解码，产物里那段中文就成乱码。CI 用 `pwsh`，本来不受影响，加 BOM 是为了保护在 5.1 本地跑这个脚本的人

---

## 27. About 页：移除横幅占位、接入本分支头像

**变更**：
1. `Views/SettingsPages/About/AboutSettingsPage.axaml` 的**横幅占位框已删除**。横幅本身仍是可选的（`LoadBanner()` 只认 `Assets/Banners/verirandom-banner-{cn,en,ja}.png`，缺 zh/ja 时回退到 `-en.png`，并**刻意不回退**到上游的 `secrandom-banner-*.png`）；没有独立横幅时页面不再显示任何占位框，只留标题。资源键 `C_BannerPlaceholder` 因此成为**死键**（`Langs/SettingsPages/About/` 三语 resx + designer），本次保留未删。
2. 新增资源 `SecRandom/Assets/ForkAvatar.png`（164×164 PNG），并把「社区」分组展开器的图标从 Fluent 字形 `PeopleFilled` 换成它——与上游作者分组使用 `AuthorAionflux.png` 的写法完全一致（`<fa:FAImageIconSource Source="/Assets/ForkAvatar.png" />`）。社区分组里那个宽条占位已替换为 `Assets/WinFunan.png`（200×200，按高度 64 等比缩放）；行文案已从「资源待补：本分支社区图片（占位）」改为「社区图片」。键名已在补上资源后从 `C_CommunityImagePlaceholder` 改名为 **`C_CommunityImage`**（三份 resx + designer + XAML 的 `x:Name` 与 `Content` 一并改），全仓代码与资源中已无旧名，旧名只作为历史说明留在该行注释与本节里。

**注意**：`FAImageIconSource` 指向**不存在**的资源会抛异常，所以这张图必须与代码一起提交（`git status` 里它显示为 `?? SecRandom/Assets/ForkAvatar.png`，容易漏）。

---

## 28. 证明重放：从"可信与否"到"本该是谁被抽中"

**背景**：此前的证明只给出可信度评分，无法回答"按这份证明本该抽中谁"。调查结论是**材料早已齐备**：`payload` 是 base64url 的二进制帧，其中含**明文种子**（偏移 17..48）与每个候选的裸 `RecordId` + `weightMicros` + `occurrenceIndex` + `isGuaranteed`，响应帧里是**裸 Guid 的中奖者**（无盐）。缺的只是解码器与重放器。

**本轮改动（全部在 Core，保持无文件 I/O）**：
- `VerificationWireCodec` 新增 `TryDecodeProofPayload` / `TryDecodeDrawRequest`（并补上缺失的 `ReadByte` / `ReadInt64` 私有助手）——此前这段帧布局知识在 `VerificationDrawCoordinator` 与 `WitnessClient` 里**各重复实现一遍**，现在有了唯一解码入口
- 新增 `ProofReplayService.Replay(payload, mode, engineVersion)`：解码 → `ManagedVerificationKernel.Draw` → 与记录的中奖者**逐位置**比对，返回 `Reproduced` / `Mismatch` / `NoLocalSeed`（正式公证的种子来自服务端签名的锁单，文件里那 32 字节是**全零**，不可由文件重放）/ `UnsupportedFormat`（负载解不开或引擎版本不符）
- 新增 `SecRandom.Core.Tests/ProofReplayTests.cs`：往返成功 + 篡改中奖者 → `Mismatch` + 篡改权重 → `Mismatch` + 正式公证 → `NoLocalSeed` + 异版本/垃圾负载 → 拒绝而不抛

**必须遵守的两条**：
- **只重放"抽样"这一步**：候选池、权重、抽样模式、数量一律取**记录里的**，绝不能拿当前名单或当前历史重算（那会重放另一次抽取，而不是证明所描述的那次）
- 重放证明的是"**记录输入 → 记录结果**"的自洽，**不是**内核无偏（那是 `scripts/FairnessAudit/` 统计线的职责），也**不能**证明种子诚实随机、名单就是真实班级名单、抽前没有筛过名单

**应用层与界面（本轮已完成）**：
- `SecRandom/Services/Verification/ProofReplayFileService.cs`：遍历 `DrawProofExportService.EnumerateProofPaths()`（`data/proofs/<yyyy-MM>/<yyyy-MM-dd>/*.srproof.json` 是**递归**布局，没有扁平目录），按 `proof.Chain.Index` 排序；base64url 自行解析（不依赖 `WitnessClient` 里那些 `internal` 助手）；名单文件按根属性 `prizes` / `students` 判别后用 `ConfigServiceBase.JsonOptions` 反序列化（注意 `Name` 是 `[JsonIgnore]`，名单名来自文件名），并以 `RosterDigest.Compute` 与审计负载里的 `rosterDigest` 比对——**该字段不是证明的独立字段**，藏在 `auditPayload` 的 JSON 里，且"抽取时的活动档案 ≠ 被抽名单"时会被**静默省略**
- `SecRandom/Services/Verification/ProofReplayViewService.cs` + `Views/Verification/ProofReplayView.axaml(.cs)`：独立**模态**视图（view id `main.proofReplay`、桌面用 `ViewPresentation.Modal` + `NewHost` 开新窗口）。**不可编辑画布**：`Canvas` + 双向 `ScrollViewer`，节点按链序等间距排布，节点上显示**抽取时间**与链序号，节点间画连线；只能点击选中，无拖动、无缩放。右侧面板显示选中节点详情、选择名单、执行重放，并列出**记录**与**重放**的中奖者（给了名单就显示**姓名**，否则显示 recordId 前 8 位）
- 入口：抽取验证页 `S_ProofFolder` 行的第三个按钮 `C_OpenProofReplay` → `OpenProofReplay_OnClick`
- **手机分支也必须注册该视图**：`App.axaml.cs` 有两处视图链（手机分支 `AddView<MobileRootView>…` 不带 presentation 参数，桌面分支带 `ViewPresentation.Modal`），而该设置页在**所有宿主**上都注册，只注册桌面会让手机端点按钮抛 `KeyNotFoundException`。两个服务注册在**共享**分支
- 文案 22 个键复用**抽取验证页自己的**本地化目录（`Langs/SettingsPages/General/Verification/`，该目录 designer 是 `Get(nameof(...))` 简式），三语齐备、无 `。` 结尾；没有新建目录，因为该视图就是该页的一个入口
- **已知限制**：`ProofChainHead` 不暴露 `RemovedIndices`（保留期删除记录只存在于 `internal` 的文档类型里），所以窗口只能显示 `RetainedFromIndex` 以下的"保留期截断"，无法区分"保留期删除"与"真正的缺口"；名单摘要缺失时核对结果会显示"不一致"而不是"未知"（文案已把这两种情况合并说明）

---

## 29. 信标「每分钟后台自动预取」开关（默认关闭）

**变更**：新增 `VerificationSettingsConfig.BeaconAutoPrefetchEnabled`（默认 `false`，抽取验证页 · 信标组第二行）。它与 §25 的 `BeaconPrefetchEnabled` **同时开启**才生效：后台每分钟取一次最新脉冲放入 `BeaconEntropyProvider` 的单槽缓存，若在这一分钟内开始抽取，`ReserveAsync` 直接消费缓存、没有任何网络等待。

**三处必须一起保留**：

1. **缓存陈旧上限**（`BeaconEntropyProvider.PrefetchedPulseMaxAge = 60 秒`）：缓存条目带取回时刻，超过**一个脉冲周期**即丢弃。没有它，每分钟预取会让几小时前的脉冲一直躺在缓存里等下一次抽取——跨周期只影响评分，但预取的意义是省成本，不该反手把半个评分赔进去
2. **`ConfigPolicyDigest.ScopeId` 再次升级**（`v3` → `v4`）：新字段落在被策略**整棵投影**的 `General.Verification` 子树里，覆盖字段集变了就必须换 id（与 §25 同一条规则，链是 `v1 → v2 → v3 → v4`）。已签发的旧策略文档会变成 `DocumentMalformed`，重新签发即可；本分支目前没有真实用户持有已签发策略，影响为零
3. **预取只取脉冲、不占序号**（§25 已确立）：`BeaconPrefetchScheduler` 只调用 `Prefetch()`，序号仍在 `ReserveAsync` 内落盘，所以定时预取即使一整天没人抽签也不消耗序号、不在证明链上留缺口——这是「每分钟跑一次」能够安全存在的前提

**实现落点**：`SecRandom/Services/Verification/BeaconPrefetchScheduler.cs`（`BackgroundService`，`TickInterval = 1 分钟`，整轮 try/catch，失败只记 debug 并在下一分钟重试），在 `App.axaml.cs` 抽取证明那组 hosted service 之后注册（**共享分支**，桌面/平板/手机都有信标设置）。

**与 §25 的关系**：§25 记录的「按动画剩余 5 秒取脉冲」那版调参**从未保留**（用户决定改为周期预取，已回退）；`Prefetch()` 与 `TakePrefetchedPulseAsync` 的端点匹配逻辑仍按 §25。

---

## 30. 证据打分并入证明重放窗口（共用自由画布）+「跳转到最新证明」

**变更**：`S_ProofTrust` 那张卡从抽取验证页**整体移入** `main.proofReplay` 窗口的右侧面板，与重放共用同一块自由画布：**选中哪个节点就评哪一份证明**（不再是「永远只看最新一份」）。画布右上角新增「跳转到最新证明」按钮（`C_ProofReplay_JumpLatest`），一键选中链尾并滚到最右端。

**为什么合并**：重放回答「按这份记录本该是谁中」，打分回答「这份记录本身有什么支撑」——两个问题指的是**同一份证明**。分成两处时，用户得先在设置页对最新一份打分，再开另一个窗口按链序号找同一份，纯属自找错位。

**两条实现要点**：

1. **链完整性改成按节点判定**（`ProofReplayFileService.IsChainIntactFor`）：旧的设置页用法是整条链 `Verify().IsHealthy` 一刀切，因为那里只评最新一份；窗口既然允许选任意节点，就必须让**自己文件被改过的那一个**归零，而不是让它搭别人的便车。因此判定是「链级断裂（gap / broken link / beyond head）照旧一票否决」+「`Modified` / `Unreadable` / `UnsupportedVersion` 这三类问题只要点名了本节点就否决」。除此之外仍完全委托 `ProofIntegrityVerifier`，不自建校验
2. **评估所需的四项证据全部来自磁盘上的同一对文件**：Up 文件给链位、回执与时间戳，参考兄弟件（`OwnProofPaths.FromUpPath`）给信标脉冲；时间戳必须验签通过才算数，回执必须绑定到这份证明。`ProofReplayFileService` 因此新增 `OwnProofExportService` / `ProofIntegrityVerifier` 两个构造依赖（都是宿主单例）

**顺带修正的历史描述**：§16 的「修改文件」一段写的 `VerificationSettingsPage.axaml(.cs)` 新增 `S_ProofTrust` 区块，**位置已被本条取代**——打分触发与 `FormatTrustReport` 等格式化助手现在都在 `Views/Verification/ProofReplayView.axaml(.cs)`；那批键继续复用抽取验证页自己的本地化目录，没有新建目录。设置页那句「按最新一份打分」的描述随卡片一起消失，别再按旧位置找它。

**布局注意**：画布外的 `ScrollViewer` 更名 `ChainScroll`。「跳转到最新证明」的滚动**必须 post 到布局之后**——点击时 `Extent` 还是布局前的旧值，按它算出的偏移会被夹回 0。

---

## 31. 参考名单：`使用当前名单` + 名单页 `导出证明参考文件`（为什么 CSV/XLSX 不行）

**两个入口**：

1. **重放窗口 · 使用当前名单**（`C_ProofReplay_UseCurrentRoster`）：按**选中节点**的抽取类型取当前活动的点名名单 / 奖池（`IProfileService.CurrentStudentList` / `CurrentPrizeList`），先用 `FAContentDialog` 弹一个**只读成员预览**（编号、姓名、分组/性别或数量，停用成员标出），确认后才作为参考名单。这是窗口里**唯一**允许读实时状态的地方，而且正是名单摘要存在的意义——"我现在这份名单是不是抽取时那份"；**重放本身仍然只用证明里的候选池、权重与种子**
2. **名单/奖池页 · 导出证明参考文件**（`C_ExportProofReference`，两个页面各一颗按钮）：`ProofRosterReferenceExporter` 生成纯 JSON，形状就是磁盘上的名单文件（`students` / `prizes` 根属性），只拷贝 `RecordId`、`Id`、`Name`、`Group`、`Gender`、`Exists`（奖品另加 `Count`、`Weight`）与 `Tags`，**不带附件设置**；重放窗口 `LoadRoster` 原样就能读

**为什么现成的导出（CSV/XLSX）不能当参考名单**（这是本轮唯一的"否"，写下来免得反复问）：

- 历史导出**故意不写 `RecordId`**（AGENTS 明令：`RecordId`/`DrawRoundId` 绝不进导出文件），而重放需要的两件事都以它为准：中奖者在证明里记的是裸 `RecordId`，名单摘要算的也是 `RecordId → 显示信息` 的映射。没有 `RecordId`，**姓名对不回中奖者，摘要也算不出来**
- 把导出的 CSV/XLSX 再导入成一份新名单**也救不了**：导入会给每条记录**新分配** `RecordId`，于是摘要必然不同——界面会说"不一致"，而实际是同一批人，这个坑比不支持更糟
- 因此参考名单只有两种合法来源：**当前名单**（实时读取）或**本功能导出的 JSON**（携带 `RecordId`）。若将来想让导出文件也能当参考，唯一路径是给历史导出**可选**加一列 `RecordId`（默认关闭），那要先改 AGENTS 里"绝不进导出文件"的约定，属于单独决策

**必须一起保留的约束**：

- `ProofRosterReferenceExporter` 拷贝的字段**必须与 `RosterDigest.Compute` 哈希的字段完全一致**（学生：`Id`/`Name`/`Group`/`Gender`/`Exists`；奖品：`Id`/`Name`/`Count`/`Weight`/`Exists`，加上各自的 `RecordId`）。少拷一个字段，摘要就变了，之后每一次核对都会报"不一致"，而界面上没有任何线索能解释
- 参考文件与**名单传输导出**（Excel/CSV/二维码）是两件事，两个按钮分开正是为了让"CSV 也能当参考"这种预期不可能出现

---

## 32. 下游版本号：`vX.Y.Z Mu N`（不递增上游 SemVer）

**目标**：本分支的版本号跟随上游，但需要在上游版本不变的前提下发布下游自有修订。约定为在上游版本后追加 **Mu 序号**：`v3.1.5 Mu 1`、`v3.1.5 Mu 2` …。排序键是**（数值核心, Mu 序号）**的元组——`Mu 2 > Mu 1`，且任何 Mu 版本都 `> 上游 v3.1.5`、`< 上游 v3.1.6`。

**为什么不用 SemVer 的 `-mu.1`**：SemVer 把 `-x` 视为"该版本的预发布"，不仅在语义上把下游的成品说成"上游版本的预览"，还会让 `3.1.5-mu.1` **排在 `3.1.5` 之下**——于是「上游发布 3.1.5 之后我们补一版」永远无法作为更新推给已经装了 3.1.5 的用户。用一个排序上位于 `3.1.5` 之后的后缀是这条需求的硬要求，这也正是它必须落在自有解析器而不是 `Version.TryParse` 上的原因。

**唯一规则**：`SecRandom.Core/Helpers/ReleaseVersion.cs`（`ReleaseVersion.TryParse` → `ReleaseVersionKey(Version Core, int MuOrdinal)`）。分隔符可以是空格、`-`、`_`、`+`、`.`，`Mu` 不区分大小写，所以 `v3.1.5 Mu 1` / `v3.1.5-Mu.1` / `v3.1.5_Mu_1` / `v3.1.5+Mu1` 等价；尾部的 SemVer 预发布后缀照旧被丢弃（`v3.0.0-beta.1` → 核心 3.0.0、序号 0）。

**所有闸门都改成走这条规则**（缺一处就会让 Mu 版本在那一处退化成"和上游版本相同"或"解析失败"）：

| 位置 | 原来的行为 | 现在 |
|---|---|---|
| `SecRandom.Core/Services/Archive/DataArchiveService.IsSupportedV3ProducerVersion` | 只剥 `-`/`+` 后缀，再 `Version.TryParse` | 走 `ReleaseVersion`，Mu 版本能恢复它自己导出的归档（否则**拒绝自己的备份**） |
| `SecRandom/Services/Updates/UpdateVersionComparer` | 同样只剥后缀再比数值核心 | 走 `ReleaseVersion` 比较（核心, 序号），于是 Mu 2 能推给 Mu 1 |
| `SecRandom.Launcher/Program.cs` `ParseVersion` | `Version.TryParse`，Mu 名字直接失败 → 两个 payload 并列 | 返回 `(Version, Mu)` 元组并按它排序（该程序集是独立可执行，无法引用 Core，故为**镜像实现**，改规则时两边一起改） |
| `scripts/validate-release-metadata.ps1` | 只认 `-alpha`/`-beta`，其余带 `-` 一律 `Unsupported prerelease tag` | Mu 标签归 `release` 频道；`tag:` 的取值正则允许空格（`[^\r\n]+?`），否则带空格的标签永远匹配不上 |
| `.github/workflows/build_publish.yml` | `-p:Version=` 与 `PKG_VERSION` 直接用标签原文 | 先过 `scripts/Format-ReleaseVersion.ps1` 变成 `3.1.5-mu.1`（MSBuild/NuGet 不接受空格）；发布产物的 prerelease 标志改为只认 `-alpha`/`-beta`/`-rc`，Mu 版本按正式版发布 |

**标签可以带空格**：`git tag "v3.1.5 Mu 1"` 之后 GitHub 的 `ref_name`、`git describe`、GitInfo 的 informational version 都会原样带回空格，因此界面显示的就是 `v3.1.5 Mu 1`。文件名的空格由 GitHub 自行 URL 编码，产物名沿用标签原文；只有 `-p:Version` 与 NuGet 包版本必须是无空格的 SemVer 形式。

**发布流程不变**：把 `metadata.yaml` 的 `channels.release.tag` 改成与 Mu 标签**完全相等**（含空格）再打标签，`validate-release-metadata.ps1` 会核对这一点；更新客户端据此解析频道 → 标签。

---

## 33. 点名结果浮窗（把抽取结果缩成置顶小窗）

**功能**：点名页控制面板新增「结果浮窗」按钮，点击后打开一块**无边框、置顶、可拖动**的小窗显示当前抽取结果，同时把主窗口收起——课堂演示课件时也能一直看见谁依次回答问题。

**实现（沿用计时器小窗那条已验证的路子，不是新机制）**：

- `Views/MainPages/ResultMiniWindow.axaml(.cs)`：直接派生 `Window`（`WindowDecorations=None`、`Topmost=True`、`ShowInTaskbar=False`、`CanResize=True`、透明背景 + 半透明圆角卡片）。内容就是主界面那个 `RollCallResultPresenter`，套在 `Viewbox` 里（设计尺寸 620×420，向下缩放），因此**结果、显示设置、动画全部仍由 Host 单例 `RollCallPageViewModel` 提供**，浮窗没有复制任何结果状态
- `Services/ViewEngine/ResultMiniWindowService.cs`：开窗/复用/还原。**顺序是承重的**：先 `Show()` 浮窗，再 `App.SetMainWindowVisibility("hide")` 收起主窗口——Avalonia 在最后一个窗口关闭时会退出应用，反过来做会在浮窗出现之前把整个应用关掉（与计时器小窗同一条规则）
- 关闭浮窗（右上角按钮或窗口关闭）一律**还原主窗口**：让用户停在"只剩一张浮窗卡片、看不到任何窗口"的状态比多一次点击更糟
- **桌面专有**：`RollCallPageViewModel.SupportsResultWindow => App.IsDesktop` 决定按钮是否出现，`ResultMiniWindowService` 只注册在 `BuildHost()` 的桌面分支。手机/平板把结果留在主界面里显示（`MobileDrawPage` 用的就是同一个 presenter）

**拖动**：整块可拖动（`PointerPressed` → `BeginMoveDrag`），但按在按钮上时交给按钮（`IsButtonDescendant`），与计时器小窗一致。

**触控与大屏（本版新增）**：

- **拖动接受触控**：`IsPrimaryContact` 在 `IsLeftButtonPressed` 之外同时接受 `PointerType.Touch`。原来的判断只看鼠标左键，所以在手指上**根本不响应**——而这块卡片最主要的用途恰恰是教室大屏
- **可缩放**：8 块透明热区（边 22、角 48）覆盖在内容之上，各自 `BeginResizeDrag(WindowEdge, e)`，走平台自己的缩放循环而不是自己算指针位移——后者在任何显示缩放下都会抖，而且手指离开热区后继续缩放只有原生循环能做到。右下角额外画一条斜向握把痕迹（`Path` + `IsHitTestVisible=False`），否则没人知道这块能抓。`MinWidth/MinHeight` 240×220 防止被压成一团
- **尺寸记忆**：`MoreSettings.ResultMiniWindowWidth/Height`（默认 360×320），关闭浮窗时写入，开窗时读回并用 `Sanitize` 夹住（非有限值、小于最小尺寸或大于 4000 的读数一律回退默认）。**位置不记忆**：卡片按当前显示器居中，记下的坐标在换成另一块屏时会把它放到屏幕外
- **还原按钮 32 → 40**：大屏上 32px 的圆钮经常按偏

**边界**：它只是"换个容器显示同一份结果"，不是新的绘制通道、不新增**设置页**入口、不写证明与信标相关配置；尺寸记忆只落在 `settings.json` 的 `moreSettings` 里，而配置策略只覆盖 `moreSettings.lotteryEnabled`，因此**不触发** `ConfigPolicyDigest.ScopeId` 升级。信标/证明/提交路径完全不受影响。

---

## 34. 外部熵源可选：NIST / drand / random.org（补完 §3 的"尚未接线"）

**变更**：`VerificationSettingsConfig.BeaconSourceId`（默认 `nist-beacon-v2`，未知 id 回退到 NIST 而不是"没有熵"），抽取验证页 · 信标组新增「随机源」下拉，三项：

| 来源 | 取回时验签 | 事后可复核 | 说明 |
|---|---|---|---|
| `nist-beacon-v2` | **是** | 是 | 原有路径，证书 subject 固定 + 签名校验，未改动 |
| `drand-quicknet` | 否 | **是** | 记录 `round`/`randomness`/`signature`，用目录里内置的链公钥可事后复核 BLS 签名 |
| `random-org` | 否 | **否** | 只记录取回到的 32 字节；它是大气的真随机，但没有任何签名或时间轴，主持人可以多次取回挑一份 |

**为什么 drand 不在取回时验签**：验 drand 的 BLS12-381 threshold 签名需要配对运算实现，本仓库没有；引入第三方库是一次供应链决策，用户选择"记录但不验签"。因此 drand 走的是与 Own 链相同的**先声明、后核验**路线：本机不拦，但任何人事后拿链公钥都能判定这一轮是不是真的。

**random.org 的特殊处理**：它不是一个 beacon——没有脉冲索引、没有周期、没有链位。所以：

- `BeaconPulse.PulseIndex = 0`、`ChainIndex = 0`、`TimeStamp = 取回时刻`，种子唯一性来自**取回的字节本身**
- `ReserveAsync` 对它**跳过 `BeaconSequencePolicy` 与 `beacon-state.json` 落盘**：没有公开时间轴就没有"缺口"语义，硬套序号反而会因为"同索引不同输出"被判成冲突而**让每次抽取都失败**
- 输出固定 32 字节（64 个十六进制字符），走同一条种子派生——但这**要求 `DecodeOutputValue` 同时接受 256 位与 512 位**，见 §36

**两处实现细节**：

- 预取缓存改为按 **source id + endpoint** 键控（原来只有 endpoint），换源后旧缓存不会被误用；外部请求统一 8 秒超时（在抽取关键路径上）
- drand 的**链哈希借 `CertificateId` 字段记录**：证明里没有别的空位承载"是哪条链"，而它与证书 ID 回答的是同一个"谁发布的"问题

**`ConfigPolicyDigest.ScopeId` 第三次升级**（`v4` → `v5`）：新字段又落在被整棵投影的 `General.Verification` 里（§25/§29 同一条规则）。

**已知边界**：这项功能只改变"种子从哪来"，不改变任何可复核性保证的边界——random.org 与本地 CSPRNG 一样无法阻止预先挑种子，差别只在于随机性来自外部物理噪声。

---

## 35. 周期预取改成对齐发布网格 + 成功路径不再写日志

**两个问题**：`BeaconPrefetchScheduler` 原本是"启动后自由跑 60 秒"，一是相位随运行时间漂移（一天之内会跨过所有可能的相位），二是取脉冲成功的调试日志落在 `Debug` 级，Debug 构建下每次预取都留一行。

**对齐**：每个 tick 睡到「当前 UTC 分钟边界 + 偏移」，而不是固定 60 秒。这样做是因为三个来源的发布都落在分钟边界上——NIST 每分钟一次，drand 3 秒一次（3 整除 60，所以每一轮也都在分钟边界上起算）；在边界之后取，拿到的才是**当前周期**的脉冲而不是上一个周期的。

**偏移自适应**：初值 `BaseOffset = 5 秒`。每次预取后按实测 RTT 把偏移收敛到 `RTT + 2 秒`，并夹在 `MinOffset = 2 秒`..`MaxOffset = 20 秒`；每 tick 最多移动 1 秒，避免一次抖动就重排时间表。网络快 → 偏移尽早取（脉冲更新鲜）；网络慢 → 提前起步，保证请求仍落在同一分钟内。

**日志静默**：

| 位置 | 改动 |
|---|---|
| `NistBeaconClient` / `ExternalEntropySourceClient` 取脉冲成功 | `Debug` → **`Trace`**（Release 与 Debug 都不写，正常预取彻底无日志） |
| drand 单个前端失败 | `Warning` → **`Debug`**（否则网络受限时每分钟两条 Warning 写盘） |
| 预取整体失败 | 调度器记一条 `Debug`；抽取侧仍会以 `BeaconEntropyException` 报出具体来源与主机 |

**结论**：成功路径不产生任何日志行；失败路径每分钟最多一条 Debug（Release 不写），真正需要用户看到的那次失败由抽取本身报。

---

## 36. 修复：drand / random.org 一律被判"输出值形状不合法"（以及换源后的序号锚点）

**现场证据**（设置页「拉取一次」，来源=drand，全局代理已开）：

```
熵源 drand 的所有前端都取回失败：Beacon output value must be 128 hexadecimal characters.
```

请求本身是通的——**是我这边的形状校验写死了 NIST 的宽度**：`BeaconSeedDerivation.DecodeOutputValue` 只接受 128 个十六进制字符（NIST 的 512 位），而 drand 的 `randomness` 是 256 位（64 字符），random.org 取的 32 字节同样只有 64 字符。两个来源在**进入派生之前**就被拒，所以既完不成抽取、也写不出证明——与网络无关。

**修法一：`DecodeOutputValue` 接受 256 位与 512 位两种宽度**。派生的 `material` 本来就按 `output.Length` 分配缓冲，因此接受更窄的输出不改变任何 NIST 派生的种子（逐字节一致），也不需要新的 DerivationId；其他长度仍被拒绝，绝不补齐或截断。`BeaconPulse` 的文档同步改成"宽度随来源"。

**修法二：序号锚点按来源区分**（这是换源后立刻会踩的第二个坑）。`beacon-state.json` 原来只记 `PulseIndex/ChainIndex/OutputValue/Sequence`，但 NIST 数的是**脉冲**（现场值 1 996 869），drand 数的是**轮次**（四千万量级）：切到 drand 会通过，切回 NIST 则必然触发 `PulseIndexRegression` 而**拒绝每一次抽取**。现在状态文档带 `SourceId`：

- 记录的来源与当前来源不一致 → 视为**没有锚点**，从新来源自己的时间线重新开始（这不是"回退"，是两个不相干的时间线）
- 旧文档没有 `SourceId`（当时只可能是 NIST）→ 按 NIST 解释，升级后 NIST 的序号连续性不受影响
- 进程内缓存也按来源失效，切源后立刻重读

**仍然存在的边界**：`BeaconPulsePeriodPolicy.Match` 的"周期预设"以时间戳周期为基准，drand 的 3 秒周期与它并不比 60 秒更自然；这条只影响**事后核对/可信度评分**的档位，不影响抽取与证明写入。

---

## 37. 证明重放可读取任意文件夹（跨设备核验）

**功能**：重放窗口新增「证明文件夹」按钮（复用同一本地化目录里已有的 `S_ProofFolder` 文案，**没有新增键**），用系统目录选择器挑任意文件夹即可加载其中的证明；摘要区第一行显示当前目录。默认仍是本机 `data/proofs`（窗口每次打开都从本机开始）。

**读取**：`ProofReplayFileService.LoadNodes(string? rootDirectory = null)`。传入目录时按 `*.srproof.json` **递归**枚举（本机布局是 `<yyyy-MM>/<yyyy-MM-dd>/`，导出的目录保持同一形状），单文件读取仍走同一个 `TryRead`，因此损坏文件照旧被跳过并记日志。

**链因子的判定必须分两种**——这是这次改动里唯一有语义风险的地方：

| 证明来源 | "链完整"的含义 |
|---|---|
| 本机 `data/proofs` | 完整本机判定：链头、保留底线、删除台账、缺口，全部沿用 `ProofIntegrityVerifier` |
| 用户选的文件夹 | **只按该证明自身的 `selfHash` 重算**（`ProofChainStore.ComputeSelfHash(index, prevHash, attestedHash)`） |

理由：别人的文件夹无法证明"它包含整条链"，拿本机链的健康状况去回答外来文件的问题，是答非所问——而且方向反了更糟（本机链健康就默认外来文件也健康）。反之，外来文件能不能自证"没被改过"是**可以**判定的，所以这一档仍然保留。

**已知边界**：外来目录**不核对链联通性与缺口**。跨设备核验时应把对方**完整**的证明目录一并拷来；只挑几个文件拷过来时，缺失的部分这里不会报，但每个文件自身的自哈希仍会核对。

---

## 38. random.org 不参与预取 + 证明重放的批量评估

**一、random.org 永不被预取**

`BeaconEntropyProvider.Prefetch()` 与 `PrefetchAsync()` 在来源为 `RandomOrgEntropy` 时**直接返回**。理由只有一条：random.org 按**来源 IP** 计配额（免费额度每天有限），预取等于替一次可能根本不发生的抽取花掉额度；而「每分钟自动预取」会让它一天烧掉上千次。

影响面：快捷抽取的预取、`BeaconPrefetchScheduler` 的周期预取，都对 random.org 变成空操作，**只有真正抽取时才会请求一次**。NIST / drand 的预取不受影响（它们是公开脉冲，可以随便取）。

**二、批量评估**

重放窗口新增「批量评估」：一次对当前画布上**所有**证明执行同样的评分，并把分数直接渲染到画布节点上（`#索引 · 87%`），便于先扫一眼再点开。

- **社会见证因子在批量里被强制排除**：它比较的是"一份证明 + 一个你回忆的抽取时间"，批量没有单一取值可套。执行期间该复选框被取消并禁用，结束后恢复可点，配置本身不改
- 批量与单条的评分规则完全一致（同一个 `ProofReplayFileService.AssessTrust`），所以节点上的分数和点开后的分数是同一个数
- 外来目录（§37）同样可批量：每个节点仍走"只按自身 selfHash"的链判定

---

## 39. random.org 签名接入的第一步：由用户自己申请，程序只引导与存放

**为什么不自动化申请**：random.org 的密钥是**网页表单 + 邮箱确认**，没有公开的发放接口；代用户提交注册信息、代收邮件，等于替用户对第三方作出同意，而且它的封禁是按 **IP/UA** 做的——一旦被判定为自动化注册，坏的不仅是签名接口，**连现在免密钥的 `integers` 抽取也会一起失效**。因此自动化止步于"打开正确的页面"。

**为什么不用嵌入式 WebView**：Avalonia 11 没有内置 WebView，三端各要一份运行时（WebView2 / WKWebView / WebKitGTK），而且登录会话与密码会落在本进程内，与"凭据只进私有目录"的边界冲突。用**系统默认浏览器**（`IExternalLauncher`）既零新增依赖，也与 SECTL 登录的既有做法一致。

**落地形态**：抽取验证页 · 信标组的「随机源」旁边，选中 random.org 时出现「接入 random.org 签名」按钮，`FAContentDialog` 里三步：

1. 「打开账户页面」→ `https://accounts.random.org/`（注册 / 登录）
2. 「打开 API 面板」→ `https://api.random.org/dashboard`（申请密钥）
3. 粘贴密钥 → 「验证密钥」真的调用一次 JSON-RPC `getUsage`，把剩余额度显示出来（失败时把 random.org 的原话带出来），确认后「保存密钥」

**凭据边界**：`RandomOrgCredentialStore` 只写 `data/config/randomorg/key.json`（原子替换），**不进 `settings.json`、不进备份、不进日志、不进 Android provider**；日志只记长度不记内容。密钥被拒（random.org 的 `-10xx` 错误段）单独抛 `RandomOrgKeyRejectedException`，不会被当成"网络问题"糊弄过去。

**边界（本步还没做的）**：抽取仍走**未签名**的 `integers` 接口——保存的密钥目前只用于校验与额度查询。把 `signedInteger` 接进抽取路径、验签并把「熵源签名有效，但结果仍可能被筛选」这句话接进打分结果，是下一步。

---

## 40. 有密钥时改用 random.org 的签名接口，并把签名记进证明

**取数**：`RandomOrgApiClient.GenerateSignedBytesAsync` 调 JSON-RPC `generateSignedIntegers`（`n=32`、`min=0`、`max=255`、`replacement=true`），取回数据 + `signature` + `serialNumber`。`ExternalEntropySourceClient` 在**存在密钥时走这条**，没有密钥时退回原来的未签名 `integers` 接口——签名是能力增强，不是前置条件。

**记录**：沿用证明里已有的两个字段，不新增模型字段——

| 字段 | 内容 |
|---|---|
| `SignatureValue` | random.org 返回的签名原文（base64） |
| `CertificateId` | `serialNumber`（"这是哪一份签名声明"，与 drand 借该字段放链哈希同理） |

**为什么这里不做密码学验签**：验 random.org 的签名需要①它当前使用的**签名公钥**（会轮换）②它签名时的**确切字节布局**（字段顺序、哈希算法、序列化方式）。这两样既不在本仓库里，我也无法离线核对——写一个"看起来对"的验签实现，结果只会是每次都显示无效，比不做更糟。因此本步的**如实结论**是：签名已记录，可事后核验；本构建不声称"签名有效"。

**所以第三条（把"熵源签名有效，但可能被筛选"接进打分）没有做**，因为那句话在有真验签之前就是假的。可交付的降级版是：在打分结果里显示"该来源的签名已记录但本构建未校验，随机数仍可能被挑选"——一句话的事，等你决定要不要这个措辞。

---

## 41. 离线验签落地 + 打分里如实说明签名状态

**验签**：按官方 Signed API 文档——签名是 random.org 私钥对 **`random` 对象 JSON 原文的 SHA-512 摘要** 的签名，用 `https://api.random.org/server.crt` 的公钥校验。`RandomOrgSignatureVerifier` 因此对 `JsonElement.GetRawText()`（**原文，不重新序列化**）做 `RSA / SHA-512 / PKCS#1 v1.5` 校验；证书在桌面端是松散文件，故**在代码里钉死其 SHA-256**（`ovIWQvHn8gUpUyZfRtw9qoJhPRWsMo7OpGhu7bcgM1E=`），文件被替换只会得到"本构建无法担保"，而不是"伪造"。验签结论在取数时写入日志，**不因验签失败而让抽取失败**——在 canonical JSON 未经实测确认前，fail-closed 的风险高于收益。

**一个必须记录的事实**：random.org 公布的验签证书 **已于 2025-11-15 过期**（`CN=RANDOM.ORG`，DigiCert EV RSA CA G2，RSA 4096）。RSA 数学不受影响，但"证书链当前有效"这句话不能说；`RandomOrgSignatureCheck.CertificateExpired` 单独上报。

**打分窗口的说明**：`ProofReplayFileService.SignatureNote` 只回答"这份证明记录了什么"，并在打分结果下追加一句：

| 证明里的情况 | 显示 |
|---|---|
| 有签名（random.org 签名接口） | 该熵源记录了签名，但证明里没有签名所覆盖的原始响应，因此本窗口不重复验签；随机数仍可能被挑选 |
| 无签名（未签名接口 / 未配密钥） | 该熵源没有签名：无法证明随机数的来源，也可能被挑选 |
| 其它来源（NIST / drand / 无信标） | 不追加任何一句 |

**为什么不显示"签名有效"**：证明只保存了签名与序列号，**没有保存被签名的原始响应**，所以窗口无法重新推导该结论；把取数瞬间的结论写进界面会让"跨设备核验"变成一句无法复核的断言。要真正做到"签名有效"随证明走，需要给证明加字段保存原始响应——**那是下一步**，且会改变证明格式（§34 的字段扩容流程）。

---

## 42. 自有证明格式扩展：保存被签名的原始响应，重放时本地重验

**格式变更**（只动 Own 节点，Up 证明一个字节未变）：`DrawProofBeacon` 新增两个**可选**字段

```jsonc
"signaturePayload": "<被签名的 random 对象 JSON 原文>",
"signatureVerified": true        // 取数瞬间的结论，仅作声明
```

**向下兼容的三条**（这是别人担心的地方，逐条核过）：

1. 旧版本读到未知字段：`System.Text.Json` 默认忽略 → 不报错
2. **不进 `ComputeAttestedProofHash`**：该哈希覆盖固定字段表，服务端按同一张表重算；新字段进去会让每一次上报复核 `proof_hash_mismatch`
3. **`OwnProof.Format` 仍是 `verirandom-own-proof/v1`**，没有升版 → 旧版本不会把它判成"不认识的格式"（升版才是会带来意外后果的那条路）

**重放时的重验**：`ProofReplayFileService.VerifyRecordedSignature` 在 `signaturePayload` 存在时，用内置证书对原文重算 RSA/SHA-512/PKCS#1 校验；`signatureVerified` **不被信任**，只是声明。窗口据此显示：

| 情况 | 文案键 |
|---|---|
| 重验通过、证书未过期 | `M_ProofReplay_SignatureVerified` — 熵源签名已复核通过，但结果仍可能被筛选 |
| 重验通过、证书已过期（**当前就是这个**，2025-11-15） | `M_ProofReplay_SignatureVerifiedExpired` — 复核通过，但证书已于 {0} 过期，链的当前有效性无法确认 |
| 重验失败 | `M_ProofReplay_SignatureInvalid` — 数据与签名不符，请勿仅凭这份证明认定结果 |
| 有签名但无原文（旧证明） | `M_ProofReplay_SignatureRecorded` — 签名已记录，本窗口不重复验签 |
| 无签名（未签名接口） | `M_ProofReplay_UnsignedSource` — 无法证明来源，也可能被挑选 |

**代价**：证明文件每份增大约 1–2 KB，且 `hashedApiKey`（API Key 的 SHA-512，不可逆）会随原文进入文件——用户已确认接受这个取舍，换的是"签名有效性可以被第三方复核"。

---

## 43. 主界面「随机数」页（`main.rawRandom`）：裸随机数 + 拒绝采样

| 文件 | 改动性质 |
|---|---|
| `SecRandom.Core/Services/Draw/RejectionSampler.cs` | 新增（Core 纯函数） |
| `SecRandom.Core/Models/Verification/RawNumberProof.cs` | 新增：裸随机数记录模型 + 链哈希规则 |
| `SecRandom.Core/Services/Verification/RawNumberSeedDerivation.cs` | 新增：多源种子派生（Core 纯函数） |
| `SecRandom.Core/Models/SubConfigs/MoreSettingsConfig.cs` | 新增字段 `RawRandomLowerBound` / `RawRandomUpperBound` |
| `SecRandom.Core/Models/SubConfigs/SecuritySettingsConfig.cs` | 新增 `ProtectRawRandomSettings`（锁定属于防护，进加密文件） |
| `SecRandom/Services/Security/SecurityService.cs` | 快照 / Capture / Restore / `IsProtectionDowngrade` / `DisableOperationProtections` 全部加入新防护 |
| `SecRandom/Services/Verification/RawNumberProofService.cs` | 新增：`data/proofs/raw` 写盘、独立哈希链、写入后自校验 |
| `SecRandom/ViewModels/MainPages/RawRandomPageViewModel.cs` | 新增 |
| `SecRandom/Views/MainPages/RawRandomPage.axaml(.cs)` | 新增（`main.rawRandom`） |
| `SecRandom/Langs/MainPages/RawRandom/` | 新增三语资源与 designer |
| `SecRandom/App.axaml.cs` | `AddMainPage<RawRandomPage>` + `AddSingleton<RawRandomPageViewModel>` |
| `SecRandom/SecRandom.csproj` | 登记 base resx + designer |

**为什么不是第四个抽签页**：`DrawEngine` 要求具体候选池，而裸随机数的范围可达 1..10⁹——物化候选既浪费又无意义。这里用**拒绝采样**：种子经 SHA-256 计数器模式展开，落在尾部不满一整块的值丢弃重来，因此不存在取模偏差（`value % span` 在 `span` 不整除 2⁶⁴ 时偏向低位）。放回语义不考虑，一次只产出一个数。

**与信标路径的分工**：不复用 `BeaconEntropyProvider`。那个服务按 `BeaconSourceId` 绑死单一来源，并为**抽签**信标序号写锚点（一次抽取占一个序号）；本页允许一次勾选多个来源，走"就地取数 + 哈希合并"（`SHA256("VeriRandomRaw/v1" ‖ 各源 id ‖ 各源输出)`），不占抽签序号，也不写抽签证明。

**可复核性的边界（界面必须说清）**：
- 只勾选**单一**可验证源（NIST / drand）→ 结果可用该源公布的公开脉冲重算
- 混入 **random.org 或本地 CSPRNG** → 可复核性受损，界面给出警示色说明，而不是脚注
- 无论哪种组合，它都**不能**证明"抽中了某个人"：没有名单就没有 `rosterDigest`

**锁定语义（属于防护，不属于界面偏好）**：锁定状态是 `SecuritySettingsConfig.ProtectRawRandomSettings`，存在**加密的** `data/config/security/settings.json` 里，`settings.json` 无法表达它，导入配置也改不了它。页面内的开关永远可点，但**任何一次翻转都走 `ISecurityService.UpdateSecuritySettingsAsync`**：关掉锁定是"放宽防护"，必须重新输一次密码（设置页 sudo 与全局 sudo 都不满足），这正是"用安全密码保护这个锁"的含义；没有配置安全凭据时（`SecurityEnabled == false`）才直接落盘，否则会弹出一个根本无法满足的密码框。`SecuritySettingsSnapshot` 已同步加入该字段，否则解锁会被当成"没有放宽"而免验证；`DisableOperationProtections` 也在保护整体关闭时一并清掉它。上下界仍按"两侧都能解析且范围一致"才写入 `MoreSettings`，避免输入 `100` 的过程中把 `1` 写回去。

**证明（已接入，本地链）**：每次生成都写一份 `data/proofs/raw/*.rawproof.json`，不提供"存这一份"按钮——能只存喜欢的结果，就等于选择性地留证据。记录包含范围、结果、每个熵源的原文（`OutputValue`、脉冲序号、时间、签名）、种子摘要，以及独立哈希链（`index` / `prevHash` / `selfHash`，头文件 `chain-head.json`）。**与抽签链分开**：`ProofIntegrityVerifier` 用抽签内核判定抽签链，把无法解码的记录塞进去会让每一次裸随机数都变成"链有缺口"。写入后立刻用记录自身**重算种子与结果**并复核链哈希，不通过就记警告并把界面文案改成"请勿使用这份记录"。

**证明的边界**：它**不**提交给 `fair.sectl.cn`。那个服务按固定字段允许列表和固定算法 id 校验匿名审计载荷，裸随机数既没有名单也没有抽签载荷，提交只会得到永久失败的证明画像。`Verifiable` 字段的含义仅是"事后有权威物可核"（恰好一个发布型来源），混合源或本地种子照样记录、照样自洽，只是无法重新锚定。

**校验入口**：证明重放窗口右侧新增「校验随机数记录」（`VerifyRawProofs_OnClick` → `RawNumberProofService.VerifyAll`），逐条用记录自带的熵源原文重算种子与结果、复核它自己那条链，结果按"全部通过 / 哪些文件没过"给出。**这些记录不进链画布**：画布走的是抽签内核重放，裸随机数没有候选池，混进去只会被报成"链有缺口"。锁定开关同时出现在 `settings.general.security` 的独立卡片（`S_RawRandomOperations`）与随机数页上，两处都走同一条密码闸门。

---

## 44. 课件标记触发（第一层：参数、标记编解码、时机判定、存储）

**目标**：让老师在任意课件里放一张标记，翻到那一页就自动点名——专门为**只用翻页笔**的场景（翻页笔只会发 PageUp/PageDown，点不了超链接、也点不了浮窗按钮）。

| 文件 | 内容 |
|---|---|
| `SecRandom.Core/Models/SlideTrigger/SlideTriggerParameters.cs` | 参数集 + `Normalize()` 夹取范围 |
| `SecRandom.Core/Models/SlideTrigger/SlideTriggerDefinition.cs` | 标记定义（id / 名称 / 参数 / 会话消费状态）+ `SlideTriggerId` 生成与校验 |
| `SecRandom.Core/Services/SlideTrigger/SlideTriggerPayload.cs` | 自包含标记载荷的二进制编解码（`VRT1:<base64url>`），参数全部在二维码里 |
| `SecRandom.Core/Services/SlideTrigger/SlideTriggerScheduler.cs` | 纯函数：已武装的标记何时该触发 |
| `SecRandom/Services/SlideTrigger/SlideTriggerStore.cs` | `data/config/slide-trigger/triggers.json`，原子替换，宿主单例 |

**参数随二维码走，不存在本机**。课件是老师在**自己的电脑**上做的（而且往往不是上课那台），只在课堂机器上放 id、让 id 去查本机配置，会让标记在它自己的出生地以外**完全失效**。因此载荷自包含：

```
version(1) flags(1) count(1) delay×10(1) inputs(1) armedSeconds(1) expiresUnixDays(4) id(8)
+ 三个长度前缀 UTF-8 串：名单 / 性别 / 分组（长度 0 表示不限制）
```

**用二进制而不是 JSON**：同样的内容用 JSON 是 300–400 字符，二维码矩阵会被推到投影+截图难以稳定解码的尺寸；打包后带头部只有 18 字节，带上名单与分组约 50 字节，矩阵小而密。

**解码端把所有值重新 `Normalize()`**：标记是"从屏幕上读下来的数据"，不是本进程写出来的，范围必须重新夹一遍。失败按原因分类（不是标记 / 版本不支持 / 损坏 / 已过期），因为"截图里没有标记"是常态，必须便宜地拒掉。

**id 格式**：8 字节随机 → 13 位 Crockford 风格字符（去掉 `I/L/O/U`）。13 位恰好是 64 bit 的 base32 长度（4 + 12×5）。id 只承担"这节课这一页抽过了就不再抽"，不再是查表键。

**参数集**（按需求逐条）：抽取名单、抽取人数、是否可重复、是否忽略历史权重、侦测后多少秒自动触发、是否显示动画、是否启用语音、是否等下一次/第 N 次键鼠输入再触发、性别与分组限制。`AllowRepeat` 与 `IgnoreHistoryWeights` **拆成两个开关**：「不回避同一个人」和「不按历史加权」是两种课堂意图，忽略权重但仍遵守重复控制的组合是合法的。

**时机判定**（`SlideTriggerScheduler`，纯函数）：`AfterDelay` 到点即触发；`AfterInputs` 等第 N 次输入，并受 `ArmedTimeoutSeconds` 约束——没有这个上限，第 12 页武装的标记会在二十分钟后因为一次无关点击而开抽，这是整个功能**唯一会被课堂立刻察觉**的失败模式。输入条件优先于超时（按键恰好落在窗口关闭那一刻，也应该抽）。

**会话消费**：`LastConsumedSession` 记录在哪个会话抽过，`StartNewSession()` 只能手动调用——「这节课结束了」应用无从推断，自动重挂会让同一页在一节课里抽两次。

**存储**：`data/config/slide-trigger/triggers.json`（宿主单例，临时文件 + `File.Move` 覆盖）。**不进 `settings.json`**：标记是每台机器的课堂配置、有自己的增删生命周期，混进主设置会让它出现在每次设置 diff 与策略投影里；它不含密钥也不含敏感信息（只有 id 与抽取参数），因此**不需要**从档案/云端备份中排除。

**尚未实现**（下一层）：`GetLastInputInfo` 事件驱动采样、放映态判定、区域截图与 ZXing 解码、临时热键与生成弹窗、桌面快捷方式。

**已实现（本层）**：`settings.slideTrigger` 设置页（`Views/SettingsPages/SlideTrigger/`）——参数表单、生成并复制（QRCoder → `SetBitmapAsync` + `FlushAsync`）、另存 PNG、标记清单（复制/另存/删除）、滚动会话。页面**只在桌面分支注册**（与 `SlideTriggerStore`、`SlideTriggerMarkerImageService` 同处），因为手机宿主既没有这两个服务，也没有可抓的放映画面。页面不放 ViewModel：没有需要同步的共享状态，标记清单本身就是事实来源，再加一份 VM 只会多一个可能与磁盘不一致的副本。触发执行时必须**复用** `LinkageDrawCoordinator.AuthorizeAsync`（课程时段与集控锁）、`ISecurityService`（`LinkageAction`）、`RollCallDrawService`/`IDrawCommitService`（事务提交）与证明链，不得另开抽签路径；并且要先判断"这次触发会不会弹验证框"，会弹就放弃——否则老师翻到那页会撞上一个没人能输入的密码框。

**安全边界（v1，必须说清）**：标记**没有签名**。任何能把这一页放到投影上的人都能在**任意一台**装了本应用的机器上触发，这与"绑机器"的设计正好相反——自包含是为了能在别的电脑上生效，代价就是不再有机器绑定。当前缓解有三条：同一会话内同 id 只触发一次、可选的过期日期、触发时界面明确显示是哪个标记。要真正防住"学生拍下这页提前显示"，需要非对称签名（老师电脑持私钥、教室机器持公钥）——那是比本功能更重的一套配对流程，未实现前应按**已知风险**对待。

**已生成标记留一份本地清单**（`MarkerText` + 参数 + 过期时间）：清单**不是**触发器的事实来源，只是让设置页能重新导出 PNG、并回答"我这份课件里到底放的是什么"。改参数会重新编码 `MarkerText`，此时 PPT 里那张旧图不会自己变——页面必须提示"需要重新导出并替换"。

---

## 45. 随机数页：批量、指定集合、高级输出；证明详情；浮窗按钮；课件标记触发

同一批下游改动，按提交顺序记录（`880a2fda` → `37152121`、`0107dc80`、`0e4b4378` 等）：

| 文件 | 改动 |
|---|---|
| `SecRandom.Core/Services/Draw/RejectionSampler.cs` | 新增 `SampleFromSet` / `SampleMany` / `SampleManyFromSet`；批次每项用 `SHA256("VeriRandomRaw/v1/batch" ‖ i ‖ 主种子)` 派生独立种子 |
| `SecRandom.Core/Models/Verification/RawNumberProof.cs` | 新增 `Values`（候选集合）、`Results`（整批结果）；两者**只在存在时**进入载荷哈希，否则老记录摘要会变 |
| `SecRandom.Core/Services/Verification/RawEntropyOutput.cs` | 新增：按位展开（SHA-256 计数器模式）、大写十六进制、可打印 ASCII（**拒绝采样 188 = 2×94**，不用取模）、香农熵测量 |
| `SecRandom/Services/Verification/RawNumberProofService.cs` | `Verify` 增加批次/集合分支（整批逐位比对，不是只看第一位） |
| `SecRandom.Core/Models/SubConfigs/MoreSettingsConfig.cs` | `RawRandomUseValues` / `RawRandomValuesText` / `RawRandomAdvancedOptionsEnabled` / `RawRandomRawEntropyEnabled` / `RawRandomBitCount` / `RawRandomAsciiOutput` |
| `SecRandom.Core/Models/SubConfigs/FloatingWindowSettingsConfig.cs` | `ShowRawRandomButton`，**默认 false** |
| `SecRandom/Views/FloatingWindow.axaml.cs` | 工厂 `"raw_random"` + 可见列表 + `GetRawRandomButton`（`App.ToggleMainWindow("main.rawRandom")`） |
| `SecRandom/Views/SettingsPages/More/MoreSettingsPage.axaml` | 「随机数高级输出」开关（`S_RawRandomAdvanced`），高级块的总闸 |
| `SecRandom/ViewModels/MainPages/RawRandomPageViewModel.cs`、`Views/MainPages/RawRandomPage.axaml` | 生成个数、指定集合、高级折叠块（默认收起）、信息熵行 |

**批量为什么不是"连续抽几次"**：每个位置的值只依赖（主种子，索引），所以校验端可以单独重算第 N 个值，而整个批次仍绑定同一个种子。重算入口是 `MatchesRecordedValues`。

**集合为什么必须进证明**：区间能从 `lower/upper` 复原，集合不能；不记录就等于这份证明无法复核。重复值在解析时折叠成 `SortedSet`，否则输入 `5,5,10` 会静默给 5 双倍权重。

**高级输出记种子、不记展示文本**：文本是 `(种子, 位数, 格式)` 的确定性函数，`SeedDigest` 已入证明，再存一份只是重复。位数越宽不等于熵越多，界面同时显示实测香农熵与熵源上限（256 bit）。

**浮窗按钮默认关闭**：浮窗是教室里长期挂着的东西，每个按钮都是"点错就抽一次"的操作面。

**证明详细信息**（`0107dc80`）：`ProofReplayFileService.TryBuildDetails` 重读文件构建 `ProofDetails`，弹窗顶部固定提示"为证明文件自身宣称的信息"。**审计承诺是本机重算的** `SHA256(auditPayload)`，不是读取的字段。

**结果浮窗触控**（`89279662` / `bc18d804`）：鼠标走 `BeginMoveDrag`/`BeginResizeDrag`；**触控走手动移动与缩放**（原生循环是鼠标语义，手指按下去毫无反应），并用 `_manualPointer` 闸门保证同一时刻只有一个指针（此前第二根手指重入原生循环直接崩溃）。尺寸记忆在 `MoreSettings.ResultMiniWindowWidth/Height`，位置刻意不记。

**课件标记自动识别**（`2965f24f` → `0e4b4378`）：`SlideTriggerWatcher` 每 100 ms 读 `GetLastInputInfo`，输入变化且前台是全屏放映时，按 +200/600/1200 ms 抓帧解码；`SlideTriggerExecutor` 先 `EvaluateGate(RollCallStart)`，不允许就放弃（不弹密码框），否则 `AuthorizeAsync` → `RollCallDrawService.DrawAsync`。**「可重复」「忽略历史权重」在 `RollCallDrawRequest` 里没有位置，因此命中即跳过并记 warning，而不是按全局配置硬抽**。手动「检测当前画面」改读**所有显示器**（`CaptureAllDisplays`），因为点它时前台一定是设置窗口。

---

## 46. 配置策略摘要扩容（v6）、设置摘要徽标、候选空间与高级输出

### 46.1 策略摘要覆盖范围变更（**作废已签发文档**）

`SecRandom.Core/Services/Security/ConfigPolicyDigest.cs`

| 项 | 变化 |
|---|---|
| 新增覆盖 | `defaultDrawSettings`、`rollCallSettings`、`quickDrawSettings`、`lotterySettings` 四棵子树 |
| `ScopeId` | `verirandom-config-policy/v5` → **`v6`** |

**为什么必须补**：这四棵子树决定重复模式、抽取数量、闪抽名单、动画等**直接影响抽取结果**的设置，此前完全不在签名范围内——改掉它们，签名照样"验证通过"，而文档写着"关键抽取策略被签名锁定"。这是一个真实的声明与实现的偏差，不是形式问题。

**后果**：已按 v5 签发的策略文档会被判为 `DocumentMalformed`，需在可信设备上重新签发。该文件自身的规则就是"覆盖字段集变化必须改 id"，因此这一步不可省。

**仍然不覆盖**（有意）：`appearance`、`floatingWindow`、`timer`、`voice`、`historyManagement`、`notification`、`update`、`moreSettings`（除 `lotteryEnabled`）。理由：它们不影响抽取结果。这条判断记录在此，便于将来被推翻时有据可查。

`SecRandom.Core.Tests/ConfigSignatureTests.cs` 里的 `Scope = "verirandom-config-policy/v1"` 只用于测 `IsDocumentWellFormed` 的非空判断，**不受**本次升级影响。

### 46.2 设置摘要徽标（本地哈希模式）

| 文件 | 改动 |
|---|---|
| `SecRandom.Core/Models/SubConfigs/MoreSettingsConfig.cs` | 新增 `ShowSettingsDigestBadge`（**默认 true**） |
| `SecRandom/ViewModels/MainPages/RollCallPageViewModel.cs` | 新增 `TrySetLocalDigestBadge()`，挂在原「策略徽标」的**未验签分支**上 |
| `SecRandom/Views/SettingsPages/More/MoreSettingsPage.axaml` | 「显示设置摘要徽标」开关（`S_SettingsDigestBadge`） |

行为：分离签名已验证 → 仍显示公钥指纹（不受开关影响）；未启用签名且 `ConfigIntegrityMode.LocalFingerprint` → 显示设置摘要前 12 位，悬停看完整 SHA-256 与路径；其余 → 不显示。

**摘要是现算的**（重读 `data/config/settings.json` 再 SHA-256），不从凭据信封读记录值：徽标必须显示"此刻磁盘上是什么"，否则它只是另一份可能过期的声明。读不到文件就隐藏徽标，真实问题由启动闸门报告。

### 46.3 候选空间：列表 + 区间 + 排除 + 枚举生成器

| 文件 | 内容 |
|---|---|
| `SecRandom.Core/Services/Verification/RawCandidateSpec.cs` | 新增：解析 → 合并区间 → 相减 → 基数 → 索引抽样（`Sample`/`SampleMany`） |
| `SecRandom.Core/Services/Verification/RawPredicate.cs` | 新增：受限判定式求值器（递归下降，仅 `X` 一个变量） |
| `SecRandom.Core/Models/Verification/RawNumberProof.cs` | 新增 `Intervals`（`List<long[]>`）+ `Cardinality`，仅在存在时进入载荷哈希 |

关键决定：

- **区间表示**：`1-1000000 排除 7` 是两段区间、基数 999999，不物化、不拒绝循环。抽样是"均匀索引 → 按段长定位"，一次抽中。
- **证明记解析后的区间，不记表达式**：记表达式就得在重放时重新解析/重新求值，一次语义变化会让**老记录重放出不同结果而文件本身看不出异常**。
- **判定式不是脚本引擎**：手写递归下降，语法只有整数、`+ - * / %`、比较、`&& || !`、括号、`X`。没有赋值、循环、I/O、反射。除零/模零**报错**而不是丢值。
- **相邻区间合并**：`5-6,7-8` → `5-8`（`nextStart <= end + 1`），否则基数会算少。
- **重复值折叠**：集合模式用 `SortedSet`，否则输入 `5,5,10` 会静默给 5 双倍权重。

### 46.4 高级输出：位宽、三种表示、拼接熵

| 项 | 决定 |
|---|---|
| 位宽 | `NumericUpDown` 可手输（8–16384），32/64/128/1280 只是快捷按钮 |
| 表示方式 | 十进制（`BigInteger` 无符号大端）、十六进制（大写）、可打印 ASCII |
| ASCII | 字符数**独立于位宽**（1–4096）；拒绝采样 `188 = 2×94`，不用取模 |
| 拼接熵 | `RawRandomEntropyConcatEnabled`：每轮重新取数、串接派生材料；文案写明只有本地 CSPRNG 与 random.org 会带来新熵 |
| 实测熵 | 按**源的发布宽度**累加（NIST 512 bit 脉冲 = 512，不是派生种子的 256），并显示熵源上限 |

`SecRandom.Core/Services/Verification/RawEntropyOutput.cs`（新增）：`Expand`（SHA-256 计数器模式）、`ToHex`、`ToDecimal`、`ToPrintableAscii`、`Analyze`（香农熵）。

**记录的是种子而非展示文本**：输出是 `(种子, 位数, 格式)` 的确定性函数，`SeedDigest` 已入证明；再存一份只是重复。日志与证明里都不出现那段 hex/ASCII。

### 46.5 其它小项

- **随机数记录进重放窗口**（`5f7d4666`）：`RawNumberProofService.Replay` 返回理论重算值，窗口用「包含随机数记录」开关显示，**不进抽签链画布**（无候选池，抽签内核无法重放）。
- **结果可选中 + 一键复制**（`6dc193b0`）：`SelectableTextBlock` + 「复制结果」；长输出（1280 bit = 320 字符）此前连选中都做不到。
- **锁定覆盖候选块与生成器**（`9cba043a`）：改为整块包 `IsEnabled`，不再逐控件绑——逐控件绑必然漏。`生成个数`不受锁（属"抽几次"，非"从哪抽"）。
- **`More/Resources.Designer.cs` 由 resx 整体重新生成**（`6fe915f0`）：该文件是多行块属性结构，局部插入连续出错三次（其中两次还被"括号平衡"掩盖）。以后修改 designer 一律重新生成 + 深度校验。
- **已知误导项（未修）**：高级模式（原始熵 / 按位）生成的随机数记录，在重放窗口显示为 `记录值 0 · 重算值 0 · 一致`。这条路径本来就只记种子（`SeedDigest`），`0` 是刻意留空的占位——两个 0 相等属实，但对读者没有任何信息量，反而像"核对通过了"。理想做法是把这类记录在列表上标成"熵记录"而不是数字。

---

## 47. 课件标记可编辑与快捷键复制；随机数「熵记录」可复核

**动机**：交接清单里的两条半成品——标记只能新建不能改参数、课上取标记必须打开设置页；以及随机数高级模式的记录在重放窗口显示「记录值 0 · 重算值 0 · 一致」，那个「一致」不含任何信息。查证时还发现一个**真实缺陷**：拼接轮数 > 1 的熵记录自校验必然失败（`SeedDigest` 记的是多轮拼接摘要，`Verify` 却按单轮重算），`SaveAsync` 只记 warning，`VerifyAll` 会把这类文件列为无效。

### 47.1 课件标记

| 项 | 文件 | 说明 |
|---|---|---|
| 编辑已有标记 | `SecRandom/Views/SettingsPages/SlideTrigger/SlideTriggerSettingsPage.axaml(.cs)` | 行内「编辑」经 `FillForm` 把参数读回表单，保存走**同一 id**（`SlideTriggerStore.Update`），保存后自动把新 PNG 放进剪贴板并提示替换课件里的旧图片；`RemainingDays` 把绝对过期时刻折回天数，避免每次编辑都把有效期往后推 |
| 更新原子化 | `SecRandom/Services/SlideTrigger/SlideTriggerStore.cs` | `Update` 先 `SlideTriggerPayload.Encode` 再改记录（超长名单名抛 `ArgumentException` 时不留半更新记录）；页面传**分离副本**（`editing` 是 store 自己的实例）；`Find` 落空时拒绝复制空标记文本 |
| 拒绝不可表达的参数 | 页面 + `SlideTriggerExecutor` | 移除 `AllowRepeatBox`/`IgnoreWeightsBox` 与资源 `C_AllowRepeat`/`C_IgnoreWeights`；运行时拒绝（`UnsupportedParameters`）保留；`DescribeParameters` 对旧标记追加 `M_UnsupportedParamsBadge`，探测结果同样带上 |
| 快捷键复制 | `SecRandom/Services/SlideTrigger/SlideTriggerQuickCopyService.cs`（新增）、`SecRandom/Services/Desktop/GlobalShortcutService.cs`、`SecRandom.Core/Models/SubConfigs/MoreSettingsConfig.cs` | 新增 `ShortcutAction.CopySlideTriggerMarker` + `MoreSettings.CopySlideTriggerMarkerShortcut`（空 = 不注册，注册仍受 `EnableShortcut` 总开关约束，实测变更即时生效走既有 `WmReload`）；`SlideTriggerCatalog.QuickMarkerId`（`Create` 覆盖为新标记、`Remove` 清空、`SetQuickMarker` 校验存在），经 `SlideTriggerStore.QuickMarker` 解析 |
| 剪贴板目标窗口 | `SlideTriggerQuickCopyService.FindTopLevel` | 从 `IClassicDesktopStyleApplicationLifetime` 取 `MainWindow`，否则任一枚举窗口；**不弹窗**——弹窗会从放映中的课件抢焦点，而隐藏窗口同样持有平台剪贴板 |
| 文案 | `SecRandom/Langs/SettingsPages/SlideTrigger/` | 三语新增 14 条（`C_Edit`、`C_CancelEdit`、`M_EditModeFormat`、`M_EditedFormat`、`M_EditCanceled`、`M_UnsupportedParamsHint`、`M_UnsupportedParamsBadge`、`C_QuickCopyShortcut`、`C_ShortcutWatermark`、`C_UseAsQuickCopy`、`M_QuickCopyHint`、`M_QuickCopyTargetFormat`、`M_QuickCopyTargetNone`、`M_QuickCopyTargetSetFormat`），删除 2 条 |

**未做**：原设想的「生成弹窗」（按键 → 小窗改参数 → 复制）改为「按键 → 直接复制已选标记」。课堂现场需要的是零交互，弹窗会抢走放映焦点；改参数仍回设置页。

### 47.2 随机数熵记录

- `SecRandom.Core/Models/Verification/RawNumberProof.cs`：新增 `AdvancedOutput`、`EntropyRoundSize`、`[JsonIgnore] IsEntropyRecord`。`IsEntropyRecord` 同时识别**旧记录**（无区间 / 集合 / 批量且数值全为占位 0），旧记录因此不必改文件就能被正确识别。
- `RawNumberProofHashing.ComputePayloadHash`：仅在存在时追加 `|advanced` 与 `|roundsize:N`，**旧记录摘要逐字不变**（与 `Values`/`Results`/`Intervals` 同一约定）。
- `SecRandom/Services/Verification/RawNumberProofService.cs`：`DeriveEntropySeed` 按 `EntropyRoundSize` 分轮派生后拼接；新增 `ReplayEntropy` + `RawDigestVerdict`（`Matches`/`Mismatch`/`Unverifiable`）；`RawNumberVerification` 增加 `ValueApplicable`，熵记录不比较占位值，但 `Succeeded` 仍要求摘要与链哈希。
  - 旧的多轮熵记录没有分轮信息、无法重组，重放如实显示「无法复核」，**不冒充「不一致」**。
- `SecRandom/Views/Verification/ProofReplayView.axaml.cs`：熵记录分支不再打印 `0 / 0`，改为核对种子摘要并说明「展示文本不保存在记录里」；列表后缀 `C_RawNodeEntropy`。
- `SecRandom/ViewModels/MainPages/RawRandomPageViewModel.cs`：`EntropyBitsOf` 按 `(SourceId, PulseIndex)` 去重（本地 CSPRNG 每次取数仍算新熵），拼接未带来新熵时在实测行追加 `M_ConcatNoGain`；排除项未命中任何候选时在候选行追加 `M_ExclusionsIneffective`（判定：以空排除重解一次并比较基数）。
- `SecRandom/Langs/SettingsPages/General/Verification/`：三语新增 5 条；`SecRandom/Langs/MainPages/RawRandom/`：三语新增 2 条。
- **筛选条件持久化**：`MoreSettingsConfig` 新增 `RawRandomExclusionsText`、`RawRandomGeneratorFromText`、`RawRandomGeneratorToText`、`RawRandomPredicateText`（默认空串），构造函数在 `_isLoading` 保护下回填，四个 `On...Changed` 统一走 `PersistFilterText`（一次性把 `_isLoading` 守卫与 `Save()` 收在一处，否则四个副本里漏一个就会在构造时把默认值写回磁盘）。锁定语义不变：页面把候选/排除/生成器整块放在 `IsEnabled="{Binding !ViewModel.IsSettingsLocked}"` 里，锁上即不可改，因此持久化天然受同一把锁约束。未进入 `ConfigPolicyDigest`（同 §47.2 的既有结论）。

**未改**：`ConfigPolicyDigest` 未新增覆盖字段（快捷键与标记库属于本机操作设置，不在签名范围）；`EntropyRoundSize` 只影响记录自校验，不进入抽签证明。

**待真机确认**：快捷键在放映全屏时是否被放映程序吞掉（`RegisterHotKey` 的既有语义如此，但需要在 PPT 全屏下实测）；编辑后的标记图片在投影分辨率下的解码率与新建时是否一致。

---

## 48. 证明自洽核对：重算输入承诺、结果帧对账、候选数有序性

**动机**：重放只信任 payload 帧；`inputHash` 从写入后再没被重算过；`result.winnerRecordIds` 与 payload 结果帧不一致时，界面显示一套、判定另一套；audit 的候选数只被逐字展示。这三处都是「宣称」，不是「核对」。

### 48.1 实现

| 位置 | 变更 |
|---|---|
| `SecRandom.Core/Services/Verification/ProofConsistency.cs`（新增） | `ProofConsistency.Check(DrawProof) → ProofConsistencyReport`，三项检查见下 |
| `SecRandom/Services/Verification/ProofReplayFileService.cs` | `Describe` 与 `TryBuildDetails` 各调用一次；`ProofReplayNode`、`ProofDetails` 增加 `Consistency` 字段 |
| `SecRandom/Views/Verification/ProofReplayView.axaml.cs` | 节点详情面板新增一行「自洽核对」，证明详情窗新增一行；三态（通过 / 部分通过 · 旧引擎 / 具体问题） |
| `SecRandom/Langs/SettingsPages/General/Verification/` | 三语 7 条：`C_ProofDetail_SelfCheck`、`M_SelfCheckOk`、`M_SelfCheckLegacyEngine`、`M_SelfCheckUnavailable`、`M_SelfCheckInputMismatch`、`M_SelfCheckResultMismatch`、`M_SelfCheckCountsImpossible` |
| `SecRandom.Core.Tests/ProofConsistencyTests.cs`（新增） | 6 例 |

三项检查：

1. **输入承诺**：用 payload 解出的 `VerificationDrawInput` 加上 proof 里真实的 audit 字节，走 `VerificationWireCodec.ComputeInputHash` 重算，与记录的 base64url 比对。**只在 `AlgorithmEngineVersion` 等于当前引擎时判定**，否则 `InputHashCheckable = false`——旧引擎的帧编码可能不同，把「编码版本不同」报成「被改过」会冤枉正确记录。
2. **结果帧对账**：`result.winnerRecordIds` 与 payload 响应帧的中奖者**按位置**比较。页面显示取前者、重放判定取后者，两者不一致时以前无人察觉。
3. **候选数有序性**：`after > 0 && after <= before && payload 候选数 <= after`。**刻意不做等值判断**：门槛与重复规则会减人，`FreezeCandidates` 还会因零概率内部规则再减人，等值检查会在每次带内部规则的抽取上误报；能说的只有「只能少、不能多」。奖池证明没有 `fairness` 块，旧记录这两个计数为 0，两种情况都**弃权**而不是猜。

### 48.2 为什么门槛证据没有进 payload / audit（重要）

这是本次唯一没做的部分，原因是硬约束，不是取舍：

- **wire payload 与 audit JSON 都被 `fair.sectl.cn` 消费**：服务端按固定字段白名单校验匿名审计载荷，并按固定编码后台重放。改 `RequestFormatVersion` 或给 audit 加属性，会让**每一条普通存证**失败在 `audit_payload_invalid` 或解码阶段。
- **`WitnessClient.ComputeAttestedProofHash` 的字段清单也不能追加**：服务端回执与 RFC 3161 时间戳都按它绑定，本机口径一动就与服务端分叉。
- 因此「门槛前集合 + 每人次数 + 门槛规则版本」只能走 **fork-local 兄弟文件**（与 `*.ownproof.json` 同构：引用 Up 节点的 `chain.selfHash`、自带链、永不外发）。落地前需要同时决定归档根、保留策略与删除语义（它必须随 Up 文件一起删除，否则会留下指向不存在证明的证据）。

### 48.3 残余缺口（如实登记）

- 门槛本身仍不可验：证明只有权重，没有门槛前集合，也没有每人历史次数。
- 即使前述兄弟文件落地，也只能证明「按自报的次数与规则，只少了这些人」，不能证明次数是真的——历史文件可被清空或整包导入覆盖，那些路径不产生证明。
- `ProofConsistency` 只回答「文件是否自相矛盾」，不回答「抽签是否公平」；公平仍由 `scripts/FairnessAudit` 负责。

---

## 49. 平均差距门槛的证据（fork-local 兄弟文件 `*.gateevidence.json`）

**动机**：门槛是唯一决定「谁不能抽」的硬过滤，而证明里只留下两个计数——无法区分「按次数移除」与「随手剔掉三人」。

**为什么不是 payload 字段**：wire payload 与匿名审计载荷都由 `fair.sectl.cn` 按固定编码/字段白名单消费（见 §47.3），动它们会让每条普通存证失败；`WitnessClient.ComputeAttestedProofHash` 的字段清单同理被服务端回执与 RFC 3161 绑定。因此新证据只能落成 **fork-local 兄弟文件**，与 `*.ownproof.json` 同构。

### 49.1 实现

| 层 | 位置 | 内容 |
|---|---|---|
| 模型 | `SecRandom.Shared/Models/Verification/GateEvidence.cs`（新增） | format `verirandom-gate-evidence/v1`；字段 `proofId`/`upChainIndex`/`upChainHash`/`gateRuleId`/`threshold`/`candidateCountBefore`/`candidateCountAfter`/`removed[{recordId,drawCount}]`/`createdAtUtc`/`selfHash`；`GateEvidenceHashing.ComputeSelfHash`（域分隔 `VeriRandomGateEvidence/v1`，成员按 `recordId` 排序后入哈希，因此枚举顺序不影响结果） |
| 快照 | `SecRandom.Core/Models/Verification/GateEvidenceSnapshot.cs`（新增） | `GateEvidenceDiff.FromSurvivors(preGate, survivors, threshold)`；**无人被移除时返回 null**——「没有文件」因此是有意义的 |
| 载体 | `SecRandom.Core/Models/Verification/VerificationDrawInput.cs` | 新增 `GateEvidence` 属性，**刻意不进 wire 帧**：`EncodeInput` 只写显式字段，故 `InputHash` 不变 |
| 采集 | `SecRandom.Core/Services/Draw/DrawEngine.Verification.cs` | `BuildGateEvidence`：仅 `DrawType.Fair`；阈值取**实际生效**的 `AverageGapProtectionThreshold`（不是设置模型里的 `GapThreshold`）；次数取门槛所用 `historyCache[...].TotalCount` |
| 写盘 | `SecRandom/Services/Verification/GateEvidenceExportService.cs`（新增） | `GateEvidencePaths`：`.srproof.json` ↔ `.gateevidence.json`，含反向 `ToUpPath`；`Create` 绑定 Up 的 `chain.selfHash`；原子写（临时文件 + move） |
| 导出顺序 | `SecRandom/Services/Verification/DrawProofExportService.cs` | Up 写盘 → Own → 门槛证据 → 存储上限清理。顺序保证**不可能存在没有 Up 的孤儿证据**；异常只记 warning，绝不让已完成的抽取失败 |
| 删除配对 | 同上 | `DeleteSiblings(upPath)` 统一删除两个兄弟，年龄清理与存储清理各调用一次，避免将来新增第三种兄弟时漏掉一处 |
| 校验 | `SecRandom/Services/Verification/ProofIntegrityVerifier.cs` | `VerifyGateEvidence` → `GateEvidenceReport(Nodes, Modified, Detached, RemovedMembers)`；校验 `selfHash`，并校验 Up 绑定（`chainHash`/`chainIndex`/`proofId` 三者）。**不计入 `IsHealthy`**——与 Own 报告同一规则 |
| 重放窗 | `SecRandom/Services/Verification/ProofDetails.cs`、`ProofReplayView.axaml.cs` | 详情新增「门槛证据」一行：移除人数、候选前后、阈值，以及「与本次证明绑定一致 / 不一致 / 内容校验失败」；**无证据时明写「没有门槛证据」**，绝不按通过处理 |
| 文案 | `SecRandom/Langs/SettingsPages/General/Verification/` | 三语 6 条（`C_ProofDetail_GateEvidence`、`M_GateEvidenceNone/PresentFormat/Bound/Detached/SelfHashInvalid`） |
| 测试 | `SecRandom.Core.Tests/GateEvidenceTests.cs`（新增） | 5 例：只报缺失者、无移除则无证据、哈希与顺序无关、计数变化即变更、哈希覆盖 Up 绑定 |

### 49.2 顺手修掉的测试侧断裂

`SecRandom.Core.Tests/PluginDrawServiceTests.cs` 的 DI 容器注册了 `DrawProofExportService` 却没有注册它依赖的 `OwnProofChainStore`/`OwnProofExportService`，一旦运行测试就会在解析时抛异常。CI 的 `Build.yml` 没有测试步骤，只有 `.bak` 里提到过 `dotnet test`，所以这类断裂不会被构建发现。本次一并补上，并给三个测试容器加注 `GateEvidenceExportService`。

### 49.3 残余缺口（如实登记）

- **次数仍是自报的**：历史文件可被清空或被整包导入覆盖，那些路径不产生证明，所以「每人几次」无法从链上独立重算。这份证据把「按次数移除」从**隐含**变成**可复算**，但没有消除「次数是真的」这个假设。
- **存储上限只统计 `*.srproof.json` 的字节**，兄弟文件不计入（`*.ownproof.json` 早已如此）。本次刻意不改，以免改动既有保留语义；代价是 `data/proofs` 实际占用可超过配置上限。
- **归档**：`proofs` 根按扩展名无关递归打包，新证据自动进入本地/自动/云端备份；诊断包不含证明文件（这一点未变）。
- 旧证明与「本次未移除任何人」都表现为没有证据文件，界面对这两种情况给出同一句说明，无法区分——这是格式上没有写入内容的必然结果。

## 50. 随机数的机密模式（不写记录、结果遮盖、状态不持久）

**动机**：随机数页目前的规则是「每次生成都立即写一份证明」，理由写在代码注释里——没有记录的数字正是这个页面要避免的情况。但课堂上确实存在「这个数不该留下痕迹」（临时口令、分组种子）的用法，因此增加一个**显式例外**，并让它把代价写在脸上。

### 50.1 实现

| 位置 | 变更 |
|---|---|
| `SecRandom/ViewModels/MainPages/RawRandomPageViewModel.cs` | 新增 `ConfidentialMode`、`IsResultRevealed`、计算属性 `DisplayResult`/`IsConfidentialMasked`/`RevealButtonText`、`ToggleResultVisibility` 命令；`DisplayResult` 在机密且未显示时返回固定 12 个 `*`（**固定宽度而非按长度**：十进制位数本身就是提示，位宽用户本来就知道） |
| 生成路径 | 普通与高级两条分支在 `SaveAsync` **之前**判断机密模式：直接返回，不构造、不写入 `RawNumberProof`；状态行改为 `M_ConfidentialGenerated` |
| 可复核提示 | `RefreshVerifiabilityNotice` 在机密模式下优先返回 `M_ConfidentialNotice` 并置 `IsVerifiabilityReduced`（红色），因为「能不能复核」已经被「没有东西可复核」回答了 |
| 状态不持久 | `ConfidentialMode` **刻意不进 `MoreSettings`**：其它开关是偏好，这一项是「这次不留证据」的承诺；持久化会让忘记关掉的人连续几周产出不可复核的数字。每次启动重新勾选 |
| 遮盖与复制 | 结果区绑定改为 `DisplayResult`，遮盖时提供「显示/隐藏结果」按钮；复制按钮仍取真实值 `ResultText`，状态行在机密模式下改为 `M_CopiedConfidentialFormat`，明说内容已进入系统剪贴板（含剪贴板历史） |
| 锁定 | 机密模式与「输出原始熵」同样受 `IsSettingsLocked` 约束：锁定态下不可改，避免在被锁定的配置上悄悄关掉取证 |
| 文案 | `SecRandom/Langs/MainPages/RawRandom/` 三语 8 条（`C_ConfidentialMode`、`C_RevealResult`、`C_HideResult`、`M_ConfidentialMasked`、`M_ConfidentialGenerated`、`M_ConfidentialNotice`、`M_ConfidentialHint`、`M_CopiedConfidentialFormat`） |

### 50.2 能保证什么、不能保证什么

- **能**：不产生任何证明文件、不写配置、不写日志；种子与结果只作为进程内对象存在，关闭应用即失去。
- **不能**：`*` 遮盖只挡肉眼与截屏，不挡**进程内存**——操作系统仍可能把内存页换出，崩溃转储也可能包含它；一旦点了复制，内容进入系统剪贴板并可能进入剪贴板历史，这一步应用无法撤回。文案把这两条写出来，而不是让「机密」二字替用户做决定。
- 机密模式与「随机数证明只存在本机」并不冲突：它只是把「本机有记录」也一并去掉。

## 51. 仓库根新增活的威胁模型 `THREAT_MODEL.md`

**动机**：可验证性已经被切成多个机制（证明重放、自洽核对、门槛证据、服务端回执、TSA、预承诺协议），但**每个机制各自能证明到哪一步**散落在代码注释、台账与对话里。结果是：一个新功能落地后，没人能一句话回答「现在这块挡得住什么」。

**新增文件**：`THREAT_MODEL.md`（仓库根，fork 自有；上游没有对应文件）

结构固定为八节：状态图例（✅ / 🟡 / ❌ / ⛔，其中「已覆盖」只表示本机能查出来）→ 范围与非目标 → 资产 → 参与者与信任边界 → 攻击面（T1–T14，按结果/门槛/链条/随机源分组）→ 机制现状表（逐条对应到代码路径）→ 闭合路径与推荐顺序 → 不可证命题（禁止文案越界）→ 带日期的变更记录。

**与既有文档的分工**（不要合并）：

| 文件 | 职责 |
|---|---|
| `THREAT_MODEL.md` | **当前代码**实际挡住什么，逐条状态与残留 |
| `docs/dual-draw-server-integration.md` | **预承诺协议**的设计（服务端契约、承诺链、未消费承诺） |
| `DownStream_Change.md` | 与上游的差异登记（本文件即登记在此） |

**写死的维护规则**（同时写进 `AGENTS.md` 的 MAINTENANCE CHECKLIST 与 WHERE TO LOOK）：

> 改动 `ProofConsistency`、`ProofIntegrityVerifier`、`GateEvidence`/`GateEvidenceExportService`、`DrawEngine.Filter.cs`/`DrawEngine.Verification.cs` 里的门槛规则、预承诺客户端、或证明保留默认值时，**必须在同一次提交里**更新 `THREAT_MODEL.md` 的：对应攻击行状态 + 机制表 + 变更记录一行。

这条规则的措辞刻意写了「**不得因为数据已存在就标为已覆盖，只有检查真正在跑才算**」——T3 当前正是这种状态（证据数据齐、复算器未实现，标 🟡），这是本文件存在的意义所在。

**登记时点的状态**（供上游合并时对照）：T1 ✅；T3/T6/T7/T13 🟡；T4/T5/T14/T11 ❌；T9 ⛔；其余 🟡。三次状态变化（`af9b70c1`、`6b17c9d2`、本次建立）已写入文件内的变更记录表。

## 52. 门槛证据与审计声明的交叉核对（威胁模型第 1 步 A 的前两项）

**动机**：`GateEvidence` 落地后，证据本身只做了自哈希与 Up 绑定；它与证明里那句「门槛移除了人」之间**没有任何比对**。而「删掉证据再宣称没人被移除」是隐藏一次排除最便宜的办法。

### 52.1 实现

| 检查 | 位置 | 判据 |
|---|---|---|
| 证据缺失（T6） | `SecRandom.Core/Services/Verification/ProofConsistency.cs` `CheckGateEvidence` | 公平抽取（审计 `fairDraw: true`）且审计声明候选数下降（`before > after`）却无证据文件 → `GateEvidenceMissing`。学生路径的候选池只经门槛收缩，因此「声明下降」与学生侧「确实移除过人」等价 |
| 旧证明豁免 | 同上 | `ProofConsistency.GateEvidenceEpoch = 2026-10-31` 之前的证明不报缺失。日期只用于**抑制**指控、从不用于制造指控——时钟被改只会藏掉一条警告，不会凭空造出一条 |
| 阈值不一致（T7） | 同上 | 证据 `threshold` ≠ 审计 `averageGapProtectionThreshold` → `GateThresholdMismatch` |
| 移除人数超过下降量（T15） | 同上 | `removed.Count > before - after` → `GateRemovalContradictsCounts`。**只取上界**：幸存者集合按 `RecordId` 去重而候选名单不去重，重复编号会让「名单人数」多于「去重后幸存者数」，等值比较会误报 |
| 证据读取 | `SecRandom/Services/Verification/ProofReplayFileService.cs` | `Describe` 与 `TryBuildDetails` 均把兄弟文件传入 `ProofConsistency.Check(proof, evidence)`；`ReadGateEvidence` 收敛为静态 `DescribeGateEvidence(proof, evidence)`，避免同一份证据被读两遍 |
| 文案 | `SecRandom/Langs/SettingsPages/General/Verification/` | 三语 3 条：`M_SelfCheckGateEvidenceMissing`、`M_SelfCheckGateThresholdMismatch`、`M_SelfCheckGateRemovalContradicts` |
| 测试 | `SecRandom.Core.Tests/ProofConsistencyTests.cs` | 5 例：缺失被报、旧证明不被报、阈值不一致被报、人数超过下降被报、一致则无问题 |
| 威胁模型 | `THREAT_MODEL.md` | T6/T7 升 ✅，新增 T15 ✅，变更记录追加一行；T3 仍 🟡（复算器未写） |

### 52.2 仍然没做的

- **T3（移除是否正当）**：数据齐了，但「按规则复算并与 `removed` 逐人比对」的 `GateReplay` 尚未实现。它需要复刻门槛的完整语义：`maxEligible = min(avg, min+1)`（仅当极差 > 1 时取后者）与「池子不足时按次数等级**整档**补回」。这一段属于下一步。
- **T4（移除是否完整）**：幸存者没有次数，任何单次核对都无法发现「该移除的留在池里」。

## 53. 门槛规则复算 `GateReplay`（威胁模型第 1 步 A 收口）

**动机**：`GateEvidence` 原本只记「被移除的人 + 各自的次数」。但门槛的阈值是**全体次数**的函数，只知被移除者的次数，永远无法判断「该移除的人是否还在池里」——T3 与 T4 都卡在这里。要让「正当」与「完整」同时可验，证据必须记录**整个门槛前候选池的次数**。

### 53.1 格式变化（fork-local，不涉及服务端）

| 项 | 变化 |
|---|---|
| `GateEvidence` | 新增 `pool[]`（每人 `recordId` + `drawCount`）；`removed[]` 保留（人可读的结论） |
| 自哈希 | 仅在 `pool` 非空时追加 `|pool:` 段，因此**本功能之前的证据文件哈希不变** |
| 体积 | 每人约 40 字节；60 人池约 2.4 KB（只在真正发生移除时写） |
| 隐私 | 随证明公开这一次抽取的**次数分布**（仍只有内部编号，无姓名）→ 已登记进威胁模型 T12 |

### 53.2 复算器

`SecRandom.Core/Services/Verification/GateReplay.cs`（新增，纯函数）：

- `ComputeRemoved(pool, drawCount, threshold)` 逐行复刻 `DrawEngine.ApplyAverageGapProtection`：
  - `maxEligible = average`；仅当 `max - min > threshold` 时收紧为 `min(average, min + threshold)`；
  - 池子不足 `drawCount` 时**整档**补回（按次数分组、整档加入，不加半个档）——这是结果与名单顺序无关、因而可复现的原因；
  - 重复 `RecordId` 按独立条目处理（引擎看到的是两个 `Student` 对象，合并会改变次数）。
- `Replay(evidence, drawCount)` 返回 `UnexpectedRemoved`（记录移除了但规则不支持）与 `MissingRemoved`（规则应移除但记录留下了）；`pool` 为空时 `Judged = false`（旧文件），**不得**被读成通过。

接线：`ProofConsistency.CheckGateEvidence` 在证据带 `pool` 时执行复算，并新增两个问题码：

| 问题码 | 含义 |
|---|---|
| `GateRemovalNotJustified` | 多移：记录移除了规则会保留的人 |
| `GateRemovalIncomplete` | 漏移：规则会移除的人被记录留在了池里 |

另加一条：`pool.Count != 审计 before` 视为候选数矛盾（`GateRemovalContradictsCounts`），因为那样的池子不是这次抽取看到的池子，照着它复算是在回答另一个问题。

### 53.3 测试与文档

- `SecRandom.Core.Tests/GateEvidenceTests.cs` 增 7 例：收紧阈值、均等池不移除、整档补回、记录一致、多移、漏移、无池不可判定。
- 文案：三语 2 条（`M_SelfCheckGateRemovalNotJustified`、`M_SelfCheckGateRemovalIncomplete`）。
- `THREAT_MODEL.md`：T3、T4 升 ✅，T12 补记隐私代价，机制表加 `GateReplay` 行，第 6 节标注 A 已完成。
- `AGENTS.md` / `SecRandom/AGENTS.md`：两个证明相关条目改写为「记录整个门槛前池 + `GateReplay` 必须与 `ApplyAverageGapProtection` 同步修改」。

### 53.4 仍未闭合

- **T5（次数真实性）**：证据把次数记下来了，但没人能证明这些次数就是当时历史里的值。这需要预承诺协议里加入被承诺的历史状态（`historyRoot`），即威胁模型第 2 步。
- **T14（保留截断）**：链上状态复演仍受保留策略限制。
- 证据本身无签名、无时间戳；整体重建链时它随链一起被重建，强度等同链条（T8）。

## 54. 预承诺协议新增「历史状态承诺」`historyRoot`（威胁模型第 2 步 C 的设计落地）

**动机**：证明与门槛证据现在能回答「按记录里的次数与规则，移除是否正当且完整」（T3/T4 ✅），但**没有人能证明这些次数就是当时的历史**（T5）。清空历史、改历史文件、整包导入覆盖，都会让门槛看到一个被人挑过的输入，而证明仍然自洽。

**改动文件**：`docs/dual-draw-server-integration.md`（fork 自有文档；用户手动同步到服务端仓库）

| 位置 | 改动 |
|---|---|
| §1 术语 | 新增「历史状态」「历史根 `historyRoot`」 |
| §2 时序 | 新增「第 0 步：先算历史状态再发承诺」及理由 |
| §3 数据模型 | `CommitmentRecord` 增 `historyRoot`、`historySize` |
| §4.1 端点 | 请求与响应均带 `historyRoot`/`historySize`（响应原样回显供交叉核对） |
| §5 规范哈希 | `inputDigest` 覆盖 `historySize`+`historyRoot`；域分隔符 `VeriRandomCommitmentInput/v1 → /v2`，`VeriRandomCommitment/v1 → /v2`（字段清单未变，但 `inputDigest` 语义变了，需要一眼区分） |
| §12 字段对应 | `historyRoot` ↔ 客户端 `*.gateevidence.json` 的 `pool[]`（同一份快照） |
| §13.1/13.2 | 产物与绑定关系加入历史根 |
| §13.3 | 新增第 10 步：重算证据池的历史根与承诺比对，并核对 `historySize` 与审计的 `candidateCountBeforeAverageGapProtection` |
| §13.4 | 「能证明」加入「本次门槛使用的历史状态与承诺一致」；「不能证明」加入「首个承诺之前的初始次数」 |
| §13.7（新增） | 历史状态的**链式对账**：相邻承诺之间 `count(N) = count(N-1) + 该成员是否在 N-1 获奖`；新出现的成员标为「未知」而非矛盾；无法衔接即**断链**，不得当作通过 |
| §15（新增） | `historyRoot` 的规范编码（`VeriRandomHistoryState/v1`，按 recordId 升序，0 次必须显式出现，重复编号逐条），服务端/客户端义务，能证明与不能证明，兼容升级 |
| §15.6 | v1 承诺自 v2 起不得签发；缺 `historyRoot` 必须 `400 history_state_required`，**不得**按「空历史」处理 |

**两个必须记住的副作用**：

1. **发布要求变了**：协议启用时，客户端必须为**每一次公平抽取**公开门槛证据（即使没人被移除），否则链式对账在那一处断链。这与当前「只在移除时写」的默认策略冲突，已在 §13.7 写明以协议要求为准。
2. **双侧必须同时升级**：只有一侧升级时，`inputDigest` 版本不同会让签署/校验整体不一致——这是有意的失败方式，比静默用错版本安全。

**未实现**：客户端（提交路径与 `historyRoot` 计算）与服务端（登记、回显、拒绝 v1）都还没有代码。`THREAT_MODEL.md` 中 T5 仍为 ❌，并注明「协议已定义、两侧均未实现」。

## 55. 威胁模型补记：验证客户端不可信（⚪）与「名单不可信」中重放的作用

**动机**：可验证性文档一直只描述「证明能证明什么」，没有把两件事写清：**验证者用的是什么工具**、以及**名单本身不可信时到底剩什么**。这两点如果说反了，最容易变成过度宣称。

### 55.1 新增内容（`THREAT_MODEL.md`）

| 位置 | 内容 |
|---|---|
| §0 图例 | 新增 `⚪ 不属提供方责任`：攻击面真实存在，但无法也无需由本软件解决，由验证者的独立实现或外部事实承担 |
| §1 非目标 | 新增一条：不试图让验证者**必须信任本软件** |
| §3 信任边界 | 新增「验证者（第三方）」角色：其工具按**不可信**处理，本模型不依赖任何特定验证实现 |
| §4.5（新增） | 名单不可信时重放的三步作用（见下） |
| §4.6（新增） | T16「验证客户端不可信」：⚪，附两句防误读说明 |
| §7 | 新增第 6 条不可证命题：「验证结果必须由本软件给出」不成立 |
| §8 | 变更记录追加一行 |

### 55.2 名单不可信时的三步（§4.5 的论证）

1. **基线只能靠社会见证**：当时谁在班里只有在场的人能确认；软件能做的是让「查看的名单」与「抽取的名单」是同一份（`rosterDigest` + 参考名单 / 使用当前名单），不是让那份名单变成真的。
2. **无效筛选，短期无所谓**：被筛掉的人按真实名单本来也抽不中时，结果对任何人可见的范围都没有改变，此时既无从检测也无需检测。
3. **有效筛选会露馅**：被筛掉的人按真实名单本应中奖时，「按记录名单重放」与「按真实名单重放」给出不同的赢家；任何持有真实名单的人都能算出差异。同理，**显示结果**被替换时，重放给出的理论赢家与现场看到的不一致，当场可被发现。

**结论**：重放在名单问题上不提供证明，只提供**定位**——把「有没有动手脚」变成「拿你手上的名单算一遍」，把「你手上那份是不是真的」留给社会见证。

### 55.3 T16 的边界（为什么标 ⚪ 而不是 ❌）

- 验证所需材料（证明、门槛证据、承诺记录、脉冲、时间戳）与算法（规范编码、SHA-256、Ed25519/ECDSA、RFC 3161、drand BLS）全部公开，可从产物独立复算；本项目的重放窗只是**一种**实现。
- 本项目自带的检查（`ProofConsistency`、`GateReplay`、`ProofIntegrityVerifier`）都跑在我们的进程里，被篡改的客户端当然能跳过——它们的价值是**替诚实读者省事**，不是给出不可绕过的判定。
- 因此提供方义务是「格式公开、算法确定、可被独立实现」，而不是「让你相信我的客户端」；任何「用我们的窗口验过」都不构成信任依据。

**这次只改文档，未改任何代码，未改变其他威胁的状态。**

## 56. 证明保留默认改为「不限」，首次引导新增保留选择

**动机**：保留策略是目前唯一**只损失取证价值、不换取任何安全性**的设置。默认 30 天 / 64 MiB 会在无人选择的情况下删掉证明，而删掉的证明再也无法参与重放、门槛复算或任何将来的状态复演。每份证明只有几 KB（60 人一次抽取约 5 KB），默认不删在容量上完全站得住。

### 56.1 改动

| 位置 | 变化 |
|---|---|
| `SecRandom.Core/Models/SubConfigs/General/ProofRetentionConfig.cs` | `RetentionDays` 与 `MaximumStorageBytes` 默认值改为 `0`（= 不限）。注释写明「年龄不限 + 容量有限」会互相矛盾，所以两者必须同时为 0 |
| `SecRandom/Views/SettingsPages/General/VerificationSettingsPage.axaml(.cs)` | `RetentionOptions` 增加 `365`，`StorageOptions` 增加 `0`（「不限」）；两个 `get` 的回退值由 30 天 / 64 MiB 改为 `0`，否则未设置的值不在候选项里时会被 ComboBox 回写成旧默认 |
| `SecRandom/Views/FirstRunOobeWindow.axaml` | 隐私页（第 7 页）新增「本机证明保留」选择器 + 一段代价说明 |
| `SecRandom/ViewModels/FirstRunOobeViewModel.cs` | 新增 `ProofRetention`、`SelectedProofRetentionIndex`（选项 `[0, 365, 90, 30]`）；**选择任何有限周期都会同时把容量上限清零**，否则年龄规则满足后容量规则还会继续删 |
| `SecRandom/Langs/SettingsPages/General/Verification/` | 三语新增 `O_Retention_365`、`O_Storage_Unlimited` |
| `SecRandom/Langs/FirstRunOobe/` | 三语新增 7 条（`C_ProofRetention`、`C_ProofRetentionDescription`、`O_ProofRetention_Forever/365/90/30`、`M_ProofRetentionWarning`） |

### 56.2 为什么放在隐私页而不是新开一页

首次引导的顺序是「法律→名单→抽奖→外观→桌面集成→集控→隐私→完成」，隐私页是「这台机器留下什么」的那一页；保留策略决定「旧证明还能不能被复核」，属于同一类决定，且它必须是**用户主动选过**的一项，不能靠新页面把人绕过去。

### 56.3 对已有安装的影响

没有。`settings.json` 里已存在的 `RetentionDays` / `MaximumStorageBytes` 不会被改写，新默认只对从未设置过的新安装生效；即使旧值恰好等于 30 天，也只是「用户本来就选过 30 天」。

### 56.4 威胁模型

`THREAT_MODEL.md` 的 T14（保留截断链条使状态复演不可能）由 ❌ 升为 ✅：默认不再删除，链从第一次抽取起保持完整；用户主动选择有限周期时按选择执行，且删除仍通过 `retainedFromIndex` 与移除台账留痕。

**注意**：`*.gateevidence.json` 的字节仍不计入容量上限（沿用 Up/Own 的既有语义），因此「不限」与「设了上限」两种情况下实际占用都可能略高于配置值。这条在 §49.3 已登记，本次未改。

### 56.5 一次实现事故（记录在案）

`FirstRunOobe/Resources.Designer.cs` 是**块式**（`public static string X { get { return ResourceManager.GetString("X", resourceCulture); } }`），与 `Verification/Resources.Designer.cs` 的表达式体式不同。用 `nameof(...)` 定位锚点时找不到任何匹配，脚本把 7 个属性插到了文件**第 1 行**（命名空间之外），随后按块式重新插入并删除误插行才修好。教训与 §46.5 相同：**designer 一律先确认风格再改，改完用行号与首行内容自检，不要只用括号配平**。

## 57. 结果浮窗触控拖动：改用屏幕坐标，修抖振与「跟手不及」

**症状**：触控大屏上拖动结果浮窗时，窗口抽搐、手指在卡片上的落点持续漂移，整体看起来像被缩放。

**根因**（`SecRandom/Views/MainPages/ResultMiniWindow.axaml.cs` 的手动触控路径）：

```csharp
var pointer = e.GetPosition(this);                  // 相对"正在移动的窗口自己"
var deltaX = (pointer.X - _startPointer.X) * scaling;
Position = _startPosition + deltaX;                 // 窗口一动，下一帧的 delta 就少掉这一动的量
```

`e.GetPosition(this)` 的坐标系会随窗口一起移动，于是出现自指反馈：窗口每跟进 Δ，下一帧测得的位移就少 Δ。结果是窗口永远滞后于手指、手指在卡片上缓慢漂移、且每帧增量不稳定 → 抖振 + 观感缩放。缩放系数越大（大屏常见 150%–200%）抖动越明显。

**修法**：

| 项 | 变化 |
|---|---|
| 基准坐标 | 按下时记录 `PointToScreen(GetPosition(this))`（屏幕像素），移动时同样取屏幕坐标；`TopLevel.PointToScreen` 对窗口自身移动不变，因此 delta 就是手指真实位移 |
| 移动 | `Position = _startPosition + (当前屏幕点 − 起始屏幕点)`，全程像素，无需换算 |
| 缩放（west/north 边） | 尺寸用 DIP、`Position` 用像素，新增 `scaling` 参数把尺寸变化换算回像素——否则 150%/200% 屏上从左边或上边拖动时，卡片会跳一截（旧代码里 `_startSize.Width` 被直接加到像素坐标上） |
| 冗余移动 | 目标位置与当前位置相同则跳过；触摸面板 100+ Hz 的事件流重复下发同一位置会让卡片发虚 |

**为什么不用 `BeginMoveDrag`**：那条通道是鼠标形状的，手指按下不会触发（旧实现的"完全拖不动"就是这么来的），且第二次按下时重入会崩窗口。触控只能手动搬窗口——这也是本修复必须在手动路径上解决坐标系问题的原因。

**未改**：鼠标/笔仍走平台的原生拖动与缩放循环（多显示器边界行为由系统负责）；窗口尺寸的记忆、位置不记忆等既有语义不变。

**真机验证要点**：在 100% 与 150% 缩放下各拖一次，确认 (a) 手指落点相对卡片不移动、(b) 不抖、(c) 从左边/上边缩放时卡片不跳。

## 58. 课件标记接入课程联动：上课自动开始新一节

**动机**：标记的消耗是按「节」记录的（同一节只触发一次）。此前只能靠老师手动点「开始新一节」，忘了点就会出现「这节课那张 PPT 不点名」——而失败方式恰好是静默的。

### 58.1 实现

| 位置 | 内容 |
|---|---|
| `SecRandom/Services/SlideTrigger/SlideTriggerClassSessionService.cs`（新增） | 订阅 `CourseLinkageService.StateChanged`，课程联动进入**新的一节课**时调用 `SlideTriggerStore.StartNewSession()` |
| `SecRandom.Core/Models/SubConfigs/MoreSettingsConfig.cs` | 新增 `SlideTriggerAutoSessionOnClassStart`（默认 `true`） |
| `SecRandom/Views/SettingsPages/SlideTrigger/SlideTriggerSettingsPage.axaml(.cs)` | 「上课时自动开始新一节」开关 + 说明，值经 `MainConfigHandler` 持久化 |
| `SecRandom/App.axaml.cs` | 在桌面分支注册 `AddHostedService<SlideTriggerClassSessionService>()` |
| `SecRandom/Langs/SettingsPages/SlideTrigger/` | 三语 2 条（`C_ClassSession`、`M_ClassSessionHint`） |

### 58.2 三个关键判断

1. **「新的一节」= 课程名 + 开始时间**。同一课程连排两节是不同的课，必须各滚一次；而同一节内的重复通知不能重复滚。
2. **启动后的第一份有效快照只用来「记基线」，不滚**。若在课上启动应用，滚会话会把这一节已经触发过的标记重新激活，于是同一张幻灯片会再抽一次——那是比"少抽一次"更糟的失败。代价是：应用没运行时开始的那节课不会自动滚，标记保持已消耗（安全方向）。
3. **课程联动不可用 / 关闭时什么都不做**。这是"会不会自己解除武装"的便利功能，不是任何抽取或识别的前置条件；`IsAvailable == false` 直接返回。

### 58.3 顺带修掉的并发风险

`SlideTriggerStore` 现在有**两个写入方**：watcher 在后台线程记 `MarkConsumed`，本服务在联动线程滚 `StartNewSession`。两者都通过 `triggers.json.tmp` 这个固定临时文件名写盘，并发时可能互相覆盖。因此给 store 的每个公开变更操作（`Create`/`Update`/`Remove`/`MarkConsumed`/`StartNewSession`/`SetQuickMarker`）加了同一把锁，并在注释里写明"两个写入方"这个前提。

### 58.4 未做（明确留白）

- **下课/课间联动**：比如课间自动隐藏浮窗、或下课自动关掉识别。需求里没提，且"下课"在 ClassIsland 里对应 `Breaking`，与午休难以区分，需要单独设计。
- **按课程名自动切换名单**：属于课程联动的既有能力（`SubjectHistoryFilterEnabled`），与标记无关，未并入。
- 服务端/集控侧没有任何入口：标记库是本机文件，`ControlSettingsCatalog` 未覆盖它。

## 59. 从事实披露里删除 SECTL 节点的具体 IP

**动机**：跨境数据传输须知里把一个具体地址钉死了（`IP [地址已删除]`）。它是**第三方基础设施**：会随对方换机房而失效，写进本仓库等于让本分支长期散布一条可能已经错误的事实；而且它不属于我们该固化的内容——地址由 SECTL 自己披露。

**改动（5 处，全部保留"境外 + 德国巴伐利亚邦阿多特多夫"，只删掉地址）**：

| 位置 | 原 | 现 |
|---|---|---|
| `ChangeLog.md`（v3.1.5 条目） | `……阿多特多夫（IP [地址已删除]）。因此……` | `……阿多特多夫。因此……` |
| `DownStream_Change.md`（原第 374 行） | `（当前节点：德国巴伐利亚邦阿多特多夫，IP [地址已删除]）` | `（当前节点位于德国巴伐利亚邦阿多特多夫，具体地址见 SECTL 官方披露）` |
| `SecRandom/Langs/FirstRunOobe/Resources.resx` | `……阿多特多夫，IP [地址已删除]）` | `……阿多特多夫，具体地址以其官方披露为准）` |
| `Resources.en-US.resx` | `(…, Germany, IP [地址已删除])` | `(…, Germany; see SECTL's own disclosure for the address)` |
| `Resources.ja-JP.resx` | `……アーデルスドルフ、IP [地址已删除]）` | `……アーデルスドルフ。具体的なアドレスは SECTL の公式情報をご確認ください）` |

**关于 `ChangeLog.md` 的只追加规则**：本次属于**经维护者要求的事实更正**（删除第三方地址），不是改写已发布的承诺、结论或历史结果。按本仓库惯例登记在此，使这次删改可追溯，避免日后被误认为"历史被改过"。

**影响**：跨境传输须知的告知强度不变——"数据出境到境外服务器"这个事实、以及"启用即构成出境"的结论都保留；只是不再替对方背书一个会过期的地址。若 SECTL 更换节点，以后只需改"城市"一处，不必再核对 IP。

## 60. 设备级「禁用所有 SECTL 联网」总开关

**问题**：跨境同意与各在线开关都住在 `settings.json`，而 `settings.json` 可以被导入 / 恢复覆盖。对只想彻底断网的机器，"别再发任何请求"需要一个**不随设置文件变化**的一票否决。

**实现**：

| 文件 | 变更 |
|---|---|
| `SecRandom/Services/Consent/SectlEgressSwitch.cs`（新增） | 设备本地开关，状态写入 `data/config/privacy/sectl-egress.json`（临时文件 + 原子替换）；文件损坏或不可读时**按已禁用处理**（fail closed）；`Changed` 事件供界面刷新 |
| `SecRandom/Services/Consent/SectlTrafficPolicy.cs` | 新增 `IsEgressSwitchOff()`；`IsEgressAllowed` 先看开关、再看两个同意；`EnsureTransferAcceptedAsync` 在开关打开时直接返回 false，不弹跨境对话框 |
| `SecRandom/Services/Verification/WitnessClient.cs` | 正式公证 `NotarizeAsync` 在发请求前检查 `IsEgressAllowed`，开关打开时直接报错——公证模式可能先被打开、开关后关，不能只靠设置页那一次授权 |
| `SecRandom/Services/RosterTransfer/RosterSyncTransferService.cs` | 构造注入 `MainConfigHandler`；上传 / 会话解析 / 下载前 `EnsureEgressAllowed()`，`RevokeAsync` 直接跳过（短传输自然过期），离线二维码不受影响 |
| `SecRandom/Services/Updates/UpdateCenterService.cs`、`SecRandom/Services/Mobile/MobileUpdateService.cs` | `GetSources()` 在开关打开时只返回 `GitHub`，不再走 `ghproxy.sectl.cn` 镜像 |
| `SecRandom/Services/Plugins/PluginMarketService.cs` | 开关打开时跳过镜像，直接按 GitHub 地址下载 |
| `SecRandom/App.axaml.cs` | 桌面与移动共用块注册 `SectlEgressSwitch` 单例 |
| `SecRandom/Views/SettingsPages/General/PrivacySettingsPage.axaml(.cs)` | 隐私页最上方新增「联网总开关」标题、一行开关与状态行；写盘失败把开关拨回真实状态并提示。该行**不加入** `ConfigPolicyLock`（策略锁保护的是 `settings.json` 里的隐私项） |
| `SecRandom/Langs/SettingsPages/General/Privacy/` | 三个语言新增 `S_SectlEgress`、`S_SectlEgress_Switch`、`S_SectlEgress_Switch_D`、`M_SectlEgressOn`、`M_SectlEgressOff` |

**边界**：

1. 开关**不**改写同意版本号。清掉已有同意会销毁"当时同意了什么"的证据；这里应覆盖它，而不是抹掉它。
2. 开关文件只在 `data/config/privacy/`，与 `data/config/security`、`data/config/control` 同样不在 `settings.json` 里，导入设置无法重新打开它。
3. 已覆盖的 SECTL 通道：`appwrite.sectl.cn`（登录 / 心跳 / 云备份 / 在线状态 / 使用统计 / 版本上报 / 公告）、`fair.sectl.cn`（证明存证 / 正式公证）、`secrandom-sync.sectl.cn`（云端名单传输）、`ghproxy.sectl.cn`（更新与插件市场镜像）。**不覆盖**用户自填地址的集控节点与控制面——那是用户自己的服务器，且分别有各自开关。
4. 关掉它不会退出账号，也不会删除云端备份。

**未做**：没有在 OOBE 增加这个开关（首次引导的隐私页仍只问 Sentry / 在线状态与证明保留），也没有为它新增自动化测试——CI 不跑测试。

**影响**：这是本分支第一个"不依赖 `settings.json`、且能压过已签发同意"的隐私开关；`THREAT_MODEL.md` T12 同步登记。

### 60.1 本版本把总开关固定为禁用（可解除）

**决定**：该版本**默认禁用且不允许从界面关闭**——`SectlEgressSwitch.ForcedDisabled = true`。理由是把"不发任何 SECTL 请求"变成这一版的实际行为，而不是一条需要用户自己发现的选项。

**实现**：

| 位置 | 变更 |
|---|---|
| `SecRandom/Services/Consent/SectlEgressSwitch.cs` | 新增 `ForcedDisabled` 常量与 `IsForced`；`IsDisabled` 在强制期恒为 true（不再读文件）；文件缺失或损坏也一律按"已禁用"（`Load()` 默认值从 `false` 改为 `true`）；`SetDisabled` 在强制期**仍然写盘**但只记 warning、不发 `Changed` |
| `SecRandom/Views/SettingsPages/General/PrivacySettingsPage.axaml.cs` | 开关在强制期 `IsEnabled = false`（只显示状态），事件处理器加同样的守卫；状态行显示 `M_SectlEgressForced` |
| `SecRandom/Langs/SettingsPages/General/Privacy/` | 三语新增 `M_SectlEgressForced` |

**留的余地**：解除只需把 `ForcedDisabled` 改成 `false`。页面与政策都只问 `IsDisabled`，不改 UI 代码就会自动恢复可操作；用户此前写入的偏好仍在 `sectl-egress.json` 里，不会被强制状态覆盖。

**代价**：本版无法登录 SECTL 账号、无法使用正式公证、云备份、在线状态、使用统计、版本上报、公告与云端名单传输；这些入口仍显示，但会在调用处给出被拒绝的结果。绑定关系与"导入设置无法解除"的约束不变。

## 61. 跨仓库接入 VisionFair（NewAlgorithm）抽取算法

**目标**：把 `WinFunan/VeriRandom.NewAlgorithm` 的欠账均衡算法作为**第三个点名算法选项**接进来，同时满足三条约束——

1. **不复制源码**：算法留在自己的仓库，带自己的项目、命名空间、测试、版本与发行说明；本仓库只表达"依赖某个版本"。
2. **不靠子模块指针**：早期曾用 submodule 挂 `vendors/NewAlgorithm`（把提交号写进树里）。现在改为**按 tag 拉取**：CI 用 `actions/checkout` 的 `repository` + `ref`，本地用脚本，版本只在一处声明。
3. **一条流水线产出**：所有编译 Core 的作业都必须先把算法仓库放进 `vendors/NewAlgorithm`，否则 `ProjectReference` 找不到项目、还原直接失败。

**实现**：

| 位置 | 变更 |
|---|---|
| `SecRandom.Core/SecRandom.Core.csproj` | `ProjectReference` 指向 `..\vendors\NewAlgorithm\SecRandom.NewAlgorithm\SecRandom.NewAlgorithm.csproj`，但**整条引用是有条件的**：只有该工程文件存在时才加入，并同时定义 `NEWALGORITHM` 编译符号；标 `PrivateAssets="all"` 是因为 Core 会被打成 NuGet 包给插件作者，而算法包不从本仓库发布 |
| `SecRandom.Core/Services/Draw/NewAlgorithmRegistration.cs`（新增） | `AddNewAlgorithmRollCallAlgorithm(...)`：有符号时注册 `builtin.newAlgorithm`，没有符号时是**空操作**。这里刻意不提供"回退到内置公平权重"的分支——用别的算法却打上这个算法的标签，比这一档不存在更糟 |
| `SecRandom.Core/Services/Draw/NewAlgorithmRollCallAlgorithm.cs`（新增） | 实现 `IRollCallAlgorithm`，只产出权重：把候选映射成 `StudentMetaData`（`Multiplier` 固定 1.0，`Cap` 固定 0——`Cap` 在对方模型里只是调用方的池过滤字段，权重计算完全不看它）、历史次数取 `History.TotalCount`、组/性别在开启时映射成均衡维度，再调 `FairDrawWeights.Compute` + `ToProbabilities`。**保底份额只应用一次**：直接把概率当作权重返回，采样器再归一化；用原始权重会丢掉保底，把概率再乘一次则是重复应用 |
| `SecRandom/App.axaml.cs` | 注册 `builtin.newAlgorithm`，显示名走 `Langs/SettingsPages/Picking/Resources.O_AlgorithmNewAlgorithm` |
| `SecRandom/Langs/SettingsPages/Picking/` | 三语新增 `O_AlgorithmNewAlgorithm`（均衡抽取 / Balanced draw / 均衡抽選） |
| `SecRandom/Views/SettingsPages/About/AboutSettingsPage.axaml` + `SecRandom/Langs/SettingsPages/About/` | 鸣谢区最上方新增「均衡抽取算法」一项：说明该算法在独立仓库按版本维护、本分支只引用不复制源码，并链接到算法仓库；三语新增 `S_Ack_NewAlgorithm` / `S_Ack_NewAlgorithm_D`。该项**不按** `NEWALGORITHM` 符号显隐——它声明的是"这一档算法的来源与致谢"，而不是"本次构建是否带上了它"，静态资源也就不必为了可用性去读 Core 的注册表 |
| `.github/workflows/build_publish.yml` | 顶部 `env` 声明 `NEWALGORITHM_REPOSITORY` / `NEWALGORITHM_REF`（tag）；`build_desktop`、`build_pluginsdk`、`build_android` 三个作业按 tag 检出到 `vendors/NewAlgorithm`，检出步 `continue-on-error: true`，并在 `Setup .NET` 之后插入探测步 |
| `.github/workflows/codeQL.yml` | C# 作业同样按 tag 检出（CodeQL 也编译桌面项目），同样允许失败并执行探测 |
| `.gitignore` | 忽略 `/vendors/NewAlgorithm/`：仓库里不再保存它的任何文件或指针 |
| `scripts/fetch-newalgorithm.ps1`（新增） | 本地等价物：`git clone --depth 1 --branch <tag>` 到同一路径 |
| `.gitmodules` | 删除 `vendors/NewAlgorithm` 条目（`vendors/EdgeTtsSharp` 仍是子模块） |

**验证口径（重要）**：新算法**不新增** `VerificationAlgorithmProfile` 取值，继续落在 `StudentFair*` 家族。理由是证明的线上请求逐候选携带 `WeightMicros`，验证端按**记录下来的权重**重放、不重算权重，所以重放仍然逐字精确；`algorithmProfile` 描述的是"历史均衡加权"这个策略家族，两套公式都属于该家族。**新增专用 profile 字节的前提是服务端重放内核认识它**——在那之前加一个字节只会让每次存证都失败。算法名与公式差异记录在此，供后续服务端升级后切换。

**弃车保帅：可选依赖绝不拖垮主程序**。这一档从设计上就是"能接就接，接不上就少一档"：

1. `SecRandom.Core.csproj` 先用 `Exists()` 判断工程文件，只有存在时才加 `ProjectReference` 并定义 `NEWALGORITHM`；不存在时 Core 与主程序照常编译。
2. 适配器整份文件包在 `#if NEWALGORITHM` 里，注册扩展在无符号时是空操作，所以 App 不必知道依赖是否存在，也不会引用一个不存在的类型。
3. CI 的检出步 `continue-on-error: true`（tag 没推、仓库不可达都只是 warning），随后探测步先单独 `dotnet build` 算法工程；**编译不过就把整棵目录删掉**，主构建于是走"工程文件不存在"的分支。
4. 结果是三档变两档：算法下拉里没有「均衡抽取」，其余功能不受影响；**不会**静默回退到内置公平权重——那样会让一次抽取打着 A 算法的标签、实际用 B 算法算权重。

**外部前提**：`WinFunan/VeriRandom.NewAlgorithm` 需要存在 `v0.1.0` 这条 tag（本地已创建，需推送到远端）。推送前 CI 不会红，只会少这一档并给出 `::warning::`。若该仓库是私有的，`actions/checkout` 步骤要补 `token:` 并授予读权限。

**未做**：`build_ios.yml.disabled` 没有加这一步（该作业当前禁用，恢复 iOS 构建时必须补上）。

---

## 62. 同步上游 3.2.0 树（`93db47a5`）：治理、认证与统计口径

**目标**：把上游 55 个提交（含历史记录组、统一统计入口、OIDC、Edge TTS GEC）并进本分支，但**不让上游的贡献者治理机制覆盖本分支自己的治理文件**，也不让上游改动悄悄打开本分支主动关掉的出网通道。

**治理层（本节的强制约定）**：

| 上游带来 | 本分支处置 | 理由 |
|---|---|---|
| 根目录 `CLA.md`（v1.0，2026-11-01） | **保留本分支自己的 `CLA.md`**，不采用上游文本 | 两者路径相同、条款不同；本分支的贡献者协议是独立文件，绝不能被上游同步替换 |
| `.github/workflows/cla.yml`（CLA Assistant，`pull_request_target` + `contents: write`） | **不采用** | 上游的分支保护与 `cla-signatures` 分支在本仓库不存在；带写权限的 `pull_request_target` 在本仓库只会增加攻击面。签署按 `pull_request_template.md` 的签署声明人工核对 |
| `.github/CODEOWNERS`（把全仓库指派给上游维护者） | **不采用** | 它指向的是上游的评审人；本仓库是否需要 code-owner 评审、由谁承担，属于本仓库自己的分支保护决定 |
| `.github/workflows/build_ios.yml`（每次 push 都跑 macOS） | **不采用**，本分支继续用 `build_ios.yml.disabled` | 本分支不发布 IPA，随 push 触发的 iOS 作业只会白烧 macOS 分钟数，并可能与 `publish` 的产物清单冲突 |
| `metadata.yaml` 的频道 tag | **保留本分支的取值** | 频道 tag 是发布决定，不由上游同步改写 |

**代码层合并口径**：

| 区域 | 处置 |
|---|---|
| `.resx` / `Resources.Designer.cs`（39+4 个冲突文件） | 按**键名并集**从两侧 stage 重建：本分支文案优先，上游新增键补齐；132 个 `.resx` 全部通过严格 UTF-8 + XML 解析且无重复键 |
| `SectlAuthService` | 采用上游的 OIDC / introspection / 回调页重写，再**重新装回本分支的出网闸门**（登录、`SendAuthorizedAsync`、令牌刷新）与 `MainConfigHandler` 构造依赖 |
| `PlatformUsageReportService` / `PlatformVersionReportService` | 采用上游的 `PlatformStatsApi.ReportUri` 统一入口，同时保留本分支的出网闸门（版本上报虽不受 `OnlineStatusMode` 约束，仍受设备级总开关约束） |
| `SecuritySettingsConfig` / `SecurityService` / `GeneralSettingsConfig` | 保留 `ProtectRawRandomSettings` 与放宽防护判定，采用上游的 `HistoryGroups` 设置子树与历史组作用域命名 |
| `DrawEngine.Verification` | 采用上游的 `ToHistoryScopeName`，保留本分支的 `BuildGateEvidence` |
| `HistoryExportService` | 采用上游的「记录组」列（导出表头/行值），本分支原有的候选优先排序不变 |
| `GlobalConstants` | 保留本分支的无 tag 回退与 `LooksLikeVersionTag` 校验；不采用上游的 `0.0.0.0` 回退 |
| 根 `AGENTS.md` | 取并集：补入上游的统计统一入口、历史组三角色作用域、OIDC/TTL、Edge TTS GEC 与 CLA 条目；并注明「`main.rawRandom` 页面已被上游移除、本分支保留」 |

**收口状态**：冲突已全部解决（0 个未合并文件、仓库内无残留冲突标记）。收口时额外做了三件事：

1. **去掉上游的 iOS 派发**：自动合并把 `validate_release` 里 `gh workflow run build_ios.yml` 这一步带了进来，还顺带要求 `actions: write`。本分支不发布 IPA，已把该步骤与权限一并删除（保留 `contents: read`）。
2. **修复一处真实重复成员**：自动合并把 `SecurityService` 的 Sudo 方法块（`IsSudoModeActive` 起共 9 个成员，约 107 行）复制了两份，会直接 CS0111。已删除第二份并按 9 个成员各一份复核。
3. **测试合并口径**：测试文件按「等签名」取舍——本分支的构造点补充 `configHandler`（`SectlAuthService` 的出网闸门依赖）保留本分支，上游新增的历史组/统一入口/永不按时间过期等断言采用上游；`GlobalConstantsTests`、`UpdateVersionComparerTests`、`PlatformVersionReportServiceTests` 的 fork 专属断言（无 tag 回退、`Mu` 序号、跨境同意开关）保留本分支。

**CI 密钥审计（本次同步）**：`build_publish.yml` 的 `secrets.*` 集合在合并前后**完全一致**，上游没有新增任何密钥引用；本分支只是多了一条注释形式的 `NEWALGORITHM_TOKEN`（私有算法仓库才需要）。各密钥缺失时的行为仍是本分支既有的降级策略——Android 四个签名密钥缺失时打 debug 签名并 `::warning::`（`ANDROID_SIGNED=false`），Windows/macOS 签名按空值跳过，NuGet 发布步骤被 `if: ${{ false }}` 挡住，`NEWALGORITHM` 检出 `continue-on-error: true`。上游新增的治理型闸门（CLA Assistant、CODEOWNERS、每次 push 的 iOS 作业）都没有进入本分支。唯一的行为性变化是上游从 `NuGet.config` 删掉了 `globalPackagesFolder=.nuget/packages`，本仓库 CI 没有缓存该路径，因此只是本机还原位置回到用户全局缓存。

**顺带发现（非本次回归）**：`ListManagement/{RollCall,LotteryList}`、`Picking`、`Update`、`Debug` 等目录的 `en-US`/`ja-JP` 早于本次同步就缺 42/26/2 条中文键的译文，本次并集合并只是把它们原样保留，未扩大缺口。
---

## 63. 同步上游 2026-11-08 树（`2024f3a9`）：集控 v4、SQLite 历史、OIDC 退场

**目标**：把上游 39 个提交并进本分支。这一轮上游改了三处"地基"，必须以台账形式钉住，否则下次同步会被误当成普通合并且回退：

| 领域 | 上游改了什么 | 本分支处置 |
|---|---|---|
| 集控（集控节点） | 从 `control-v1` 整体换成 **v4.1/v4.2**：`wss://sectl.cn/control/ws`、首帧 `hello.payload` 带凭据、`req`/`res`/`evt` 三分信封、`cmd.ack` + `cmd.result` 两帧回执、`desired_state` 单调 `revision`、双因子接入（地点ID + 配对码）、`class.select`/`class.release` 占班；并删除了 `docs/client-protocol.md` | **采用上游 v4**（本分支上一轮同步时用的本来就是上游 v1，未再改），AGENTS 的集控行、`SecRandom/AGENTS.md` 的集控说明、`SecRandom.Core/AGENTS.md` 的协议行同步改为 v4；协议事实源改为 `../SECTL-auth/docs/control-center-protocol-v4.md`。本分支原有的出网闸门、设备级总开关与"节点不上报班级名"的约定继续有效 |
| 历史存储 | 档案历史从 JSON 改成 **SQLite**（`data/history/{roll_call_history,lottery_history}/{name}.srhdb`，`ProfileHistoryDatabase`/`ProfileHistoryPaths`；首次读取导入旧 JSON 并改名为 `{name}.json.migrated`；按 `row_hash` 增量写入） | 采用上游；新增包 `Microsoft.Data.Sqlite`。档案包仍能读到旧文件（`.migrated` 不匹配 `*.json`），保留一次性回滚副本 |
| 认证 | 上游**删除 OIDC 分支**（`SectlIdTokenValidator`、`SectlOAuthMetadata` 及其测试），新增 `SectlTokenIntrospection`（`/api/oauth/introspect`，`active:false` 才清会话）；令牌仍不按时间过期 | 采用上游；AGENTS 中上一轮记录的 OIDC 条目已删除，introspection 的文件路径改为 `SecRandom/Services/Auth/SectlTokenIntrospection.cs`。本分支的出网闸门（登录 / `SendAuthorizedAsync` / 令牌刷新）在自动合并后复核仍在 |

**其余采用的上游内容**：密码强度评估（`PasswordStrengthEvaluator`，仅供提示、绝不作为保存门槛）、全屏结果通知与文案库、悬浮窗左右两侧同时显示/自定义文字/字号、简洁模式、历史记录组按组独立计重复上限与持久化默认组、预览动画不污染公平计数（`PreviewAnimationFairnessTests`）、档案序号、平台层 `IPlatformApplicationIconExtractor`、便携包开机启动改指向 `Utils.LauncherFileName`。

**本分支必须保留的改动（本轮复核过）**：

| 位置 | 保留内容 |
|---|---|
| `SecRandom.Shared/Utils.cs` | 采用上游新实现，但把产品标识改回本分支：`VERIRANDOM_PACKAGE_ROOT`、`VeriRandomLauncher(.exe)`、`LocalApplicationData/VeriRandom/data`、`VeriRandom.package.json` |
| `SecRandom.Core/SecRandom.Core.csproj` | 采用上游（SQLite、密码表嵌入资源），保留 `<Company>WinFunan</Company>` 与**可选的 NewAlgorithm 条件引用**（`NEWALGORITHM` 符号、`PrivateAssets="all"`） |
| `SecRandom/App.axaml.cs` | 采用上游的悬浮窗尺寸/居中/不抢焦点逻辑，保留窗口标题 `VeriRandom` 与 `Utils.LauncherFileName` 用法 |
| `SecRandom/Langs/**` | 仍按键名并集合并（本轮 26 个 `.resx` + 3 个 designer），共 132 个 `.resx` 全部通过严格 UTF-8 + XML 校验、无重复键 |
| `SecRandom/Services/Updates/UpdateCenterService.cs` | 采用上游的 `Utils.LauncherFileName`，本分支的 `UpdatesEnabled = false` 策略不变 |
| 根 / 子 `AGENTS.md` | 以本分支版本为底，替换为上游的新事实（集控 v4、SQLite 历史、密码强度、悬浮窗两侧、历史组按组计数、预览公平、档案序号），删除已退场的 OIDC 条目 |

**删除的文件**：`docs/client-protocol.md`（上游已删，v4 协议文档在上游的另一仓库）；仓库内所有对它的引用已改为 `../SECTL-auth/docs/control-center-protocol-v4.md`。

**照旧不做**：iOS 构建、CLAUDE 助手工作流、上游 CODEOWNERS、上游频道 tag；见 §62。
---

## 64. 发布工作流的两个手动开关（只构建 / 是否带 NewAlgorithm）

**目的**：`build_publish.yml` 的 `workflow_dispatch` 原先只有 `release_tag`，任何一次手动派发都会走到 `publish` 作业（创建 GitHub Release、上传资产、签 manifest），而 NewAlgorithm 每次都会检出。现在给维护者两个布尔开关：

| 输入 | 类型 | 默认 | 作用 |
|---|---|---|---|
| `publish_release` | boolean | true | 关闭时 `validate_release` 与 `publish` 两个作业一并跳过：不校验 `metadata.yaml`、不创建 Release、不上传资产、不签 manifest；其余作业照常构建并把产物留在工作流页 |
| `include_newalgorithm` | boolean | true | 关闭时三个编译作业都跳过 `Checkout NewAlgorithm`；`SecRandom.Core` 的条件引用因目录不存在而只编译内置的公平/随机两档。探测步以 `steps.newalgorithm.outcome != 'skipped'` 为条件，所以检出**失败**时仍会执行并删掉不可用的目录（关掉开关时才跳过） |

**为什么 `validate_release` 也受 `publish_release` 约束**：该预检的唯一职责是拦住"频道 tag 与发布 tag 不一致"的发布；只构建、不发布时它没有意义，若仍然运行，一个不在 `metadata.yaml` 里的测试 tag 会让预检失败，而构建作业只接受 `success` 或 `skipped`，于是整条流水线什么都不建。

**非手动派发不受影响**：检出步写成 `github.event_name != 'workflow_dispatch' || inputs.include_newalgorithm`，push / PR 构建恒为真；`publish` 作业保持 `github.event_name == 'workflow_dispatch'` 前置，只有手动派发才可能发布。`release_tag` 仍然必填——它同时是构建版本号的来源，即使不发布也要用它决定产物版本。
---

## 65. 修复合并后的 XAML 结构 + 两个依赖的安全版本

**XAML**：上一轮合并 `FloatingWindowSettingsPage.axaml` 时，本分支的「闪抽结束后还原焦点」与上游的「不抢焦点」两行在同一个位置，按并集拼接后少了第一个 `FASettingsExpander.Footer`/`FASettingsExpander` 的闭合标签，Avalonia 编译期报 `AVLN1001`。已改回两个平级的完整 `FASettingsExpander`，并用严格的 XML 解析复核了仓库内全部 `.axaml`（0 个不合法）。

**依赖**：CI 的 NU1902/NU1903 指出两个已知漏洞，均为同一发行带内的补丁版本，直接升级：

| 包 | 原版本 | 新版本 | 说明 |
|---|---|---|---|
| `System.Security.Cryptography.Pkcs`（`SecRandom/SecRandom.csproj`） | 10.0.0 | 10.0.14 | GHSA-2fmv-rv2c-59x7（中）与 GHSA-846f-f764-76mx（高）都在 10.0.x 补丁带内修复 |
| `Microsoft.SourceLink.GitHub`（`Global.props`，`PrivateAssets=All`） | 10.0.301 | 10.0.403 | 传递依赖 `Microsoft.Build.Tasks.Git` 10.0.301 的 GHSA-23fw-v26w-5fgq（中）；新版本与 CI 使用的 SDK 10.0.403 同一发行带 |

两者都是构建期/运行期补丁升级，不改变代码行为与公共接口。
---

## 66. 合并后的编译修复（本地 .NET SDK 10.0.403 实证）

上游把 `Edge_tts_sharp/EdgeTtsGecToken.cs` 移进子模块后，本次合并的 gitlink 仍停在旧提交，CI 报 `CS2001`。本地装好 SDK 后逐项修完，并顺手修掉几处只有编译才能发现的并集损伤：

| 问题 | 修复 |
|---|---|
| `CS2001` 找不到 `EdgeTtsGecToken.cs` | 子模块指针跟到上游 `5dd3b232`（新增 GEC v2 令牌与 `CreateSynthesisUri`）；应用层的 `EdgeTtsSharpCompatibility` 只补 `ConnectionId`，不再重复改写令牌 |
| `RollCall/HistoryManagement/More` 的 `Resources.Designer.cs` 结构损坏（多余 `}`、缺属性） | 按各自的 `.resx` 键表重新生成 designer（表达式体属性），保证每个键都有属性且类只闭合一次 |
| `PlatformVersionReportService` / `PlatformUsageReportService` 缺 `MainConfigHandler`、`SectlTrafficPolicy` 的 using | 补 `SecRandom.Core.Services.Config` / `SecRandom.Services.Consent` |
| `UpdateCenterService` 被上游版本覆盖，丢失本分支"更新关闭"策略 | 恢复 `IsSupported`、`CanCheck`/`CanDownloadAndInstall`/`CanApplyUpdate` 的 `UpdatesEnabled` 前置，并在 `CheckAsync` 直接返回 `M_UpdatesDisabled` |
| `UpdateVersionComparer` 被上游简化版覆盖，`Mu` 序号不再参与排序 | 恢复 `ReleaseVersion` 版本的比较器 |
| 测试编译：`GateReplay` 命名空间、`BeaconEntropyProvider` 新构造参数 | 补 using；用一个 `ExternalEntropySourceClient` 包装原有 NIST 桩 |
| 测试语义：跨境同意只签了一半 | 测试辅助同时写入 `AcceptedSecRandomServicesVersion`（闸门要求两个都签） |
| 测试语义：证明保留默认值 | `ProofRetentionConfigTests` 改为断言本分支的 0 天 / 0 字节 |

**ImageSharp 的处理结论**：3.1.12 的六条公告在 3.2.0 修复，但 **3.2.0 起加了构建期许可证校验**（`Six Labors license found` 缺失即编译失败），没有许可证 key 就无法升级。因此保持 3.1.12，公告以 NU1902/NU1903 警告形式存在。可选后续：向 Six Labors 申请 OSS 许可证并配置 `$(SixLaborsLicenseKey)`、替换该库（仅 `FloatingWindowIconService` 与 `RosterTransferService` 使用）、或用 `NuGetAuditSuppress` 显式登记接受风险——三者都需要维护者决定。

**本地验证结果**：`SecRandom`、`SecRandom.Desktop`、`SecRandom.Core.Tests` 全部编译通过；测试 1934 项中 1908 通过、26 失败；其中 `ConfigSignatureTests` 的 7 项失败在本机是 `CngKey.Create`/`ECDsaCng` 的加密提供程序不可用（环境限制），其余分别属于上游测试与本次 API 变更的滞后对齐，待逐组处理（CI 不跑测试，不影响构建）。
---

## 67. 修复 `verirandom://` 链接被启动参数过滤掉

**症状**：`secrandom://` 正常，但 `verirandom://` 第二次启动时弹「已有实例」提示、目标链接不打开。

**根因**：`SecRandom/Services/Desktop/ProtocolActivation.cs` 的 `Validate` 把可用 scheme 写死成 `"secrandom"`。两个 scheme 的注册命令都是 `--url "%1"`，所以第二次启动能拿到 `verirandom://…` 参数，却被这个过滤器丢弃 → `startupProtocolUri` 为 null → 转交逻辑退化成「只请求显示已运行实例的主窗口」；管道不通时就会走 `MultiInstance_Unreachable` 提示。协议解析器（`ProtocolRequestParser`）本身早就接受两个 scheme，缺的只是启动阶段的这一处判断。

**修复**：改用 `ProtocolRequestParser.IsSupportedScheme(uri.Scheme)`（主 scheme `verirandom` + 兼容 scheme `secrandom` 都接受），并在 `ProtocolActivationTests` 补两条 `verirandom://` 用例（`--url` 形式与直接传参形式）。这是本分支自有代码，`secrandom://` 的兼容行为不变。

---

## 68. 新增 FIDO2 硬件安全密钥能力（基础层，尚未接入验证因子）

本分支新增"用安全密钥证明自己是同一个人"的完整能力，但**刻意不接入**任何界面或验证因子：具体在哪些操作上要求安全密钥仍未决定，所以本轮只交付可被后续因子直接调用的服务与可测试的校验内核。上游没有这一层，属于新增文件，合并上游时不会冲突，但必须保留。

### 交付内容

| 位置 | 作用 |
|---|---|
| `SecRandom.Core/Services/Security/Fido2/Base64Url.cs` | WebAuthn 的二进制字段一律是无填充 base64url；比较走解码后的字节，避免填充与 `+/` vs `-_` 差异造成误判 |
| `SecRandom.Core/Services/Security/Fido2/WebAuthnContracts.cs` | 失败码枚举、登记/断言结果、凭据描述符 |
| `SecRandom.Core/Services/Security/Fido2/WebAuthnClientData.cs` | 解析浏览器产出的 `clientDataJSON`，校验 type / challenge / origin / `crossOrigin` |
| `SecRandom.Core/Services/Security/Fido2/AuthenticatorData.cs` | 解析 `authenticatorData`（rpIdHash、flags、signCount、attestedCredentialData、COSE 公钥） |
| `SecRandom.Core/Services/Security/Fido2/CoseCredentialPublicKey.cs` | 解析 COSE_Key 并用 BCL 验签：ES256/384/512、RS256/384/512、PS256/384/512 |
| `SecRandom.Core/Services/Security/Fido2/WebAuthnVerifier.cs` | 登记与断言的唯一判定入口；断言签名覆盖 `authData ‖ SHA256(clientDataJSON)`，签名计数器不前进判定为被复制 |
| `SecRandom.Core/Services/Security/Fido2/WebAuthnOptionsBuilder.cs` | 生成 `navigator.credentials.create/get` 的选项 JSON（字段名按 WebAuthn 线格式直写，不依赖命名策略） |
| `SecRandom/Services/Security/Fido2/Fido2CredentialStore.cs` | `data/config/security/fido2-keys.json`：原子替换 + 目录属主收紧；文件损坏时改名保留而不是覆盖 |
| `SecRandom/Services/Security/Fido2/Fido2BrowserTransport.cs` | 回环 `HttpListener` + 系统浏览器页面，把浏览器当作 CTAP2 客户端；一次性会话 nonce、单次完成、CSP/no-store |
| `SecRandom/Services/Security/Fido2/Fido2SecurityKeyService.cs` | `RegisterAsync` / `AssertAsync` / `Remove` / `ListCredentials`，会话串行化，结果映射到稳定状态码 |
| SecRandom.Core/SecRandom.Core.csproj | 新增 System.Formats.Cbor 10.0.15：attestation/authData 与 COSE 公钥都是 CBOR；Core 本身被打包给插件作者，因此这是有意扩大的依赖面 |

### 关键设计决定

- **浏览器即 CTAP2 客户端**：不引入 USB/HID 原生依赖，Windows/Linux/macOS 同一套代码；页面本身不写说明文字（浏览器自己的安全密钥提示已本地化），因此本轮没有新增三语资源，界面上线时再补。
- **RP ID 固定 `localhost`**：WebAuthn 不允许 IP 作为 RP ID，而 `localhost` 在所有浏览器里都是安全上下文。凭据因此绑定到本机的回环源，不能拿去别的 RP 重放。
- **不校验 attestation**：`fmt` 任意接受、`attStmt` 忽略，只取真实公钥。目标只是"证明持有"而不是"只允许某厂商的密钥"；若未来要做密钥白名单，必须先在服务端/策略层定义信任根。
- **EdDSA（COSE -8）明确拒绝**：BCL 在各目标框架上没有统一的 Ed25519 实现，宁可在登记时直接报 `UnsupportedAlgorithm`，也不能把它当作已校验。
- **登记记录不进加密凭据信封**：信封只能用主密码打开，而"只用安全密钥"的场景没有主密码；公钥/计数器不是秘密。代价是能写该文件的人可以回退计数器（掩盖复制检测）或换掉公钥（造成拒绝服务，不构成绕过），与既有的锁定状态同一安全边界。
- **计数器语义**：`stored > 0 && new > 0 && new <= stored` 判为 `CounterRegression`（`CloneSuspected`）；任一侧为 0 视为"该密钥没有计数器"，是 `CounterReset` 而不是错误。
- **iOS 暂不支持**：`IsSupported` 在 iOS 返回 false；后续要么复用 `ASAuthorization`，要么由 head 注入原生 seam。

### 验证

`SecRandom.Core.Tests/WebAuthnVerifierTests.cs` 用合成认证器覆盖：登记成功、challenge/origin/rpId/UP 标志/不支持算法各自拒绝、断言成功、签名被篡改拒绝、计数器回退判为复制、零计数器不算复制、clientData 类型不符拒绝、RS256 全流程。`WebAuthnOptionsBuilderTests.cs` 固定线格式字段名与 base64url 形状。`Fido2CredentialStoreTests.cs` 固定持久化、按两种 id 查找、重登记不重复、计数器只增不减、损坏文件保留。

本机 `ECDsa.Create(ECCurve)` 的 CNG 提供程序不可用（与既有 `ConfigSignatureTests` 同因），11 条 ES256 用例在本机 `Assert.Skip`，CI/正常 Windows 上会真实执行；RS256 用例在本机已通过。
---

## 69. 接入 FIDO2 安全因子 + 用安全密钥本地签发分离配置

§68 只交付了能力层（Core 校验内核、浏览器回环运输、凭据文件），没有接任何界面。本轮把它接成真正的验证因子，并让同一把密钥可以在**不受信任的机器**上对当前配置签发分离签名——那台机器不需要、也不会留下 ECDSA 私钥。

### 安全因子接入

| 位置 | 改动 |
|---|---|
| `SecRandom/Services/Security/SecurityContracts.cs` | `SecurityFactor.Fido2`；`SecurityVerificationRequest.Fido2Challenge`（一次性 challenge）；`SecurityVerificationResponse.Fido2`；新记录 `Fido2AssertionProof(CredentialId, ClientDataJson, AuthenticatorData, Signature, Origin)`；`SecuritySettingsUiState.HasFido2Key`（追加在末尾，保持位置参数兼容） |
| `SecRandom.Core/Models/SubConfigs/SecuritySettingsConfig.cs` | `Fido2Enabled`（随安全设置一起存进加密文件，属于受保护开关） |
| `SecRandom/Services/Security/SecurityService.cs` | 注入 `Fido2CredentialStore`；`GetRequiredFactors` 两处按「已启用且至少登记一把密钥」加入；`NormalizeSettings` 两处在没有密码或没有密钥时强制关闭；`VerifyAsync` 先算 `fido2Passed`，并在「任意已选验证方式」的提前放行分支里算一项；`IssueFido2Challenge`/`VerifyFido2` 负责一次性 challenge 的发放与校验；`SecuritySettingsSnapshot` 增加 `Fido2Enabled`，关闭该因子按「放宽防护」处理（要一次专门的新鲜验证） |
| `SecRandom/Services/Security/SecurityVerificationWindow.cs` | 验证对话框新增安全密钥行：按钮触发浏览器断言，状态行显示等待/通过/失败；`VerifyAsync` 只校验带回的 proof，不再触发第二次浏览器操作 |
| `SecRandom/Services/Security/SecurityVerificationEligibility.cs` | `CanSubmit` 增加 `fido2Asserted` |
| `SecRandom/Views/SettingsPages/General/SecuritySettingsPage.axaml(.cs)` | 新增「安全密钥」卡片（列表、登记、移除）与验证方式里的「安全密钥」选项；移除最后一把密钥时同时关闭该因子并保存 |
| `SecRandom/Langs/SettingsPages/Security/Resources*.resx` + Designer | 新增 28 个键（三语），覆盖登记/移除/等待/超时/复制嫌疑/浏览器不可用等状态 |

**密码仍是基础因子**：`NormalizeSettings` 在没有主密码时依旧关闭 TOTP、USB 与 FIDO2。这与既有模型一致，避免本轮顺手引入「无密码保护」这一更大的策略变更；FIDO2 的独立性体现在「任意已选验证方式」模式下它可以单独通过（不需要解锁信封），和 USB 一样。安全页的登记/移除按钮**不要求先设主密码**：否则在不受信任的机器上登记一把用于签发分离配置的密钥，会先被迫在那边建立一整套密码保护；有保护时 `AuthorizeAsync` 仍会要求一次验证，没有保护时登记只写公钥与计数器，不影响任何判定。

**challenge 只发一次**：`IssueFido2Challenge` 在构建验证请求时生成并存入服务，`ClearFido2Challenge` 在这一次提示结束时（`prompt.RequestAsync` 返回后）清空它。同一个对话框里密码输错可以继续用已经做好的断言重试，但下一次授权请求会拿到新 challenge，把上一次的断言重放过去一定失败——`SecurityServiceTests.Fido2Factor_CannotReuseOneProofForTwoVerifications` 钉住这一点；`Fido2Factor_RejectsAnAssertionForAnotherChallenge` 钉住「用旧 challenge 的断言也不行」。

### 分离配置的安全密钥签发

| 位置 | 改动 |
|---|---|
| `SecRandom.Core/Services/Security/ConfigSignature.cs` | 新算法 id `webauthn-es256-v1`；`ConfigSignatureDocument` 增加 `CredentialId`/`ClientDataJson`/`AuthenticatorData`/`Origin`/`SignCount`（仅该算法使用，写成 null 时省略）；`CreateConfigChallenge(digest)` 是**域分离**的确定性 challenge；`VerifyWebAuthn` 校验 origin 是回环、challenge 绑定了配置摘要、并用文档里的 COSE 公钥验签；`IsDocumentWellFormed` 按算法分支校验字段 |
| `SecRandom/Services/Security/ConfigPolicySignatureService.cs` | `Verify()` 按算法分派（ECDSA 与安全密钥两种文档并存）；新增 `SignWithSecurityKeyAsync`：计算摘要 → 派生 challenge → 走浏览器断言 → 原子写出文档 |
| `SecRandom/Services/Security/Fido2/Fido2SecurityKeyService.cs` | `AssertAsync(id, challenge, ct)` 重载；`Fido2AssertionOutcome` 增加 `Proof` 与 `Origin` |
| `SecRandom.Core/Services/Security/Fido2/WebAuthnOriginPolicy.cs` | 新增：origin 必须是回环页面（`http(s)://localhost|127.0.0.1|::1`，无路径/查询/片段）；两个校验入口共用 |
| 安全设置页「分离签名」卡片 | 新增「用安全密钥签发」：选择已登记密钥 → 授权 → 签名 → 刷新状态 |

**为什么可以这样签**：WebAuthn 断言签的是 `authenticatorData ‖ SHA256(clientDataJSON)`，而 challenge 由我们决定。把 challenge 定义成 `Base64Url(SHA256("VeriRandom/ConfigSignature/webauthn-v1\0" ‖ digest))` 后，签名就等价于「对这份配置摘要的签名」，且不能挪到另一份配置上（challenge 变了）。域分离前缀保证同一个 challenge 不会被当成验证提示的 challenge 复用。私钥永不离开密钥，因此签发可以发生在任何一台机器上；抽取机只需要文档里的 COSE 公钥就能验证。

**验证端不比较计数器**：这份文档是我们持有的唯一一次断言，没有「上一次计数」可比；新鲜性由一次性 challenge 保证，所以 `VerifyWebAuthn` 传 `storedSignCount: 0`。因子验证路径（`SecurityService.VerifyFido2`）则用凭据文件里的计数判断复制嫌疑。

**格式兼容性**：`ConfigSignatureDocument.CurrentFormatVersion` 仍为 1；ECDSA 文档的字段与校验一字未改，旧文档继续通过；旧版本客户端读到安全密钥文档会因算法 id 不认识被判为格式不符（而不是误判为已签名），这是正确的降级行为。

### 新增/修改的测试

- `SecRandom.Core.Tests/ConfigSignatureWebAuthnTests.cs`（6 项）：challenge 确定性与域分离、按摘要验证通过、摘要换掉即失败、非回环 origin 失败、签名篡改失败、字段完整性按算法分支。
- `SecRandom.Core.Tests/SecurityServiceTests.cs`：新增 3 项因子级用例（安全密钥单独通过、旧 challenge 被拒、同一份断言不能重放），并把 fixture 扩展出 `Fido2Store` 与 `ScriptedPrompt.ResponseFactory`（按请求里的 challenge 现场构造响应）。

本机 `ECDsa.Create(ECCurve)` 的 CNG 提供程序不可用，因此这些用例全部用 RSA（RS256）合成认证器；ES256 路径仍由 `WebAuthnVerifierTests` 在正常机器/CI 上覆盖。
---

## 70. 新增「优先保障课堂进行」（熵源降级）

开关 `VerificationSettingsConfig.PrioritizeClassProgress`（设置 · 抽取验证，默认关闭）。开启后，当**正式公证或信标不可用**、或**任一阶段超过 1 秒**时，抽取不再失败，而是按 **正式公证 → 信标 → random.org → 本地熵** 回退；界面在开关打开时用 `FAInfoBar` 明确写出「可信度可能受影响」。

### 实现

| 位置 | 改动 |
|---|---|
| `SecRandom.Core/Services/Verification/ClassProgressEntropyPolicy.cs` | 新增纯策略：`StageBudget = 1s`、`FallbackAfter(start, randomOrgAvailable)` 给出后续阶段、`ClassProgressFallback(Abandoned, Used)` 记录被放弃与实际使用的来源 |
| `SecRandom/Services/Verification/BeaconEntropyProvider.cs` | 新增 `ReserveAsync(BeaconSource, CancellationToken)`：按指定来源预留，供回退链在不改配置的情况下尝试 random.org |
| `SecRandom/Services/Verification/VerificationDrawCoordinator.cs` | 正式分支走 `TryNotarizeWithinClassBudgetAsync`（1 秒预算，超时即回退）；普通模式 + 信标开启时分阶段回退；回退后的证明一律是 `OfflineReproducible`，`beacon` 只在真的取到脉冲时写入；`VerificationDrawOutcome.ClassProgressFallback` 暴露降级信息 |
| `SecRandom/Services/Draw/SharedDrawServices.cs` | 四个 `*DrawResult` 增加 `ClassProgressFallback`，供界面/插件读取 |
| `SecRandom/Views/SettingsPages/General/VerificationSettingsPage.axaml(.cs)` | 新开关 + 警告条（仅开启时显示）；该控件计入 `ConfigPolicyLock` 覆盖范围 |
| `SecRandom/Langs/SettingsPages/General/Verification/Resources*.resx` + Designer | `S_PrioritizeClass`、`S_PrioritizeClass_D`、`M_PrioritizeClassWarning`（三语） |
| `SecRandom.Core/Services/Security/ConfigPolicyDigest.cs` | `ScopeId` 升到 `verirandom-config-policy/v7`：新增的开关属于被签名的策略范围，否则抽签机可以自行降低证据强度还继续通过签名 |

### 语义边界（重要）

- **降级不冒充强模式**：正式公证回退后写的是 `OfflineReproducible`，不会出现「看似正式、实则本地」的证明；回退到本地熵时证明里没有任何外部熵源记录，与默认普通抽取等价。
- **random.org 只在配置了 API 密钥时参与回退**：该服务拒绝匿名请求；没有密钥时直接跳到本地熵，不会每次都抛一次失败。
- **formal 的 1 秒超时不等于服务端没有锁定**：服务端可能仍完成了锁定并留下记录，但本地不使用该结果，因此两侧不会互相声称一致。
- **新增开关让已有的分离签名失效**：作用域升级是既有约定（v6 同理），升级后需要在可信设备（或插入安全密钥）重新签发；`ChangeLog.md` 的「需要注意」已写明。

### 测试

`SecRandom.Core.Tests/ClassProgressEntropyPolicyTests.cs`：预算固定为 1 秒；正式公证/信标各自的后续顺序；无 random.org 密钥时跳过该级；random.org 不会被重试；来源 id 稳定。
---

## 71. 关于页可查看分支变更记录（外置）+ 第三方公告补上 NewAlgorithm

### 关于页入口

`DownStream_Change.md` 是本分支相对上游的**工程台账**，此前只存在于仓库里。现在它随安装包外置发布，并在「关于 · VeriRandom」里多了一行「分支变更记录」：点击后由 `FAContentDialog` + `LiveMarkdown` 直接渲染 Markdown，不依赖系统里有没有 Markdown 关联程序。

| 位置 | 改动 |
|---|---|
| `SecRandom.Desktop/SecRandom.Desktop.csproj` | 新增 `None Include="..\DownStream_Change.md" Link="DownStream_Change.md"`，并设 `CopyToOutputDirectory` / `CopyToPublishDirectory = PreserveNewest`：本机 `dotnet build`/`dotnet run` 与 `dotnet publish` 都会把它放到程序目录 |
| `SecRandom/Views/SettingsPages/About/AboutSettingsPage.axaml(.cs)` | 新行 `S_App_ForkChangelog`（`IsClickEnabled` + `DocumentTextFilled` 图标），`IsForkChangelogAvailable` 用 `File.Exists(AppContext.BaseDirectory/DownStream_Change.md)` 决定是否显示；读取失败给警告 toast |
| `SecRandom/Views/SettingsPages/About/ForkChangeLogContent.axaml(.cs)` | 新增渲染控件：构造时接收 Markdown 文本，沿用公告页同一个 `MarkdownRenderer` + `ValueConverters.ToObservableStringBuilder` 绑定 |
| `SecRandom/Langs/SettingsPages/About/Resources*.resx` + Designer | `S_App_ForkChangelog`、`S_App_ForkChangelog_D`、`M_ForkChangelogMissing`（三语） |

**发布链路不需要改工作流**：便携 ZIP 与 Windows 安装包都是整体复制发布目录（`Setup.iss` 的 `Source: "{#MyAppOutDir}\*" ... recursesubdirs`），文件随 `CopyToPublishDirectory` 自然进入 `artifacts/release/publish/*` 之后的所有产物。手机端不发布该文件，入口整行隐藏，不会出现点了没反应的按钮。

**为什么外置而不是嵌进程序集**：台账是纯文本、会随每次改动增长，嵌进程序集需要为它维护 `AvaloniaResource` 与读取路径，而且用户无法在安装目录里直接查看；外置文件还能被任何文本工具打开，符合「可核对的公开材料」这一定位。

### 第三方公告

`THIRD-PARTY-NOTICES.md` 增加 `## VeriRandom.NewAlgorithm`：算法核心位于独立仓库、以 tag 检出后作为 `ProjectReference` 使用（源码不复制进屋），该仓库按路径双许可（`SecRandom.NewAlgorithm/`、`SecRandom.Sim/`、`SecRandom.Sim.Console/` 为 MIT，插件/宿主集成路径为 GPL-3.0），本应用只编译 MIT 的算法核心，因此按 MIT 条款转载全文与版权行。
---

## 72. 修复悬浮窗（及主窗口）偶发交互冻结

**症状**：悬浮窗偶尔整窗失去点击响应，切走再切回来才恢复；主窗口也出现过同样现象，从缩边小球展开后最严重。

### 根因

`SecRandom/Views/FloatingWindow.axaml.cs` 有两条会把输入状态卡死的路径，都集中在"缩边 ↔ 展开"的过渡上：

1. **过渡期间把整个窗口设成 `Opacity = 0`**（`CollapseToDockAsync` / `RestoreFromDock` / 启动停靠），随后靠 `SizeToContent` 改变窗口尺寸再设回 1。悬浮窗在 Windows 上是分层窗口（`Background=Transparent` + `TransparencyLevelHint=Transparent`）：整窗透明度归零时它变成**点击穿透**，而原生命中区域要等下一帧真正呈现才跟着尺寸更新；展开时这一帧没有及时生成，于是"看得见但点不动"，直到窗口失活/重新激活触发一次重呈现。三条路径都踩中同一个写法，所以缩边展开最明显。
2. **按下瞬间同步补置顶**：`OnPointerPressed`（隧道 + `handledEventsToo`）先调 `ReassertNativeTopmost()` → 平台层 `SetWindowPos(..., SWP_FRAMECHANGED)`。在 `WM_LBUTTONDOWN` 处理中同步改窗口框架会让 Windows 丢掉这次指针捕获，配套的 `WM_LBUTTONUP` 不再送达，控件停在按下状态，后续点击被当成拖动/被吞掉，直到失活时系统复位输入状态。

另外，`PointerCaptureLost` 完全没有处理：捕获被系统收走不等于松手，`_isMovingWindow` / `_isMovingDockHandle` / `_isPendingWindowDrag` 会一直为真。

### 改动

| 位置 | 改动 |
|---|---|
| `CollapseToDockAsync` / `RestoreFromDock` / `RestoreStartupPositionAndScheduleDock` | 不再改窗口自身的 `Opacity`，只切换 `ExpandedContent` / `DockButton` 的可见性与内容透明度；窗口全程保持呈现，不会进入点击穿透态 |
| 同上 | 展开前改用 `WaitForLayoutPassAsync()`（两帧 Render 优先级）等 `SizeToContent` 的新尺寸真正落地，再按当前尺寸定位——只等一帧会拿旧尺寸算坐标，视觉与命中区域对不上 |
| `RestoreFromDock` | 展开动画结束后补 `InvalidateVisual()` 与一次原生置顶，让 Windows 按新尺寸重新计算命中区域 |
| `OnPointerPressed` | `ReassertNativeTopmost()` 改为 `Dispatcher.UIThread.Post(..., DispatcherPriority.Background)`：保留"点击后补置顶"的效果，但不再在按下处理里同步调 `SetWindowPos` |
| 构造 + 手势状态 | 订阅 `PointerCaptureLost` 与 `Deactivated`，统一走 `ResetGestureState()` 复位拖动状态 |

**关于主窗口**：主窗口本身是不透明的 Mica 窗口，不存在分层窗口命中区域问题；它的"冻结"与悬浮窗用的是同一类输入状态——置顶悬浮窗的同步 `SetWindowPos` 与整窗透明态都会让前台窗口的捕获/命中状态失衡。上述两处改动移除了应用内唯一的"输入处理中同步改窗口框架"和"整窗透明过渡"，因此一并覆盖。

### 验证

`SecRandom`、`SecRandom.Desktop`、`SecRandom.Core.Tests` 编译通过；测试集与改动前同一批（无新增失败）。这类窗口状态问题只能在真机交互中复现，因此改动的正确性依据是移除上述两条确定会破坏捕获/命中区域的调用路径，并补上捕获丢失的复位。
---

## 73. 修复安全密钥签发的分离配置在读取时报「不是 Base64」

**症状**：用登记的安全密钥签发分离配置后，安全设置页刷新（以及任何检查策略锁的页面）直接抛 `FormatException`，提示输入不是有效的 Base64 字符串。

### 根因

`ConfigPolicySignatureService.Verify()` 在读文档时**先**算公钥指纹，再按算法校验：

```
var fingerprint = ConfigSignature.Fingerprint(document.PublicKey);   // 总是在算法分派之前
```

`ConfigSignature.Fingerprint` 用 `Convert.FromBase64String` 解析，而安全密钥文档里的 `PublicKey` 是 WebAuthn 侧的 **base64url**（无填充 COSE 公钥，来自 `Fido2CredentialStore`）。base64url 合法的 `-` / `_` 与缺失的 `=` 都会让 `Convert.FromBase64String` 抛 `FormatException`——签发本身是成功的，崩在读取阶段。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom.Core/Services/Security/ConfigSignature.cs` | `Fingerprint` 改为经 `DecodeKeyMaterial`：先按标准 Base64 解析，失败再按 base64url 解析。两种签名模式写出的 `PublicKey` 都能算指纹 |
| `SecRandom/Services/Security/ConfigPolicySignatureService.cs` | 签发时把 `PublicKey` 统一写成**标准 Base64**（由凭据里的 base64url COSE 键转换），断言字段仍保持 base64url（那是 WebAuthn 线格式）；`Verify()` 对仍无法解析的公钥返回 `DocumentMalformed` 而不是抛异常 |
| `SecRandom.Core.Tests/ConfigSignatureWebAuthnTests.cs` | 新增：两种字母表算出的指纹相同；早期用 base64url 记录公钥的文档仍能通过 `VerifyWebAuthn` 并算出指纹 |

**兼容性**：已经用出问题的版本签发过的文档**不需要重新签发**——读取端现在接受两种字母表；新签发的文档改用标准 Base64，任何按 Base64 读取的实现都能直接解析。

### 验证

`ConfigSignatureWebAuthnTests` 8 条全部通过；全套 1976 条测试：1939 通过 / 11 跳过 / 26 失败（与改动前同一批既有问题），无新增失败。
---

## 74. 隐藏 secrandom:// 兼容协议开关（已启用的继续生效）

上游 `secrandom://` 的兼容注册是早期为了接住旧链接加的开关，配置项 `BasicSettingsConfig.LegacyUrlProtocol`，界面在「设置 · 通用 · 基本 · URL 协议」下面多出一行。现在把它从界面移除：一个 URL scheme 只有一个属主，这个开关本身就会和已安装的上游 SecRandom 抢注册，普通用户很难判断该不该开。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom/Views/SettingsPages/General/BasicSettingsPage.axaml` | 删除 `S_Behavior_LegacyUrlProtocol` 那一行（含开关） |
| `SecRandom/Views/SettingsPages/General/BasicSettingsPage.axaml.cs` | 删除该属性的变更分支、`ConfirmLegacyUrlProtocolAsync`（带 5 秒确认框的弹窗）、`SetLegacyUrlProtocol`、`ApplyUrlProtocolRegistration`；主 `UrlProtocol` 开关仍通过 `DesktopIntegrationService.TrySetUrlProtocol` 应用全部 scheme |
| `SecRandom/Services/Settings/SettingsSearchService.cs` | `ExcludedSettingIds["General.Basic"]` 排除 `S_Behavior_LegacyUrlProtocol`，否则搜索仍会列出这个已经没有控件的旧设置 |
| `SecRandom/Langs/SettingsPages/General/Basic/Resources*` | 文案保留未删：已发布的资源键不回收，避免与旧版本之间的键顺序/审校记录产生无意义 diff |

### 已启用的用户不受影响

`DesktopIntegrationService.ActiveProtocolSchemes` **没有改**：它仍然读 `Settings.LegacyUrlProtocol`，为真时同时注册 `verirandom://` 与 `secrandom://`。启动时 `EnsureConfiguredIntegrations()` 也照旧调用 `TrySetUrlProtocol(true)`，所以：

- 升级前已经开启兼容注册的用户，重启后 `secrandom://` 仍然由本程序接管，不需要任何操作；
- 升级前没开启的用户，界面上不再有打开的入口，行为保持默认（只注册 `verirandom://`）；
- 关闭主 `UrlProtocol` 开关时依旧两个 scheme 一起注销（与原来一致）。

### 验证

`SecRandom`、`SecRandom.Desktop` 编译通过；测试集与改动前同一批。界面回归点：基本设置页不再出现「接受 secrandom:// 链接」一行，且设置搜索里搜不到它。
---

## 75. 悬浮窗新增「拖拽手柄」（默认开启）

**问题**：悬浮窗原来整窗可拖：按下后只要移动超过 4px 就进入窗口拖动，并把事件标记为已处理。教师点按钮时手常常会歪一下，这一步就被判成拖动，按钮的点击被吞掉——表现为「点了没反应」。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom.Core/Models/SubConfigs/FloatingWindowSettingsConfig.cs` | 新增 `DragHandleEnabled`，**默认 `true`**：旧配置文件没有这个键时反序列化即为开启 |
| `SecRandom/Views/FloatingWindow.axaml` | `ExpandedContent` 顶部新增 `Border#DragHandle`（40×10 圆角条，默认隐藏，由设置决定） |
| `SecRandom/Views/FloatingWindow.axaml.cs` | `ApplyWindowSettings` 里按 `Draggable && DragHandleEnabled` 控制手柄可见性；`OnPointerPressed` 在停靠小球分支之后增加判定：手柄模式下**只有手柄**能开始窗口拖动，其它区域（按钮）直接返回，不再进入拖动状态机，`IsDragHandleChild` 与 `IsDockButtonChild` 同型 |
| `SecRandom/Views/SettingsPages/Personalized/FloatingWindowSettingsPage.axaml` | 交互分组新增「拖拽手柄」开关（`S_Interaction_DragHandle`），「可拖动」关闭时该开关置灰 |
| `SecRandom/Langs/SettingsPages/FloatingWindow/Resources*` + Designer | `S_Interaction_DragHandle` / `_D`（三语） |
| `SecRandom.Core/Services/ControlNode/ControlSettingsLabels.cs` | `drag_handle_enabled` 标签，集控设置目录因此仍有描述 |
| `SecRandom.Core.Tests/FloatingWindowSettingsConfigTests.cs` | 旧配置（无该键）默认开启；开关可 JSON 往返 |

**行为**：开启时手柄以外的区域严格按「按下+弹起=点击」处理，手抖不再触发拖动；关掉开关回到原来的整窗可拖（含 4px 阈值），供已经习惯旧操作的用户使用。停靠小球仍是停靠态的拖动/展开入口，不受影响。

### 验证

`FloatingWindowSettingsConfigTests` 7 条通过；`SecRandom`、`SecRandom.Desktop` 编译通过；全套测试与改动前同一批失败。界面回归点：手柄出现在悬浮窗顶部、能拖动窗口，点按钮手抖也不会被吞；关闭「拖拽手柄」后恢复整窗拖动。
---

## 76. 交互冻结的第二次修复：z 序断言不再取消指针捕获

**症状（第二次报告）**：上一轮修复后冻结依旧存在。冻结时双击悬浮窗按钮**有时会在没有按下动画的情况下直接触发功能**；主窗口冻结时双击无任何反应，且无法拖动标题栏。此前没有在中间的构建上验证过，所以无法判断是不是那次修复引入的。

### 判定

三条症状指向同一个机制——**系统级鼠标捕获卡在悬浮窗上**：

- 捕获在该窗口上时，所有鼠标消息都送到它，主窗口（包括原生标题栏拖动）一个都收不到 → 主窗口"双击无交互、拖不动标题栏"；
- 悬浮窗自己收到的是"已经按下/刚松开"混合状态的输入，第一次点击被用来退出这个坏状态，第二次才落到按钮上 → "双击有时能触发，但没有按下动画"；
- 失活（Alt+Tab、点别的程序）时 Windows 会释放捕获 → "失焦再回焦就恢复"。

触发点在 `ReassertNativeTopmost` → `WindowsWindowFeatureService.TrySetTopmost`：它用 `SetWindowPos(HWND_TOPMOST, …, SWP_FRAMECHANGED)` 补置顶，而悬浮窗**每次按下**都会调用它（上一轮只是把同步调用挪到 Background，仍然发生在按下与松开之间）。`SWP_FRAMECHANGED` 会让窗口重算非客户区，并在鼠标仍按着时改变捕获归属；Avalonia 与 Windows 对"谁还持有捕获"的认知因此分叉，捕获就留在了悬浮窗上。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom.Platforms.Windows/WindowsWindowFeatureService.cs` | `TrySetTopmost` 去掉 `SwpFrameChanged`：单纯改 z 序不需要重算非客户区。样式刷新仍保留 `FRAMECHANGED`（`TrySetExtendedStyle` 里，与 `SWP_NOZORDER` 一起），置顶补偿也走不带 `FRAMECHANGED` 的那次调用 |
| `SecRandom/Views/FloatingWindow.axaml.cs` | 按下时**不再**做任何置顶断言；改为在 `OnPointerReleased` 里投递一次（手势结束后），既保留"点完抬到最上层"，又不碰手势期间的捕获 |
| 同上 | `PointerCaptureLost` 里显式 `e.Pointer.Capture(null)` 再复位手势状态：即使 Avalonia 与系统再次分叉，也主动把捕获清掉 |
| 同上 | `OnPointerMoved` 增加自愈：拖动状态还在、但指针已经不再按住时，立即释放捕获并复位；哪怕松手事件再次丢失，下一次移动就能恢复，不必重启或切窗口 |

### 验证

`SecRandom`、`SecRandom.Desktop` 编译通过；测试集与改动前同一批失败。此问题只能在真机复现，请重点回归：频繁点悬浮窗按钮（含斜向点按）、缩边展开后立刻点击、以及冻结发生时主窗口标题栏是否能正常拖动。

---

## 77. 本分支的界面外观层（降低与上游的混淆度）

**背景**：本分支是 `SECTL/SecRandom` 的 GPLv3 分支，产品名与图标已经不同，但界面长期与上游一致。除「整体外观混淆」的风险外，仓库里还留着三张上游自有的宣传横幅：`SecRandom/Assets/Banners/secrandom-banner-{cn,en,ja}.png` 与 upstream **逐字节相同**，运行时没有任何引用（关于页只找 `verirandom-banner-*`），却会随 `Assets/**` 一起打进安装包和便携包。这一节把所有刻意做出的外观差异集中收口，并删掉那三张图。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom/Assets/Banners/secrandom-banner-*.png` | **删除**。不在任何界面引用，删除不影响关于页（`AboutSettingsPage` 只按语言探测 `verirandom-banner-*`） |
| `SecRandom.Core/GlobalConstants.cs` | `DefaultThemeColor` `#0078D4` → **`#00897B`**（品牌青）。它同时是 `AppearanceSettingsConfig.ThemeColor` 与 `DrawSettingsConfigBase.AnimationFixedColor` 的默认值，所以强调色与抽取动画的固定色一起变 |
| `SecRandom.Core/Models/SubConfigs/Personalized/AppearanceSettingsConfig.cs` | `ThemeColorMode` 默认 `System` → **`Custom`**。跟随系统时新装用户看到的仍是 Windows 蓝，等于没有差异；旧配置文件里已持久化的 `system` 值不受影响，用户可在「设置 · 个性化 · 外观」切回 |
| `SecRandom.Core/Models/SubConfigs/Picking/DrawSettingsConfigBase.cs` | `DisplayStyle` 默认 `Default` → **`Card`**（结果卡片）。抽取页是截图里出现最多的区域，默认形态不同对整体观感的贡献最大；旧配置仍按已保存的值渲染 |
| `SecRandom/App.axaml`（`Application.Resources`） | 覆写 Fluent 形状键：`ControlCornerRadius` = 8、`OverlayCornerRadius` = 12。放在 `Application.Resources` 而不是样式里，是因为资源查找先看应用资源、再看样式资源，主题按变体合并的字典不会盖掉这里的值 |
| `SecRandom.Core/StylesBase.axaml` | `PageContainerWidth` 960 → **1024**；末尾新增一条 `StyleInclude Source="/Styles/ForkIdentity.axaml"`（必须是最后一条 include，覆盖才压得过 `SampleAppNav.axaml`） |
| `SecRandom.Core/Styles/ForkIdentity.axaml`（新增） | 全部差异样式集中在这里：`Border.fork-accent-strip`（3px、`IsHitTestVisible=False`、`AccentFillColorDefaultBrush`）、`SampleAppNav` 侧栏 `OpenPaneLength` 72 → 80、presenter 宽 80 / 最小高 64、图标 `IconBox` 高 28 → 30、选中项 `Border#SelectionIndicator` 由默认隐藏改为常显（`Opacity=1`） |
| `SecRandom/Views/MainView.axaml` / `SecRandom/Views/SettingsView.axaml` | 各在最外层末尾放一个 `<Border Classes="fork-accent-strip" />`。主窗口放在 `Panel` 最后一个子元素（`OverlayHost` 之后），设置窗口放在根 `Grid` 的 `Grid.Row="0"` |

### 约束

- **所有外观差异必须留在 `ForkIdentity.axaml` 与上表的默认值里**：上游同步时的冲突面就是那一行 `StyleInclude` 加几个常量，不要把这些样式散回各页面。
- `fork-accent-strip` 必须保持 `IsHitTestVisible="False"`：它画在标题栏之上，一旦参与命中测试就会压住 `ElementRole=TitleBar` 区域的拖动，和 §76 的冻结属于同一类故障。
- 颜色一律用 `DynamicResource` 跟随当前强调色，不写死品牌色：用户在外观设置里改强调色后，装饰条与选中指示条要一起变。
- 刻意**没有**改字体，也没有改侧栏形态：字体替换涉及再分发许可，侧栏改成 `PaneDisplayMode="Top"` 会把 `FooterMenuItemsSource` 里的「设置」折进溢出菜单（FluentAvalonia 的顶部模式），把一个高频入口藏起来不划算。若以后仍要顶部导航，需要先把设置项提升为顶部项并重做 `SampleAppNav` 的水平项模板。

### 验证

`SecRandom`、`SecRandom.Desktop` 编译通过（XAML 在编译期完成类型检查，`CornerRadius` 资源写法与选择器语法若有误会直接失败）。视觉效果只能真机确认：主窗口/设置窗口顶部有 3px 品牌色，侧栏更宽且选中项左侧有指示条，按钮与输入框圆角更明显，页面内容区更宽，点名结果默认是卡片；旧配置升级后强调色与结果样式保持原样。

---

## 78. 主窗口改为顶部导航；设置页顺序按日常教学重排

**背景**：§77 的界面差异化刻意没有动导航形态（顶部模式会把页脚项折进溢出菜单，设置入口会被藏起来）。维护者确认「还是要顶部」，于是把设置项提升为顶部项后启用 `PaneDisplayMode="Top"`，并顺带把设置页顺序按「上课最常用的在前」重排。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom/Views/MainView.axaml` | `FANavigationView.PaneDisplayMode` `Left` → **`Top`**；删掉 `IsPaneOpen="True"`（顶部模式没有可开合的侧栏） |
| `SecRandom/Views/MainView.axaml.cs` | `BuildNavigationMenuItems()` 改用 `useTopNav`（桌面 / 浏览器 / `UseDesktopUI` 且非简洁模式）：主页面按 `PageLocation` 排序（`Top` 组在前、`Bottom` 组在后，组内保持注册顺序）后**全部**进 `MenuItemsSource`，设置项追加到同一行末尾；`NavigationViewFooterItems` 在顶部模式下保持为空。`PaneDisplayMode` 设为 `Top`、`IsPaneOpen=false`、隐藏标题栏折叠按钮；简洁模式仍是 `LeftMinimal` |
| `SecRandom.Core/Styles/ForkIdentity.axaml` | 原来的 `SampleAppNav`（左侧图标栏 72→80）覆盖换成 `ForkTopNav`：`FANavigationView` 关闭折叠按钮，`FANavigationViewItem` 给 `MinHeight=44` 与 `Padding=10 0`。**不重写** `FANavigationViewItemPresenter` 模板 |
| `SecRandom/App.axaml.cs`（`BuildHost` 设置页注册） | 顺序改为：首页 → **抽取设置** → **名单管理** → **历史记录** →（分隔）**通用** → **个性化** → **通知** →（分隔）插件 → 底部（公告 / 更新 / 关于）。分组 id、页面 id、`[PageInfo]` 全部不变，只改注册顺序与分隔符位置 |

### 为什么这样做

- **顶部模式没有页脚分区**：`FooterMenuItemsSource` 里的项会被折进右侧溢出菜单。设置入口是 `SelectsOnInvoked = false` 的高频入口，因此必须作为普通顶部项追加在 `MenuItemsSource` 末尾。这也顺带绕开了 AGENTS 里记录过的 FluentAvalonia 页脚集合变更崩溃路径（顶部模式下页脚集合始终为空）。
- **不覆盖顶部项模板**：顶部模式的横向排版与「窗口变窄时收进溢出」由 FluentAvalonia 自己的主题负责，重写 `FANavigationViewItemPresenter` 会连带丢掉溢出处理。只调高度与内边距。
- **`PageLocation` 的语义变了**：它现在只决定顶部栏里的先后顺序，不再表示"钉在侧栏底部"。注册顺序仍是「点名 → 抽奖 → 远程抽取 → 历史 → 随机数」，所以 `TabletControlHostTests` 钉住的「远程抽取紧跟抽奖」仍然成立。
- **设置顺序即注册顺序**：`PagesRegistryService.SettingsItems` 的注册顺序直接决定设置窗口侧栏与移动端目录的顺序，因此重排只动 `App.axaml.cs` 的注册块，不新增排序字段。

### 验证

`SecRandom`、`SecRandom.Desktop` 编译通过；测试集与改动前同一批失败（26 条既有）。需要真机确认：顶部栏能横向排下各入口、窗口变窄时溢出菜单可用且设置入口不被折进去、点击设置只弹设置窗口而不改主页面高亮、简洁模式仍是无导航的单页形态、设置窗口的顺序与文案对得上。

---

## 79. 顶部导航后的三处回归修复

**症状（维护者报告）**：
1. 主界面顶部有一条蓝色间隙；
2. 刚启动时开启「左右两侧同时显示」的浮窗左右高度不一致；
3. 配置摘要徽标离主界面导航栏几乎没有上边距（更新后首次启动时发现）。

### 判定与改动

| 症状 | 原因 | 改动 |
|---|---|---|
| 顶部蓝色间隙 | §77 加的 3px `Border.fork-accent-strip` 压在窗口最顶端。标题栏背景是透明的，这条线与标题栏之间没有任何承接，读起来就是一条彩色缝隙（用系统强调色时正好是蓝色） | 删除 `MainView` / `SettingsView` 里的 `Border` 与 `ForkIdentity.axaml` 中的 `Border.fork-accent-strip` 样式；§77 里"必须保留"的约束同步删除 |
| 启动时两侧浮窗高度不一致 | `FloatingWindow` 是 `SizeToContent`，`OnLoaded` 还会先把 `Width` 设成 20 触发一次布局。启动阶段 `Bounds` 里是旧尺寸（甚至 1px），`RestorePinnedStartupPosition` / `ApplyUnifiedAnchor` 按这个尺寸算锚点与落点；等真正尺寸落定后没有任何路径重新对齐，于是两窗停在不同高度 | `FloatingWindow` 新增 `AlignAfterSizeSettled()` 并由 `OnSizeChanged` 调用：主窗按**当前**尺寸重算 `_dockAnchorCenterY` 再发布给副窗，副窗则请主窗按自己现在的尺寸重放一次（`App.AlignFloatingWindowAnchors`，改为 `internal`）。`ApplyUnifiedAnchor` 在 `!IsLoaded` 或 `Bounds` 仍是 1px 时直接返回，不再把"半个旧尺寸"写进两侧；`AlignFloatingWindowAnchors` 同样跳过未完成布局的主窗；副窗 `OnOpened` 在布局结束后请求一次对齐；`RestoreFromDock` 在过渡结束后补一次对齐（过渡期间的尺寸变化会被 guard 跳过） |
| 摘要徽标贴住导航栏 | 徽标原先 `Margin="12"`，而点名页标题行是隐藏的，页面内容直接从顶部导航栏下面开始，12px 在新形态下不足 | `RollCallPage.axaml` 徽标改为 `Margin="16 24 16 16"` |

### 约束

- 两侧对齐**只由主窗发布锚点**（`_isSecondary` 分支不发布），否则两扇窗会互相追着跑；副窗只负责按自己的当前尺寸重新落位。
- 对齐必须跳过三种时刻：未完成首次布局（`Bounds` 没有真实尺寸）、停靠态（锚点由停靠逻辑维护）、展开/收起过渡（尺寸在一帧内连续变化）。`RestoreFromDock` 结束后补的那一次就是为过渡期间被跳过的尺寸变化收尾。
- 不要再用"窗口最顶端的一条线与留白"做识别元素：标题栏是透明的，任何贴顶装饰都会被读成缝隙。识别度由顶部导航、`DefaultThemeColor`、圆角与内容宽度承担。

### 验证

`SecRandom`、`SecRandom.Desktop` 编译通过；测试集与改动前同一批失败（26 条既有）。真机回归点：顶部不再有彩色细线；冷启动（两侧同时显示 + 两侧高度统一）后两窗同高，展开/收起任一侧后仍同高；开启摘要徽标时它与导航栏之间有可见间距。

---

## 80. 更新通道改走本分支自建文件代理并重新启用

**背景**：更新长期关闭（`UpdatesEnabled = false`），原因只有一个——发现地址仍指向上游 `SECTL/SecRandom` 的 `metadata.yaml` 与 `SecRandom-update-manifest.json`，本分支不能消费上游产物。现在本分支有了自建文件代理 `https://vr-ghproxy.yeyixiao.net`（只代理 `github.com/WinFunan/VeriRandom` 的 raw / releases / archive，GET/HEAD + Range，不代理网页、API 与其它仓库），因此把更新与插件市场的取数路径整体换掉并启用。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom.Core/GlobalConstants.cs` | 新增 `GitHubFileProxyBaseUrl = "https://vr-ghproxy.yeyixiao.net"`；`UpdatesEnabled` `false` → **`true`** |
| `SecRandom/Services/Updates/UpdateCenterService.cs` | `Product` `SecRandom` → **`VeriRandom`**；`Repository` `SECTL/SecRandom` → **`WinFunan/VeriRandom`**；清单与签名 `VeriRandom-update-manifest.json` / `.sig`；元数据 `https://raw.githubusercontent.com/WinFunan/VeriRandom/master/metadata.yaml`；代理侧元数据 `/WinFunan/VeriRandom/raw/master/metadata.yaml`、产物 `/WinFunan/VeriRandom/releases/download/<tag>/<asset>`；便携包标记文件名改读 **`VeriRandom.package.json`** |
| `SecRandom/Services/Mobile/MobileUpdateService.cs` | 代理侧元数据与产物改路径式；`GetSources()` 不再查询 `SectlTrafficPolicy`；清单 `product` 校验改成 `VeriRandom` |
| `SecRandom/Services/Plugins/PluginMarketService.cs` | 删掉 `ghproxy.sectl.cn` 前缀与"联网总开关开则直连"的分支，改为**直连 GitHub**（索引在 `SECTL/SecRandom-PluginIndex`、插件包在各自仓库，代理不覆盖） |
| `metadata.yaml` | 删掉 `sources.sectl`；`sources.github_mirror` 的 `prefix` 改为自建代理、显示名改为「VeriRandom 文件代理」 |
| `scripts/ReleaseManifest/Update-ReleaseManifest.ps1` | 清单 `product` 断言 `SecRandom` → `VeriRandom`（iOS 回填工作流在本分支是关闭的，但脚本必须接受本分支自己的清单） |

### 约束

- **代理是路径式、且只服务本仓库**：`/<owner>/<repo>/raw/<ref>/<path>`、`/<owner>/<repo>/releases/download/<tag>/<asset>`、`/archive/<ref>.zip`。它不像旧的 ghproxy 那样"前缀 + 完整 URL"，不要再拼前缀；其它仓库、GitHub API 与网页一律不走它。
- **更新与插件市场不属于 SECTL 通道**：自建代理是维护者自己的域名，插件市场是 `github.com`，都与 SECTL 无关，因此两者**不得**再查询 `SectlTrafficPolicy`。联网总开关继续只约束 SecRandom/SECTL 的在线功能。
- **`product` 字段是承重的**：`metadata.yaml`、签名清单、便携包标记三处都必须是 `VeriRandom`，且 `UpdateCenterService.Product` 必须与它们一致；任一改回 `SecRandom` 都会让元数据校验或便携部署直接失败。
- 便携包标记文件名由 CI 写成 `VeriRandom.package.json`，客户端原先读的是 `SecRandom.package.json`，因此便携更新根本认不到版本标记——这次一并修正。

### 验证

`SecRandom`、`SecRandom.Desktop` 编译通过；测试集与改动前同一批失败（26 条既有）。真机验证需要一次真实发布：`metadata.yaml` 当前 `release: v3.1.6` 必须对应一个确实带 `VeriRandom-update-manifest.json` / `.sig` 的 Release，否则检查更新的结果是「发布清单缺失」——那是数据问题，不是代码问题。建议按顺序确认：代理上 `raw/master/metadata.yaml` 可取 → 清单与签名可取且验签通过 → 产物长度/SHA-512 校验通过 → 便携包内的 `VeriRandom.package.json` 与当前 RID/运行时一致。

---

## 81. 暂时隐藏 SECTL 隐私政策与跨境传输须知

**背景**：维护者要求隐藏 SECTL 在线服务隐私政策，并暂时隐藏跨境数据传输文本，同时**保留那个首次引导页面**（普通模式抽取证明上传的选择还在那一步）。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom.Core/GlobalConstants.cs` | 新增 `ShowSectlServicesPolicy = false`、`ShowCrossBorderTransferNotice = false` |
| `SecRandom/Views/FirstRunOobeWindow.axaml` | 法律页的 SECTL 披露（条款 / 免责声明 / `SecRandomPrivacyPolicy` 全文与确认框）整块套进 `StackPanel IsVisible="{x:Static core:GlobalConstants.ShowSectlServicesPolicy}"`；跨境页的标题 / 正文 / 提示 / 确认框套进 `ShowCrossBorderTransferNotice`。页面与轮播步数不变（`StepCount` 仍为 9，`OobeLayoutTests` 的子项数不变） |
| `SecRandom/Views/SettingsPages/General/PrivacySettingsPage.axaml` | 同一个开关隐藏跨境卡片（分组标题 + 设置卡） |

### 隐藏不等于同意

- **不写入任何确认值**：隐藏期间 `AcceptedSecRandomServicesVersion` / `AcceptedCrossBorderTransferVersion` 保持原值（新装为 0），`SectlTrafficPolicy.IsEgressAllowed` 仍然要求两者，`SectlEgressSwitch` 仍然拦着所有 SECTL 通道，所以没有任何功能会因为"看不见的条款"而被悄悄放开。
- **真正的签署点没有删除**：`SecRandomServicesConsent.AppendDisclosure`/`EnsureAsync`（在线服务条款）与 `EnsureTransferAcceptedAsync`（跨境须知）仍会在用户实际使用在线功能、且出网开关放行时弹出各自的一次性确认。恢复显示只需要把这两个常量改回 `true`。
- **跨境的 OOBE 页面保留**：该步仍然要求用户主动选择抽取证明上传（`AttestationUpload != Unset`）；由于两项确认被隐藏，`IsSectlEgressConsented` 为假，「开启上传」的单选保持禁用——这与本版本固定禁用 SECTL 联网一致。
- 隐私设置页的联网总开关（`S_SectlEgress`）仍在最上方，不受这两个开关影响。

### 验证

`SecRandom`、`SecRandom.Desktop` 编译通过（`x:Static` 绑定常量在 XAML 编译期校验）。真机回归点：全新安装的法律页只剩验证提示、本分支隐私政策、时间戳说明与 GPLv3；跨境的下一步只剩抽取证明上传选择且「开启」不可点；隐私设置页看不到跨境卡片；把任一常量改回 `true` 后对应文本与确认框立即恢复。

---

## 82. 发布清单重新纳入 CI，并换上本分支自己的更新签名密钥

**背景**：§80 启用了更新通道（客户端会去读每个 Release 的 `VeriRandom-update-manifest.json`），但 `.github/workflows/build_publish.yml` 里生成清单的那一步仍带着 `if: ${{ false }}`（关闭更新时期留下的），发布出来的 Release 不会有清单，所有客户端的「检查更新」都会以「发布清单缺失」失败。另一个更隐蔽的问题：仓库内嵌的 `SecRandom/Assets/Updates/release-public-key.txt` 与上游**逐字节相同**，本分支没有对应的私钥，无法签出任何客户端愿意接受的清单。

### 改动

| 位置 | 改动 |
|---|---|
| `.github/workflows/build_publish.yml` | 删掉 `Generate signed update manifest` 上的 `if: ${{ false }}`：该步骤现在是必跑项。它本来就要求 `UPDATE_MANIFEST_PRIVATE_KEY_PEM_BASE64` 存在，并会用 openssl 从私钥导出公钥、与内嵌公钥逐字比对，因此缺 secret 或密钥不配对时会直接抛错、不会发出一个没有清单的 Release |
| `SecRandom/Assets/Updates/release-public-key.txt` | 上游公钥 `aSGvutqx…NBI=` → 本分支自己的公钥 `oMQZKliD0…r4Q=`（原始密钥的 SHA-256 指纹 `09178bb5…b0f1`） |
| GitHub Actions Secrets | 需要 `UPDATE_MANIFEST_PRIVATE_KEY_PEM_BASE64`（Base64 编码的 Ed25519 PEM 私钥），由 `scripts/ReleaseManifest/New-UpdateSigningKey.ps1` 或等价的 `openssl genpkey -algorithm ED25519` 生成；私钥只放 Secrets，绝不入库 |

### 约束

- **清单与密钥必须成对轮换**：改内嵌公钥就必须同步更新 secret，反之亦然，否则发布会停在那一步。密钥只影响**改完之后编译**的客户端（客户端信任的是自己内嵌的公钥），本次之前没有任何发布版本会检查更新，因此这次换钥没有兼容负担。
- **发布路径不变**：`validate_release` 先校验 `metadata.yaml` 的频道标签与 `release_tag` 完全相等；`publish` 只在手动触发、`publish_release` 为真、三个构建 job 都成功时运行；`release-action` 的产物列表已经包含清单与签名两个文件，并把 Release 先建成草稿。
- **不要再把它关掉**：临时关闭更新时正确做法是把 `GlobalConstants.UpdatesEnabled` 置回 `false`（客户端不再读清单），而不是让发布流程产出缺清单的 Release。
- 更新签名密钥与插件市场密钥是两套独立密钥，互不影响；`release-public-key.txt` 与 `plugin-market-public-key.txt` 都从 `OverlayAssetLoader` 的物理覆盖中排除，只能随构建内嵌。

### 验证

本地用生成的私钥复算公钥，与仓库内嵌值逐字一致。真机/CI 验证需要一次发布：确认 Release 里出现清单与签名、客户端能通过元数据→清单→产物三段校验，并确认缺少 secret 时 job 会在签名步骤失败而不是产出草稿。

---

## 83. 两侧浮窗顶部严格对齐；启动时不再覆盖已保存的纵向锚点

**症状**：启用「左右两侧同时显示」并开启「两侧高度统一」时，两扇浮窗的顶部总差几个像素，看起来一高一低。

**原因**：对齐只同步了**中心点**，两扇窗再各自用自己的 `Bounds.Height` 反推 `Position.Y`。两窗内容相同，但 DPI 取整、`SizeToContent` 的亚像素测量会让最终高度差 1–2 像素，除以 2 再取整后，顶部就差了 3–4 个像素。中心对齐在高度完全相同时才等价于顶部对齐。

**改动**：

| 位置 | 改动 |
|---|---|
| `SecRandom/Views/FloatingWindow.axaml.cs` | `ApplyUnifiedAnchor(int anchorCenterY, int? referenceHeight = null)`：落点改用 `referenceHeight`（发布锚点那一侧的真实高度）计算，两扇窗因此得到同一个 `Y`；`PositionExpandedWindowAtDockAnchor` 增加 `heightOverride`，锚点夹取与落点都用同一个参考高度 |
| `SecRandom/App.axaml.cs` | `AlignFloatingWindowAnchors()` 与 `SyncFloatingWindowAnchor()` 都把发布方的像素高度传过去：主窗启动对齐、拖动实时跟随、副窗 `Opened` 后的重放、展开结束后的补对齐全部走同一条规则 |
| 同上 | `ApplyFloatingWindowLayout()` 把主窗 `AnchorCenterY` 写入 `SecondaryAnchorCenterY` 之前，要求主窗 `IsLoaded` 且 `Bounds.Height > 1`。主窗尚未恢复位置时它的锚点只是构造期默认值，写进去会冲掉上次保存的锚点，表现为"下次启动两扇窗都跑到屏幕顶部" |

**持久化现状（检查结果）**：两侧同时显示时，纵向位置只保存一份 `FloatingWindowSettings.SecondaryAnchorCenterY`；主窗还会保存自己的 `FloatPosition`（横向由"哪一侧"决定，纵向在统一模式下不参与恢复），副窗从不写 `FloatPosition`，所以两扇窗不会争同一个坐标。启动时两扇窗都从 `SecondaryAnchorCenterY` 恢复，任一侧拖动结束后都会写回同一个值——这部分没有发现问题，之前的隐患只在"布局完成前被默认值覆盖"，现已加守卫。

**验证**：`SecRandom`、`SecRandom.Desktop` 编译通过；测试集与改动前同一批失败（26 条既有）。真机回归：冷启动、拖动任一侧、收起/展开任一侧之后，两扇窗顶部应逐像素对齐；重启后高度不应回到屏幕顶部。

---

## 84. 同步上游 v3.2.0（合并登记：保留项、移除项与新增项）

**范围**：把上游 `SECTL/SecRandom` 的 v3.2.0（39 个提交，合并基点 `2024f3a9`，上游 HEAD `7e8bc4c6`）并入本分支。合并前本分支 HEAD 为 `e7015237`，合并分支为 `sync/upstream-3.2.0-wip`。本节记录这次同步里**所有与上游不同的取舍**，下一次同步时逐条确认它们仍然存在。

### 一、保留的分支能力（上游删除或改写了，本分支不跟随删除）

| 能力 | 保留方式 |
|---|---|
| Up + Own 双链证明、`*.gateevidence.json`、`ProofIntegrityVerifier`、链头/保留下限/删除登记 | 上游 3.2.0 删除了整条本地链与时间戳开关；本分支从 `master` 恢复全部相关文件，`WitnessContracts` 补回 `WitnessChainAnchor` / `WitnessAttestationResponse.Chain` |
| RFC 3161 时间戳开关（`VerificationSettingsConfig.TimestampAuthorityEnabled`） | 保留设置页与 `TimestampAuthorityClient.IsEnabled`，不跟随上游“始终启用” |
| 设置文件完整性（`SettingsIntegrityService` / `SettingsIntegrityRecoveryService`） | 保留；随云备份移除，自动恢复来源收窄为**本地备份 only**（`SettingsIntegrityRecoveryResult`/状态枚举去掉云端分支，测试改写为 4 条本地用例）。`SecurityCredentialStore` 已补回 `SettingsIntegrityRecord` 与 `SecurityCredentialMetadata.SettingsIntegrity`，`App` 的启动闸门、`BuildHost` 注册保持原样 |
| 可配置控制面地址（`IControlPlaneEndpointStore`、`ControlPlaneEndpointPolicy`） | 上游改为固定 `sectl.cn`；本分支保留地址存储、设置卡片与 `services.general.control` 的地址组 |
| 随机数页（`main.rawRandom`）、课件标记（SlideTrigger）、幕后附加设置（`BehindSceneAttachedSettings`） | 保持注册与页面；后台内部规则加权目前仍是**回归状态**（见“已知回归”） |
| 历史记录组 | 保留全部 Core 文件与页面；`General.HistoryGroups` 与 `MainConfigModel.EffectiveHistoryGroups` 从 `master` 恢复（合并时整段丢失），默认开启 |
| 悬浮窗自定义文字（`EnableFloatingWindowText` / `FloatingWindowText` / `FloatingWindowTextFontSize`） | `FloatingWindowSettingsConfig` 从 `master` 恢复这三个字段 |
| 全屏通知背景模糊（`BackgroundBlurRadius`） | 上游删除了该字段；本分支在 `FullscreenNotificationSettings` 中补回字段、`EffectiveBackgroundBlurRadius` 与 `NormalizeBackground()` 的夹取，设置页仍显示该行 |
| 证明文件名去标识化 | `DrawProofExportService.CreateFileName(DrawProof)` 保持“时间 + 证明号”，不采用上游把名单名/筛选值/算法名写进文件名的做法；同时保留 `CreateFileName(proof, context)` 重载供上游调用点使用 |
| 远程抽取宿主矩阵（桌面/平板侧栏、手机底部第 5 档、平板 = 集控节点、真闸门/解锁闸门互斥） | `AppHostShape`、`MobileRemoteDrawViewModel`（11 参构造）、`DeviceRow.cs`、`RemoteDrawPage`、`MobileRemoteDrawPage` 全部恢复为分支版本；上游把它们改成了 4 参 VM + `IMobileSettingsNavigator` 注入的视图，直接采用会丢功能 |
| 设置页/对话框的分支版式 | 恢复 `Notification/*` 页面（透明滑块、监视器 `SelectedItem` TwoWay、展开器只在启用时展开、默认页 9 行无折叠控件）、`SecuritySetupWindows.cs`（USB 绑定对话框按标签页 + 单选行 + `!device.IsBound`）、`ControlSettingsPage`（接入卡无展开器、双因子各自上限）、`AboutSettingsPage`（机器信息与引擎版本）、`QuickDrawPage` 的既有结果行模板 |

### 二、跟随上游移除的

| 位置 | 处理 |
|---|---|
| 账号云备份（`CloudBackupService`、`CloudAutomaticBackupService`、`SectlCloudStorageClient`、云备份设置页签、云备份测试） | 全部删除，`App.BuildHost()` 不再注册；`DataArchiveService` 只保留本地 v3 导入导出 |
| 设置完整性“云端恢复来源” | 随云备份一并移除，恢复来源只剩 `data/backup` 本地快照 |
| `ProfileService` 首启自动创建 `default` 名单 | 跟随上游：首启没有活动名单，由 OOBE 或列表管理显式创建。所有依赖“默认名单”的分支测试改为通过 `SecRandom.Core.Tests/TestProfiles.cs` 显式建表 |

### 三、采用的上游新能力

| 能力 | 接入点 |
|---|---|
| 数据根解析与迁移（`DesktopDataRootResolver`、`DataRootAnchorStore`、`DataRootMigrationEngine`、`DataRootMigrationWindow`、`--data-root` / `--data-root-migration`） | `SecRandom.Desktop/Program.cs` 解析启动参数并写 `DataRootLaunchState`；`App.Initialize()` 在迁移模式下**不**准备数据根、不读设置，`OnFrameworkInitializationCompleted()` 先创建 `DataRootMigrationWindow` 并在 Host 之前返回。`StorageSettingsPage` 的迁移按钮因此真正可用 |
| 名单数据库 `ProfileRosterDatabase`（名单/奖池集中存储、旧 JSON 一次性迁移） | `ProfileService` 采用上游实现；`ResolveProfileName` 只在名单库中挑选，不再凭空造 `default` |
| 编排抽取（`OrchestrationVerification`、`DrawEngine.Orchestration`、编排设置页） | `VerificationDrawCoordinator.DrawOrchestratedStudentsAsync` 按上游语义实现（顺序冻结、名单摘要、历史图；正式公证模式直接拒绝） |
| 快速抽取抑制、集成通道独占、计时器独占、证明播放的窗口钩子 | `App` 补 `NotifyQuickPickStarted/Finished`、`NotifyQuickPickVisibilityIntentChanged`、`Acquire/ReleaseIntegrationLinkage`、`Enter/ActivateProofPlayback`、`NotifyTimerSurfaceEntered/Exited`、`FloatingWindowForNotice`、`Is*Visible`、`IsOobeActive` |
| 悬浮窗快速抽取（`FloatingWindow.QuickPick.cs`）与停靠协作 | 补齐 `IsQuickPickActive`、`IsOnLeftSide`、`RequestAutoDock`、`CompleteWindowDrag` 与两个拖动状态字段 |
| 通知渠道版式与浮窗通知页（`NotificationFloatingWindowSettingsPage`） | 保留上游新页面与其服务方法（`ShowBuiltInTestNotification`、`ShowTestNotificationAsync`、`QueueLottery(..., formattedResults)`）；`NotificationService` 采用上游实现，分支的两条投递顺序规则（渠道开关先于内置窗口、主窗回退后不再投递）已包含在其中 |
| 信标来源选择（`ExternalEntropySourceClient`、drand/random.org） | 采用上游依赖；`PluginDrawServiceTests` 的测试容器补注册该客户端（信标在测试里从不开启） |
| 抽奖参数扩展 | `LotteryDrawRequest.DrawGroups`、`LotteryDrawService.GetEligibleGroups`、`Reset(..., drawGroups)`、`ResetNumbers(..., behavior)` |
| 集控 `roster.list` 命令（`ControlRosterListHandler`） | 合并时该处理程序实现了但未在 `BuildHost()` 注册，桌面首次启动即因 `ControlCommandDispatcher` 解析失败崩溃；已补注册，并新增 `ControlDispatcherRegistrationTests` 钉住 dispatcher 的每个构造依赖都必须在 `BuildHost()` 里有注册 |
| `App.Restart(IEnumerable<string>?)` | 供数据根迁移带参重启；桌面托盘与设置页的无参调用保持不变 |

### 四、本地化与资源

- 合并后的 `.resx` 以本分支为底（上游条目按语言并入，不覆盖本分支文案）。
- 合并把部分 `.resx` 写成了非法 XML（冲突块切断 `<data>`），已整份重建；合并期先用 `Resources.Extra.cs` 分部类兜住缺失的访问器，收尾时已把 26 个目录的缺失属性**按各目录自己的写法**（`ResourceManager.GetString("K", resourceCulture)` 块体 / `Get(nameof(K))` / `Text(nameof(K))`）直接补进对应 `Resources.Designer.cs`，并删除全部 `Resources.Extra.cs`。新增属性按文件命名空间形态（file-scoped 与块命名空间）插入到类体末尾，`SettingsPages/Debug` 仍不参与（`DebugStrings` 非 partial）。
- 本分支新增的三语文案（如 `RD_*`、`M_JsonAi*`）目前只存在于补丁类中，`LocalizationHygieneTests` 因此仍报“designer 缺属性”，属于下一次收口的待办。

### 五、已知回归（未解决，必须在合并后跟踪）

- **幕后附加设置的内部规则不再影响权重**：上游 3.2.0 删除了内部规则加权，界面仍在但抽取不使用它。恢复需要重写 `DrawEngine` 的规则注入，尚未做。
- **设置完整性的恢复来源 UI 仍显示三项**，实际只支持本地。
- **点名页“无法抽取”提示条**只有属性（`IsDrawUnavailableNoticeVisible` / `DrawUnavailableMessage`），尚未接到 `ShowDrawUnavailableToast`。
- **测试基线**：合并后 `SecRandom.Core.Tests` 仍为 26 条既有失败（CNG/EC 环境、`ConfigPolicyDigest` 的作用域条目、`LocalizationHygiene` 的补丁类、`OobeLayoutTests` 的 10 vs 9、`PortableLauncher`、`LogExportSharing`、`SecurityService`、`ProofTrustScorer` 等），与合并前同一批。

### 六、验证

- `SecRandom.Desktop`、`SecRandom.Core`、`SecRandom.Launcher`、`SecRandom.ExamplePlugin`、`SecRandom.Mobile.Tests`、`SecRandom.Core.Tests` 均编译通过（Android/iOS head 需要对应 workload，本机未安装）。
- `SecRandom.Core.Tests`：2159 通过 / 11 跳过 / 26 失败（与合并前基线一致）。

---

## 85. 名单/设置传输改接自建中继（`VeriRandomSyncRelay`）

**背景**：二维码与会话码传输原先走 SECTL 托管的 SecRandom Sync（信封 `secrandom-sync-envelope/v1`，AES-256-GCM + PBKDF2，地址硬编码 `https://secrandom-sync.sectl.cn`，并受联网总开关约束）。本分支改为对接用户自建的 `VeriRandomSyncRelay`（协议 v3），地址由用户配置，且不属于 SECTL 通道，因此不受 `SectlEgressSwitch` 约束。

### 协议（与服务端逐字节一致）

| 项目 | 取值 |
|---|---|
| 信封 | `verirandom-sync-envelope/v3` / `aes-128-ctr-hmac-sha256` |
| 载荷密钥 | quick：32 字节随机主密钥（放 URL fragment）；session：`Argon2id(会话码, 盐)` 派生 32 字节主密钥 |
| 密钥拆分 | `HKDF-SHA256(master, info="verirandom-sync/v3/enc")` → 16 字节 AES 密钥；`info="verirandom-sync/v3/mac"` → 32 字节 HMAC 密钥 |
| 加密 | AES-128-CTR（128 位大端计数器，初值 = IV） |
| 认证 | HMAC-SHA256，Encrypt-then-MAC；输入按「长度前缀（大端 int32）+ 内容」依次写入 format、cipher、content_type、KDF 块（`raw` 或 `argon2id`+盐+参数）、IV、context（会话码 SHA-256 原始字节）、密文长度、密文 |
| Argon2id | 64 MiB / 3 次 / 4 并行（服务端允许 8 MiB–256 MiB、1–10 次、1–8 并行） |
| 接口 | `POST /v1/transfers`、`PUT /v1/transfers/{id}/payload`（`X-VeriRandom-Upload-Token`）、`GET /v1/transfers/{id}`、`POST /v1/sessions/resolve`、`DELETE /v1/transfers/{id}` |
| 创建请求 | `mode`、`content_type`、`payloadLength`（**密文**长度）、`payloadSha256`（密文小写 hex）、`sessionCodeHash`（12 位码规范化后的 SHA-256 小写 hex） |
| 配对 URL | `{base}/#t={id}&k={base64url(masterKey)}`，fragment 不发给服务端 |

### 新增文件

| 文件 | 作用 |
|---|---|
| `SecRandom/Services/RosterTransfer/Relay/RelayEnvelope.cs` | v3 信封与 `password_kdf` 的线格式，Argon2 参数上下界 |
| `SecRandom/Services/RosterTransfer/Relay/RelayAesCtr.cs` | AES-128-CTR（ECB 计数器加密后异或） |
| `SecRandom/Services/RosterTransfer/Relay/RelayEnvelopeCrypto.cs` | HKDF 拆分、加密/解密、MAC 计算、Argon2id（BouncyCastle，与凭据存储同一实现） |
| `SecRandom/Services/RosterTransfer/Relay/RelaySessionCode.cs` | 12 位无歧义字母表、`XXXX-XXXX-XXXX` 显示、SHA-256 查找哈希 |
| `SecRandom/Services/RosterTransfer/SyncRelayEndpointPolicy.cs` | 中继地址校验（https；http 仅回环；拒绝用户信息/查询/片段；允许路径前缀）与默认值常量 |
| `SecRandom/Services/RosterTransfer/SyncRelayEndpointStore.cs` | `ISyncRelayEndpointStore` + `data/config/sync-relay/endpoint.json`（原子替换） |
| `SecRandom.Core.Tests/SyncRelayTests.cs` | 与服务端的参考信封互解、往返、篡改拒绝、地址策略、地址存储 |

### 改动

| 位置 | 改动 |
|---|---|
| `RosterSyncTransferService` | 构造改为 `(IHttpClientFactory, ISyncRelayEndpointStore)`；改用 v3 信封与 relay 端点；上传头改为 `X-VeriRandom-Upload-Token`；删除 `SectlTrafficPolicy` 校验；未配置地址时抛「尚未配置名单传输中继地址（设置 · 通用 · 备份）」；`RevokeAsync` 在未配置时直接跳过（短过期兜底） |
| `App.BuildHost()` | 注册 `ISyncRelayEndpointStore`、命名客户端 `sync-relay`（60 s 超时）与 `RosterSyncTransferService` 单例；删除硬编码 BaseAddress 的类型化客户端 |
| `BackupSettingsPage` | 新增「名单传输中继」卡片：地址输入 + 保存 + 恢复默认 + 当前状态行；无 items，只放 Footer，避免出现无意义的展开箭头 |
| `Langs/SettingsPages/General/Backup` | 新增 `S_SyncRelay`、`S_SyncRelay_D`、`C_SyncRelay_*`、`M_SyncRelay_*` 三语文案与 designer 属性（简体中文 / en-US / ja-JP） |
| `SecRandom/AGENTS.md`、根 `AGENTS.md` | 传输协议描述改为 v3，并把 `RosterSyncTransferService` 从「受 SECTL 总开关约束」名单中移除 |

### 兼容与边界

- **旧信封不再接受**：v1 信封（AES-256-GCM/PBKDF2）与会话码都不再解析；升级前生成的二维码/会话码需要重新导出。离线二维码（本地分帧）不受影响，也不受中继是否配置影响。
- **地址独立于 `settings.json`**：与集控节点、控制面地址同一取舍——设置导入/恢复不应把名单上传改指向别处。
- **默认未配置**：`SyncRelayDefaults.DefaultBaseUrl` 目前为空，等待部署地址；未配置时快速二维码/会话码不可用并在状态行说明，离线二维码照常可用。
- **服务端仍可离线猜会话码**：与 relay README 的结论一致——服务端只存盐与密文，但 12 位码只有约 59 bit 熵，Argon2id 只是提高单次猜测成本；quick QR 的主密钥在 fragment 中，服务端永远看不到。

### 验证

- `SyncRelayTests` 21 条全部通过：其中两条用 relay 自身的 `EnvelopeCrypto` 生成的参考信封（quick 与 session 各一份，含固定 Argon2 盐与参数）在本实现中解密成功，证明 HKDF、CTR 计数器、HMAC 排布与 Argon2id 参数逐字节一致。
- `SecRandom.Desktop` 编译通过；`SecRandom.Core.Tests` 全量套件通过数与既有基线一致。

---

## 86. 配置摘要重启后自行变化：修掉更新设置的反序列化误判，并让徽标改统计「配置本身」

**症状**：不启用分离签名时，主界面左上角的「摘要 …」在重启程序后变化，即使没有进入设置、也没有改过任何配置。

### 原因一：`UpdateSettingsConfig` 的存在性标记在反序列化时永远为假

`UpdateModeVersion` 用 `[ObservableProperty]` 生成，字段的变更回调 `OnUpdateModeVersionChanged` 只在**值真正改变**时触发。配置文件里保存的正是默认值 `update_mode_version: 1`，反序列化时新旧值相等，回调不触发 → `_updateModeVersionLoaded` 保持 `false` → `IJsonOnDeserialized.OnDeserialized` 把**每一次加载**都当成旧配置升级，执行 `AutoUpdateMode = AutoUpdateMode == 0 ? 0 : 1`。于是：

- 内存里的 `auto_update_mode` 从 3 被改成 1（用户的「自动检查并安装」被静默降级）；
- 下一次任何 `Save()`（浮动窗写入 `FloatPosition`、主窗保存尺寸、更新检查写入时间等）都会把迁移后的值写回磁盘，`settings.json` 的字节因此变化。

### 原因二：徽标统计的是原始文件，天然包含与配置无关的运行时记账

`RollCallPageViewModel.TrySetLocalDigestBadge` 直接对 `data/config/settings.json` 做 SHA-256。同一个文件里还写着：浮动窗位置（`float_position`）、保存的窗口宽高（`basic.main_window_width/height`、`settings_window_width/height`）、最近计时预设（`recent_timer_preset_seconds`）、上次更新检查时间（`update_settings.last_check_time`）、结果小窗尺寸（`more_settings.result_mini_window_width/height`）。这些值会由程序自己在启动/关闭时写入，所以即使没有任何配置改动，重启后文件的哈希也可能变化。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom.Core/Models/SubConfigs/UpdateSettingsConfig.cs` | `UpdateModeVersion` 改为手写属性：setter 无条件置 `_updateModeVersionLoaded = true` 再 `SetProperty`；删除只会在值变化时触发的 `OnUpdateModeVersionChanged`。迁移只在字段**确实缺失**时执行 |
| `SecRandom.Core/Services/Security/SettingsDigest.cs`（新增） | 对 `MainConfigModel` 的规范化投影做 SHA-256：按 `ConfigServiceBase.JsonOptions` 序列化，移除上表列出的运行时记账路径，按键名排序后哈希。返回小写 hex |
| `SecRandom/ViewModels/MainPages/RollCallPageViewModel.cs` | 本地指纹模式的徽标改用 `SettingsDigest.Compute(Config)`，不再读文件；`SignedPolicyFingerprint`（分离签名模式）保持不变 |
| `SecRandom/Langs/MainPages/RollCall/Resources*.resx` | `C_SettingsDigestBadgeTipFormat` 三语改为「配置摘要（SHA-256）：{0}」并注明不含窗口位置与尺寸、最近计时预设与上次检查更新时间 |
| `SecRandom.Core.Tests/SettingsRoundTripStabilityTests.cs`（新增） | 默认配置与「翻转所有布尔/字符串/枚举」的配置都必须 save → load → save 后逐字节一致；迁移存在性标记（`*Initialized`）不参与翻转，避免把有意为之的旧配置迁移当成不稳定 |
| `SecRandom.Core.Tests/SettingsDigestTests.cs`（新增） | 改浮动窗位置/窗口尺寸/最近计时预设/检查时间/结果小窗尺寸，摘要不变；改 `TimestampAuthorityEnabled` 摘要变化；保存-加载往返摘要不变；两台只有窗口几何不同的机器摘要相同 |

### 边界

- **篡改检测没有放松**：`SettingsIntegrityService` 仍然对 `settings.json` 的**原始字节**做 SHA-256 并记录指纹，窗口位置被改动同样会被它发现。徽标只是换成了一个「配置摘要」，两者服务的目的不同。
- **迁移逻辑保留**：确实没有任何 `update_mode_version` 的旧配置仍然按原规则降级为 1（旧版把非零视为定时检查），只是不再把已经带版本的配置误判成旧配置。
- 徽标现在统计**已加载的模型**：手工改坏文件导致回退默认值时，徽标也会反映默认值，而完整性闸门会在启动时提示文件被改动。

### 验证

- `SecRandom.Desktop` 编译 0 错误。
- `SecRandom.Core.Tests`：2191 通过 / 11 跳过 / 24 失败（全部为既有基线；新增的 6 条稳定性与摘要测试全部通过）。
- 真机回归点：开启「显示设置摘要徽标」后连续重启不应改变摘要；拖动浮动窗、调整主窗口尺寸、等待一次更新检查后重启，摘要仍不变；改一项真正的抽取/隐私设置后摘要立即变化。

---

## 87. 普通模式重放存证接入自建见证服务，参考链节点随之上链

**背景**：`witness.yeyixiao.com` 已上线（`D:\Source\Repos\VeriRandom-Witness`），对外提供 `POST /v1/proofs/attest`、`POST /v1/own-proofs/attest`、`GET /v1/chains/head`、`GET /v1/chains/{clientId}`、`GET /v1/keys`、`GET /healthz`，用 ECDSA P-256 签发回执，回执格式为 `base64url(json-payload).base64url(der-signature)`。它与本仓客户端既有契约同形，因此不再维护第二套协议。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom/Services/Verification/WitnessClient.cs` | `WitnessServiceUrl` 改为 `https://witness.yeyixiao.com/`；正式公证当时仍用 `NotaryServiceUrl`（`https://fair.sectl.cn/`），后由 §95 改为同一 witness 的 `/v1/online-draws`；新增可测试的 `SelectReceiptKeys` 与多密钥回执校验（`TrustedReceiptKeys`：witness 的 `p256-ef512914deb4ae56` 与其 SPKI 公钥，加一条无 `keyId` 的旧 SECTL 公证公钥作为回溯）；新增 `AttestOwnAsync`，把参考节点提交到 `/v1/own-proofs/attest` 并校验回执 `role = "server-own-anchor"` 与 `proofId` |
| `SecRandom/Services/Verification/WitnessContracts.cs` | `IWitnessClient` 增加 `AttestOwnAsync`；`WitnessAttestationResult` 增加 `KeyId` |
| `SecRandom.Shared/Models/Verification/OwnProof.cs` | 参考节点新增可空 `witnessToken`（`WitnessToken`）：见证服务锚定该节点后写回，未锚定时保持 `null` |
| `SecRandom/Services/Consent/SectlTrafficPolicy.cs` | 新增 `IsAttestationUploadSelected`（只看用户是否选择上传普通证明）；普通重放存证改用它，因此**不再**被 SECTL 出境开关或跨境须知截断；正式公证当时仍走 `SectlTrafficPolicy`，§95 起同样不再经过它 |
| `SecRandom/Services/Verification/DrawProofAttestationService.cs` | `IsEnabled` 改用 `IsAttestationUploadSelected`；Up 证明回执取得后（或队列项已有回执时）调用 `AttestOwnProofAsync`，把 `*.ownproof.json` 锚定到见证服务并写回 `witnessToken`；失败时抛给队列退避重试，只补做这一步，不回退已取得的 Up 回执 |
| `SecRandom.Core.Tests/WitnessLiveTests.cs`（新增） | 仅在 `VERIRANDOM_WITNESS_LIVE=1` 时运行的真实服务冒烟测试：用内核生成一份可重放的 `DrawProof`（带链）POST 到 witness，校验回执绑定与 `chain.status = genesis`，再提交对应参考节点并校验 `server-own-anchor`；随后读取 `/v1/keys` 比对 `keyId`/公钥常量，并读 `/v1/chains/{clientId}` 校验 Up / Own 两个链头哈希与本次提交一致（GET 带三次短重试：本机代理偶尔对复用连接上的 `v1/chains/...` 返回一次陈旧 IIS 403，持续失败仍会让测试失败） |
| `SecRandom.Core.Tests/WitnessReceiptKeySelectionTests.cs`（新增） | 回执密钥环规则：命名已发布密钥时只允许该密钥；无 `keyId` 或未知 `keyId` 时回退到全部受信密钥（旧公证回执仍可验）；并钉住 witness 常量 |
| `SecRandom/Langs/SettingsPages/General/Verification/Resources*.resx` | `M_ModeConfirmLocal`、`S_AttestationUpload_D`、`C_ProofTrust_Server` 三语改为“本分支自建的见证服务（witness.yeyixiao.com）”；删除“未同意跨境须知时不可用”的过期描述（该项已不受跨境须知约束） |
| `SecRandom/Langs/FirstRunOobe/Resources*.resx` | `VerificationNotice`、`C_AttestationBody` 三语改为见证服务；`C_CrossBorderBody` 三语把“抽取证明提交与服务端重放验证”从 SECTL 跨境功能清单中移除（正式公证当时仍在清单内，§95 起也移出） |
| `SecRandom/Views/SettingsPages/General/VerificationSettingsPage.axaml.cs` | 抽取上传单选组不再按 `SectlTrafficPolicy.IsEgressAllowed` 置灰（普通证明的去处不是 SECTL）；同卡片内的补签提示保持隐藏。`SectlTrafficPolicy.IsAttestationUploadAllowed`（出境 + 选择）随之删除，只保留 `IsAttestationUploadSelected` |

### 边界

- **见证服务不是 SECTL 服务**：它由本分支自行部署，地址固定为 `witness.yeyixiao.com`，因此 `SectlEgressSwitch` 与跨境须知不阻断普通证明上传；但 `VerificationSettingsConfig.AttestationUpload` 仍是用户显式选择，`Unset` 永不上传。
- ~~**正式公证仍在 SECTL**：witness 目前没有 `POST /v1/notarizations`，`WitnessClient.NotarizeAsync` 只指向 `NotaryServiceUrl`，且仍由 `SectlTrafficPolicy.IsEgressAllowed` 把关。~~ 已由 §95 取代：witness 新增 `POST /v1/online-draws`（`/v1/notarizations` 为同逻辑别名），正式模式改走它并标注为在线抽取。
- **回执密钥选择是防降级的一部分**：回执声明了已发布 `keyId` 时，只允许用该密钥验证；`keyId` 缺失或未知才回退到全部受信密钥，保证早期 SECTL 公证回执仍能验证，同时新回执不能换钥冒充。
- **参考链只是声明**：`witnessToken` 绑定参考节点自哈希，不改写 Up 链，也不进入 `WitnessClient.ComputeAttestedProofHash` 或匿名审计载荷。
- **旧证明不回补**：启动时不扫描历史 `*.srproof.json`；只有进入 `attestation-queue.json` 的新抽取才会做参考节点上链。
- **已知缺口**：witness 暂无公开的证明验证网页；设置页“打开验证网站”按钮已改指 `https://witness.yeyixiao.com/` 服务根，而不是旧的 `https://fair.sectl.cn/`。如需面向普通证明与在线抽取的验证页，应在 witness 侧先行提供后再改按钮。

### 验证

- `SecRandom.Desktop` 与 `SecRandom.Core.Tests` 构建 0 错误。
- `WitnessReceiptKeySelectionTests` 4/4 通过。
- `WitnessLiveTests` 在 `VERIRANDOM_WITNESS_LIVE=1` 下对真实服务通过：普通证明被接受为 `genesis` 链头，参考节点被接受为 `server-own-anchor`，回执字段与本地证明一致，`/v1/keys` 与内置公钥一致，`/v1/chains/{clientId}` 返回的两条链头哈希与本次提交相同（连续 3 次运行均通过）。
- 本机 Windows CNG 无法导入 P-256 SPKI（仓库既有 “EC unavailable” 基线），因此冒烟测试在本机退化为“读取回执载荷但不验签”；在 CNG 正常的机器上仍走 `VerifyToken` 完整验签路径。

---

## 88. 修复建名单后主界面只显示“不使用名单”、OOBE 证明上传无法勾选，并接住见证服务限流

### 症状

- 在名单管理里新建点名名单后，主界面下拉框仍只有“不使用名单”，名单无法被选中使用。
- 首次设置的证明上传页里“提交”单选按钮是灰的，用户只能选“不提交”。
- 见证服务增加了签名接口限流；一旦被限流，普通证明提交会被当作一次失败尝试，可能耗尽重试上限。

### 原因

- 名单自 v3.2.0 并入后存放在 `data/list/roll_call.srl`（`ProfileRosterDatabase`），但 `RollCallPageViewModel.RefreshLists()` 仍扫描 `data/list/roll_call_list/*.json`。新格式创建的名单在旧目录里没有文件，`realNames` 永远为空，于是 `hasDrawable = false` 且下拉框只剩首项。同日发现名单/历史仍被 `SecRandom/AGENTS.md` 描述为 JSON 文件，属于合并遗留。
- OOBE 的“提交”单选按钮绑定了 `IsSectlEgressConsented`（`AcceptedSecRandomServices && AcceptedCrossBorderTransfer`）。跨境须知被 `ShowCrossBorderTransferNotice=false` 隐藏后该值恒为 false，选项永久禁用；而普通证明早已改投本分支自建见证服务，不应再受 SECTL 同意约束。
- `WitnessClient` 把 429 当作普通 `HttpRequestException` 抛出，`DrawProofAttestationService.RecordFailureLocked` 会 `Attempts++` 并在 6 次后把队列项置为 Failed。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom/ViewModels/MainPages/RollCallPageViewModel.cs` | 下拉框改读 `_profileCatalogManager.GetStudentListNames()`（SQLite 名册库），只做排序与 `RosterSelection.IsUsable` 过滤；不再扫描旧 JSON 目录。`CreateStudentListWatcher()` 改为监听 `data/list` 目录、过滤 `roll_call.srl*`（含 `-wal`/`-shm`），不再监听旧目录的 `*.json` |
| `SecRandom/Views/FirstRunOobeWindow.axaml` | “提交”单选按钮移除 `IsEnabled="{Binding ViewModel.IsSectlEgressConsented}"`；跨境须知仍单独隐藏，证明上传选择始终可选 |
| `SecRandom/ViewModels/FirstRunOobeViewModel.cs` | 删除仅供该绑定使用的 `IsSectlEgressConsented`；`NotifyEgressConsentChanged` 重命名为 `NotifyCanContinueChanged`，只通知 `CanContinue` |
| `SecRandom/Services/Verification/WitnessClient.cs` | 新增 `WitnessRateLimitedException`（`HttpStatusCode.TooManyRequests` + `RetryAfter`）；`AttestAsync`/`AttestOwnAsync` 失败改为 `CreateWitnessFailureAsync`，429 读取 `Retry-After` 头，头缺失再读响应体 `retry_after_ms`/`retry_after` |
| `SecRandom/Services/Verification/DrawProofAttestationService.cs` | `RecordFailureLocked` 遇到限流异常时不增加 `Attempts`、不置 Failed，只按服务给的窗口（缺省 30s，限制在 5s–15min）改 `NextAttemptUtc`，队列项保持 Pending |
| `SecRandom.Core.Tests/WitnessLiveTests.cs` | POST 遇到 429 按 `Retry-After` 等待后重试一次（上限 60s）；GET 重试也优先使用该窗口 |
| `SecRandom.Core.Tests/WitnessRateLimitTests.cs`（新增） | 钉住 `Retry-After` 头解析、响应体毫秒窗口解析、不可用响应体时不猜测 |
| `SecRandom.Core.Tests/RosterListRefreshSourceTests.cs`（新增） | 结构回归：点名页面必须从目录服务取名、不得再出现旧 JSON 目录扫描与旧 `*.json` watcher |
| `SecRandom/AGENTS.md`、`SecRandom.Core/AGENTS.md` | 把“名单/历史是 JSON 文件”的过期描述改为 SQLite 名册库与历史库，并写明下拉框只能通过 `IProfileCatalogManager.Get*ListNames()` 取名 |

### 边界

- 限流不是提交失败：被限流的队列项不消耗 6 次尝试额度，避免课堂连续抽取时因短时限流把证明永久判死；仍按服务窗口重试，不会立刻重放。
- 证明上传的开关仍由用户显式选择（`AttestationUpload`，`Unset` 不上传）；本次只是不再拿 SECTL 同意去禁用该选择。
- 名单下拉框的修复只改读取来源，不改 `IProfileService` 的活动档案切换规则；旧 JSON 目录仍作为迁移输入由 `ProfileRosterDatabase` 首次导入处理。
- `data/list` 目录在创建 watcher 前会 `Directory.CreateDirectory`，避免全新数据根下 watcher 构造抛异常。

### 验证

- `SecRandom.Desktop` 与 `SecRandom.Core.Tests` 构建 0 错误。
- `WitnessRateLimitTests` + `WitnessReceiptKeySelectionTests` + `RosterListRefreshSourceTests` 全部通过（16/16 中的新增 7 条）。
- `WitnessLiveTests` 在 `VERIRANDOM_WITNESS_LIVE=1` 下通过一次（未触发限流）。

---

## 89. 修复“服务正常但证明提交必失败”（回执验签依赖平台加密组件），并让插件商城走自建代理

### 症状

- 见证服务 `/healthz` 正常、`/v1/proofs/attest` 也返回 200，但客户端把每一次提交都记为失败，重试到上限后队列项变为 Failed。
- 队列里的 `LastError` 是 `Witness token signature is invalid.`。

### 原因

- `WitnessClient.AttestAsync` 在拿到 200 回执后必须用 P-256 验签，原实现只调用平台 `ECDsa`（Windows 上是 CNG）。本机 CNG 在 `CngHelpers.OpenStorageProvider` 就抛 `CryptographicException`，于是**服务端已经签发的合法回执被本地判成签名无效**，每次提交都走“失败并重试”分支；`healthz`/`keys` 不需要验签，所以看起来一切正常。
- 此前的冒烟测试用“平台不可用时只读载荷、不验签”的兜底掩盖了这一点，等于从未在真机上验证过生产验签路径。
- 插件市场仍在直连 GitHub；自建文件代理已在放行插件索引仓库与各插件仓库的发布资产（实测 `index.json`、`index.json.sig`、两个插件 `.srpx` 均为 200）。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom/Services/Verification/WitnessClient.cs` | `TryVerifySignature` 平台验签失败或返回 false 时回退到 BouncyCastle 托管验签：解析 SPKI → `ECDsaSigner`，签名先按 DER 解出 r/s，并**先做 SHA-256 摘要**（BC 的 `ECDsaSigner` 接收的是摘要，不是原文）。绑定检查改为按字段列出不一致项（`proofId`/`inputHash`/`payloadHash`/`auditPayloadHash`/`proofHash`/`mode`） |
| `SecRandom/Services/Verification/WitnessClient.cs` | 节流判定扩展：`429`，或带 `Retry-After`（头或 `retry_after_ms` 体）的 `403`/`503` 都抛 `WitnessRateLimitedException`（携带真实状态码）；裸 `403` 仍按硬失败处理，避免把拒绝当作可无限重试 |
| `SecRandom/Services/Plugins/PluginMarketService.cs` | 新增 `TryGetProxyUri`：`github.com/<owner>/<repo>/releases/download/...` 原样映射，`raw.githubusercontent.com/<owner>/<repo>/<ref>/<path>` 改写为 `<owner>/<repo>/raw/<ref>/<path>`，其它主机直连；`DownloadAsync` 代理优先，`HttpRequestException` 或单次超时后回退 GitHub。索引签名与包 SHA-256 仍是信任边界 |
| `SecRandom.Core.Tests/WitnessTokenVerificationTests.cs`（新增） | 用 BouncyCastle 生成 P-256 密钥与 token，走 `WitnessClient.VerifyToken` 校验；在本机（平台验签不可用）会实际覆盖托管回退路径 |
| `SecRandom.Core.Tests/WitnessLiveTests.cs` | 删除“平台不可用就只读载荷”的兜底，改为始终调用生产 `VerifyToken`；证明改用生产形态（`secrandom-draw-proof/v2` + `AlgorithmEngineVersion` 3.5.0），避免 v1 冒烟掩盖服务端版本/格式问题 |
| `SecRandom.Core.Tests/PluginMarketTests.cs` | 钉住代理映射：release 资产、raw 内容、非 GitHub 主机不代理、已代理地址不二次代理 |
| `AGENTS.md`、`SecRandom/AGENTS.md` | 更新“证明验签不得依赖 CNG”“插件商城 proxy-first”两处约定，并修正“代理只服务 VeriRandom”的过期描述 |

### 边界

- 托管验签不是“跳过验签”：仍然完整校验 ECDSA-P256-SHA256 与回执绑定，只是在平台提供程序不可用时换一个实现。
- 节流仍不消耗 6 次尝试额度；但只有服务明确给出窗口（或 429）才按节流处理，普通 4xx 依旧是失败。
- 插件下载仍以 Ed25519 签名的索引与每包 SHA-256 为准；代理只改变传输，不改变信任根，也不受 SECTL 出境开关约束。
- 代理不可用、未放行或超时会自动回源 GitHub，因此旧代理行为不会把商城卡死。

### 验证

- `SecRandom.Desktop` 与 `SecRandom.Core.Tests` 构建 0 错误。
- `WitnessLiveTests` 在 `VERIRANDOM_WITNESS_LIVE=1` 下**启用完整验签**后通过（本机 CNG 不可用，实际走托管回退）。
- 实测代理：`SECTL/SecRandom-PluginIndex/releases/download/generated/index.json`、`.../index.json.sig`、`lzy98276/SecRandom-Blue-Archive-Plugins/...srpx`、`SECTL/SecRandom-SecAgent-Plugin/...srpx` 均 200。

---

## 90. 集控界面暂时置灰（仅界面层）

### 背景

集控（控制节点 + 控制面）暂时不对外开放配置，但完整移除页面会牵连导航、搜索、OOBE 步骤与既有注册，改动面过大。这里只做**界面层的临时置灰**，保留页面与运行服务。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom.Core/GlobalConstants.cs` | 新增 `ControlNodeUiEnabled = false`（临时开关，改回 `true` 即恢复交互） |
| `SecRandom/Views/SettingsPages/General/ControlSettingsPage.axaml` | 根 `ScrollViewer` 绑定 `IsEnabled` 到该常量，整页控件置灰 |
| `SecRandom/Views/SettingsView.axaml.cs` | 构建导航后把 `settings.general.control` 的 `FANavigationViewItem.IsEnabled` 置为 false，条目仍可见但不可点击 |
| `SecRandom/Views/FirstRunOobeWindow.axaml` | 集控页根 `ScrollViewer` 绑定同一个 `IsEnabled`，OOBE 该页控件置灰；步骤本身仍保留 |

### 边界

- **只影响界面**：`data/config/control/node-state.json` 中已保存的开关/身份、`ControlNodeHostedService` 的连接行为、控制面 REST 客户端与 IPC 路由都不变。若要让节点真正停止连接，需要另行关闭设备开关或停用宿主服务。
- 页面仍注册在 `PagesRegistryService`，因此设置搜索仍能跳到该页（页面为置灰态），不会出现“搜到但打不开”的死链。
- 恢复方式只有一处：把 `ControlNodeUiEnabled` 改回 `true`，导航项、页面与 OOBE 同时恢复。

### 验证

- `SecRandom.Desktop` 构建 0 错误（含 XAML 编译）。

---

## 91. 编排抽取与证明的冲突：引擎版本写错导致无法存证；回放必须声明其非随机性质

### 冲突结论

编排抽取**会**生成证明，而且回放是"成功"的，但这正是危险点：证明只能说明"记录的结果与排定的顺序一致、事后未改"，不说明抽取公平或随机。检查中同时发现一个真实缺陷：

- `VerificationDrawCoordinator.CreateProof` 对所有抽签方式都写入 `VerificationWireCodec.AlgorithmEngineVersion`（3.5.0），而编排抽取使用 `SequentialOrder`，存证服务要求该方式的引擎版本为 **3.6.0**（`OrchestratedAlgorithmEngineVersion`）。结果是：本地回放正常，**提交到存证服务却总是 `algorithm_engine_mismatch`**。
- 本地 `ProofReplayService` 同样只接受 3.5.0，等于本地能回放、服务端不认，两个"验证"给出相反结论。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom/Services/Verification/VerificationDrawCoordinator.cs` | `CreateProof` 的 `AlgorithmEngineVersion` 改为 `VerificationWireCodec.GetEngineVersion(input.SamplingMode)`（3.5.0 普通 / 3.6.0 编排 / 3.7.0 分组均匀） |
| `SecRandom.Core/Services/Verification/ProofReplayService.cs` | 先解码再判定：正式公证仍返回 `NoLocalSeed`；其它证明按解码出的抽样方式计算期望引擎版本，只有与记录一致才回放，编排证明因此可以本地回放且不再被误判为"不支持" |
| `SecRandom.Core/Services/Verification/ProofConsistency.cs` | `InputHashCheckable` 同样按抽样方式对应的引擎版本判断，编排/分组均匀证明不再被当成"旧引擎"而跳过输入承诺核对 |
| `SecRandom/Services/Verification/ProofReplayFileService.cs` | `ProofReplayNode` 新增 `IsOrchestrated`（解码后的 `SamplingMode == SequentialOrder`） |
| `SecRandom/Views/Verification/ProofReplayView.axaml.cs` | 选中编排证明时在详情行常驻警告；点击"回放"先弹出模态说明，取消则不显示结果；证明详情顶部、可信度评估结果也追加同一警告；抽样方式显示为"按编排顺序（非随机）" |
| `SecRandom/Langs/SettingsPages/General/Verification/Resources*.resx` + designer | 三语新增 6 个键：弹窗标题/正文/继续按钮、常驻警告、可信度提示、编排抽样标签 |
| `SecRandom.Core.Tests/OrchestrationProofTests.cs`（新增） | 5 条：审计声明 `repeatMode=orchestrated` 且 `fairDraw=false`；引擎版本为 3.6.0；按 3.6.0 可本地回放；按 3.5.0 必须被拒绝（钉住本次冲突）；编排证明仍通过输入承诺自检 |
| `SecRandom.Core.Tests/TestWitnessAuthority.cs` | 模拟服务端补充引擎版本校验（与真实服务一致），否则模拟会掩盖这次冲突 |
| `SecRandom.Core.Tests/WitnessSubmissionSimulationTests.cs` | 新增编排证明的完整提交模拟：提交、回执验签、落盘、状态全部通过 |

### 边界

- 编排证明现在是**合法可存证**的记录，但它的含义被明确限定：只证明"排定顺序与记录未被事后改动"。回执不改变这点，回放成功也不改变这点。
- 回放前的模态说明是强制门槛：取消即不展示回放结果，避免"复现成功"被读成"公平性通过"。
- 正式公证不支持编排抽取（协调器原本就拒绝），本次未改变。
- **v3.2.0-Mu.1 已发布**：本节的改动进入下一个版本（ChangeLog 新增 `v3.2.0-Mu.2` 段），不修改已发布的 `v3.2.0-Mu.1` 条目；`metadata.yaml` 的 release 标签在真正发布下一版前保持指向已发布的 `v3.2.0-Mu.1`。

### 验证

- `SecRandom.Desktop` 与 `SecRandom.Core.Tests` 构建 0 错误。
- `OrchestrationProofTests` 5/5、`WitnessSubmissionSimulationTests` 4/4（含编排提交）通过。
- 全量测试回归结果见提交说明。

---

## 92. 证明重放：批量评估改为后台执行并限制条数

### 症状

证明数量一多，点击「评估全部」后窗口长时间无响应，看起来像卡死。

### 原因

`ProofReplayView.AssessAll_OnClick` 在 UI 线程上同步遍历整条链；每条又要重新读取证明文件与参考证明、校验时间戳并计算评分，于是节点越多，界面冻结越久。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom/Views/Verification/ProofReplayView.axaml` | 批量评估前增加「最多」数值框（`AssessLimitBox`，默认 200，范围 1–100000，带说明提示）；按钮文案改为「批量评估」 |
| `SecRandom/Views/Verification/ProofReplayView.axaml.cs` | `AssessAll_OnClick` 改为 `async`：按链尾（最新）截取最多 N 条；每条评分放到 `Task.Run` 执行，UI 线程只更新进度与单个节点分数；评估期间禁用相关按钮与上限框，结束后恢复；失败时显示中断原因 |
| `SecRandom/Langs/SettingsPages/General/Verification/Resources*.resx` + designer | 三语新增上限标签/提示、评估进度、受限完成、中断提示，并把 `C_ProofReplay_AssessAll` 的文案改为「批量评估」 |

### 边界

- 限制取的是**最新 N 条**（链尾），不是随机抽样：旧证明仍可单独选中评估，只是批量时默认不扫全链。
- 单条「评估所选证明」仍保留，行为不变。
- 没有取消按钮：关闭窗口不会中止已经在跑的那一条，但不会再更新已关闭的界面；评分本身无副作用。
- 评分过程读取文件与校验时间戳都在后台线程，避免阻塞渲染。

### 验证

- `SecRandom.Desktop` 构建 0 错误（含 XAML 编译）。
- 批量逻辑无可自动化的 UI 断言；该文件的 XAML 绑定与编译期字段由 Avalonia 编译检查。

---

## 93. 修复自动化/链接触发闪抽时的崩溃：没有窗口不得弹验证框，IPC 命令异常不得击穿进程

### 症状

通过 `verirandom://`（或同名 IPC 命令）触发闪抽时应用崩溃；从浮窗按钮触发同一抽取则正常。

### 原因

- 闪抽的自动化入口调用 `StartProtocolDrawAsync(protectLinkage: true)`，它比浮窗按钮多带一个 `LinkageAction`。只要 `QuickDrawStart` 或 `LinkageAction` 被列为受保护操作，`SecurityService` 就会尝试弹出本机验证框。
- 验证框的根窗口来自 `App.GetRootWindow()`：主窗口收进托盘、且没有可用的浮窗时，它返回 **null**。`FATaskDialog.XamlRoot = null` 会让验证对话框构造/显示过程抛异常；自动化路径没有调用方 catch，异常一路上抛，最终表现为应用崩溃或崩溃恢复提示。
- 自动化命令本身也没有兜底：命令处理抛出的异常会沿单实例管道回传，而不是变成一个结构化的失败结果。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom/Services/Security/SecurityVerificationPrompt.cs` | `RequestAsync` 在根窗口为 null 时直接返回 `Cancelled`，不再把 null 交给 `FATaskDialog`；调用方按“用户取消/未授权”处理，闪抽只返回拒绝，不崩溃 |
| `SecRandom/Services/Ipc/ProtocolCommandRouter.cs` | UI 线程命令分发外层加 try/catch：除取消外的异常记录日志并返回 `internal_error` 失败信封，外部命令不会再击穿单实例管道 |
| `SecRandom.Core.Tests/SecurityVerificationPromptTests.cs`（新增） | 钉住“无根窗口 → Cancelled”的行为，防止以后又把 null 传进对话框 |

### 边界

- 这是**拒绝而不是绕过**：没有窗口时受保护操作一律不执行，局域网/自动化调用方会收到授权失败；有窗口时行为不变。
- 非受保护的操作（关闭相应保护开关）仍可在没有窗口时执行，不受此守卫影响。
- `AuthorizePasswordCoreAsync` 不在此守卫内：它的调用方都是已有界面的设置/安全页，传入的根窗口本就是必要的 UI 上下文；测试里用假提示层传 null 依赖的是测试替身。

### 验证

- `SecRandom.Desktop`、`SecRandom.Core.Tests` 构建 0 错误。
- 新增测试通过；全量回归 2214 通过 / 23 既有基线失败 / 13 跳过，无新增失败。

## 94. 修复闪抽结果权重恒为 1：显示实际抽样概率，随机/编排抽取不再显示伪权重

### 症状

闪抽浮窗与闪抽结果里，每个中选成员的「权重」恒为 `1`，即使同一名单里各成员的抽取历史差距很大。

### 原因

- 上游 v3.2.0 把学生公平抽取的权重改成统一差额算法：`Weight = ceiling - count`，候选池再按平均差额过滤。所有可抽成员的权重因此落在同一档（通常就是 `1`），中选者按定义总是来自这一档，所以显示出来永远是 `1`。
- 旧版权重是基础权重 + 频次/组别/性别/时间指数，范围约 0.5–5，所以旧显示本来会变化；合并后显示代码仍按旧含义直接输出原始权重，才表现为「恒为 1」。
- 结果项原先还会在提交历史后重新计算权重，中选者已经变成下一档，或因 `ReferenceEquals` 在名单重载后失配而回退到 `1`，进一步掩盖了真实值。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom/ViewModels/MainPages/QuickDrawPageViewModel.cs` | 结果显示改为**抽样概率**：`weight / Σweight`，格式化为百分比；最终结果直接使用抽取时冻结的 `FrozenWeights` 计算，避免提交历史后重算和引用失配 |
| 同上 | 预览帧仍按当前名单计算概率，但匹配改用稳定的 `RecordId`；`BuildResultOpacity` 改按「相对平均份额」计算，概率数值很小也能保留透明度差异 |
| 同上 | 随机抽取（`builtin.random`）与编排抽取不显示权重：前者人人等权，后者是排定顺序，显示任何数字都会误导；`IsWeightVisible` 随之为 false |

### 边界

- 显示的是**本次抽取时的实际概率**，不是旧版指数权重；不改变抽取、提交、证明或历史数据。
- 平均差额过滤后同档候选人的概率本来就相同，这是算法本身的性质；中选者不再因此恒显示为 `1`，而是显示该档在本次候选池中的真实占比。
- 仅闪抽结果改动；点名/抽奖的权重显示语义未动，后续如需要按同一规则统一。

### 验证

- `SecRandom.Desktop` Release 构建 0 错误。
- 手工验证：公平闪抽显示如 `权重 3.3%`，随机闪抽隐藏权重项，编排闪抽隐藏权重项。

## 95. 正式模式改接见证服务的在线抽取，并统一标注为「在线抽取」

### 背景

见证服务（`D:\Source\Repos\VeriRandom-Witness`）新增 `POST /v1/online-draws`（`POST /v1/notarizations` 是同一处理逻辑的路径别名）：客户端提交零种子请求、匿名审计数据、算法规格、候选池承诺、名单摘要和 `DrawProofContext`，服务端锁定后用自己的 CSPRNG 生成熵、计算结果并签发 `OnlineWitnessed` 证明。旧 `fair.sectl.cn` 的 `v1/notarizations` 请求体不含这些新字段，服务端会以 `online_request_fields_required` 拒绝，因此本分支的正式模式必须按新契约发请求。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom/Services/Verification/WitnessClient.cs` | `NotarizeAsync` 改发 `https://witness.yeyixiao.com/v1/online-draws`；删除 `NotaryServiceUrl` 与 `SectlTrafficPolicy` 出境闸门（在线抽取不是 SECTL 服务）；错误处理改用 witness 的限流分类；校验响应里的 `entropy` 等于锁定回执 `serverNonce`、`seed` 等于本地 `DeriveFormalSeed`（字段缺省时仅跳过这两项，兼容旧部署） |
| `SecRandom/Services/Verification/WitnessContracts.cs` | `FormalNotarizationRequest` 增加 `EntropySource`（固定 `server-csprng`）；`FormalNotarizationResponse` 增加 `Entropy` / `Seed` / `EntropySource` |
| `SecRandom/Services/Verification/VerificationDrawCoordinator.cs` | 新增可测试的 `CreateFormalNotarizationRequest` 与 `BuildFormalContext`：填充 `AlgorithmSpecId/Hash`、`AlgorithmEngineVersion`（按抽样模式 3.6.0 / 3.7.0）、`AlgorithmId`、`CandidatePoolCommitment`、`RosterDigest`、`DrawProofContext`（channel、settingsType、drawMode、samplingMode、algorithmProfile、requestedCount、pool 计数、scope、roster、environment、sessionId）；编排抽取、未登记算法、学生/奖品缺少名单摘要时在发请求前抛出既有的 `FormalNotarizationException`；号码抽取允许无名单摘要 |
| `SecRandom/Views/SettingsPages/General/VerificationSettingsPage.axaml.cs` | 切换到正式模式时不再要求 SECTL 在线服务同意（该路径已不是 SECTL）；“打开验证网站”改指 witness 服务根 |
| `SecRandom/Langs/SettingsPages/General/Verification/Resources*.resx` | 模式名、说明、确认弹窗、证明详情、回放提示、优先保障课堂提示统一改为“在线抽取 / online draw / オンライン抽選”，并删除 `fair.sectl.cn` 与 SECTL 正式公证描述 |
| `SecRandom/Langs/FirstRunOobe/Resources*.resx`、`SecRandom/Langs/SettingsPages/General/Privacy/Resources*.resx` | 首次引导与隐私页把正式公证从 SECTL 功能清单移出，明确在线抽取与普通存证使用本分支自建见证服务；SECTL 出境开关不再声称关闭它们 |
| `SecRandom.Core.Tests/FormalOnlineDrawRequestTests.cs`（新增） | 钉住请求必须携带算法规格、候选池承诺、名单摘要、上下文、`server-csprng` 与零种子帧；并验证序列化字段名 |
| `SecRandom/Services/FirstRun/FirstRunOobeService.cs` | `CurrentVerificationNoticeVersion` 从 1 升到 2：首次运行须知中的正式模式说明已改为在线抽取，已接受旧须知的用户需要重新确认一次 |

### 边界

- **不是法律公证**：界面只叫“在线抽取”，并明确说明见证服务不是 SECTL 服务、也不是法律意义上的公证。
- **信任根转移**：正式模式的信任根从 `fair.sectl.cn` 变为本分支自建的 `witness.yeyixiao.com`；证明仍为 `OnlineWitnessed`，回执由内置密钥环验证（witness 的 `keyId` 只允许对应公钥）。
- **只发去标识化数据**：请求包含匿名候选池、权重、规则、名单记录映射摘要、上下文与零种子审计载荷，不包含姓名、学号、组别、课程或路径；名单摘要仍是低熵名单的成员猜测风险来源。
- **不改变证明语义**：锁定后不可替换、补抽、重算；网络失败或课堂优先回退时仍写 `OfflineReproducible`，绝不冒充在线抽取。
- **SECTL 开关边界**：`SectlEgressSwitch` 与跨境须知不再阻断在线抽取；用户显式选择正式模式本身就是这次上传的授权。

### 验证

- `SecRandom.Desktop` Release 构建 0 错误。
- `FormalOnlineDrawRequestTests` 2/2 通过。
- 本机 witness 无法启动：Windows CNG 在 `PfxSigningKeyProvider.GenerateKey` 处报“占位程序接收到错误数据”，与仓库既有 CNG 基线一致；服务端在线抽取测试已在 witness 仓覆盖。
- 新增可选 `WitnessLiveTests.PerformsAnOnlineDrawAgainstTheLiveService`（`VERIRANDOM_WITNESS_LIVE=1`）。当前部署的 `witness.yeyixiao.com` 对 `POST /v1/online-draws` 与 `/v1/notarizations` 均返回 404，而 `/v1/proofs/attest` 正常返回 400（说明仅在线抽取路由尚未部署）；待服务端发布后该测试才会真正通过，客户端请求契约已由上述离线测试钉住。

## 96. 修复 URI/IPC 自动化命令因缺少页面路由服务而崩溃

### 症状

使用 `verirandom://` URI 触发闪抽（以及其他经过 `ProtocolCommandRouter` 的 URL/IPC 命令）时应用崩溃：

```text
Unable to resolve service for type 'SecRandom.Services.Ipc.PageRouteResolver'
while attempting to activate 'SecRandom.Services.Ipc.ProtocolCommandRouter'.
```

崩溃发生在 `App.HandleProtocolUri` 调用 `IAppHost.GetService<ProtocolCommandRouter>()` 时。

### 原因

- 上游在桌面/平板控制节点分支内注册了完整的 v2 自动化管道：`SingleInstanceService.Instance`、`PageRouteResolver`、`AutomationEventBus`、`IpcAuditLogger`、`AutomationCommandRegistry`、`AutomationEventServer`、`AutomationIpcServer`。
- 本分支合并 v3.2.0 时丢失了这段注册，但 `ProtocolCommandRouter` 的构造函数仍依赖 `PageRouteResolver`，因此第一次解析路由器就抛 `InvalidOperationException`。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom/App.axaml.cs` | 在 `hostShape.RunsControlNode` 分支、`ControlSettingsReadHandler` 之后恢复上游的 v2 自动化管道注册，包含 `PageRouteResolver`、事件总线/审计记录器/命令注册表/事件服务/IPC 服务及两个 `IHostedService` |
| `SecRandom/AGENTS.md` | 记录「`ProtocolCommandRouter` 依赖 `PageRouteResolver`，v2 自动化管道必须在 `RunsControlNode` 分支整体注册」的约束 |

### 边界

- 只影响桌面/平板（`RunsControlNode`）的 IPC/URL 命令解析；手机仍不注册控制节点与自动化管道，也不走 `OnIpcRequestReceived`。
- 恢复的是上游既有管道，不改变命令路由、鉴权、页面解析或事件协议。
- 不涉及闪抽本身的抽取逻辑；修复后 URI 闪抽应能正常进入原有的安全验证/抽取流程。

### 验证

- `SecRandom.Desktop` Release 构建 0 错误。
- 该缺陷属于 DI 注册缺失，编译器不报；需在实际 URI/IPC 触发路径或完整 Host 启动后验证。当前修复恢复了上游的完整注册块。

## 97. 修复主界面抽取后结果姓名偶发消失

### 症状

点名抽取完成后，结果区偶尔只显示卡片/空白，姓名文本不可见；重新抽取或改一次显示设置后恢复。属偶发，和抽取结果、名单内容无关。

### 原因

- 预览帧会为每一帧触发 `PreviewAnimationRevision`，结果区把每次通知都 `Post` 到 UI 线程执行 `DrawAnimationHelper.PreviewAsync`。当抽取结束、结果项替换为新对象时，队列里仍可能残留上一轮的预览动画。
- `DrawAnimationHelper` 用 `target.Opacity = 0` 作为动画起点；动画被新一轮动画取消时，旧的 `AnimateAsync` 直接 `return`，没有恢复目标透明度。若最后残留的是预览动画、且没有新的 reveal 动画接手，结果项会停在 `Opacity=0`，姓名与卡片一起不可见。
- 插件展示在预览阶段选择 `HideHostResult` 时，会隐藏整个宿主结果区；re-lottery/结果阶段没有统一恢复，也会造成姓名消失。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom/Helpers/DrawAnimationHelper.cs` | 取消动画时仅在它仍拥有该控件时才恢复（`ResetIfCurrent`）；被新动画替换时由新动画负责最终透明度；每个已排队的动画帧在应用前再检查 token，过期帧直接丢弃，不能再把新动画的透明度覆盖成 0；正常结束时也只有仍拥有控件的那一个动画才做最终恢复 |
| `SecRandom/Views/MainPages/RollCallResultPresenter.axaml.cs` | 结果阶段先恢复被插件隐藏的宿主结果；队列里过期的预览动画在 `IsDrawing == false` 时直接跳过 |
| `SecRandom/Views/MainPages/LotteryResultPresenter.axaml.cs`、`QuickDrawPage.axaml.cs` | 同样的保护：结果揭示前恢复宿主结果，抽取结束后不再启动残留预览动画 |

### 边界

- 不改变抽取、提交、证明或结果数据；只影响结果区的动画生命周期。
- 动画被取消后要么由新动画接管并最终恢复为 `Opacity=1`，要么在自己仍拥有控件时立即恢复；不会把“透明”作为永久状态。
- 插件仍可在 reveal 阶段主动隐藏宿主结果，这是插件自己的展示决定。

### 验证

- `SecRandom.Desktop` Release 构建 0 错误。
- 动画竞态没有自动化 UI 测试覆盖；修复点由代码路径约束（取消时归属检查 + 结果阶段跳过过期预览）保证，建议在开启动画、连续快速抽取时手工回归。

## 98. 允许 URI 触发闪抽，并让 URL 失败不再静默

### 症状

`verirandom://roll_call/quick_draw` 不再崩溃，但点击链接没有任何反应；课堂中调用也一样。此前所有 `roll_call/*` 都被 `IsActivationForbidden` 拒绝，而 `App.HandleProtocolUri` 不读取 `HandleUrlAsync` 的结果，因此拒绝只留在日志里。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom/Services/Ipc/ProtocolCommandRouter.cs` | `IsActivationForbidden` 只对 `roll_call/quick_draw` 放行；其余 `roll_call/*`、全部 `lottery/*`、`tray/restart`、`tray/exit` 仍禁止 URL 激活。新增 `quick_draw` / `quickdraw` 顶层别名 |
| 同上 | `HandleUrlAsync` 读取路由结果；URL 激活失败（包括业务失败）时在 UI 线程显示 warning toast，避免“链接没反应” |
| `SecRandom.Core.Tests/IpcRouteRegistrationTests.cs` | 固定 URL 激活策略：闪抽放行，其余抽取/重启/退出仍禁止 |

### 边界

- 放行不等于绕过授权：`HandleQuickDrawAsync` 仍调用 `QuickDrawStart.StartProtocolDrawAsync(protectLinkage: true)`，受 `LinkageDrawCoordinator`、课程时间限制与 `ISecurityService` 保护；需要本机验证却没有窗口时返回失败而不是崩溃。
- 只放行闪抽一个动作；点名开始、抽奖、重启、退出仍必须走 IPC 授权路径。
- URL 成功时仍按原闪抽流程展示结果；失败时现在会弹出警告 toast。

### 验证

- `SecRandom.Desktop` Release 构建 0 错误。
- `IpcRouteRegistrationTests` 7/7 通过（含 URL 放行策略）。

## 99. 修复课程映射页无法打开，并新增按课程隔离历史的兼容选项

### 症状

- 设置 · 课程联动 · 课程名单映射的「管理课程名单」按钮点击后没有页面。
- 旧的「按课程隔离历史」行为在 v3 记录组模型下没有迁移入口：旧记录没有记录组，新的课程抽取也不会自动落到课程组。

### 原因

- `CourseRosterSettingsPage` 只有 `[PageInfo]`，`App.BuildHost()` 没有 `AddSettingsPage<CourseRosterSettingsPage>`，`CourseRosterCourseCatalog` 与 `CourseRosterMappingService` 也没有注册；`NavigateToPage` 找不到页面，页面构造时还缺少服务。
- 旧记录的 `CourseName` 与新的 `HistoryGroup` 是两个独立字段；没有迁移逻辑把未分组记录映射到课程组，也没有策略在课程没有指定记录组时决定读写组。

### 改动

| 位置 | 改动 |
|---|---|
| `SecRandom/App.axaml.cs` | 注册 `CourseRosterCourseCatalog`、`CourseRosterMappingService`、`CourseHistoryIsolationService`，并注册隐藏的 `CourseRosterSettingsPage`，使课程映射按钮可以真正打开页面 |
| `SecRandom.Core.Models.SubConfigs.General.HistoryGroupSettingsConfig` | 新增 `LegacyCourseIsolationEnabled`（默认关闭）：开启后课程没有指定记录组时按课程名读写历史；开启动作触发迁移 |
| `SecRandom.Core.Models.Linkage.CourseRosterBinding` | 新增可选 `HistoryGroup`：课程映射页可给某个科目指定专用记录组；空值表示自动使用课程名 |
| `SecRandom.Core.Services.Linkage.CourseRosterBindingResolver` | 新增 `ResolveHistoryGroup`：按当前数据源与课程名取专用记录组 |
| `SecRandom.Core.Services.Profiles.CourseHistoryGroupPolicy` | 纯策略：`ResolveReadGroup` / `ResolveWriteGroup` 统一课程隔离的读取范围与写入标记，显式组优先，其次课程专用组，最后课程名 |
| `SecRandom.Core.Abstraction.Services.IHistoryGroupCatalog` + `HistoryGroupCatalog` | 新增 `MigrateCourseGroups`：为课程创建记录组，只把 `HistoryGroup` 为空的旧记录迁入目标组；已有手工组、无效课程名与保留名（如 `__break__`）保持不动 |
| `SecRandom/Services/Linkage/CourseHistoryIsolationService` | 汇总当前数据源课程目录、课程映射和旧记录中的课程，分别迁移点名/抽奖历史；返回创建组数与迁移记录数 |
| `SecRandom/Services/Verification/VerificationDrawCoordinator`、`SecRandom.Core/Services/Draw/DrawCommitCoordinator` | 读取权重/证明与写入历史使用同一策略；写入字段优先显式记录组，其次课程专用组，最后课程名 |
| `SecRandom/Views/SettingsPages/History/HistoryManagementSettingsPage.axaml(.cs)` | 历史记录组区域增加「按课程隔离历史（兼容旧版）」开关与「立即迁移旧记录」按钮 |
| `SecRandom/Views/SettingsPages/Linkage/CourseRosterSettingsPage.axaml(.cs)` | 课程映射表增加「记录组」列；空值显示自动（课程名），可指定已有记录组 |
| `SecRandom/Langs/SettingsPages/{HistoryManagement,Linkage}/Resources*.resx` | 三语文案与设计器键 |
| `SecRandom.Core.Tests/CourseHistoryIsolationTests.cs`（新增） | 钉住旧记录迁移、专用组优先、手工组不被覆盖、提交时自动写入课程组 |

### 边界

- **只处理当前活动档案**：迁移读写当前 `IProfileService` 的历史；其他名单档案需要切换到该档案后再次执行迁移。
- **只迁移未分组记录**：`HistoryGroup` 非空的记录被视为用户已明确分组，不会被课程迁移覆盖。
- **无效课程名不落组**：超过 32 字符、控制字符或 `__...__` 保留名的课程不会创建/写入记录组，避免产生幽灵组。
- **课程专用组优先于课程名**：课程映射页指定了记录组时，读写使用该组；未指定时才使用课程名；页面上的显式运行时选择仍优先。
- **关闭兼容开关不会回滚迁移**：只是停止按课程自动读写；已有记录组保留，用户可继续手动管理。
- **课程映射页仍只在课程数据源非 Off 时有可读课程**；没有数据源时页面会显示读取不到课程，而不是空白页面。

### 验证

- `SecRandom.Desktop` Release 构建 0 错误。
- `CourseHistoryIsolationTests` 3/3 通过；`IpcRouteRegistrationTests` 8/8 通过（含课程映射页/服务注册守卫）。
