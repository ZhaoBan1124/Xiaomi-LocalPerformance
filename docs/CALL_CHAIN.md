**English** · [简体中文](CALL_CHAIN.zh-CN.md)

# Original host dispatch and initialization · 5.8.1.140

These observations apply to one verified version. The original executable is an x64 native launcher. XiaomiPcManager.dll is the managed .NET 6 host. Recheck assembly and binary identities on any version change.

## Message path

1. The WebView2 path in `dist/static/js/main.js` allocates IDs from zero and stores callbacks in a Map. L sends one-shot requests. R subscribes persistently. Both use mode 0 and send id, persistent and request. Mode 1 removes a subscription by ID. The JavaScript listener looks up the returned ID. The bundle also includes a legacy CEF path.
2. `WebViewService.Init` registers WebMessageReceived and calls `ModuleController.CreateSvrCModule` after initiating navigation. Page load connects success and failure handlers. `OnWebMessageReceived` deserializes the message and `HandleJsQuery` selects request or cancellation. `JsRequestHandler` gets the first chance to handle internal operations.
3. `HandleJsRequest` registers the method, ID and lifetime in `JsCallbackManager.Add`. It serializes the inner request and sends the ID separately as a 64-bit argument through `SvrCModuleClrWrapper.dll`. The verified route uses ModuleController. The separate SvrCModuleInvoker declaration has no equivalent confirmed call site on this path.
4. `ModuleController.Execute` passes the request and ID to each selected module until one accepts it. Its return does not prove hardware completion. Slots 1 and 2 in the original table correspond to success and failure. The new adapter preserves the error code and ID while discarding untrusted message text.
5. `HandleJsResponse` has dedicated handling for some methods. Its general path compares the callback ID with the default -1 at IL 0313–031A. For -1, `JsCallbackManager.GetId` supplies listeners of the same method. Otherwise the host uses the supplied ID. `PostJsResponse` queues `PostWebMessageAsJson`. In the original manager, the final listener's persistent flag controls retention of a method list. This adapter separates single-use and persistent method sets.
6. The original signed host's callback manager ran in a separate process. Ten behavior checks passed. Eight traces yielded the same destinations for 2,259 default-ID callbacks, covering 234 historical and 78 new getter windows. Zero native read IDs matched exactly. Another client could also trigger the same broadcasts.

| Type | Handling | Limit |
| --- | --- | --- |
| Query | Require an allowed method, matching native ID and method, valid status and data and current revision. | A default ID is observation-only and cannot populate the authority cache. |
| Setting | Keep protection checks, capability verification, native confirmation and readback separate. | An untagged broadcast cannot complete a write. |
| Subscription | A live registration accepts the corresponding ID or a default notification for the same method. | A notification does not acknowledge another command. |
| Error or cancellation | Match directed errors. Separate stale, foreign, duplicate and mismatched replies. Remove registrations and old state on resume. | An unconfirmed operation remains uncertain. |

## Modules and dependencies

- The mixed-mode wrapper contains a construction sequence of 21 module types. The retained subset follows the relative order 3, 0, 17, 18 and 21 for display, core, scheduling, performance and brightness. The adapter supplies the display and performance x64 configuration objects with the observed host field values. Both orders were exercised in the read-only lab with unchanged default-ID behavior. Resource 109 and duplicate unplug notice suppression are retained.
- The client, device service entry and related processes reference fixed pipes and product paths. On the reference PC the E09DF953 pipe belonged to MiDeviceService. Its child MiScenarioRecognition owned miperf_helper_share_data. File-mapping imports exist in the service entry. The shared memory object, participants and payload semantics remain unconfirmed.
- Signatures, digests, server identity, isolated registry records and read-only callbacks were tested separately. Service deployment still requires protected machine storage, proven ownership, compatible drivers, verified responses, failure recovery and a clean supported device. A per-user directory cannot host the privileged service binaries.
- Both original AI paths retain their executables, models and policies. The brightness program checks the foreground window, power, light and system changes before running qualifying content through OpenVINO. The policy selects a target and adjusts the panel in steps. Input, recommendation, target and observed effect are separate checks. No replacement algorithm was added.
- [Windows battery reports](https://learn.microsoft.com/en-us/uwp/api/windows.devices.power.battery.getreport) and [power status](https://learn.microsoft.com/en-us/windows/win32/api/winbase/ns-winbase-system_power_status) form a separate read-only path. They cannot grant rated-power eligibility or an OEM health grade.
