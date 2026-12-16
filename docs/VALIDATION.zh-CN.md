[English](VALIDATION.md) · [简体中文](VALIDATION.zh-CN.md)

# 复核方法

1. 按[构建文档](BUILD.zh-CN.md)使用干净的源码目录。`test.ps1` 执行七组策略样本和源码构建预检。`tests/MutationCheck.ps1` 在临时程序集故意替换一个档位，确认对照测试能检出错误。
2. `tests/OfflineInspection.ps1` 在新的临时目录检查 EXE。`tests/HostInstaller.ps1` 接受本版安装器、保留在本机的原始前代 EXE、新建临时目录和证据目录。加 `-WithShell` 可检查应用界面。请勿指向已有安装。`tests/EntryFixture.ps1` 只在临时副本中注入故障，不影响正式安装器的机型判断。
3. `tests/UpgradeCompatibility.ps1` 使用临时用户目录和示例设置测试迁移。`tests/Measure-Idle.ps1` 在新生成的安装载荷目录中采样默认后台进程。采集数据保存在源码目录以外。
4. 实机测试先记录起始状态，手动选择原厂连接，检查来源和支持条件，每次只操作一个可恢复开关。对照独立读取和服务记录，结束后恢复初值。不能以单次点击或一条共享回调作为确认。默认模式和接入模式分别记录。

`tests/OriginalContracts.js` 的原厂前端对照需要本机匹配版本和 Node.js。项目未附带原厂前端包。详见[实际结果](TEST_REPORT.zh-CN.md)。
