**English** · [简体中文](RELEASE_NOTES.zh-CN.md)

# V2.0.0.3 Demo · Windows x64

Local candidate · Internal build `2.0.4.0` · 16 December 2026

**The existing interface now reports more about the installation environment.** At the bottom of the performance page, open **组件与运行说明** and select **检查本地组件**. The panel inventories OEM files, alert resources, Windows dependencies, registered services, pipe names and driver file sets. These checks run on demand.

Setup retains the `V2_Demo` identity and the existing migration, backup and recovery workflow. Use `/inspect` for a fresh machine report and `/check` to look up an upgrade target. Existing services, drivers and product settings remain outside the installer's ownership.

**Independent hardware validation is incomplete.** Package integrity, a registered service or a matching pipe name cannot establish control of performance modes, charging limits, model execution or panel brightness. This local-only build registers no OEM service, installs no driver and changes no hardware protection.

[Changes](../CHANGELOG.md) · [Acceptance](CANDIDATE_TEST_REPORT.md) · [Installation and rollback](CANDIDATE_INSTALL.md)
