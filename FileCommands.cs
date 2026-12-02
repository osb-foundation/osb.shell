using OsbKT;

namespace Osb.Shell.Userspace
{
    // Slice 4 filesystem read commands.
    internal static unsafe class FileCommands
    {
        private const int NameCap = 256;
        private const int BufCap = 512;

        public static void DoMd(char* line, int len)
        {
            int i = 2;
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
                {
                    int effLang = I18nCatalog.GetEffectiveLanguage();
                    Syscall.PrintString("MD <dir>");
                    fixed (char* key = "shell.help.md")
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
            if (i >= len) { Syscall.PrintString("Usage: MD <dir>\r\n"); return; }
            var path = stackalloc byte[256];
            int n = 0;
            for (int k = i; k < len && n < 255; k++) path[n++] = (byte)line[k];
            int r = Syscall.Mkdir(path, n);
            if (r != 0)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.error.generic")
                {
                    I18nCatalog.PrintKey(effLang, key, 14);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
            }
        }

        public static void DoRd(char* line, int len)
        {
            int i = 2;
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
                {
                    int effLang = I18nCatalog.GetEffectiveLanguage();
                    Syscall.PrintString("RD <dir>");
                    fixed (char* key = "shell.help.rd")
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
            if (i >= len) { Syscall.PrintString("Usage: RD <dir>\r\n"); return; }
            var path = stackalloc byte[256];
            int n = 0;
            for (int k = i; k < len && n < 255; k++) path[n++] = (byte)line[k];
            int r = Syscall.Rmdir(path, n);
            if (r != 0)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.error.generic")
                {
                    I18nCatalog.PrintKey(effLang, key, 14);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
            }
        }

        public static void DoDel(char* line, int len)
        {
            int i = 3;
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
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
            }
            if (i >= len)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.cmd.usage")
                {
                    I18nCatalog.PrintKeyFmtStr(effLang, key, 15, "DEL <file>");
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }
            // The kernel's delete syscall (0x27) expects "DEL <filename>" —
            // it skips the command-name token before parsing the file path.
            var buf = stackalloc byte[256];
            int n = 0;
            buf[n++] = (byte)'D'; buf[n++] = (byte)'E'; buf[n++] = (byte)'L'; buf[n++] = (byte)' ';
            for (int k = i; k < len && n < 255; k++) buf[n++] = (byte)line[k];
            Syscall.Delete(buf, n);
        }

        public static void DoRen(char* line, int len)
        {
            int i = 3;
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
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
            }
            int s1 = i;
            while (i < len && line[i] != ' ') i++;
            int l1 = i - s1;
            if (l1 <= 0)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.cmd.usage")
                {
                    I18nCatalog.PrintKeyFmtStr(effLang, key, 15, "REN old new");
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }
            while (i < len && line[i] == ' ') i++;
            int s2 = i;
            while (i < len && line[i] != ' ') i++;
            int l2 = i - s2;
            if (l2 <= 0)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.cmd.usage")
                {
                    I18nCatalog.PrintKeyFmtStr(effLang, key, 15, "REN old new");
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }
            var p1 = stackalloc byte[256];
            var p2 = stackalloc byte[256];
            int n1 = 0, n2 = 0;
            for (int k = s1; k < s1 + l1 && n1 < 255; k++) p1[n1++] = (byte)line[k];
            for (int k = s2; k < s2 + l2 && n2 < 255; k++) p2[n2++] = (byte)line[k];
            Syscall.Rename(p1, n1, p2, n2);
        }

        public static void DoCopy(char* line, int len)
        {
            int i = 4;
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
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
            }
            int s1 = i;
            while (i < len && line[i] != ' ') i++;
            int l1 = i - s1;
            if (l1 <= 0)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.cmd.usage")
                {
                    I18nCatalog.PrintKeyFmtStr(effLang, key, 15, "COPY src dst");
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }
            while (i < len && line[i] == ' ') i++;
            int s2 = i;
            while (i < len && line[i] != ' ') i++;
            int l2 = i - s2;
            if (l2 <= 0)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.cmd.usage")
                {
                    I18nCatalog.PrintKeyFmtStr(effLang, key, 15, "COPY src dst");
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }
            var p1 = stackalloc byte[256];
            var p2 = stackalloc byte[256];
            int n1 = 0, n2 = 0;
            for (int k = s1; k < s1 + l1 && n1 < 255; k++) p1[n1++] = (byte)line[k];
            for (int k = s2; k < s2 + l2 && n2 < 255; k++) p2[n2++] = (byte)line[k];
            Syscall.Copy(p1, n1, p2, n2);
        }

        public static void DoLn(char* line, int len)
        {
            int i = 2;
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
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
            }
            var buf = stackalloc byte[256];
            int n = 0;
            for (int k = 0; k < len && n < 255; k++) buf[n++] = (byte)line[k];
            Syscall.Ln(buf, n);
        }

        public static void DoTrash(char* line, int len)
        {
            int i = 5;
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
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
            }
            var buf = stackalloc byte[256];
            int n = 0;
            for (int k = 0; k < len && n < 255; k++) buf[n++] = (byte)line[k];
            Syscall.Trash(buf, n);
        }

        public static void DoPwd(char* line, int len)
        {
            int i = 3;   // skip "PWD"
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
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
            }
            var buf = stackalloc byte[256];
            int n = Syscall.GetCwd(buf, 256);
            if (n < 0) n = 0;
            Syscall.Write(buf, n);
            Syscall.PutChar('\r'); Syscall.PutChar('\n');
        }

        public static void DoCd(char* line, int len)
        {
            int i = 2;
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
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
            }
            if (i >= len)
            {
                DoPwd(line, len);
                return;
            }
            var path = stackalloc byte[256];
            int n = 0;
            for (int k = i; k < len && n < 255; k++) path[n++] = (byte)line[k];
            if (Syscall.ChDir(path, n) != 0)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.error.path_not_found")
                {
                    I18nCatalog.PrintKey(effLang, key, 24);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
            }
        }

        public static void DoSize(char* line, int len)
        {
            int i = 4;   // skip "SIZE"
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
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
            }
            if (i >= len)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.cmd.usage")
                {
                    I18nCatalog.PrintKeyFmtStr(effLang, key, 15, "SIZE <file>");
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }
            var path = stackalloc byte[256];
            int n = 0;
            for (int k = i; k < len && n < 255; k++) path[n++] = (byte)line[k];
            uint ino; ushort mode, uid; ulong size;
            if (!Syscall.ResolvePath(path, n, out ino, out mode, out uid, out size))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.error.file_not_found")
                {
                    I18nCatalog.PrintKey(effLang, key, 20);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }
            if ((mode & 0x4000) != 0)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.error.file_not_found")
                {
                    I18nCatalog.PrintKey(effLang, key, 20);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }
            // print size
            var num = stackalloc char[16];
            int nl = Fmt.U32(num, (uint)size);
            Syscall.Print(num, nl);
            Syscall.PutChar('\r'); Syscall.PutChar('\n');
        }

        public static void DoType(char* line, int len)
        {
            int i = 4;   // skip "TYPE"
            while (i < len && line[i] == ' ') i++;
            if (i < len && line[i] == '/')
            {
                i++;
                if (i < len && line[i] == '?')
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
            }
            if (i >= len)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.cmd.usage")
                {
                    I18nCatalog.PrintKeyFmtStr(effLang, key, 15, "TYPE <file>");
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }
            var path = stackalloc byte[256];
            int n = 0;
            for (int k = i; k < len && n < 255; k++) path[n++] = (byte)line[k];
            int h = Syscall.Open(path, n);
            if (h < 0)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                if (h == -3)
                {
                    fixed (char* key = "shell.error.permission_denied")
                    {
                        I18nCatalog.PrintKey(effLang, key, 22);
                    }
                }
                else
                {
                    fixed (char* key = "shell.error.file_not_found")
                    {
                        I18nCatalog.PrintKey(effLang, key, 20);
                    }
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }
            var buf = stackalloc byte[512];
            for (;;)
            {
                int got = Syscall.Read(h, buf, 512);
                if (got <= 0) break;
                Syscall.Write(buf, got);
            }
            Syscall.Close(h);
            Syscall.PutChar('\r'); Syscall.PutChar('\n');
        }

        public static void DoDir(char* line, int len)
        {
            // DIR [path] [/W] [/?] — long form shows type, permissions, owner, size
            bool wide = false;
            bool help = false;
            int i = 3;   // skip "DIR"
            while (i < len && line[i] == ' ') i++;
            var path = stackalloc byte[256];
            int pn = 0;
            for (int k = i; k < len; k++)
            {
                if (line[k] == '/' && k + 1 < len)
                {
                    if (line[k + 1] == 'W' || line[k + 1] == 'w')
                    {
                        wide = true;
                        k++; continue;
                    }
                    if (line[k + 1] == '?')
                    {
                        help = true;
                        k++; continue;
                    }
                }
                if (line[k] != ' ' && pn < 255) path[pn++] = (byte)line[k];
            }
            if (help)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                Syscall.PrintString("DIR [path]");
                fixed (char* key = "shell.help.dir")
                {
                    I18nCatalog.PrintKey(effLang, key, 13);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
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
            if (pn == 0)
            {
                var cwd = stackalloc byte[256];
                int cl = Syscall.GetCwd(cwd, 256);
                if (cl < 0) cl = 0;
                for (int k = 0; k < cl && pn < 255; k++) path[pn++] = cwd[k];
            }
            uint ino; ushort mode, uid; ulong size;
            if (!Syscall.ResolvePath(path, pn, out ino, out mode, out uid, out size))
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.error.path_not_found")
                {
                    I18nCatalog.PrintKey(effLang, key, 24);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }
            if ((mode & 0x4000) == 0)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.error.path_not_found")
                {
                    I18nCatalog.PrintKey(effLang, key, 24);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
                return;
            }
            // ensure path ends with separator for child resolution
            if (pn > 0 && path[pn - 1] != '\\' && path[pn - 1] != '/' && pn < 255)
                path[pn++] = (byte)'\\';

            var ebuf = stackalloc byte[256];
            int idx = 0;
            bool any = false;
            for (;;)
            {
                bool r = Syscall.DirNext(ino, idx, ebuf, 256);
                if (!r) break;
                uint cino = (uint)(ebuf[0] | (ebuf[1] << 8) | (ebuf[2] << 16) | (ebuf[3] << 24));
                byte type = ebuf[4];
                byte nlen = ebuf[5];

                // build child path: parent path + name
                int cpn = pn;
                for (int k = 0; k < nlen && cpn < 255; k++) path[cpn++] = ebuf[6 + k];

                ushort cmode; ushort cuid; ulong csize;
                if (Syscall.ResolvePath(path, cpn, out cino, out cmode, out cuid, out csize))
                {
                    any = true;
                    if (wide)
                    {
                        for (int k = 0; k < nlen; k++) Syscall.PutChar((char)ebuf[6 + k]);
                        Syscall.PutChar(' ');
                    }
                    else
                    {
                        Syscall.PutChar((cmode & 0x4000) != 0 ? (char)'d' : (char)'-');
                        Syscall.PutChar((cmode & 0x100) != 0 ? (char)'r' : (char)'-');
                        Syscall.PutChar((cmode & 0x080) != 0 ? (char)'w' : (char)'-');
                        Syscall.PutChar((cmode & 0x040) != 0 ? (char)'x' : (char)'-');
                        Syscall.PutChar((cmode & 0x020) != 0 ? (char)'r' : (char)'-');
                        Syscall.PutChar((cmode & 0x010) != 0 ? (char)'w' : (char)'-');
                        Syscall.PutChar((cmode & 0x008) != 0 ? (char)'x' : (char)'-');
                        Syscall.PutChar((cmode & 0x004) != 0 ? (char)'r' : (char)'-');
                        Syscall.PutChar((cmode & 0x002) != 0 ? (char)'w' : (char)'-');
                        Syscall.PutChar((cmode & 0x001) != 0 ? (char)'x' : (char)'-');
                        Syscall.PutChar(' ');
                        PrintUInt((ulong)cuid);
                        Syscall.PutChar(' ');
                        PrintULong(csize);
                        Syscall.PutChar(' ');
                        for (int k = 0; k < nlen; k++) Syscall.PutChar((char)ebuf[6 + k]);
                        Syscall.PutChar('\r'); Syscall.PutChar('\n');
                    }
                }
                idx++;
            }
            if (!any && !wide)
            {
                int effLang = I18nCatalog.GetEffectiveLanguage();
                fixed (char* key = "shell.error.empty")
                {
                    I18nCatalog.PrintKey(effLang, key, 12);
                }
                Syscall.PutChar('\r'); Syscall.PutChar('\n');
            }
            if (wide) { Syscall.PutChar('\r'); Syscall.PutChar('\n'); }
        }

        private static void PrintUInt(ulong v)
        {
            var buf = stackalloc char[24];
            int n = 0;
            if (v == 0) { PutChar2('0'); return; }
            while (v != 0) { buf[n++] = (char)('0' + (int)(v % 10)); v /= 10; }
            while (n > 0) PutChar2(buf[--n]);
        }

        private static void PrintULong(ulong v)
        {
            var buf = stackalloc char[24];
            int n = 0;
            if (v == 0) { PutChar2('0'); return; }
            while (v != 0) { buf[n++] = (char)('0' + (int)(v % 10)); v /= 10; }
            while (n > 0) PutChar2(buf[--n]);
        }

        private static void PutChar2(char c)
        {
            var b = stackalloc char[1]; b[0] = c;
            Syscall.Print(b, 1);
        }
    }
}