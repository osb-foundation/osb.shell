using OsbKT;

namespace Osb.Shell.Userspace
{
    // Slice 11: CONFIG persistence layer.
    // Path construction, config file read/write, and language resolution.
    // All helpers are zero-allocation (stack buffers only).
    internal static unsafe class ConfigPersistence
    {
        private const int PathCap = 260;
        private const int LineCap = 128;
        private const int NameCap = 32;

        // Config file format: first line "[Language]", second line "<value>"
        // (e.g. "[Language]\r\nPT-BR\r\n").

        // Supported languages (CONFIRMED): EN-US and PT-BR (case-insensitive).
        public static bool IsValidLanguage(char* lang, int langLen)
        {
            if (langLen != 5) return false;
            for (int k = 0; k < 5; k++)
            {
                char c = lang[k];
                if (c >= 'a' && c <= 'z') c -= (char)32;
                char expected = k == 0 ? 'E' : k == 1 ? 'N' : k == 2 ? '-' :
                                k == 3 ? 'U' : 'S';
                if (c != expected) return false;
            }
            return true;
        }

        public static bool IsValidLanguagePtBr(char* lang, int langLen)
        {
            if (langLen != 5) return false;
            for (int k = 0; k < 5; k++)
            {
                char c = lang[k];
                if (c >= 'a' && c <= 'z') c -= (char)32;
                char expected = k == 0 ? 'P' : k == 1 ? 'T' : k == 2 ? '-' :
                                k == 3 ? 'B' : 'R';
                if (c != expected) return false;
            }
            return true;
        }

        // ---- path construction ----

        public static int BuildGlobalConfPath(byte* dst, int cap)
        {
            fixed (char* p = "A:\\OSB\\CONF\\I18N.CONF")
            {
                int n = 0;
                for (int k = 0; k < cap && p[k] != '\0'; k++) dst[n++] = (byte)p[k];
                return n;
            }
        }

        public static int BuildUserConfPath(char* userName, int userNameLen, byte* dst, int cap)
        {
            int n = 0;
            fixed (char* prefix = "A:\\OSB\\")
            {
                for (int k = 0; prefix[k] != '\0' && n < cap; k++) dst[n++] = (byte)prefix[k];
            }
            for (int k = 0; k < userNameLen && n < cap; k++)
            {
                char c = (char)(byte)userName[k];
                if (c >= 'a' && c <= 'z') c -= (char)32;
                dst[n++] = (byte)c;
            }
            fixed (char* suffix = "\\CONF\\I18N.CONF")
            {
                for (int k = 0; suffix[k] != '\0' && n < cap; k++) dst[n++] = (byte)suffix[k];
            }
            return n;
        }

        public static int BuildUserConfDir(char* userName, int userNameLen, byte* dst, int cap)
        {
            int n = 0;
            fixed (char* prefix = "A:\\OSB\\")
            {
                for (int k = 0; prefix[k] != '\0' && n < cap; k++) dst[n++] = (byte)prefix[k];
            }
            for (int k = 0; k < userNameLen && n < cap; k++)
            {
                char c = (char)(byte)userName[k];
                if (c >= 'a' && c <= 'z') c -= (char)32;
                dst[n++] = (byte)c;
            }
            fixed (char* suffix = "\\CONF")
            {
                for (int k = 0; suffix[k] != '\0' && n < cap; k++) dst[n++] = (byte)suffix[k];
            }
            return n;
        }

        public static int BuildGlobalConfDir(byte* dst, int cap)
        {
            int n = 0;
            fixed (char* p = "A:\\OSB\\CONF")
            {
                for (int k = 0; k < cap && p[k] != '\0'; k++) dst[n++] = (byte)p[k];
            }
            return n;
        }

        // ---- config file read ----

        // Reads the language value from a section-based config file.
        // Expected format:
        //   [Language]
        //   PT-BR
        // Returns the language length (uppercase, written into `outLang`),
        // or -1 when missing/invalid/malformed.
        public static int ReadConfigLang(byte* path, int pathLen, char* outLang, int outCap)
        {
            int h = Syscall.Open(path, pathLen);
            if (h < 0) return -1;

            var buf = stackalloc byte[LineCap];
            int got = Syscall.Read(h, buf, LineCap);
            Syscall.Close(h);
            if (got <= 0) return -1;

            // Parse line 1: must be "[Language]" (case-insensitive).
            int line1End = 0;
            while (line1End < got && buf[line1End] != (byte)'\n' && buf[line1End] != (byte)'\r')
                line1End++;
            if (line1End != 10) return -1;  // "[Language]" is exactly 10 chars
            bool sectionOk = true;
            fixed (char* section = "[Language]")
            {
                for (int k = 0; k < 10; k++)
                {
                    char c = (char)buf[k];
                    if (c >= 'a' && c <= 'z') c -= (char)32;
                    char s = section[k];
                    if (s >= 'a' && s <= 'z') s -= (char)32;
                    if (c != s) 
                    { 
                        sectionOk = false; break; 
                    }
                }
            }
            if (!sectionOk) return -1;

            int i = line1End;
            while (i < got && (buf[i] == (byte)'\n' || buf[i] == (byte)'\r')) i++;

            // Parse line 2: the language identifier.
            int line2Start = i;
            int line2End = i;
            while (line2End < got && buf[line2End] != (byte)'\n' && buf[line2End] != (byte)'\r')
                line2End++;
            int langLen = line2End - line2Start;
            if (langLen <= 0 || langLen > outCap - 1) return -1;

            for (int k = 0; k < langLen; k++)
            {
                char c = (char)buf[line2Start + k];
                if (c >= 'a' && c <= 'z') c -= (char)32;
                outLang[k] = c;
            }
            return langLen;
        }

        // ---- config file write ----

        // Creates all missing directories along dirPath (mkdir -p style).
        // Walks each path segment from the root, resolving or creating each
        // level in turn. Returns 0 when the full path exists, or a negative
        // kernel error code on failure.
        public static int EnsureConfDir(byte* dirPath, int dirLen)
        {
            var tmp = stackalloc byte[PathCap];
            int n = 0;

            int i = 0;
            if (dirLen >= 3 && dirPath[1] == (byte)':')
            {
                for (int k = 0; k < 3 && k < dirLen; k++) tmp[n++] = dirPath[k];
                i = 3;
            }

            while (i < dirLen)
            {
                while (i < dirLen && dirPath[i] == (byte)'\\') i++;
                if (i >= dirLen) break;

                int segStart = i;
                while (i < dirLen && dirPath[i] != (byte)'\\') i++;
                int segLen = i - segStart;

                if (n > 0 && tmp[n - 1] != (byte)'\\') tmp[n++] = (byte)'\\';
                for (int k = 0; k < segLen && n < PathCap; k++) tmp[n++] = dirPath[segStart + k];

                uint ino; ushort mode, uid; ulong size;
                if (!Syscall.ResolvePath(tmp, n, out ino, out mode, out uid, out size))
                {
                    int rc = Syscall.Mkdir(tmp, n);
                    if (rc != 0) return rc;
                }
            }
            return 0;
        }

        public static int WriteConfigLang(byte* path, int pathLen, char* lang, int langLen)
        {
            // Ensure parent directory exists.
            byte* dirPath = stackalloc byte[PathCap];
            int dirLen = 0;
            int slash = pathLen - 1;
            while (slash >= 0 && path[slash] != (byte)'\\') slash--;
            if (slash >= 0)
            {
                for (int k = 0; k < slash && k < PathCap; k++) dirPath[k] = path[k];
                dirLen = slash;
            }
            if (dirLen > 0)
            {
                int rc = EnsureConfDir(dirPath, dirLen);
                if (rc != 0 && rc != -4) return rc;
            }

            int h = Syscall.CreateFile(path, pathLen);
            if (h < 0) return h;

            // Build "[Language]\r\n<lang>\r\n".
            var line = stackalloc byte[LineCap];
            int n = 0;
            fixed (char* section = "[Language]")
            {
                for (int k = 0; section[k] != '\0' && n < LineCap; k++) line[n++] = (byte)section[k];
            }
            line[n++] = (byte)'\r';
            line[n++] = (byte)'\n';
            for (int k = 0; k < langLen && n < LineCap; k++) line[n++] = (byte)lang[k];
            line[n++] = (byte)'\r';
            line[n++] = (byte)'\n';

            int written = Syscall.WriteFile(h, line, n);
            Syscall.Close(h);
            return written >= 0 ? 0 : written;
        }

        // ---- current user name ----

        public static int GetCurrentUser(char* nameBuf, int nameCap)
        {
            var bytes = stackalloc byte[NameCap];
            int rc = Syscall.WhoAmI(bytes, nameCap);
            if (rc > 0)
            {
                for (int k = 0; k < rc; k++) nameBuf[k] = (char)bytes[k];
            }
            return rc;
        }

        // ---- language resolution ----

        // Resolves the effective language: user config → global config → EN-US.
        // Writes the language into `outLang` (cap 8) and returns its length.
        // Writes the source description into `outSource` (cap 32) and returns
        // its length (NUL-terminated).
        public static int ResolveEffectiveLanguage(char* outLang, int outLangCap,
                                                    char* outSource, int outSourceCap)
        {
            // 1. User configuration.
            var userName = stackalloc char[NameCap];
            int userNameLen = GetCurrentUser(userName, NameCap);
            if (userNameLen > 0)
            {
                var path = stackalloc byte[PathCap];
                int pathLen = BuildUserConfPath(userName, userNameLen, path, PathCap);
                var lang = stackalloc char[8];
                int langLen = ReadConfigLang(path, pathLen, lang, 8);
                if (langLen > 0 && (IsValidLanguage(lang, langLen) || IsValidLanguagePtBr(lang, langLen)))
                {
                    for (int k = 0; k < langLen && k < outLangCap; k++) outLang[k] = lang[k];
                    int s = 0;
                    fixed (char* src = "user configuration")
                    {
                        for (; src[s] != '\0' && s < outSourceCap; s++) outSource[s] = src[s];
                    }
                    outSource[s] = '\0';
                    return langLen;
                }
            }

            // 2. Global configuration.
            var gpath = stackalloc byte[PathCap];
            int gpathLen = BuildGlobalConfPath(gpath, PathCap);
            var glang = stackalloc char[8];
            int glangLen = ReadConfigLang(gpath, gpathLen, glang, 8);
            if (glangLen > 0 && (IsValidLanguage(glang, glangLen) || IsValidLanguagePtBr(glang, glangLen)))
            {
                for (int k = 0; k < glangLen && k < outLangCap; k++) outLang[k] = glang[k];
                int s = 0;
                fixed (char* src = "global configuration")
                {
                    for (; src[s] != '\0' && s < outSourceCap; s++) outSource[s] = src[s];
                }
                outSource[s] = '\0';
                return glangLen;
            }

            // 3. Built-in default.
            fixed (char* def = "EN-US")
            {
                for (int k = 0; k < 5 && k < outLangCap; k++) outLang[k] = def[k];
            }
            int ds = 0;
            fixed (char* src = "built-in default")
            {
                for (; src[ds] != '\0' && ds < outSourceCap; ds++) outSource[ds] = src[ds];
            }
            outSource[ds] = '\0';
            return 5;
        }
    }
}
