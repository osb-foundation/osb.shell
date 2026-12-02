using OsbKT;

namespace Osb.Shell.Userspace
{
    // Slice 11: CONFIG command — centralized configuration interface.
    // I18N is the initial configuration domain. CONFIG is designed to be
    // extensible to future domains without redesigning the command.
    //
    // DoConfig        — user scope (plain CONFIG). Persists to user config.
    // DoConfigGlobal  — global scope (SUDO CONFIG). Persists to global config.
    // DoSudo intercepts CONFIG and routes it to DoConfigGlobal via
    // TryHandleSudoConfig.
    internal static unsafe class ConfigCommands
    {
        private const int PathCap = 260;
        private const int LineCap = 128;
        private const int NameCap = 32;

        // Called by DoSudo: if the command after "SUDO " is CONFIG, handle it
        // in-process (global scope) instead of spawning. Returns true if handled.
        public static bool TryHandleSudoConfig(char* line, int start, int len)
        {
            int i = start;
            while (i < len && line[i] == ' ') i++;
            if (i + 6 > len) return false;
            fixed (char* name = "CONFIG")
            {
                for (int k = 0; k < 6; k++)
                {
                    char c = line[i + k];
                    if (c >= 'a' && c <= 'z') c -= (char)32;
                    if (c != name[k]) return false;
                }
            }
            DoConfigGlobal(line + i, len - i);
            return true;
        }

        // ---- command handlers (user scope) ----

        public static void DoConfigListUser()
        {
            var lang = stackalloc char[8];
            var src = stackalloc char[32];
            int langLen = ConfigPersistence.ResolveEffectiveLanguage(lang, 8, src, 32);
            int effLang = I18nCatalog.GetEffectiveLanguage();
            int slen = 0;
            while (slen < 32 && src[slen] != '\0') slen++;

            // Look up the translated source value in the catalog.
            var srcVal = stackalloc char[64];
            int srcValLen = 0;
            bool srcFound = false;
            if (SourceEq(src, slen, "user configuration"))
            {
                fixed (char* key = "shell.config.source_user")
                    srcFound = I18nCatalog.Lookup(effLang, key, 24, srcVal, 64, out srcValLen);
            }
            else if (SourceEq(src, slen, "global configuration"))
            {
                fixed (char* key = "shell.config.source_global")
                    srcFound = I18nCatalog.Lookup(effLang, key, 26, srcVal, 64, out srcValLen);
            }
            else if (SourceEq(src, slen, "built-in default"))
            {
                fixed (char* key = "shell.config.source_builtin")
                    srcFound = I18nCatalog.Lookup(effLang, key, 25, srcVal, 64, out srcValLen);
            }

            fixed (char* key = "shell.config.effective_language")
            {
                I18nCatalog.PrintKeyFmt(effLang, key, 30, lang, langLen);
            }
            Syscall.PutChar('\r'); Syscall.PutChar('\n');
            fixed (char* key = "shell.config.source")
            {
                if (srcFound)
                    Syscall.Print(srcVal, srcValLen);
                else
                    I18nCatalog.PrintKeyFmt(effLang, key, 16, src, slen);
            }
            Syscall.PutChar('\r'); Syscall.PutChar('\n');
        }

        private static bool SourceEq(char* s, int len, string lit)
        {
            if (len != lit.Length) return false;
            fixed (char* p = lit)
            {
                for (int i = 0; i < len; i++)
                    if (s[i] != p[i]) return false;
            }
            return true;
        }

        public static void DoConfigShowUser()
        {
            DoConfigListUser();
        }

        public static void DoConfigSetUser(char* lang, int langLen)
        {
            if (!ConfigPersistence.IsValidLanguage(lang, langLen) &&
                !ConfigPersistence.IsValidLanguagePtBr(lang, langLen))
            {
                fixed (char* key = "shell.config.invalid_language")
                {
                    I18nCatalog.PrintKey(I18nCatalog.GetEffectiveLanguage(), key, 30);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }

            var userName = stackalloc char[NameCap];
            int userNameLen = ConfigPersistence.GetCurrentUser(userName, NameCap);
            if (userNameLen <= 0)
            {
                fixed (char* key = "shell.config.no_user")
                {
                    I18nCatalog.PrintKey(I18nCatalog.GetEffectiveLanguage(), key, 18);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }

            var path = stackalloc byte[PathCap];
            int pathLen = ConfigPersistence.BuildUserConfPath(userName, userNameLen, path, PathCap);

            var norm = stackalloc char[8];
            for (int k = 0; k < langLen; k++)
            {
                char c = lang[k];
                if (c >= 'a' && c <= 'z') c -= (char)32;
                norm[k] = c;
            }

            int rc = ConfigPersistence.WriteConfigLang(path, pathLen, norm, langLen);
            if (rc != 0)
            {
                fixed (char* key = "shell.config.persist_failed_user")
                {
                    I18nCatalog.PrintKey(I18nCatalog.GetEffectiveLanguage(), key, 32);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }
            // Apply language immediately to the current session.
            bool isPtBr = langLen == 5 &&
                norm[0] == (char)'P' && norm[1] == (char)'T' &&
                norm[2] == (char)'-' && norm[3] == (char)'B' &&
                norm[4] == (char)'R';
            I18nCatalog.SetEffectiveLanguage(isPtBr ? 1 : 0);
            fixed (char* key = "shell.config.user_set")
            {
                I18nCatalog.PrintKeyFmt(I18nCatalog.GetEffectiveLanguage(), key, 17, norm, langLen);
            }
            Syscall.PutChar('\r'); Syscall.PutChar('\n');
        }

        // ---- command handlers (global scope) ----

        public static void DoConfigListGlobal()
        {
            var gpath = stackalloc byte[PathCap];
            int gpathLen = ConfigPersistence.BuildGlobalConfPath(gpath, PathCap);
            var lang = stackalloc char[8];
            int langLen = ConfigPersistence.ReadConfigLang(gpath, gpathLen, lang, 8);
            int effLang = I18nCatalog.GetEffectiveLanguage();
            if (langLen > 0 && (ConfigPersistence.IsValidLanguage(lang, langLen) ||
                                ConfigPersistence.IsValidLanguagePtBr(lang, langLen)))
            {
                fixed (char* key = "shell.config.global_set")
                {
                    I18nCatalog.PrintKeyFmt(effLang, key, 17, lang, langLen);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                fixed (char* key = "shell.config.source_global")
                {
                    I18nCatalog.PrintKey(effLang, key, 23);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
            }
            else
            {
                fixed (char* key = "shell.config.global_not_configured")
                {
                    I18nCatalog.PrintKey(effLang, key, 36);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                fixed (char* key = "shell.config.source_builtin")
                {
                    I18nCatalog.PrintKey(effLang, key, 21);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
            }
        }

        public static void DoConfigShowGlobal()
        {
            DoConfigListGlobal();
        }

        public static void DoConfigSetGlobal(char* lang, int langLen)
        {
            if (!ConfigPersistence.IsValidLanguage(lang, langLen) &&
                !ConfigPersistence.IsValidLanguagePtBr(lang, langLen))
            {
                fixed (char* key = "shell.config.invalid_language")
                {
                    I18nCatalog.PrintKey(I18nCatalog.GetEffectiveLanguage(), key, 30);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }

            var gpath = stackalloc byte[PathCap];
            int gpathLen = ConfigPersistence.BuildGlobalConfPath(gpath, PathCap);

            var norm = stackalloc char[8];
            for (int k = 0; k < langLen; k++)
            {
                char c = lang[k];
                if (c >= 'a' && c <= 'z') c -= (char)32;
                norm[k] = c;
            }

            int rc = ConfigPersistence.WriteConfigLang(gpath, gpathLen, norm, langLen);
            if (rc != 0)
            {
                fixed (char* key = "shell.config.persist_failed_global")
                {
                    I18nCatalog.PrintKey(I18nCatalog.GetEffectiveLanguage(), key, 34);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }
            // Apply language immediately to the current session.
            bool isPtBr = langLen == 5 &&
                norm[0] == (char)'P' && norm[1] == (char)'T' &&
                norm[2] == (char)'-' && norm[3] == (char)'B' &&
                norm[4] == (char)'R';
            I18nCatalog.SetEffectiveLanguage(isPtBr ? 1 : 0);
            fixed (char* key = "shell.config.global_set")
            {
                I18nCatalog.PrintKeyFmt(I18nCatalog.GetEffectiveLanguage(), key, 17, norm, langLen);
            }
            Syscall.PutChar('\r'); Syscall.PutChar('\n');
        }

        public static void PrintConfigHelp()
        {
            int effLang = I18nCatalog.GetEffectiveLanguage();
            PrintHelpEntry(effLang, "CONFIG", "shell.help.config.list");
            PrintHelpEntry(effLang, "CONFIG /I18N", "shell.help.config.i18n_show");
            PrintHelpEntry(effLang, "CONFIG /I18N EN-US", "shell.help.config.i18n_en");
            PrintHelpEntry(effLang, "CONFIG /I18N PT-BR", "shell.help.config.i18n_pt");
            PrintHelpEntry(effLang, "SUDO CONFIG", "shell.help.config.sudo_list");
            PrintHelpEntry(effLang, "SUDO CONFIG /I18N", "shell.help.config.sudo_i18n_show");
            PrintHelpEntry(effLang, "SUDO CONFIG /I18N EN-US", "shell.help.config.sudo_i18n_en");
            PrintHelpEntry(effLang, "SUDO CONFIG /I18N PT-BR", "shell.help.config.sudo_i18n_pt");
            PrintHelpEntry(effLang, "/?", "shell.help.cmd_suffix");
        }

        private static void PrintHelpEntry(int effLang, string cmd, string key)
        {
            fixed (char* c = cmd)
                Syscall.Print(c, cmd.Length);
            fixed (char* k = key)
                I18nCatalog.PrintKey(effLang, k, 0);
            Syscall.PutChar('\r'); Syscall.PutChar('\n');
        }

        // Main entry point for CONFIG (user scope).
        public static void DoConfig(char* line, int len)
        {
            int i = 6;   // skip "CONFIG"
            while (i < len && line[i] == ' ') i++;

            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
                {
                    PrintConfigHelp();
                    return;
                }
            }

            if (i >= len)
            {
                DoConfigListUser();
                return;
            }

            if (MatchFlag(line, ref i, len, "I18N"))
            {
                while (i < len && line[i] == ' ') i++;
                if (i >= len)
                {
                    DoConfigShowUser();
                    return;
                }

                int langS = i;
                while (i < len && line[i] != ' ') i++;
                int langL = i - langS;
                DoConfigSetUser(line + langS, langL);
                return;
            }

            fixed (char* key = "shell.config.unknown_option")
            {
                I18nCatalog.PrintKey(I18nCatalog.GetEffectiveLanguage(), key, 26);
            }
            Syscall.PutChar('\r'); Syscall.PutChar('\n');
        }

        // Main entry point for CONFIG (global scope, used by SUDO CONFIG).
        public static void DoConfigGlobal(char* line, int len)
        {
            int i = 6;   // skip "CONFIG"
            while (i < len && line[i] == ' ') i++;

            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
                {
                    PrintConfigHelp();
                    return;
                }
            }

            if (i >= len)
            {
                DoConfigListGlobal();
                return;
            }

            if (MatchFlag(line, ref i, len, "I18N"))
            {
                while (i < len && line[i] == ' ') i++;
                if (i >= len)
                {
                    DoConfigShowGlobal();
                    return;
                }

                int langS = i;
                while (i < len && line[i] != ' ') i++;
                int langL = i - langS;
                DoConfigSetGlobal(line + langS, langL);
                return;
            }

            fixed (char* key = "shell.config.unknown_option")
            {
                I18nCatalog.PrintKey(I18nCatalog.GetEffectiveLanguage(), key, 26);
            }
            Syscall.PutChar('\r'); Syscall.PutChar('\n');
        }

        // Case-insensitive flag match: consumes "/FLAG" and advances i past it.
        private static bool MatchFlag(char* line, ref int i, int len, string flag)
        {
            int start = i;
            int fl = 0;
            fixed (char* f = flag)
            {
                while (f[fl] != '\0') fl++;
                if (i + fl > len) return false;
                for (int k = 0; k < fl; k++)
                {
                    char c = line[start + k];
                    if (c >= 'a' && c <= 'z') c -= (char)32;
                    if (c != f[k]) return false;
                }
                i = start + fl;
                return true;
            }
        }
    }
}
