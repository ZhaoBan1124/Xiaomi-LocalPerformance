using System.Linq; namespace LocalPerformance { public static class NativeModelText { public static string[] Scheduling(Hardware h){string model=OriginalDetection.Model(h);
if(new[]{"TM2305","TM2303","TM2403","TM2301","TM2205","TM2401"}.Contains(model))return new[]{"场景智能省电","支持在系统电源模式为平衡和最佳能效模式，且未连接外接电源时开启，开启后智能识别使用场景和调度算力资源以降低功耗"};
if(new[]{"TM2309","TM2307","TM2422","TM2423"}.Contains(model))return new[]{"动态性能调度","根据使用场景智能调度硬件算力资源，提升前台应用流畅度并降低功耗优化续航"};
if(new[]{"TM2409","TM2411","TM2424","TM2425","TM2426","TM2427","TM2428"}.Contains(model))return new[]{"AI智能调度","根据使用场景智能调度硬件算力资源，提升性能与续航体验"};
if(new[]{"TM2415","TM2419","TM2413","TM2417","TM2421","TM2420","TM2424","TM2425","TM2426","TM2427","TM2428"}.Contains(model))return new[]{"AI智能调度","离电状态下根据使用场景智能调度硬件算力资源，提升性能与续航体验"};
return new[]{"场景智能省电","支持在系统电源模式为平衡和最佳能效模式，且未连接外接电源时开启，开启后智能识别使用场景和调度算力资源以降低功耗"};}
}}
