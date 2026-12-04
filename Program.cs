using OsbKT;

namespace Osb.Shell.Userspace
{
    // Phase 1c/2 shell: kernel-owned session identity plus the slice-2 line
    // editor. Verifies the kernel ABI (>= 4), runs the login flow, then a
    // command loop with the canonical OSB prompt `[@]` ("At OSB"). Commands: WHOAMI, LOGIN,
    // LOGOUT, SUDO <cmd>, ECHO <text>, HISTORY [N], EXIT, plus "(:N)" history
    // recall. Editing (arrows/Home/End/Delete/Backspace), Up/Down history and
    // TAB completion are handled by LineEditor/History/Completion; dispatch is
    // table-driven (Commands). Zero GC allocations (stack buffers only; osbkt
    // is called through its byte*/SpawnReq overloads).
    internal static unsafe partial class Program
    {
        private const int LineCap = 128;
        private const int NameCap = 32;
        private const int CwdCap = 256;
        private static void Main()
        {
            if (Syscall.GetABI() < Syscall.AbiVersion)
            {
                Syscall.PrintString("SHELL: kernel ABI too old (need >= ");
                PrintUShort(Syscall.AbiVersion);
                Syscall.PrintString("), halting.\r\n");
                return;
            }
            Commands.Init();
            I18nCatalog.LoadCatalogs();
            Login(null, 0);
            ResolveAndSetEffectiveLanguage();
            Session();   // returns only on EXIT (which exits the process)
        }
        // Interactive login: "login:" and, for password-protected accounts,
        // "Password:" (no echo). The kernel decides whether a password is
        // needed: we try an empty password first; a -3 means either an unknown
        // user or a user that has a password, so we prompt and retry (the two
        // cases stay indistinguishable to the caller — no user enumeration).
        private static void DoLogout(char* line, int len)
        {
            int i = 6;   // skip "LOGOUT"
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
                {
                    int effLang = I18nCatalog.GetEffectiveLanguage();
                    Syscall.PrintString("LOGOUT");
                    fixed (char* key = "shell.help.logout")
                    {
                        I18nCatalog.PrintKey(effLang, key, 18);
                    }
                    Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    Syscall.PrintString("/?");
                    fixed (char* key = "shell.help.cmd_suffix")
                    {
                        I18nCatalog.PrintKey(effLang, key, 16);
                    }
                    Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    return;
                }
            }
            HistoryPersistence.Disable();
            Syscall.Logout();
            Login(line, len);
        }
        // Command loop. Each line is read with the full line editor (history +
        // completion), then "(:N)" recall is honoured, the line is recorded in
        // history, and the first matching command runs.
        private static void Dispatch(char* line, int len)
        {
            int s = 0;
            while (s < len && line[s] == ' ') s++;
            int e = s;
            while (e < len && line[e] != ' ') e++;
            int nameLen = e - s;

            // Narrow the first token to bytes (osbkt path arguments are B1
            // byte strings; the source line is UTF-16 char*).
            var name = stackalloc byte[128];
            int nb = nameLen > 127 ? 127 : nameLen;
            for (int k = 0; k < nb; k++) name[k] = (byte)line[s + k];

            // Current-directory .OSL wins over internal Shell commands
            // (extensionless names only).
            if (nb > 0 && !External.HasExt(name, nb))
            {
                int argS = e;
                while (argS < len && line[argS] == ' ') argS++;
                int argLen = len - argS;
                var args = stackalloc byte[128];
                int ab = argLen > 127 ? 127 : argLen;
                for (int k = 0; k < ab; k++) args[k] = (byte)line[argS + k];
                if (External.TryOslInCwd(name, nb, args, ab)) return;
            }

            int id = Commands.Identify(line, len);
            switch (id)
            {
                case Commands.EXIT:
                    Syscall.PrintString("bye\r\n");
                    Syscall.Exit(0);
                    return;
                case Commands.WHOAMI: DoWhoAmI(line, len); return;
                case Commands.LOGIN: Login(line, len); return;
                case Commands.LOGOUT: DoLogout(line, len); return;
                case Commands.SUDO: DoSudo(line, len); return;
                case Commands.HISTORY: DoHistory(line, len); return;
                case Commands.ECHO: DoEcho(line, len); return;
                case Commands.SET: DoSet(line, len); return;
                case Commands.DIR: FileCommands.DoDir(line, len); return;
                case Commands.CD: FileCommands.DoCd(line, len); return;
                case Commands.PWD: FileCommands.DoPwd(line, len); return;
                case Commands.TYPE: FileCommands.DoType(line, len); return;
                case Commands.SIZE: FileCommands.DoSize(line, len); return;
                case Commands.MD: FileCommands.DoMd(line, len); return;
                case Commands.RD: FileCommands.DoRd(line, len); return;
                case Commands.DEL: FileCommands.DoDel(line, len); return;
                case Commands.REN: FileCommands.DoRen(line, len); return;
                case Commands.COPY: FileCommands.DoCopy(line, len); return;
                case Commands.LN: FileCommands.DoLn(line, len); return;
                case Commands.TRASH: FileCommands.DoTrash(line, len); return;
                case Commands.VER: DoVer(line, len); return;
                case Commands.HELP: DoHelp(line, len); return;
                case Commands.CLS: DoCls(line, len); return;
                case Commands.MEM: DoMem(line, len); return;
                case Commands.REBOOT: DoReboot(line, len); return;
                case Commands.TIME: DoTime(line, len); return;
                case Commands.DATE: DoDate(line, len); return;
                case Commands.TICKS: DoTicks(line, len); return;
                case Commands.SLEEP: DoSleep(line, len); return;
                case Commands.USER: DoUser(line, len); return;
                case Commands.CHOWN: DoChown(line, len); return;
                case Commands.CHMOD: DoChmod(line, len); return;
                case Commands.CONFIG: ConfigCommands.DoConfig(line, len); return;
                case Commands.TASK: DoTask(line, len); return;
                case Commands.KILL: DoKill(line, len); return;
                case Commands.WAIT: DoWait(line, len); return;
                case Commands.TAB: DoTab(line, len); return;
                case Commands.SPAWN: DoSpawn(line, len); return;
                default:
                    // Unknown first token: an external program (C3). A known
                    // but not-yet-implemented command (NONE) just re-prompts.
                    if (id < 0) External.Run(line, len);
                    return;
            }
        }

        private static void DoWhoAmI(char* line, int len)
        {
            int i = 6;   // skip "WHOAMI"
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
                {
                    Syscall.PrintString("WHOAMI [show current user name]\r\n");
                    Syscall.PrintString("/? [show this help]\r\n");
                    return;
                }
            }
            var buf = stackalloc byte[NameCap];
            int n = Syscall.WhoAmI(buf, NameCap);
            if (n < 0) n = 0;
            Syscall.Write(buf, n);
            Syscall.PutChar('\r'); Syscall.PutChar('\n');
        }

        // ECHO [text]: prints the text after "ECHO" (leading spaces skipped).
        private static void DoEcho(char* line, int len)
        {
            int i = 4;   // skip "ECHO"
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
                {
                    int effLang = I18nCatalog.GetEffectiveLanguage();
                    Syscall.PrintString("ECHO [text]");
                    fixed (char* key = "shell.help.echo")
                    {
                        I18nCatalog.PrintKey(effLang, key, 14);
                    }
                    Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    Syscall.PrintString("/?");
                    fixed (char* key = "shell.help.cmd_suffix")
                    {
                        I18nCatalog.PrintKey(effLang, key, 16);
                    }
                    Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    return;
                }
            }
            if (i < len) Syscall.Print(line + i, len - i);
            Syscall.PutChar('\r'); Syscall.PutChar('\n');
        }

        // HISTORY [N|text]: list history entries. Legacy behavior:
//   HISTORY           - last 100 entries
//   HISTORY N         - last N entries (N > 0)
//   HISTORY text      - filter by command prefix (case-insensitive)
// After listing, prompts for entry number to re-execute.
// Pagination: 20 entries per page.
        private static void DoHistory(char* line, int len)
        {
            int effLang = I18nCatalog.GetEffectiveLanguage();
            int i = 7;        // skip "HISTORY"
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
                {
                    Syscall.PrintString("HISTORY [N|text]");
                    fixed (char* key = "shell.help.history")
                    {
                        I18nCatalog.PrintKey(effLang, key, 20);
                    }
                    Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    Syscall.PrintString("  default: last 100 entries\r\n");
                    Syscall.PrintString("  N: show last N entries\r\n");
                    fixed (char* key = "shell.help.history_n")
                    {
                        I18nCatalog.PrintKey(effLang, key, 17);
                    }
                    Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    Syscall.PrintString("  text: filter by command prefix\r\n");
                    fixed (char* key = "shell.help.history_filter")
                    {
                        I18nCatalog.PrintKey(effLang, key, 27);
                    }
                    Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    Syscall.PrintString("/?");
                    fixed (char* key = "shell.help.cmd_suffix")
                    {
                        I18nCatalog.PrintKey(effLang, key, 16);
                    }
                    Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    return;
                }
            }

            int total = History.Count;
            if (total == 0)
            {
                fixed (char* key = "shell.history.empty")
                {
                    I18nCatalog.PrintKey(effLang, key, 25);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }

            // Determine display mode
            bool isFilter = false;
            int requestedCount = 100;
            var filterBuf = stackalloc char[History.LineCap];
            int filterLen = 0;

            if (i < len)
            {
                // Check if it's a number
                if (line[i] >= '0' && line[i] <= '9')
                {
                    int n = 0;
                    bool anyDigit = false;
                    while (i < len && line[i] >= '0' && line[i] <= '9')
                    {
                        n = n * 10 + (line[i] - '0');
                        i++;
                        anyDigit = true;
                    }
                    if (anyDigit && n > 0)
                    {
                        requestedCount = n;
                    }
                    else
                    {
                        requestedCount = 100;
                    }
                }
                else
                {
                    // Filter by prefix
                    isFilter = true;
                    while (i < len && filterLen < History.LineCap - 1)
                    {
                        filterBuf[filterLen++] = line[i++];
                    }
                    filterBuf[filterLen] = '\0';
                }
            }

            // Collect entries to display (in chronological order)
            var displayIndices = stackalloc int[History.MaxEntries];
            int displayCount = 0;

            if (isFilter)
            {
                // Filter by prefix (case-insensitive)
                var entryBuf = stackalloc char[History.LineCap];
                for (int idx = 0; idx < total; idx++)
                {
                    int elen;
                    History.CopyVisible(idx, entryBuf, out elen);
                    if (elen <= 0) continue;

                    // Check if entry starts with filter (case-insensitive)
                    bool match = elen >= filterLen;
                    for (int k = 0; match && k < filterLen; k++)
                    {
                        char a = entryBuf[k];
                        char b = filterBuf[k];
                        if (a >= 'a' && a <= 'z') a -= (char)32;
                        if (b >= 'a' && b <= 'z') b -= (char)32;
                        if (a != b) match = false;
                    }
                    if (match)
                    {
                        displayIndices[displayCount++] = idx;
                    }
                }
                if (displayCount == 0)
                {
                    fixed (char* key = "shell.history.no_match")
                    {
                        // Use PrintKeyFmt with filterBuf as the format value
                        I18nCatalog.PrintKeyFmt(effLang, key, 23, filterBuf, filterLen);
                    }
                    Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    return;
                }
            }
            else
            {
                // Last N entries
                int count = requestedCount < total ? requestedCount : total;
                int start = total - count;
                for (int idx = start; idx < total; idx++)
                {
                    displayIndices[displayCount++] = idx;
                }
            }

            // Display with pagination (20 per page)
            const int pageSize = 20;
            var numBuf = stackalloc char[8];
            var cmdBuf = stackalloc char[History.LineCap];

            for (int d = 0; d < displayCount; d++)
            {
                int idx = displayIndices[d];
                int entryNum = History.NumberOf(idx);

                int nlen = Fmt.U32(numBuf, (uint)entryNum);
                for (int k = nlen; k < 5; k++) Syscall.PutChar(' ');
                Syscall.Print(numBuf, nlen);
                Syscall.PrintString("  ");

                int clen;
                History.CopyVisible(idx, cmdBuf, out clen);
                Syscall.Print(cmdBuf, clen);
                Syscall.PutChar('\r'); Syscall.PutChar('\n');

                // Pagination
                if ((d + 1) % pageSize == 0 && d + 1 < displayCount)
                {
                    fixed (char* key = "shell.history.press_enter")
                    {
                        I18nCatalog.PrintKey(effLang, key, 33);
                    }
                    // Wait for Enter
                    var dummy = stackalloc char[1];
                    LineEditor.Read(null, 0, dummy, 1, true, false);
                }
            }
        }

        // SUDO <cmd>: elevate, run the external program, de-elevates. A
        // non-sudoer gets the legacy message and nothing runs.
        private static void DoSudo(char* line, int len)
        {
            int i = 5;   // skip "SUDO "
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
                {
                    int effLang = I18nCatalog.GetEffectiveLanguage();
                    Syscall.PrintString("SUDO <command>");
                    fixed (char* key = "shell.help.sudo")
                    {
                        I18nCatalog.PrintKey(effLang, key, 16);
                    }
                    Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    Syscall.PrintString("/?");
                    fixed (char* key = "shell.help.cmd_suffix")
                    {
                        I18nCatalog.PrintKey(effLang, key, 16);
                    }
                    Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    return;
                }
            }
            if (i >= len)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.sudo.usage")
                {
                    I18nCatalog.PrintKey(effLang, key, 19);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }

            // SUDO CONFIG runs in-process (global scope) rather than being
            // spawned, so it can persist to A:\OSB\CONF\I18N.CONF.
            if (ConfigCommands.TryHandleSudoConfig(line, i, len)) return;

            // Password prompt unless already root.
            var who = stackalloc byte[NameCap];
            int wn = Syscall.WhoAmI(who, NameCap);
            bool isRoot = wn == 4 && who[0] == (byte)'r' && who[1] == (byte)'o'
                       && who[2] == (byte)'o' && who[3] == (byte)'t';
            if (!isRoot)
            {
                var passP = stackalloc char[11];
                int ppLen = CopyLit(passP, "Password: ");   // 10
                var pass = stackalloc char[NameCap];
                int plen = LineEditor.Read(passP, ppLen, pass, NameCap, false, false);
                Syscall.PutChar('\n');
                if (plen < 0) { 
                    int effLang = I18nCatalog.GetEffectiveLanguage();
                    fixed (char* key = "shell.sudo.aborted")
                    {
                        I18nCatalog.PrintKey(effLang, key, 15);
                    }
                    Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    return; 
                }
                var pbuf = stackalloc byte[NameCap];
                Narrow(pass, pbuf, plen);
                // verify password by re-logging in as the current user
                var nbuf = stackalloc byte[NameCap];
                Narrow((char*)who, nbuf, wn);
                if (Syscall.Login(nbuf, wn, pbuf, plen) != 0)
                {
                    int effLang = I18nCatalog.GetEffectiveLanguage();
                    fixed (char* key = "shell.sudo.password_incorrect")
                    {
                        I18nCatalog.PrintKey(effLang, key, 25);
                    }
                    Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    return;
                }
            }

            if (Syscall.Sudo() != 0) { 
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.sudo.not_sudoer")
                {
                    I18nCatalog.PrintKey(effLang, key, 30);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return; 
            }

            int pid = SpawnCmd(line + i, len - i);
            if (pid < 0) { 
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.sudo.cannot_run")
                {
                    I18nCatalog.PrintKey(effLang, key, 23);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
            }
            else Syscall.Wait(pid);
            Syscall.EndSudo();
        }

        // Spawn an external program given the raw command bytes (a DOS path).
        // Builds a SpawnReq on the stack (zero GC allocations).
        private static int SpawnCmd(char* cmd, int clen)
        {
            return SpawnCmdHandles(cmd, clen, -1, -1);
        }

        // Spawn with custom stdin/stdout handles (for pipes).
        private static int SpawnCmdHandles(char* cmd, int clen, int stdinHandle, int stdoutHandle)
        {
            var path = stackalloc byte[260];
            int n = clen < 260 ? clen : 260;
            for (int k = 0; k < n; k++) path[k] = (byte)cmd[k];
            var req = new Syscall.SpawnReq
            {
                PathPtr = (ulong)path,
                PathLen = (uint)n,
                ArgsPtr = 0,
                ArgsLen = 0,
                StdinHandle = stdinHandle,
                StdoutHandle = stdoutHandle
            };
            return Syscall.SpawnPath(&req);
        }

        // SET [NAME[=VALUE]]: no args lists all, NAME lists matching entries,
        // NAME=VALUE defines/redefines. Over 63h/64h (ABI v5).
        private static void DoSet(char* line, int len)
        {
            int i = 3;   // skip "SET"
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
                {
                    int effLang = I18nCatalog.GetEffectiveLanguage();
                    Syscall.PrintString("SET [NAME[=VALUE]]");
                    fixed (char* key = "shell.help.set")
                    {
                        I18nCatalog.PrintKey(effLang, key, 13);
                    }
                    Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    Syscall.PrintString("/?");
                    fixed (char* key = "shell.help.cmd_suffix")
                    {
                        I18nCatalog.PrintKey(effLang, key, 16);
                    }
                    Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    return;
                }
            }
            if (i >= len) { ListEnv(null, 0); return; }
            int eq = i;
            while (eq < len && line[eq] != '=') eq++;
            if (eq >= len) { ListEnv(line + i, len - i); return; }

            int nl = eq - i;
            int vs = eq + 1;
            int vl = len - vs;
            var nb = stackalloc byte[64];
            var vb = stackalloc byte[256];
            for (int k = 0; k < nl && k < 63; k++) nb[k] = (byte)line[i + k];
            for (int k = 0; k < vl && k < 255; k++) vb[k] = (byte)line[vs + k];
            if (nl <= 0 || nl > 63 || vl > 255 || !Syscall.SetEnv(nb, nl, vb, vl))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.env.cannot_set")
                {
                    I18nCatalog.PrintKey(effLang, key, 36);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
            }
        }

        // SET listing: 63h with nameLen 0 returns "NAME=VALUE\n" lines; print
        // the ones whose name starts with `prefix` (case-insensitive), or all.
        private static void ListEnv(char* prefix, int plen)
        {
            var buf = stackalloc byte[1024];
            int n = Syscall.GetEnv(null, 0, buf, 1024);
            bool any = false;
            int i = 0;
            while (i < n)
            {
                int st = i;
                while (i < n && buf[i] != (byte)'\n') i++;
                int lineLen = i - st;
                if (i < n) i++;
                if (plen > 0)
                {
                    bool match = lineLen >= plen;
                    for (int k = 0; match && k < plen; k++)
                        if (Commands.Upper((char)buf[st + k]) != Commands.Upper(prefix[k])) match = false;
                    if (!match) continue;
                }
                Syscall.Write(buf + st, lineLen);
                Syscall.PutChar('\r');
                Syscall.PutChar('\n');
                any = true;
            }
            if (!any && plen > 0)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.env.not_defined")
                {
                    I18nCatalog.PrintKey(effLang, key, 31);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
            }
        }

        // Canonical OSB prompt: "[@]" ("At OSB") plus one separating space; the cursor is tracked independently by LineEditor.
        private static int BuildPrompt(char* dst)
        {
            dst[0] = '['; dst[1] = '@'; dst[2] = ']'; dst[3] = ' ';
            return 4;
        }

        // Copy a string literal into a stack buffer; returns the length.
        private static int CopyLit(char* dst, string s)
        {
            int n = s.Length;
            fixed (char* p = s)
            {
                for (int k = 0; k < n; k++) dst[k] = p[k];
            }
            return n;
        }

        // char (UTF-16) -> byte string: the byte-string syscalls (LOGIN/WHOAMI/
        // GETCWD) carry ASCII bytes, not UTF-16 chars, so a char* buffer cannot
        // be passed to them directly.
        private static void Narrow(char* src, byte* dst, int n)
        {
            for (int k = 0; k < n; k++) dst[k] = (byte)src[k];
        }
        private static void PrintUShort(ushort v)
        {
            var buf = stackalloc char[8];
            int n = Fmt.U32(buf, v);
            Syscall.Print(buf, n);
        }

        // Resolve the effective language (user -> global -> EN-US) and set it
        // in I18nCatalog so subsequent localized output uses it. Called at
        // startup, after LOGIN/LOGOUT, and after a successful CONFIG change.
        private static void ResolveAndSetEffectiveLanguage()
        {
            var lang = stackalloc char[8];
            var src = stackalloc char[32];
            int langLen = ConfigPersistence.ResolveEffectiveLanguage(lang, 8, src, 32);
            if (langLen > 0)
            {
                // Map language tag to index: EN-US = 0, PT-BR = 1
                bool isPtBr = langLen == 5 &&
                    lang[0] == (char)'P' && lang[1] == (char)'T' &&
                    lang[2] == (char)'-' && lang[3] == (char)'B' &&
                    lang[4] == (char)'R';
                I18nCatalog.SetEffectiveLanguage(isPtBr ? 1 : 0);
            }
        }
    }
}
