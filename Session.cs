using System;
using OsbKT;

namespace Osb.Shell.Userspace
{
    internal static unsafe partial class Program
    {
        private static void Session()
        {
            var line = stackalloc char[LineCap];
            var prompt = stackalloc char[CwdCap + NameCap + 8];
            var cwd = stackalloc byte[CwdCap];
            var rc = stackalloc char[History.LineCap];   // recall target (once)
            var expanded = stackalloc char[Env.ExpandCap];
            for (;;)
            {
                // Print the current working directory on the line directly
                // above the prompt, so every input line is preceded by its
                // directory (e.g. "A:\OSB"). GetCwd reflects directory changes
                // (CD, LOGIN, LOGOUT), so the line stays current across the
                // session. On error fall back to a blank line.
                int clen = Syscall.GetCwd(cwd, CwdCap);
                if (clen < 0) clen = 0;
                if (clen > 0) Syscall.Write(cwd, clen);
                Syscall.PutChar('\r'); Syscall.PutChar('\n');

                int plen = BuildPrompt(prompt);
                int len = LineEditor.Read(prompt, plen, line, LineCap, true, true);
                if (len < 0) continue;   // Ctrl+C: re-prompt, no separator
                if (len == 0) continue;  // empty line: re-prompt, no separator (avoid blank-line accumulation)

                if (History.LooksLikeRecall(line, len))
                {
                    int rlen;
                    if (History.ParseRecall(line, len, rc, out rlen))
                    {
                        Syscall.Print(rc, rlen);           // echo the line being re-run
                        Syscall.PutChar('\r'); Syscall.PutChar('\n');
                        if (History.Push(rc, rlen))
                            HistoryPersistence.SaveCurrentOrWarn();
                        Dispatch(rc, rlen);
                    }
                    else
                    {
                        int effLang = I18nCatalog.GetEffectiveLanguage();
                        fixed (char* key = "shell.history.no_entry")
                        {
                            I18nCatalog.PrintKey(effLang, key, 23);
                        }
                        Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    }
                }
                else
                {
                    if (History.Push(line, len))
                        HistoryPersistence.SaveCurrentOrWarn();
                    // Expand $VAR references ($USER, $HOME, ...) before dispatch.
                    // Undefined names round-trip, so SET PROMPT=$P$G keeps its tokens.
                    int elen = Env.Expand(line, len, expanded, Env.ExpandCap);
                    if (elen > 0)
                    {
                        Dispatch(expanded, elen);
                    }
                }

                // Single blank line of visual separation between command cycles.
                // Placed after command/output processing so it is consistent
                // whether a command produces output or is silent. Skipped after
                // Ctrl+C or empty Enter (which continue above) so blank lines
                // never accumulate.
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
            }
        }

        // First command that matches the line's first token. EXIT exits;
        // LOGIN/LOGOUT re-enter Login() in place; SUDO runs one command as root.

    }
}
