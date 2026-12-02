using OsbKT;

namespace Osb.Shell.Userspace
{
    // Slice 3 environment helpers: $VAR expansion for the command line.
    // All values come from the kernel through 63h GETENV (per-session store;
    // see osbkt/docs/ABI.md v5). No GC allocations: every buffer is a
    // stackalloc.
    //
    // Expansion rules (legacy parity, Osb.Kernel.Shell.Environment.Expand):
    //   * $NAME (letters/digits/underscore) is replaced by its value;
    //   * an undefined name round-trips literally;
    //   * a lone '$' at the end stays '$'.
    internal static unsafe class Env
    {
        public const int ExpandCap = 256;   // line expansion buffer
        public const int ValueCap = 256;    // one variable's value

        // Reads NAME (char*, not NUL-terminated) into buf. Returns the byte
        // length (0 for a defined-but-empty value), -4 when undefined, or
        // another negative error from the kernel.
        public static int Get(char* name, int nameLen, byte* buf, int cap)
        {
            if (nameLen <= 0) return 0;
            if (nameLen > 63) nameLen = 63;
            var nbuf = stackalloc byte[64];
            for (int k = 0; k < nameLen; k++) nbuf[k] = (byte)name[k];
            return Syscall.GetEnv(nbuf, nameLen, buf, cap);
        }

        public static int Get(char* name, int nameLen, char* dst, int cap)
        {
            var vbuf = stackalloc byte[ValueCap];
            int n = Get(name, nameLen, vbuf, ValueCap);
            if (n <= 0) return n;
            if (n > cap - 1) n = cap - 1;
            for (int k = 0; k < n; k++) dst[k] = (char)vbuf[k];
            return n;
        }

        // Expands $VAR references in src into dst; returns the new length.
        public static int Expand(char* src, int slen, char* dst, int dcap)
        {
            int o = 0;
            int i = 0;
            char* nm = stackalloc char[64];
            var vbuf = stackalloc byte[ValueCap];
            while (i < slen && o < dcap - 1)
            {
                if (src[i] != '$') { dst[o++] = src[i++]; continue; }
                if (i + 1 >= slen) { dst[o++] = '$'; i++; continue; }
                char n0 = src[i + 1];
                bool ident = (n0 >= 'A' && n0 <= 'Z') || (n0 >= 'a' && n0 <= 'z') || n0 == '_';
                if (!ident) { dst[o++] = '$'; i++; continue; }
                int st = i + 1;
                int j = st;
                while (j < slen && (((src[j] >= 'A' && src[j] <= 'Z') || (src[j] >= 'a' && src[j] <= 'z') ||
                                     (src[j] >= '0' && src[j] <= '9') || src[j] == '_'))) j++;
                int nameLen = j - st;
                for (int k = 0; k < nameLen && k < 63; k++) nm[k] = src[st + k];
                int vl = Get(nm, nameLen, vbuf, ValueCap);
                if (vl >= 0)
                {
                    for (int k = 0; k < vl && o < dcap - 1; k++) dst[o++] = (char)vbuf[k];
                    i = j;
                    continue;
                }
                dst[o++] = '$';
                i++;
            }
            dst[o] = '\0';
            return o;
        }
    }
}