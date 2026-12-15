namespace LocalPerformance {
    // Channel and product identity stay stable. Only Build controls installer ordering.
    internal static class ReleaseIdentity {
        internal const string Product = "V2_Demo";
        internal const string Release = "V2.0.0.1";
        internal const string Channel = "Demo";
        internal const string Build = "2.0.2.0";
        internal const string Display = Release + " " + Channel;
    }
}
