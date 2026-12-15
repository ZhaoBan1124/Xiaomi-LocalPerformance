[English](CANDIDATE_DEPENDENCIES.md) · [简体中文](CANDIDATE_DEPENDENCIES.zh-CN.md)

# V2_Demo 的原厂依赖与证据

## 文件来源与保留依据

使用本机小米电脑管家 5.8.1.140 和 MiService 4.1.1.778。旧 130 条记录中 9 组只差文件名大小写，哈希相同。合并后 121 个路径，补入 23 个文件，共 144 个，438,128,368 字节。逐文件的来源、用途、版本、保留原因、普通及延迟导入、证据和 SHA-256 见 [COMPONENTS.csv](COMPONENTS.csv)。无文件版本资源时保留空值，来源版本单列。

| 等级 | 文件数 | 证据边界 |
|---|---:|---|
| stock-mapped | 36 | 12 月 15 日在原环境的 LocalPerformance、MiAIBrightness 或 PerfWndHelper 中观察到模块映射。 |
| historical-stock-only | 4 | 12 月 7 日曾观察到 OpenVINO 的 auto、auto_batch、hetero、NPU 插件，本次未再次看到。 |
| static-or-config-candidate | 94 | 由 PE 导入、字符串、配置或资源关联筛选，运行必要性未知。 |
| driver-package-candidate | 10 | 驱动文件及包材料。服务是否存在和运行另外列出。 |

以上等级互斥。MiService、MiDeviceService、MiScenarioRecognition 和 OSDUtility 在本机能看到进程，模块清单不可用。不能由进程存在推断模型已加载。没有复制完整管家目录，候选文件集尚未证明最小。

## 逐功能路径

| 功能 | 原接口与组件 | 仍缺的运行证据 |
|---|---|---|
| 性能与切档同步 | 原生桥接请求 `SvrCModule.dll` 的 0、18、17、21、3 模块。使用 `get_workLoad_mode`、`set_workLoad_mode`、`register_workLoad_mode_change`。 | 五个模块启动、回调编号、外部切档与硬件效果。 |
| 电源与狂暴保护 | `register_battery_notify.if_battery`、`get_workLoad_mode_decepticon_enable.enable`、机型和原生支持标志共同决定。TM2409 额定接电提供静谧、智能、狂暴，离电或明确功率不足提供省电、智能、极速。接电但额定判断缺失时禁用选择。 | 实测原装 140W、功率不足和拔电回退。120W 可能慢充，最终由原接口判定。 |
| Fn+K 与 Insert | 原 WMI `HID_EVENT20` 事件识别与可选 Insert 共用切档逻辑。保留去重和原有供电检查。 | 固件事件及焦点下的真实输入。当前只保存 Insert 偏好。 |
| 原厂切档提示 | MiDeviceServiceEntry 引用 OSDLauncher，后者引用 OSDUtility。OSD_resource.7z 列出 1,700 个条目。SvrCModule 的 ZIPRES 109 为 241,884 字节，135 个成员通过 CRC，含拔电提示 XML。 | 实际加载路径、登录会话、原提示及通知去重。没有加第二套切档弹窗。 |
| AI 智能调度 | `get_turbo_engine_enable`、`set_turbo_engine`、`register_turbo_engine_changed`，以及 MiScenarioRecognition、PerfWndHelper、MiAISceneRecognition、ScenariRecognition.xml/bin、策略表。TM2409 位于 AIPerformanceModel 和 AIEnduranceModel。 | 服务启动、策略选择、输入输出、调度效果和网络需求。 |
| AI 屏幕亮度 | `is_support_ai_brightness`、`set_aibrightness`、`get_aibrightness_state`，以及 MiAIBrightness、AmbientLightSensor、OpenvinoWrapper、bright3.xml/bin。 | 场景、环境光、偏好建立、暂停与恢复、实际推理、最终调光和网络需求。未复制 userMemory.bin。 |
| 养护充电及上限 | `get_charging_protect` 与 `set_charging_protect`，`is_support_hyper_charging`、`get_charging_threshold`、`set_charging_threshold`。 | 是否支持每个上限、原生读回及真实停充。功能未知时不开放写入。 |
| 电池与健康 | 通知提供电量、供电状态和时间。`get_battery_health_status` 提供等级。`get_battery_original_info` 与 `get_battery_info` 补充原厂信息和容量比。 | 原生等级与实际读数。容量比不参与等级判定。 |
| 窗口与后台 | WPF、WebView2、当前用户专用互斥体和命名管道，外观及快捷键配置独立。 | 干净系统的物理托盘交互、重新登录、异常退出和睡眠恢复。 |

## 服务、注册表与通信

- 文件树以 `runtime/vendor` 为根。原厂主体放在 `pcmanager`，32 位 MiService 放在 `service`，64 位 MiDeviceService 及其引擎放在 `service/MiDeviceService`。相同库名不会跨目录合并。
- 在 64 位 HKLM 下，`SOFTWARE\Timi Personal Computing\Update\Clients\XiaomiPCManager` 和同级 `MiService` 的 `InstallPath` 及 `Version` 与来源一致。直接的 `SOFTWARE\MI\MiService` 与 `SOFTWARE\MI\MiDeviceService` 未观察到该路径值。字符串与值同时存在仍不能确定具体的调用顺序和回退分支。
- 两项原服务均为 LocalSystem、自动启动、依赖 RPCSS。本机观察到 `E09DF953-5B84-4CB7-A23B-969218E24781` 和 `miperf_helper_share_data` 两条管道，只枚举名称，没有接入。端点所有者、权限、消息及启动顺序均待核对。
- 不把用户可写的演示目录注册为系统服务路径。未来的机器级部署需要受保护的二进制目录、明确权限、所有权及回滚方案。运行目录中的部署计划只描述候选项，不执行注册。
- 116 个 PE 中有 86 个 x64 和 30 个 x86。449 条包内导入逐一核对目标目录和架构，909 条外部导入中 440 条为 API 集，467 条指向本机系统文件，2 条指向本机驱动文件。合计含 15 条延迟导入。统计量是关系数，不代表不同的 DLL 数。干净机仍需核对动态加载。
- MiService 的导入链涉及 SSO、CEF 和更新组件。plugins.xml 另列 MKLDNNPlugin 与 clDNNPlugin，实际启用路径未知。未擅删导入链或修改原厂代码。旧插件候选及 MiService 路径是后续精简验证重点。

## 驱动、配置与隐私

XiaomiBusEnumerator、XiaomiEcIo、MiServiceDaemon 本机已注册并处于运行状态，未观察到 xiaomisysmon 注册。总线 INF、CAT、SYS 三件与 DriverStore 完全一致，系统目录中的 SYS 也相符。总线、EC 与 sysmon 六个 INF/SYS 通过各自目录文件的 SignTool `/pa /c` 检查。EC 和 sysmon 的 INF 直接 Authenticode 检查返回 UnknownError，不能替代目录核验。MiServiceDaemon 仅发现目标架构的直接 SYS。上述证据不能证明驱动在新系统上的适配、安装、共享所有权或必要性。

配置仍需核对 MiService 的 ProgramData 日志路径、初始状态、插件选择及运行时创建的文件。没有带入个人日志、缓存、账号、凭据、偏好或启动项备份。未尝试绕过模型或原厂校验。未改变风扇、固件、温控或额定供电保护。

## 补充核验 · 原厂调用与外部依赖

本次静态核验逐项读取了包内导入符号。16,983 个常规导入和 38 个延迟导入在对应文件的导出表中有匹配项，含 1,886 个按序号导入。1,028 项转发到本机 ucrtbase。另对本机 Windows 文件核对 9,117 项直接或延迟导入。系统再次转发的 815 项及 API 集没有跟踪到最终装载位置。

| 关联 | 在本机构建中发现的证据 | 验收仍需记录 |
|---|---|---|
| 全局安装路径 | SvrCModule 内引用 InstallPath 的代码范围有打开和查询注册表的调用。设备服务入口内同一段代码引用 Clients 前缀及 InstallPath，并调用含注册表打开操作的函数。 | 具体产品键、视图、读值顺序、缺失时的回退行为和最终访问目录。 |
| 设备服务 | MiDeviceService 内同一段代码引用 MiDeviceServiceEntry.dll、GetModuleFileNameW、LoadLibraryW 和 GetProcAddress。入口 DLL 的亮度及场景程序引用关联到进程创建函数。 | 实际会话、进程目录、依赖服务、启动顺序和退出管理。 |
| 两条管道 | 主管道名称可在 SvrCModule、OSDUtility、设备服务入口、场景和亮度程序中定位。另一个名称可在场景程序和 PerfWndHelper 中定位。前述设备服务入口和场景程序均有创建管道调用。 | 仅由名称与调用点无法确定哪个进程创建了具体管道。没有接入任何管道。 |
| AI 链 | 两个场景模型文件名和亮度 XML 名分别关联到 OpenvinoWrapper 的初始化调用。亮度程序另有 RegisterLuxNotify 调用。两个使用方均调用张量设置和推理请求接口。包装库内有模型读取、编译、异步请求及等待调用。 | 两个 XML 均无法按普通 XML 解析。没有解密、替换或执行。权重匹配、设备选择、联网、推理及硬件效果未知。 |
| 系统文件 | 32 位 msvcp140 延迟导入 CONCRT140。64 位 GPU 插件与旧 clDNNPlugin 依赖 OpenCL，NPU 插件依赖 ze_loader。OpenCV 和 CEF 引用媒体框架。安装时逐项核对架构和 PE 标头。 | 干净系统实际可用性、运行时选择的插件和函数解析。不会从本机打包系统 DLL。 |
| 设备绑定 | 原环境的总线设备在场，版本 1.0.0.3，已发布 INF 与来源一致。EC 和守护驱动的配置路径仍指向原安装，目标文件与包内相符。另有 VirtualControlHID 19.27.15.36 在场，来源与驱动仓库匹配。 | 未证明 VirtualControlHID 为本项目所需，仅记录冲突名称，不打包。原环境任何绑定均不代表独立安装可用。 |

机型配置中 MiSmartSceneConfig.ini 的两个分组都没有 TM2409。对 MiSmartTuning 和 MiSceneRecognitionService 的代码引用因此继续保留为调查线索。OSDUtility 引用的 MiDisFre.ini 包含刷新率表，未证明切档提示需要它。以上项目未因单个字符串而加入候选文件集。
