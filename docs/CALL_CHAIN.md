[English](CALL_CHAIN.md) · [简体中文](CALL_CHAIN.zh-CN.md)

# Native communication on TM2409

The interoperability comparison used Xiaomi PC Manager 5.8.1.140 and MiService 4.1.1.778. Only descriptions and checksums are included. The original host, JavaScript bundle and native modules stay on the user's computer.

## What the request ID means

The OEM web client keeps a callback map keyed by an ID. A WebView message carries the ID, a persistence flag, method and parameters. The original host's `WebViewService` and `JsCallbackManager` register listeners. In the original CLR callback path a positive ID can address a matching listener. For `-1` the host can fan out by method and restore listener IDs for the web layer. A restored UI ID cannot prove that the native producer addressed the originating call.

In an earlier read-only capture, 234 queries saw a same-method event and zero saw the exact positive ID. A further 78 reads followed the same pattern. A separate two-client test observed mode and brightness messages on a passive listener, while scheduling state reached the active client. A scheduling capability query itself could also produce setter-shaped traffic. These are observations on this stack, with no general guarantee about future builds.

## What V2 does

1. The packaged WebView2 page posts a small named action to its WPF host. The host restricts navigation and validates the page origin and action. The hardware connection is initially off.
2. After opt-in V2 verifies the computer, its application files, both registered installation paths and versions, the local file catalog, publisher signatures, service processes and device pipe owner. OEM binaries are loaded from the verified path. The original manager window is unnecessary.
3. The application bridge calls the OEM `SvrCModule.dll` factory using the contract observed in `SvrCModuleClrWrapper.dll`. It initializes original prompt resources and the existing unplug notification filter, then creates modules 3, 0, 17, 18 and 21 in order. V2 uses the original native modules directly. The callback router implements the observed listener behavior in project code.
4. Persistent registrations precede model, performance, capability, battery and AI queries. Reads are serialized. A direct reply requires the current method and ID. A valid shared read is a state observation in an open request window. A notification can invalidate a prior mode or power snapshot. Unknown, stale, mismatched or malformed data cannot grant control.
5. The adapter captures the initial state before a write, checks the active service session and power, sends once and requires a valid result. It waits for the applicable notification and takes two new readings. A rejected call, missing data, conflicting readings or a session or power change leaves the result unconfirmed. Setters are never retried automatically.

| Action | OEM calls and state evidence |
| --- | --- |
| Performance | `set_workLoad_mode`, `register_workLoad_mode_change` and two `get_workLoad_mode` readings. On AC the app also rechecks `get_workLoad_mode_decepticon_enable`. |
| AI scheduling | `set_turbo_engine` and a new `register_turbo_engine_changed` event. Each `get_turbo_engine_enable` capability query must yield a fresh state notification. Its capability flag alone cannot confirm the switch. |
| AI brightness | `is_support_ai_brightness`, `set_aibrightness` and two `get_aibrightness_state` readings. The model, sensor policy and final panel adjustment remain under OEM control. |
| Battery | `register_battery_notify`, `get_battery_info`, `get_battery_health_status` and `get_battery_original_info`. V2 only requests battery information. |

**ObservedOnly** means the requested state was observed. **DirectedAndReadBack** additionally requires a matching, directed setter response. **AlreadyInState** skips the write. **Unconfirmed** never produces a success claim. See [test scope](TEST_REPORT.md).
