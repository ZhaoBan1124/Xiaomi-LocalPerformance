[English](DEPENDENCIES.md) · [简体中文](DEPENDENCIES.zh-CN.md)

# 运行依赖

| 功能 | 组件来源 | 范围 |
| --- | --- | --- |
| 主窗口、托盘、设置 | 项目 WPF 应用、.NET Framework 4.8、WebView2 和项目页面资源 | Windows x64。缺少运行时时可调用内置的微软签名引导程序。 |
| Windows 电池信息 | 系统电池报告和电源通知 | 无需小米软件。缺失字段保持未知。 |
| 原厂连接 | 已注册的小米电脑管家 5.8.1.140、MiService 4.1.1.778 及其目录下的 MiDeviceService | 需主动选择、TM2409、版本文件核验、服务运行与端点归属核验。 |
| 性能与提示 | 项目桥接、SvrCModule.dll、原厂资源、设备服务及现有固件支持 | 沿用原厂档位、供电要求和切换提示。 |
| Fn+K 与 Insert | HID_EVENT20 和可选的 Windows 热键注册 | 进入同一切档逻辑。V1 已运行时 V2 让行。 |
| AI 调度 | 原厂调度组件、MiScenarioRecognition、MiAISceneRecognition 和 ScenariRecognition 模型文件 | 策略由原厂执行，确认开关状态无法证明实际负载收益。 |
| AI 亮度 | MiAIBrightness、AmbientLightSensor、OpenvinoWrapper、bright3 模型和原厂配置 | 原厂根据场景、内容和传感器决定推理。V2 未增加学习系统。 |
| 电池等级 | 原厂健康枚举值 | 与完整充电容量相对设计容量的比例分别显示。 |

[COMPONENTS.csv](COMPONENTS.csv) 逐项列出 103 个本机文件的来源版本、用途、哈希、证据等级、核验原因、导入项和签名规则。[local-components.json](../catalog/local-components.json) 是程序读取的版本清单。其中电脑管家版本目录 40 项、MiService 版本目录 1 项、其下 MiDeviceService 目录 62 项。全部进行哈希核验，其中 12 项另查发布者签名。

这些核验描述一套已测软件组合。静态或配置候选只用于保守判定版本。曾有文件使用证据和实际模块加载证据的项目分别标注。未证明 103 项都是最小依赖。安装器不分发其中任何文件，不复制其他安装目录，不部署系统服务、驱动或模型，不写入小米全局注册项。原厂升级后需重新审查兼容性。

尚未确认原厂所有场景的联网需求。项目未另行实现在线替代服务。
