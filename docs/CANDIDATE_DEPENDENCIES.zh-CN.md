[English](CANDIDATE_DEPENDENCIES.md) · **简体中文**

# V2.0.0.4 Demo 原厂组件与证据

本地包复用已安装的 Xiaomi PC Manager 5.8.1.140 和 MiService 4.1.1.778 的原件。[逐文件表](COMPONENTS.csv)记录来源、版本、用途、SHA-256、导入项、保留理由、证据和分发状态。

**145 个原厂文件，共 444,420,040 字节。** 与 V2.0.0.2 相比，145 个原件均保持不变。第二版加入的 `SSO_dat.dll` 为 x86，版本 1.3.0.1，本机验证小米签名有效。MiService 实际占用它，SSO_SDK.dll 中有同名引用。它作为该服务的条件依赖保留，未打包账号会话或凭据。当前文件集尚未证明最小。

| 清单证据级别 | 数量 | 解释 |
|---|---:|---|
| stock-mapped | 36 | 通过原进程模块枚举观察到映像映射。 |
| stock-file-user | 47 | Windows Restart Manager 报告关联的原进程或服务。仅凭占用无法证明已执行 DLL 中的代码。 |
| static-or-config-candidate | 52 | 只有导入表、配置、字符串或资源关联。 |
| driver-package-candidate | 10 | 驱动包材料或单独的驱动映像，实际绑定和部署另验。 |

四类互斥。文件占用与模块枚举的覆盖范围存在重叠。另查三个原厂目录顶层、旧清单之外的 502 个 EXE/DLL，475 个当时未见占用，26 个无法归属，1 个定位到 MiService。单次未观察到占用不能作为删减依据。

## 逐功能调用链

| 功能 | 保留的组件与逻辑 | 仍需验证 |
|---|---|---|
| 档位、电池和养护 | `SvrCModule.dll` 的 3、0、17、18、21 号模块，档位查询与通知、电池通知、养护开关、`get_charging_threshold` 和 `get_battery_health_status` | 无完整管家时的真实回调与硬件效果。等级取原生状态码，不用容量比例替代。 |
| 供电与快捷键 | `if_battery`、机型、支持标志、`get_workLoad_mode_decepticon_enable`。Fn+K 与可选 Insert 共用切档逻辑。 | 快速换接和睡眠恢复后的原生回调。系统供电变化只使旧数据失效，不能授权狂暴模式。 |
| 档位提示 | OSDLauncher、OSDUtility、OSD_resource.7z 与 Duilib 内嵌 ZIPRES 109 | 保留 241,884 字节、135 个成员的资源。仍需验证独立环境中的进程、加载路径和通知去重。 |
| AI 调度 | MiDeviceServiceEntry、MiScenarioRecognition、MiAISceneRecognition、PerfWndHelper、ScenariRecognition.xml/bin、场景和性能配置 | 两个 AI 机型组均含 TM2409。原厂环境的分类记录无法证明 V2 能独立加载模型并执行策略。 |
| AI 屏幕亮度 | MiAIBrightness、AmbientLightSensor、OpenvinoWrapper、OpenVINO、bright3.xml/bin | 验证实际插件、输入、推理、暂停恢复及最终面板行为。未附个人偏好文件。 |
| 窗口与后台 | 原有托盘、WebView2、用户互斥体、应用管道与登录偏好 | 本版结果以安装包外单独记录的实测报告为准。 |

## 部署缺口

- 两个产品的 64 位 Clients 键均有 `InstallPath` 和 `Version`。32 位视图中都没有对应键。30 秒跟踪记录到日用程序 8 次相关开键事件，但读值对照没有命中，具体读取值和调用顺序仍未确认。私有配置测试使用 `RegLoadAppKey` 和一次性读取进程，未改全局注册。
- 两个原服务以 LocalSystem 运行，依赖 RPCSS。MiAIBrightness 和 MiScenarioRecognition 的父进程均为 MiDeviceService，PerfWndHelper 的父进程为 MiScenarioRecognition。MiService 对目标功能的必要性尚未证明。用户可写目录不作为系统服务路径。
- 可见两条管道名称 `E09DF953-5B84-4CB7-A23B-969218E24781` 与 `miperf_helper_share_data`。本应用只清点名称。独立测试工具曾在虚拟机内通过管道服务端进程、签名和模块核实第一条的归属。第二条的独立使用条件仍待确认。
- 总线、EC 与 sysmon 的 INF、SYS 通过指定 CAT 的 SignTool 内核策略成员核对。四个 SYS 单独核验时均返回 1。EC 的 INF 没有 AddService 项，已观察到的 MiServiceDaemon 只有 SYS，所选目录没有配套 INF/CAT。没有授权驱动安装或绑定。VirtualControlHID 单独记录，未纳入安装包。
- 117 个 PE，451 条包内依赖、479 条系统文件依赖和 440 条 API 集引用。匹配 17,023 个包内导入符号。分架构检查 2,923 个 API 集导入项。虚拟机缺少 Intel NPU 插件引用的 x64 系统文件 ze_loader.dll。未从本机复制系统 DLL，无法据此判定所有模型都依赖 NPU。
- 无法据此判断是否需要联网。默认配置、可写目录、IPC 归属、目标平台签名策略和原生硬件效果仍需验证。

## 服务与通信

`deployment.serviceInventory` 分别记录两个固定服务的 Windows 状态、注册路径分类、两个 AppID 在系统和当前用户的两种注册表视图，以及两条命名管道的名称。八条视图记录可能对应同一个底层键，界面按两个 AppID 去重。

| 原厂服务 | LocalService 对应的 AppID | 软件边界 |
|---|---|---|
| MiDeviceService | `{8325D04D-65F4-4A30-A0BE-2772A4C10661}` | 负责设备服务入口。正在启动、已运行和设备读回分开记录。 |
| MiService | `{16B321D6-8D52-4FDE-BB47-64F887C33FC4}` | 更新和账号服务。对性能、电池或 AI 的必要性仍未证明。 |

本机安装器只查询状态和登记名称，不读已有服务进程的内存，不改写 AppID 或产品路径。虚拟机实验采用单独的受保护目录、原厂签名文件和按需服务，测试结果不用于自动授权。[Microsoft 对 LocalService 的定义](https://learn.microsoft.com/en-us/windows/win32/com/localservice)说明了这种注册映射。[Windows 服务状态说明](https://learn.microsoft.com/en-us/windows/win32/api/winsvc/nf-winsvc-queryservicestatusex)提示启动中进程标识可能无效。

[安装与回滚](CANDIDATE_INSTALL.zh-CN.md) · [验收](CANDIDATE_TEST_REPORT.zh-CN.md) · [第三方说明](../THIRD_PARTY_NOTICES.zh-CN.md)

## 本轮增加的核验

- 直接查看[原厂宿主与通信](CALL_CHAIN.zh-CN.md)和[品牌规则](COMPATIBILITY.zh-CN.md)。原厂主界面和 CLR 包装器仅用于定位与核对，不随应用启动。
- 设备只读信息单独取自 Windows。用户界面关闭后解除电池报告订阅。小米性能、电池控制、AI 调度及 AI 亮度仍需独立的原厂后端。
- 通过 x86/x64 进程及只写测试文件的私有注册表，复核产品路径、版本与两个 AppID 的 LocalService 对应。虚拟机服务实验属于旧构建。注册表中存在键值不能证明服务实际使用了该路径。
- 本机三个带目录文件的驱动组通过指定 CAT 的 INF 和 SYS 成员检查。四个 SYS 单独做内核策略验证时均返回非零。MiServiceDaemon 未找到匹配的 INF/CAT。XiaomiEcIo 的 INF 缺失 AddService 指令，实际观察为直接路径服务。不可据此安装驱动。
