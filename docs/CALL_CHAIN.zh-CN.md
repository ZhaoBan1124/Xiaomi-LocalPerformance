[English](CALL_CHAIN.md) · [简体中文](CALL_CHAIN.zh-CN.md)

# TM2409 原厂通信调用链

本次互操作对照使用小米电脑管家 5.8.1.140 和 MiService 4.1.1.778。仓库只保留说明、校验信息和项目适配代码。原厂宿主、前端包和底层模块仍位于用户自己的电脑。

## 应答编号能证明什么

原厂网页以请求编号管理回调映射，发送给 WebView 的消息包含编号、持续订阅标志、方法和参数。宿主的 `WebViewService` 与 `JsCallbackManager` 注册监听者。原厂 CLR 回调带正编号时可定向发送。当编号为 `-1` 时，宿主可以按方法分发，再把各监听者的编号填回网页层。网页拿到原来的编号，仍无法证明底层生产者定向答复了这次调用。

早期只读对照中，234 次查询都观察到同名事件，底层精确正编号匹配为 0 次。补充的 78 次查询表现相同。双客户端实测还发现，未发指令的一端也能收到档位与亮度消息。调度状态发回了操作端，查询调度能力本身也可能产生形似设置回包的消息。这些结果只适用于已核验的版本。

## V2 如何处理

1. 应用内置的 WebView2 页面发送受限操作名到 WPF 宿主。宿主限制页面导航，核对消息来源与动作。初始状态关闭硬件连接。
2. 用户主动选择后，应用核验机型、自身文件、两个原厂注册路径与版本、文件清单、发布者签名、服务进程及设备管道归属。随后从核验过的路径加载原厂模块，不需要打开管家主窗口。
3. 项目桥接层按 `SvrCModuleClrWrapper.dll` 中核对过的调用约定，直接调用原厂 `SvrCModule.dll` 模块工厂。初始化原厂提示资源和原有拔电通知去重后，依次建立 3、0、17、18、21 五个模块。底层复用原件，回调分发由项目适配层按原厂观察规则实现。
4. 先注册持续通知，再依次查询机型、档位、原生能力、电池和 AI。读取串行处理。定向回复要同时匹配方法与编号。请求等待期间收到的有效共享读数仅作为状态观察。通知可使旧档位和旧供电数据失效。未知、过期、归属错误或格式异常的数据无法授权操作。
5. 写入前获取初态，复核会话、服务和供电。指令只发送一次，检查返回结果，等待对应通知，再独立读取两次。拒绝、缺数、两次读数冲突或期间供电及会话变化均按未确认处理。写入不会自动重试。

| 功能 | 原厂调用及核验依据 |
| --- | --- |
| 性能 | `set_workLoad_mode`、`register_workLoad_mode_change` 和两次 `get_workLoad_mode`。接电时另查 `get_workLoad_mode_decepticon_enable`。 |
| AI 调度 | `set_turbo_engine` 后等待新的 `register_turbo_engine_changed`。两次 `get_turbo_engine_enable` 能力查询均须伴随新的状态通知。单独的能力标记无法证明开关状态。 |
| AI 亮度 | `is_support_ai_brightness`、`set_aibrightness` 和两次 `get_aibrightness_state`。模型、传感器策略和最后的面板调光均由原厂负责。 |
| 电池 | `register_battery_notify`、`get_battery_info`、`get_battery_health_status` 和 `get_battery_original_info`。V2 只读取电池信息。 |

**ObservedOnly** 表示读到了所选状态。**DirectedAndReadBack** 另外要求设置回包精确匹配。**AlreadyInState** 表示初态相同，跳过写入。**Unconfirmed** 表示未确认，不会显示已成功。详见[测试范围](TEST_REPORT.zh-CN.md)。
