**English** · [简体中文](VALIDATION.zh-CN.md)

# Validation order · V2.0.0.4 Demo

1. Build the application without a runtime. Run the power, callback, shortcut, import and missing-runtime suites.
2. On a matching development machine verify all 145 selected files against the pinned manifest. Validate the resource archive, private registry variants and OS exports for each architecture.
3. Use a new folder for each setup test. Exercise preflight, in-place upgrades, backup rejection, rollback, removal, both themes and a 120-second idle sample. Verify that no settings, services or drivers on the host changed.
4. Treat physical V1 observations from earlier sessions as reference inputs. V2 hardware controls remain unavailable until deployment tests pass.
5. VM results apply only to the recorded installer. Count only completed and verified steps. Independent hardware acceptance still requires a supported physical system.

[Acceptance](CANDIDATE_TEST_REPORT.md) · [Build](BUILD.md)
