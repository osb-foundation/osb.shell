using OsbKT;

namespace Osb.Shell.Userspace
{
    internal static unsafe partial class Program
    {
        private static void DoHelp(char* line, int len)
        {
            int i = 4;   // skip "HELP"
            while (i < len && line[i] == ' ') i++;
            if (i >= len)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.help.commands_header")
                {
                    I18nCatalog.PrintKey(effLang, key, 23);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                Syscall.PrintString("  VER HELP CLS CLEAR MEM REBOOT\r\n");
                Syscall.PrintString("  TIME DATE TICKS SLEEP ECHO SET DIR CD PWD TYPE SIZE MD RD\r\n");
                Syscall.PrintString("  DEL REN MOVE COPY CP SIZE LN\r\n");
                Syscall.PrintString("  TRASH USER LOGIN LOGOUT WHOAMI\r\n");
                Syscall.PrintString("  CHOWN CHMOD SUDO CONFIG HISTORY TASK PS KILL WAIT TAB SPAWN\r\n");
                Syscall.PrintString("  EXIT LOGOUT\r\n");
                return;
            }
            // find the command name token
            int s = i, e = i;
            while (e < len && line[e] != ' ') e++;
            int tl = e - s;

            // Match command name (case-insensitive)
            bool match(int slen, string lit)
            {
                if (tl != slen) return false;
                fixed (char* p = lit)
                {
                    for (int k = 0; k < tl; k++)
                    {
                        char c = line[s + k];
                        if (c >= 'a' && c <= 'z') c -= (char)32;
                        if (c != p[k]) return false;
                    }
                }
                return true;
            }

            if (match(3, "VER"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("VER");
                fixed (char* key = "shell.help.ver_main")
                {
                    I18nCatalog.PrintKey(effLang, key, 15);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                Syscall.PrintString("/O");
                fixed (char* key = "shell.help.ver_o")
                {
                    I18nCatalog.PrintKey(effLang, key, 13);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                Syscall.PrintString("/S");
                fixed (char* key = "shell.help.ver_s")
                {
                    I18nCatalog.PrintKey(effLang, key, 13);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                Syscall.PrintString("/A");
                fixed (char* key = "shell.help.ver_a")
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
            if (match(3, "CLS"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("CLS");
                fixed (char* key = "shell.help.cls")
                {
                    I18nCatalog.PrintKey(effLang, key, 12);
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
            if (match(3, "MEM"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("MEM");
                fixed (char* key = "shell.help.mem")
                {
                    I18nCatalog.PrintKey(effLang, key, 12);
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
            if (match(4, "TIME"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("TIME");
                fixed (char* key = "shell.help.time")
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
            if (match(4, "DATE"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("DATE");
                fixed (char* key = "shell.help.date")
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
            if (match(5, "TICKS"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("TICKS");
                fixed (char* key = "shell.help.ticks")
                {
                    I18nCatalog.PrintKey(effLang, key, 15);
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
            if (match(5, "SLEEP"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("SLEEP <seconds>");
                fixed (char* key = "shell.help.sleep")
                {
                    I18nCatalog.PrintKey(effLang, key, 19);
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
            if (match(4, "ECHO"))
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
            if (match(3, "SET"))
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
            if (match(3, "DIR"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("DIR [path]");
                fixed (char* key = "shell.help.dir")
                {
                    I18nCatalog.PrintKey(effLang, key, 13);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                Syscall.PrintString("  long: type perms owner size name\r\n");
                Syscall.PrintString("/W");
                fixed (char* key = "shell.help.dir_w")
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
            if (match(2, "CD"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("CD [path]");
                fixed (char* key = "shell.help.cd")
                {
                    I18nCatalog.PrintKey(effLang, key, 15);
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
            if (match(3, "PWD"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("PWD");
                fixed (char* key = "shell.help.pwd")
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
            if (match(4, "TYPE"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("TYPE <file>");
                fixed (char* key = "shell.help.type")
                {
                    I18nCatalog.PrintKey(effLang, key, 17);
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
            if (match(4, "SIZE"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("SIZE <file>");
                fixed (char* key = "shell.help.size")
                {
                    I18nCatalog.PrintKey(effLang, key, 15);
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
            if (match(2, "MD"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("MD <dir>");
                fixed (char* key = "shell.help.md")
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
            if (match(2, "RD"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("RD <dir>");
                fixed (char* key = "shell.help.rd")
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
            if (match(3, "DEL"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("DEL <file>");
                fixed (char* key = "shell.help.del")
                {
                    I18nCatalog.PrintKey(effLang, key, 15);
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
            if (match(3, "REN"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("REN old new");
                fixed (char* key = "shell.help.ren")
                {
                    I18nCatalog.PrintKey(effLang, key, 15);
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
            if (match(4, "COPY"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("COPY src dst");
                fixed (char* key = "shell.help.copy")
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
            if (match(2, "LN"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("LN [/S]");
                fixed (char* key = "shell.help.ln")
                {
                    I18nCatalog.PrintKey(effLang, key, 12);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                Syscall.PrintString("/S");
                fixed (char* key = "shell.help.ln_s")
                {
                    I18nCatalog.PrintKey(effLang, key, 23);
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
            if (match(5, "TRASH"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("TRASH [/F pattern] [/U name]");
                fixed (char* key = "shell.help.trash")
                {
                    I18nCatalog.PrintKey(effLang, key, 17);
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
            if (match(6, "REBOOT"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("REBOOT");
                fixed (char* key = "shell.help.reboot")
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
            if (match(4, "USER"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("USER [/ADD name [pass] | /CHANGE name [pass] | /DEL name [/HOME] | /SUDO name | /UNSUDO name]");
                fixed (char* key = "shell.help.user")
                {
                    I18nCatalog.PrintKey(effLang, key, 35);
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
            if (match(5, "CHOWN"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("CHOWN <user> <path>");
                fixed (char* key = "shell.help.chown")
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
            if (match(5, "CHMOD"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("CHMOD <octal> <path>");
                fixed (char* key = "shell.help.chmod")
                {
                    I18nCatalog.PrintKey(effLang, key, 28);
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
            if (match(6, "CONFIG"))
            {
                ConfigCommands.PrintConfigHelp();
                return;
            }
            if (match(4, "TASK"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("TASK [&]");
                fixed (char* key = "shell.help.task")
                {
                    I18nCatalog.PrintKey(effLang, key, 25);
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
            if (match(4, "KILL"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("KILL <pid>");
                fixed (char* key = "shell.help.kill")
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
            if (match(4, "WAIT"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("WAIT <pid>");
                fixed (char* key = "shell.help.wait")
                {
                    I18nCatalog.PrintKey(effLang, key, 17);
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
            if (match(3, "TAB"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("TAB <pid>");
                fixed (char* key = "shell.help.tab")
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
            if (match(5, "SPAWN"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("SPAWN <program>");
                fixed (char* key = "shell.help.spawn")
                {
                    I18nCatalog.PrintKey(effLang, key, 20);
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
            if (match(6, "WHOAMI"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("WHOAMI");
                fixed (char* key = "shell.help.whoami")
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
            if (match(5, "LOGIN"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("LOGIN");
                fixed (char* key = "shell.help.login")
                {
                    I18nCatalog.PrintKey(effLang, key, 15);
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
            if (match(6, "LOGOUT"))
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
            if (match(4, "SUDO"))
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
            if (match(7, "HISTORY"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("HISTORY [/N N]");
                fixed (char* key = "shell.help.history")
                {
                    I18nCatalog.PrintKey(effLang, key, 20);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                Syscall.PrintString("  default: last 100 entries\r\n");
                Syscall.PrintString("/N <n>");
                fixed (char* key = "shell.help.history_n")
                {
                    I18nCatalog.PrintKey(effLang, key, 17);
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
            if (match(4, "HELP"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("HELP [<cmd>]");
                fixed (char* key = "shell.help.help")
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
            if (match(4, "EXIT"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("EXIT");
                fixed (char* key = "shell.help.exit")
                {
                    I18nCatalog.PrintKey(effLang, key, 12);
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
            if (match(5, "CLEAR"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("CLEAR");
                fixed (char* key = "shell.help.clear")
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
            if (match(4, "MOVE"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("MOVE old new");
                fixed (char* key = "shell.help.move")
                {
                    I18nCatalog.PrintKey(effLang, key, 15);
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
            if (match(2, "CP"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("CP src dst");
                fixed (char* key = "shell.help.cp")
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
            if (match(2, "PS"))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("PS");
                fixed (char* key = "shell.help.ps")
                {
                    I18nCatalog.PrintKey(effLang, key, 12);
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
            // Simple: print the same page as '/?' for known commands (minimal).
            Syscall.PrintString("No help for ");
            Syscall.Print(line + s, tl);
            Syscall.PrintString("\r\n");
        }


    }
}
