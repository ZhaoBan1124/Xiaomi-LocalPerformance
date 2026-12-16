<div align="center">
  <img src="assets/App.png" width="112" height="112" alt="Xiaomi-LocalPerformance" />
  <h1>Xiaomi-LocalPerformance · V2.0.0.4 Demo</h1>
  <p>Fourth Demo · test branch · Windows x64 · Internal build 2.0.5.0</p>
  <p>
    <a href="README.md"><img src="assets/language-en-active.svg" height="32" alt="English" /></a>
    <a href="README.zh-CN.md"><img src="assets/language-zh-CN-inactive.svg" height="32" alt="简体中文" /></a>
  </p>
</div>


Xiaomi-LocalPerformance extracts and reuses key Xiaomi PC Manager features and original components. The existing window, native WebView2 scrolling, tray and shortcut preferences remain. This branch contains **V2.0.0.4 Demo source**. Building the single integrated installer requires the matched original files in an authorized local environment. The repository excludes those files.

## Available in this build

- Setup checks Xiaomi or Redmi notebook identity before extraction. Recognized models without full adaptation receive a compatibility notice. See the [model policy](docs/COMPATIBILITY.md).
- On the verified TM2409, even a build without an OEM runtime directory displays Windows battery level, charge state and available capacity ratio. Discharge time appears only if supplied by the OS. Health grades still require the factory interface.
- Existing themes, native scrolling and the single-instance tray remain available. Closing the window leaves the app running in the background. Insert preferences persist without claiming a hardware shortcut while native control is unavailable.
- The component panel checks files, dependencies, services, AppIDs, pipe names and driver packages without attaching to the installed Xiaomi services.

**Independent performance switching, charging writes, AI scheduling and factory AI brightness remain unqualified and disabled.** The adapter now routes observations according to the original host's rules. Command confirmation still requires an attributable response and separate readback. Shared broadcasts cannot establish success. For daily hardware control use [V1.1.1](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/tag/v1.1.1) with its matching Xiaomi installation.

## Use and updates

Requires Windows x64, .NET Framework 4.8, Windows PowerShell 5.1 and WebView2. Follow the [build guide](docs/BUILD.md) for a source-only trial. Users with the private integrated build can run `Xiaomi-LocalPerformance-V2.0.0.4-Demo-Setup.exe`. Setup runs per user, checks compatibility and offers installation or upgrade followed by launch. It creates the desktop shortcut and sign-in background entry by default. The Microsoft bootstrapper needs a network connection only when the WebView2 Runtime is missing.

The fourth public version component is the test revision, with zero reserved for stable releases. Internal build `2.0.5.0` uses the existing `V2_Demo` product identity. Setup preserves previous settings and a rollback copy. Keep the daily version separate.

[Install and roll back](docs/CANDIDATE_INSTALL.md) · [Release notes](docs/RELEASE_NOTES.md) · [Call chain](docs/CALL_CHAIN.md) · [Dependencies](docs/CANDIDATE_DEPENDENCIES.md) · [Inventory](docs/COMPONENTS.csv) · [Test report](docs/CANDIDATE_TEST_REPORT.md) · [Changes](CHANGELOG.md) · [Third-party notices](THIRD_PARTY_NOTICES.md)
