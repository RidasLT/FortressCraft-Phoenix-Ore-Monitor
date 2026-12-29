using System;
using System.IO;
using System.Security.Cryptography;
using Ridas.OreMonitor;
using UnityEngine;

namespace Lab
{
    public static class Result
    {
        public static int Failed, Passed;
        public static void Check(string what, bool ok, string detail) { if (ok) Passed++; else Failed++; Debug.Log($"LAB {(ok ? "PASS" : "FAIL")} {what}{(detail.Length > 0 ? "  [" + detail + "]" : "")}"); }
        public static void Done() { Debug.Log($"LAB RESULT {Passed} passed, {Failed} failed"); if (Failed > 0) throw new Exception(Failed + " checks failed"); }
    }

    // Tests from dev.5 on use the shipped plugin DLL directly.
    public static class DeviceTest
    {
        public static string Sha(string file) { using (var h = SHA256.Create()) using (var f = File.OpenRead(file)) return BitConverter.ToString(h.ComputeHash(f)).Replace("-", ""); }
        public static string Hash(byte[] data) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(data)).Replace("-", ""); }
        // Mono finds the plugin next to the harness. It must be the very file under test.
        public static void Bind()
        {
            string own = Path.Combine(Path.GetDirectoryName(typeof(Result).Assembly.Location), "Ridas.OreMonitor.dll"), given = Studio.Arg("-labPlugin");
            if (Sha(own) != Sha(given)) throw new Exception("harness copy differs from " + given);
            Debug.Log("LAB plugin sha256=" + Sha(given) + " bundle sha256=" + Sha(Studio.Arg("-labBundle")));
        }
        public static OreMonitorAssets Load()
        {
            var bank = new OreMonitorAssets(); bank.Load(Studio.Arg("-labBundle"), Sha(Studio.Arg("-labBundle"))); return bank;
        }
    }
}
