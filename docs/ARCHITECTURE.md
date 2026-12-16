[English](ARCHITECTURE.md) · [简体中文](ARCHITECTURE.zh-CN.md)

# Application and deployment boundaries

WPF manages the shell, tray, theme and lifecycle. WebView2 maps the local page with native scrolling. Settings, login entry, mutex and per-user pipe are separate. Background startup defers the window and WebView. Isolated diagnostics are distinct from native startup.

`CandidateRuntime` checks the pinned inventory and deployment plan, rejects redirection, unexpected files, wrong versions and incorrect hashes, and enumerates known registry and pipe names without loading from them. Native startup stops before `BridgeStart`. Editing a metadata flag cannot grant approval.

The adapter retains five modules, original resource initialization, duplicate suppression and power safeguards. Queries match IDs and method names. Notifications are handled separately. Failed readings, stale power checks and pre-resume state are invalidated. Native callbacks, factory settings and real hardware require separate observations.

[Dependencies](CANDIDATE_DEPENDENCIES.md) · [Validation](VALIDATION.md)

[Host and native call chain](CALL_CHAIN.md) · [Setup policy](COMPATIBILITY.md)
