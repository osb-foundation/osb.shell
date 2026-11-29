using OsbKT;

namespace Osb.Tests
{
    // TIpcOwner: the Card 3.1 Phase 3D IPC E2E controller. It runs as the boot
    // program (A:\OSB\CONF\BOOT -> TIpcOwner.EXE) and is a real Ring 3 process
    // with its own PID and address space. It creates a dynamic topic, then
    // spawns independent Ring 3 peers (TIpcPeer.EXE) to exercise the public
    // ABI v11 IPC + ACL path end to end:
    //   A. authorized publish/subscribe + explicit ACK (no auto-ack)
    //   B. unauthorized subscribe/publish denied (possession != authorization)
    //   C. Subscribe revocation -> denied
    //   D. owner exit destroys a dynamic topic (peer observes ENOENT)
    // The topic handle (u64) is transferred to peers as two decimal u32 halves
    // "hi lo" in the SPAWNPATH (6Ah) argument string (handle = hi<<32 | lo) —
    // no discovery API is used and no precision is lost.
    // Prints "E2E:PASS" or "E2E:FAIL" as the machine-detectable result.
    internal static unsafe class Program
    {
        private const long Ok = 0;
        private const long Eagain = -10;

        private static void Main()
        {
            Print("A: start pid="); PrintU64(Syscall.GetPid()); Print("\r\n");

            ulong h = (ulong)Syscall.CreateTopic("IPC");
            Print("A: handle="); PrintU64(h); Print("\r\n");
            if ((long)h < 0) { Fail("create"); }

            int s = (int)Syscall.Subscribe(h); // owner subscribe before peers run
            Print("A: owner sub="); PrintS32(s); Print("\r\n");

            int pidB = SpawnPeer("subpub", h);
            Print("A: B pid="); PrintS32(pidB); Print("\r\n");
            long g = Syscall.GrantTopicPermission(h, (ulong)pidB,
                Syscall.AclPublish | Syscall.AclSubscribe);
            Print("A: grantB="); PrintS32((int)g); Print("\r\n");

            // A is already subscribed; B publishes a stream. Receive the first
            // message, then explicitly ACK it. If Receive auto-acked, the ACK
            // would fail (delivery already freed) — so ACK==0 proves no auto-ack.
            bool got = false;
            long ack = -99;
            ulong mid = 0;
            int sz = 0;
            var dest = new byte[64];
            for (int i = 0; i < 8000; i++)
            {
                IpcMessageView view;
                long r = Syscall.Receive(h, dest, out view);
                if (r == Ok) { got = true; mid = view.MessageId; sz = view.Size; ack = Syscall.Ack(view.Delivery); break; }
                if (r == Eagain) { Syscall.Sleep(1); continue; }
                Print("A: recv err="); PrintS32((int)r); Print("\r\n");
                break;
            }
            if (got)
            {
                Print("A: recv mid="); PrintU64(mid);
                Print(" size="); PrintS32(sz);
                Print(" ack="); PrintS32((int)ack); Print("\r\n");
            }
            else Print("A: FAIL no-message\r\n");

            int bCode = Syscall.Wait(pidB);

            // B. unauthorized peer (no grant): both must be denied.
            int pidC = SpawnPeer("unauth", h);
            int cCode = Syscall.Wait(pidC);
            Print("A: unauth exit="); PrintS32(cCode); Print("\r\n");

            // C. revoke B's Subscribe, then a fresh peer must be denied.
            long rv = Syscall.RevokeTopicPermission(h, (ulong)pidB, Syscall.AclSubscribe);
            Print("A: revokeB="); PrintS32((int)rv); Print("\r\n");
            int pidB2 = SpawnPeer("resub", h);
            int r2Code = Syscall.Wait(pidB2);
            Print("A: resub exit="); PrintS32(r2Code); Print("\r\n");

            // D. owner-exit destroys a dynamic topic (validated by sub2 marker).
            int pidO = SpawnPeer("owner2", 0);
            int oCode = Syscall.Wait(pidO);
            Print("A: owner2 exit="); PrintS32(oCode); Print("\r\n");
            Syscall.Sleep(300); // let the orphaned sub2 observe ENOENT and print

            bool ok = got && ack == Ok && g == Ok && rv == Ok
                      && s == Ok && bCode == 0 && cCode == 0 && r2Code == 0 && oCode == 0;
            if (ok) Syscall.PrintString("E2E:PASS\r\n");
            else Syscall.PrintString("E2E:FAIL\r\n");
            Syscall.Exit(ok ? 0 : 1);
        }

        private static void Fail(string what)
        {
            Print("A: FAIL "); Print(what); Print("\r\n");
            Syscall.PrintString("E2E:FAIL\r\n");
            Syscall.Exit(1);
        }

        // Spawn TIpcPeer.EXE with "<role> <hi> <lo>" (or "<role>" when h==0).
        private static int SpawnPeer(string role, ulong h)
        {
            var path = stackalloc byte[32];
            Lit(path, "A:\\OSB\\BIN\\TIpcPeer.EXE");
            var arg = stackalloc byte[48];
            int alen = BuildArg(arg, role, h);
            var req = new Syscall.SpawnReq
            {
                PathPtr = (ulong)path,
                PathLen = (uint)StrLen(path),
                ArgsPtr = alen > 0 ? (ulong)arg : 0,
                ArgsLen = (uint)alen,
                StdinHandle = -1,
                StdoutHandle = -1
            };
            return Syscall.SpawnPath(&req);
        }

        private static int BuildArg(byte* dst, string role, ulong h)
        {
            int n = 0;
            fixed (char* p = role)
                for (int k = 0; k < role.Length; k++) dst[n++] = (byte)p[k];
            if (h != 0)
            {
                dst[n++] = (byte)' ';
                n += Fmt.U32((char*)(dst + n), (uint)(h >> 32));
                dst[n++] = (byte)' ';
                n += Fmt.U32((char*)(dst + n), (uint)h);
            }
            return n;
        }

        private static void Print(string s)
        {
            fixed (char* p = s) Syscall.Print(p, s.Length);
        }

        private static void PrintU64(ulong v)
        {
            var b = stackalloc char[16];
            int n = Fmt.U32(b, (uint)(v >> 32));
            Syscall.Print(b, n);
            Syscall.PrintString(":");
            n = Fmt.U32(b, (uint)v);
            Syscall.Print(b, n);
        }

        private static void PrintS32(int v)
        {
            var b = stackalloc char[16];
            int n = Fmt.S32(b, v);
            Syscall.Print(b, n);
        }

        private static int StrLen(byte* s) { int n = 0; while (s[n] != 0) n++; return n; }

        private static void Lit(byte* dst, string s)
        {
            fixed (char* p = s)
                for (int k = 0; k < s.Length; k++) dst[k] = (byte)p[k];
        }
    }
}