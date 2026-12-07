[English](ARCHITECTURE.md) · [简体中文](ARCHITECTURE.zh-CN.md)

# 架构与适配边界

`UserInterface.cs` 提供 WPF 外壳、侧栏和托盘；`BrowserPanel.cs` 承载本地 WebView2 页面；`Appearance.cs` 管理应用外观。浏览器只映射本地页面，禁用外部导航及页面网络请求。

`LocalPerformance.cs` 中的 Hardware / Controller 通过 `NativeBridge.cpp` 调用原 SvrCModule。原厂接口返回功能支持、供电、档位、AI 开关、充电和电池信息；每次修改后核对实际返回值。`OriginalDetection.cs` 保存当前适配的分组规则，未知状态不会替换为估计值。

NativeBridge 只创建所需模块。它还为原组件自身静态链接的 DuiLib 初始化内嵌资源，修复外部宿主缺少资源上下文的问题。该适配包含版本相关入口，受原 DLL 完整 SHA-256 和额外入口字节检查保护；不是通用跨版本接口。

`Hotkeys.cs` 接收本机 `HID_EVENT20` 固件通知，将匹配的 Fn+K 数据交给同一切档方法。Insert 使用 Windows 全局快捷键注册，不持续轮询键盘。原管家主程序同会话运行时，Fn+K 交由原程序处理，避免重复切档。

右下角通知过滤限定到本进程及 `DuiLibDecepticonPowerRemoveAlertWnd` 窗口类；其他对话与原厂独立 OSD 不受该规则影响。它不修改原厂 DLL、固件或散热策略。

AI 模型仍由原厂进程运行。开关开启表示允许原策略运行，不代表此刻一定推理或调光；供电、环境光、显示场景及用户/系统亮度变化会参与暂停、恢复和偏好记忆。

## 固定依赖

- 适配的 SvrCModule 版本：5.8.1.140。
- 适配 DLL SHA-256：`178B026363C186871E36DFF7DC28232DE621319C03D6BE1844732C51CBC1C489`。
- WebView2 SDK：1.0.4370.26；本机另需 WebView2 Runtime。
- 原厂服务、模型、资源与固件由用户已有安装提供，仓库和发布包不捆绑它们。

系统更新、组件升级或其他机型需要重新验证。风扇页保留状态说明，当前没有独立风扇写入接口。
