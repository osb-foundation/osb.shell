using OsbKT;

namespace Osb.Shell.Userspace
{
    internal static unsafe partial class Program
    {
        private static void Login(char* line, int len)
        {
            int i = 5;   // skip "LOGIN"
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
                {
                    Syscall.PrintString("LOGIN [log in as a user]\r\n");
                    Syscall.PrintString("/? [show this help]\r\n");
                    return;
                }
            }
            var name = stackalloc char[NameCap];
            var pass = stackalloc char[NameCap];
            var nbuf = stackalloc byte[NameCap];
            var pbuf = stackalloc byte[NameCap];
            var loginP = stackalloc char[16];
            var passP = stackalloc char[16];
            int effLang = I18nCatalog.GetEffectiveLanguage();
            int lpLen = 0;
            fixed (char* key = "shell.login.prompt")
            {
                I18nCatalog.Lookup(effLang, key, 15, loginP, 16, out lpLen);
            }
            if (lpLen == 0) lpLen = CopyLit(loginP, "login: ");
            int ppLen = 0;
            fixed (char* key = "shell.password.prompt")
            {
                I18nCatalog.Lookup(effLang, key, 17, passP, 16, out ppLen);
            }
            if (ppLen == 0) ppLen = CopyLit(passP, "Password: ");

            for (;;)
            {
                int nlen = LineEditor.Read(loginP, lpLen, name, NameCap, true, false);
                if (nlen <= 0) continue;   // aborted or empty: re-prompt
                Narrow(name, nbuf, nlen);  // char (UTF-16) -> byte string

                if (Syscall.Login(nbuf, nlen, null, 0) == 0) 
                { 
                    Syscall.PutChar('\n'); 
                    ResolveAndSetEffectiveLanguage(); 
                    HistoryPersistence.Enable(name, nlen);
                    return; 
                }

                int plen = LineEditor.Read(passP, ppLen, pass, NameCap, false, false);
                Syscall.PutChar('\n');   // the extra newline the legacy flow prints
                if (plen < 0) continue;
                Narrow(pass, pbuf, plen);

                if (Syscall.Login(nbuf, nlen, pbuf, plen) == 0) 
                { 
                    Syscall.PutChar('\n'); 
                    ResolveAndSetEffectiveLanguage(); 
                    HistoryPersistence.Enable(name, nlen);
                    return; 
                }
                effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.login.incorrect")
                {
                    I18nCatalog.PrintKey(effLang, key, 16);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
            }
        }


    }
}
