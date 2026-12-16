[English](VALIDATION.md) · [简体中文](VALIDATION.zh-CN.md)

# Repeating the checks

1. Follow [Build](BUILD.md) in a clean checkout. `test.ps1` runs seven policy fixtures plus a source-only preflight. `tests/MutationCheck.ps1` checks that the mode matrix rejects an intentionally incorrect result in a disposable assembly.
2. `tests/OfflineInspection.ps1` exercises the signed-off EXE in a new scratch directory. `tests/HostInstaller.ps1` takes the setup, an original locally retained predecessor EXE, a new scratch directory and evidence output. Use `-WithShell` for the application checks. Do not run against an existing installation. The injector in `tests/EntryFixture.ps1` is for a disposable copy and cannot change the normal installer's eligibility decision.
3. `tests/UpgradeCompatibility.ps1` checks preference migration with temporary user directories and example files. `tests/Measure-Idle.ps1` measures the default background process in a fresh payload folder. Do not place captures in the public source tree.
4. For real-device checks, record the original state, select the local connection, verify the source and support flags, and check one reversible change at a time. Compare separate native reads and service records. Restore the initial setting. A click or shared callback alone is inconclusive. Record the independent and connected cases separately.

The original bundle comparison in `tests/OriginalContracts.js` needs a local matching installation and Node.js. The proprietary bundle is excluded from the project. See [results](TEST_REPORT.md).
