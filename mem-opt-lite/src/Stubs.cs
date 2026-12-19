using System;

namespace MemOptLite
{
    // 精简版不使用自定义进程策略；这里仅保留 MemoryOptimizer 共享核心编译所需的最小定义。
    internal sealed class ProcessRule
    {
        public string Name = "";
        public string Mode = "threshold";
        public int ThresholdMB = 20;
    }

    internal static class PresetStore
    {
        public const string ModeExclude = "exclude";
        public const string ModeThreshold = "threshold";
        public const string ModeAlways = "always";
    }
}
