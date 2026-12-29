using System; using LongWay.Core;
static class Program { static int Main(string[] a) { string m = a.Length > 0 ? a[0] : "test"; if (m == "bench") { Tests.Bench(); return 0; } return Tests.Run() > 0 ? 1 : 0; } }
