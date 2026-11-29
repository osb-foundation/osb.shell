using OsbKT;

namespace Osb.Tests
{
    // TIpcPeer: a real Ring 3 process used by the Card 3.1 Phase 3D IPC E2E
    // fixture. Spawned by TIpcOwner with an argument string:
    //     "<role> <hi> <lo>"   where topic handle = (hi << 32) | lo
    //     "owner2"             (no handle)
    // Roles:
    //   subpub <hi> <lo>  subscribe (retry until granted), then publish a stream
    //   unauth <hi> <lo>  subscribe + publish, both must be denied (EACCES)
    //   resub  <hi> <lo>  subscribe must be denied after the owner revoked it
    //   owner2            create topic T2, spawn sub2 with its handle, then EXIT
    //                     (owner exit must destroy T2)
    //   sub2   <hi> <lo>  subscribe must fail with ENOENT once owner2 has exited
    // Every operation goes through the public OSBKT ABI v11 wrappers.
    internal static unsafe class Program
    {
        private const long Eacces = -3;
        private const long Enoent = -4;

        private static void Main()
        {
            var ab = stackalloc byte[160];
            int n = Syscall.GetArgs(ab, 159);
            int sp = -1;
            for (int i = 0; i < n; i++) if (ab[i] == (byte)' ') { sp = i; break; }
            string role = sp < 0 ? Tok(ab, 0, n) : Tok(ab, 0, sp);
            ulong h = 0;
            if (sp >= 0)
            {
                int p = sp + 1;
                uint hi = ParseU32(ab, ref p, n);
                uint lo = ParseU32(ab, ref p, n);
                h = ((ulong)hi << 32) | lo;
            }

            if (role == "subpub") SubPub(h);
            else if (role == "unauth") Unauth(h);
            else if (role == "resub") Resub(h);
            else if (role == "owner2") Owner2();
            else if (role == "sub2") Sub2(h);
            else { Syscall.PrintString("PEER: bad role\r\n"); Syscall.Exit(2); }
        }

        private static void SubPub(ulong h)
        {
            Print("PEER subpub pid="); PrintU64(Syscall.GetPid());
            Print(" h="); PrintU64(h);
            int s = -1;
            for (int i = 0; i < 4000; i++)
            {
                s = (int)Syscall.Subscribe(h);
                if (s == 0) break;
                if (s != Eacces && s != Enoent) break;
                Syscall.Sleep(1);
            }
            Print(" sub="); PrintS32(s); Print("\r\n");
            if (s == 0)
            {
                var payload = new byte[] { (byte)'P', (byte)'I', (byte)'N', (byte)'G' };
                for (int i = 0; i < 100; i++) { Syscall.Publish(h, payload); Syscall.Sleep(1); }
                Syscall.PrintString("PEER subpub published\r\n");
            }
            Syscall.Exit(s == 0 ? 0 : 1);
        }

        private static void Unauth(ulong h)
        {
            int s = (int)Syscall.Subscribe(h);
            var payload = new byte[] { (byte)'X' };
            long p = Syscall.Publish(h, payload);
            Print("PEER unauth pid="); PrintU64(Syscall.GetPid());
            Print(" sub="); PrintS32(s);
            Print(" pub="); PrintS32((int)p); Print("\r\n");
            Syscall.Exit(s == Eacces && p == Eacces ? 0 : 1);
        }

        private static void Resub(ulong h)
        {
            int s = (int)Syscall.Subscribe(h);
            Print("PEER resub pid="); PrintU64(Syscall.GetPid());
            Print(" sub="); PrintS32(s); Print("\r\n");
            Syscall.Exit(s == Eacces ? 0 : 1);
        }

        private static void Owner2()
        {
            long h = Syscall.CreateTopic("T2");
            Print("PEER owner2 pid="); PrintU64(Syscall.GetPid());
            Print(" h2="); PrintU64((ulong)h); Print("\r\n");
            if (h < 0) { Syscall.Exit(1); }
            var path = stackalloc byte[32];
            Lit(path, "A:\\OSB\\BIN\\TIpcPeer.EXE");
            var arg = stackalloc byte[40];
            int alen = BuildArg(arg, "sub2", (ulong)h);
            var req = new Syscall.SpawnReq
            {
                PathPtr = (ulong)path,
                PathLen = (uint)StrLen(path),
                ArgsPtr = alen > 0 ? (ulong)arg : 0,
                ArgsLen = (uint)alen,
                StdinHandle = -1,
                StdoutHandle = -1
            };
            int child = Syscall.SpawnPath(&req);
            Print("PEER owner2 child="); PrintS32(child); Print("\r\n");
            Syscall.Exit(child >= 0 ? 0 : 1);
        }

        private static void Sub2(ulong h)
        {
            int s = -1;
            for (int i = 0; i < 4000; i++)
            {
                s = (int)Syscall.Subscribe(h);
                if (s == Enoent || s == 0) break;
                Syscall.Sleep(1);
            }
            Print("PEER sub2 pid="); PrintU64(Syscall.GetPid());
            Print(" sub="); PrintS32(s); Print("\r\n");
            Syscall.Exit(s == Enoent ? 0 : 1);
        }

        // ---- helpers ----

        private static string Tok(byte* s, int start, int len)
        {
            if (len == 6 && Eq(s, start, "subpub")) return "subpub";
            if (len == 6 && Eq(s, start, "unauth")) return "unauth";
            if (len == 5 && Eq(s, start, "resub")) return "resub";
            if (len == 6 && Eq(s, start, "owner2")) return "owner2";
            if (len == 4 && Eq(s, start, "sub2")) return "sub2";
            return "?";
        }

        private static bool Eq(byte* s, int start, string lit)
        {
            fixed (char* p = lit)
                for (int k = 0; k < lit.Length; k++)
                    if (s[start + k] != (byte)p[k]) return false;
            return true;
        }

        // Parse one decimal u32 starting at *p, advancing *p past the digits.
        private static uint ParseU32(byte* s, ref int p, int end)
        {
            while (p < end && s[p] == (byte)' ') p++;
            uint v = 0;
            while (p < end && s[p] >= (byte)'0' && s[p] <= (byte)'9')
                v = v * 10 + (uint)(s[p++] - (byte)'0');
            return v;
        }

        private static int BuildArg(byte* dst, string role, ulong h)
        {
            int n = 0;
            fixed (char* p = role)
                for (int k = 0; k < role.Length; k++) dst[n++] = (byte)p[k];
            dst[n++] = (byte)' ';
            n += Fmt.U32((char*)(dst + n), (uint)(h >> 32));
            dst[n++] = (byte)' ';
            n += Fmt.U32((char*)(dst + n), (uint)h);
            return n;
        }

        private static void Print(string s)
        {
            fixed (char* p = s) Syscall.Print(p, s.Length);
        }

        // Print a u64 as "<hi>:<lo>" (two u32 decimals) — no custom formatter.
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