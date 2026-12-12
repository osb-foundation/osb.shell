using OsbKT;

namespace Osb.Tests
{
    // Tests MEMGROW (11h) - memory allocation in 2 MiB steps.
    internal static unsafe class Program
    {
        private static void Main()
        {
            // Query initial frame count (RDI = 0)
            long current = Syscall.MemGrow(0);
            if (current < 0)
            {
                Syscall.PrintString("TMEMCGROW: Query failed, code=");
                PrintLong(current);
                Syscall.PrintString("\r\n");
                Syscall.Exit(1);
            }
            Syscall.PrintString("TMEMCGROW: Initial frames=");
            PrintLong(current);
            Syscall.PrintString("\r\n");

            // Arena alignment: 2 MiB = 0x200000 (Layout.ArenaAlign)
            const ulong ArenaAlign = 0x200000UL;

            ulong prevBaseVa = 0UL;
            bool first = true;

            // Grow in exactly 512-frame (2 MiB) steps until we hit the
            // per-process limit of 4096 frames (16 MiB).
            for (int seg = 0; seg < 8; seg++)
            {
                long result = Syscall.MemGrow(512);
                if (result <= 0)
                {
                    Syscall.PrintString("TMEMCGROW: Alloc 512 segment ");
                    Syscall.PrintString(seg.ToString());
                    Syscall.PrintString(" failed, code=");
                    PrintLong(result);
                    Syscall.PrintString("\r\n");
                    Syscall.Exit(1);
                }
                // Every successful return is a positive 64-bit base VA.
                CheckPositive(result);
                // Verify contiguity: each segment advances by ArenaAlign.
                if (!first)
                {
                    Check((ulong)result == prevBaseVa + ArenaAlign,
                        "TMEMCGROW: segments not contiguous at 2 MiB");
                }
                prevBaseVa = (ulong)result;
                first = false;
                Syscall.PrintString("TMEMCGROW: Segment ");
                Syscall.PrintString(seg.ToString());
                Syscall.PrintString(" ok, baseVA=0x");
                PrintHex((ulong)result);
                Syscall.PrintString("\r\n");

                // Verify the limit query reflects the growth.
                long newLimit = Syscall.MemGrow(0);
                if (newLimit != current + 512 * (seg + 1))
                {
                    Syscall.PrintString("TMEMCGROW: Limit mismatch after segment ");
                    Syscall.PrintString(seg.ToString());
                    Syscall.PrintString(": ");
                    PrintLong(newLimit);
                    Syscall.PrintString(" expected ");
                    PrintLong(current + 512 * (seg + 1));
                    Syscall.PrintString("\r\n");
                    Syscall.Exit(1);
                }
            }

            // At 4096 frames, one more 512-frame request must be rejected
            // with -5 EINVAL (exceeds per-process limit).
            long overLimit = Syscall.MemGrow(512);
            if (overLimit != -5)
            {
                Syscall.PrintString("TMEMCGROW: Over-limit check failed, code=");
                PrintLong(overLimit);
                Syscall.PrintString(" expected -5\r\n");
                Syscall.Exit(1);
            }
            Syscall.PrintString("TMEMCGROW: Over-limit rejection ok\r\n");

            // Verify the limit query still reports 4096 after rejection.
            long stillLimit = Syscall.MemGrow(0);
            if (stillLimit != 4096)
            {
                Syscall.PrintString("TMEMCGROW: Limit after rejection=");
                PrintLong(stillLimit);
                Syscall.PrintString(" expected 4096\r\n");
                Syscall.Exit(1);
            }
            Syscall.PrintString("TMEMCGROW: Limit after rejection ok\r\n");

            Syscall.PrintString("TMEMCGROW: ALL TESTS PASS\r\n");
            Syscall.Exit(0);
        }

        // Verify a signed 64-bit value is positive (a valid base VA).
        private static void CheckPositive(long value)
        {
            if (value <= 0)
            {
                Syscall.PrintString("TMEMCGROW: non-positive base VA=");
                PrintLong(value);
                Syscall.PrintString("\r\n");
                Syscall.Exit(1);
            }
        }

        // Simple check helper: prints failure and exits if condition is false.
        private static void Check(bool condition, string message)
        {
            if (!condition)
            {
                Syscall.PrintString("TMEMCGROW: CHECK FAILED: ");
                Syscall.PrintString(message);
                Syscall.PrintString("\r\n");
                Syscall.Exit(1);
            }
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