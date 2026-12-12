using OsbKT;

namespace Osb.Tests
{
    // Tests MEMGROW (11h) - memory allocation in 2 MiB steps.
    internal static unsafe class Program
    {
        private static void Main()
        {
            // Query current limit (RDI = 0)
            long current = Syscall.MemGrow(0);
            if (current < 0)
            {
                Syscall.PrintString("TMEMCGROW: Query failed, code=");
                PrintLong(current);
                Syscall.PrintString("\r\n");
                Syscall.Exit(1);
            }
            Syscall.PrintString("TMEMCGROW: Current frames=");
            PrintLong(current);
            Syscall.PrintString("\r\n");

            // Request 512 frames (2 MiB)
            long result = Syscall.MemGrow(512);
            if (result <= 0)
            {
                Syscall.PrintString("TMEMCGROW: Alloc 512 failed, code=");
                PrintLong(result);
                Syscall.PrintString("\r\n");
                Syscall.Exit(1);
            }
            Syscall.PrintString("TMEMCGROW: Alloc 512 ok, baseVA=0x");
            PrintHex((ulong)result);
            Syscall.PrintString("\r\n");

            // Verify new limit
            long newLimit = Syscall.MemGrow(0);
            if (newLimit != current + 512)
            {
                Syscall.PrintString("TMEMCGROW: Limit mismatch: ");
                PrintLong(newLimit);
                Syscall.PrintString(" expected ");
                PrintLong(current + 512);
                Syscall.PrintString("\r\n");
                Syscall.Exit(1);
            }
            Syscall.PrintString("TMEMCGROW: Limit verify ok\r\n");

            // Request another 512 frames
            result = Syscall.MemGrow(512);
            if (result <= 0)
            {
                Syscall.PrintString("TMEMCGROW: Alloc 512 again failed, code=");
                PrintLong(result);
                Syscall.PrintString("\r\n");
                Syscall.Exit(1);
            }
            Syscall.PrintString("TMEMCGROW: Alloc 512 again ok, baseVA=0x");
            PrintHex((ulong)result);
            Syscall.PrintString("\r\n");

            // Test EINVAL: not multiple of 512
            result = Syscall.MemGrow(100);
            if (result != -5) // EINVAL
            {
                Syscall.PrintString("TMEMCGROW: EINVAL check failed, code=");
                PrintLong(result);
                Syscall.PrintString(" expected -5\r\n");
                Syscall.Exit(1);
            }
            Syscall.PrintString("TMEMCGROW: EINVAL (not multiple of 512) ok\r\n");

            // Test EINVAL: exceeds per-process limit (4096 frames = 16 MiB)
            // current + 512 + 512 = current + 1024. Try to add enough to exceed 4096.
            long remaining = 4096 - newLimit - 512;
            if (remaining > 0)
            {
                result = Syscall.MemGrow((int)(remaining + 512)); // exceed limit
                if (result != -5) // EINVAL
                {
                    Syscall.PrintString("TMEMCGROW: EINVAL limit check failed, code=");
                    PrintLong(result);
                    Syscall.PrintString(" expected -5\r\n");
                    Syscall.Exit(1);
                }
                Syscall.PrintString("TMEMCGROW: EINVAL (exceeds limit) ok\r\n");
            }

            Syscall.PrintString("TMEMCGROW: ALL TESTS PASS\r\n");
            Syscall.Exit(0);
        }

        private static void PrintLong(long value)
        {
            var buf = stackalloc char[24];
            int n;
            if (value == 0)
            {
                buf[0] = '0';
                n = 1;
            }
            else if (value < 0)
            {
                buf[0] = '-';
                n = 1 + FormatUDec(buf + 1, (ulong)(-value));
            }
            else
            {
                n = FormatUDec(buf, (ulong)value);
            }
            Syscall.Print(buf, n);
        }

        // Format an unsigned 64-bit value as decimal digits, returns char count.
        private static int FormatUDec(char* buf, ulong value)
        {
            var tmp = stackalloc char[24];
            int i = 0;
            if (value == 0) { tmp[i++] = '0'; }
            else { while (value > 0) { tmp[i++] = (char)('0' + (int)(value % 10)); value /= 10; } }
            int n = 0;
            while (i > 0) buf[n++] = tmp[--i];
            return n;
        }

        private static void PrintHex(ulong value)
        {
            var buf = stackalloc char[18];
            buf[0] = '0';
            buf[1] = 'x';
            for (int i = 0; i < 16; i++)
            {
                int nib = (int)((value >> ((15 - i) * 4)) & 0xF);
                buf[2 + i] = (char)(nib < 10 ? '0' + nib : 'a' + nib - 10);
            }
            Syscall.Print(buf, 18);
        }
    }
}