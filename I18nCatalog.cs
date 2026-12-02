using OsbKT;

namespace Osb.Shell.Userspace
{
    // I18nCatalog: lightweight localization catalog for the OSB Shell.
    //
    // Loads system catalogs from A:\OSB\I18N\<lang>.i18n (UTF-8, no BOM),
    // parses "key = value" entries, and provides lookup with fallback:
    //   effective language -> EN-US -> key string.
    //
    // No BCL collections, no GC allocations, no exceptions. Fixed-buffer
    // storage with linear search. Suitable for freestanding NativeAOT.
    //
    // Namespace ownership (per Card 11 architecture):
    //   shell.* — owned by OSB Shell.
    internal static unsafe class I18nCatalog
    {
        // Language indices
        private const int LangEnUs = 0;
        private const int LangPtBr = 1;
        private const int MaxLangs = 2;

        // Catalog capacity
        private const int MaxEntries = 128;
        private const int MaxKeyLen = 48;
        private const int MaxValueLen = 128;

        // Buffer for reading catalog files from disk
        private const int FileBufCap = 8192;

        // Effective language index (resolved from user/global config)
        private static int _effectiveLang = LangEnUs;
        private static bool _loaded;

        // Flat storage: [lang][entry] for keys, values, lengths
        private static CatalogData _data;

        private struct CatalogData
        {
            public fixed char keys[MaxLangs * MaxEntries * MaxKeyLen];
            public fixed char values[MaxLangs * MaxEntries * MaxValueLen];
            public fixed int keyLens[MaxLangs * MaxEntries];
            public fixed int valueLens[MaxLangs * MaxEntries];
            public fixed int entryCounts[MaxLangs];
        }

        // ---- Public API -------------------------------------------------

        // Load both system catalogs from the filesystem. Missing catalogs
        // are tolerated (falls back to EN-US built-in behavior).
        public static void LoadCatalogs()
        {
            if (_loaded) return;
            _loaded = true;

            var p1 = stackalloc char[64];
            var p2 = stackalloc char[64];
            int n1 = CopyToBuf("A:\\OSB\\I18N\\en-US.i18n", p1, 64);
            int n2 = CopyToBuf("A:\\OSB\\I18N\\pt-BR.i18n", p2, 64);
            LoadCatalog(LangEnUs, p1, n1);
            LoadCatalog(LangPtBr, p2, n2);
        }

        // Set the effective language index. Called at startup, after LOGIN,
        // after LOGOUT, and after a successful CONFIG language change.
        public static void SetEffectiveLanguage(int langIndex)
        {
            _effectiveLang = langIndex;
        }

        // Return the effective language index.
        public static int GetEffectiveLanguage() => _effectiveLang;

        // Print a localized message for the given key (no substitution).
        // Falls back to EN-US, then prints the key itself if not found.
        // `key` must be NUL-terminated; keyLen is ignored.
        public static void PrintKey(int langIndex, char* key, int keyLen)
        {
            keyLen = StrLen(key);
            var buf = stackalloc char[MaxValueLen];
            int n;
            if (Lookup(langIndex, key, keyLen, buf, MaxValueLen, out n))
                Syscall.Print(buf, n);
            else
                Syscall.Print(key, keyLen);
        }

        // Print a localized message with {0} replaced by fmtValue.
        // `key` must be NUL-terminated; keyLen is ignored.
        public static void PrintKeyFmt(int langIndex, char* key, int keyLen,
            char* fmtValue, int fmtValueLen)
        {
            keyLen = StrLen(key);
            var tmpl = stackalloc char[MaxValueLen];
            int tn;
            if (!Lookup(langIndex, key, keyLen, tmpl, MaxValueLen, out tn))
            {
                Syscall.Print(key, keyLen);
                return;
            }
            PrintFormatted(tmpl, tn, fmtValue, fmtValueLen);
        }

        // Print a localized message with {0} replaced by a string literal.
        // `key` must be NUL-terminated; keyLen is ignored.
        public static void PrintKeyFmtStr(int langIndex, char* key, int keyLen,
            string fmtValue)
        {
            keyLen = StrLen(key);
            var fv = stackalloc char[128];
            int fvl = fmtValue.Length;
            if (fvl > 127) fvl = 127;
            for (int k = 0; k < fvl; k++) fv[k] = fmtValue[k];
            PrintKeyFmt(langIndex, key, keyLen, fv, fvl);
        }

        // Look up a key in the effective language catalog (with EN-US fallback).
        // Returns true if found (in any catalog), false if absent everywhere.
        // `key` must be NUL-terminated; keyLen is ignored.
        public static bool Lookup(int langIndex, char* key, int keyLen,
            char* outBuf, int outCap, out int outLen)
        {
            keyLen = StrLen(key);
            outLen = 0;
            if (FindEntry(langIndex, key, keyLen, outBuf, outCap, out outLen))
                return true;
            if (langIndex != LangEnUs &&
                FindEntry(LangEnUs, key, keyLen, outBuf, outCap, out outLen))
                return true;
            return false;
        }

        // Resolve the effective language tag string ("EN-US" or "PT-BR").
        public static void GetEffectiveLanguageTag(char* outBuf, int outCap, out int outLen)
        {
            var tag = _effectiveLang == LangPtBr ? "PT-BR" : "EN-US";
            outLen = CopyToBuf(tag, outBuf, outCap);
        }

        // ---- Internal: catalog loading ----------------------------------

        private static void LoadCatalog(int langIndex, char* path, int pathLen)
        {
            var bpath = stackalloc byte[260];
            Narrow(path, bpath, pathLen);
            int h = Syscall.Open(bpath, pathLen);
            if (h < 0) return;

            var fbuf = stackalloc byte[FileBufCap];
            int total = 0;
            for (;;)
            {
                int got = Syscall.Read(h, fbuf + total, FileBufCap - total);
                if (got <= 0) break;
                total += got;
                if (total >= FileBufCap) break;
            }
            Syscall.Close(h);

            if (total == 0) return;
            ParseCatalog(langIndex, fbuf, total);
        }

        // Parse raw catalog text into fixed-buffer entries.
        private static void ParseCatalog(int langIndex, byte* text, int textLen)
        {
            fixed (CatalogData* d = &_data)
            {
                int baseIdx = langIndex * MaxEntries;
                int count = d->entryCounts[langIndex];
                int i = 0;

                while (i < textLen && count < MaxEntries)
                {
                    while (i < textLen && (text[i] == (byte)' ' || text[i] == (byte)'\t' ||
                                           text[i] == (byte)'\r' || text[i] == (byte)'\n')) i++;
                    if (i >= textLen) break;

                    if (text[i] == (byte)'#')
                    {
                        while (i < textLen && text[i] != (byte)'\n' && text[i] != (byte)'\r') i++;
                        continue;
                    }

                    int lineStart = i;
                    while (i < textLen && text[i] != (byte)'\n' && text[i] != (byte)'\r') i++;
                    int lineLen = i - lineStart;
                    if (lineLen == 0) continue;

                    while (lineLen > 0 &&
                           (text[lineStart + lineLen - 1] == (byte)'\r' ||
                            text[lineStart + lineLen - 1] == (byte)'\n')) lineLen--;

                    int eq = -1;
                    for (int k = 0; k < lineLen; k++)
                        if (text[lineStart + k] == (byte)'=') { eq = k; break; }
                    if (eq < 1) continue;

                    int kStart = lineStart;
                    int kEnd = lineStart + eq;
                    while (kStart < kEnd && text[kStart] == (byte)' ') kStart++;
                    while (kEnd > kStart && text[kEnd - 1] == (byte)' ') kEnd--;
                    int kLen = kEnd - kStart;
                    if (kLen == 0 || kLen > MaxKeyLen) continue;

                    int vStart = lineStart + eq + 1;
                    int vEnd = lineStart + lineLen;
                    while (vStart < vEnd && text[vStart] == (byte)' ') vStart++;
                    while (vEnd > vStart && text[vEnd - 1] == (byte)' ') vEnd--;
                    int vLen = vEnd - vStart;
                    if (vLen == 0) continue;

                    if (HasKey(d, langIndex, baseIdx, count, text, kStart, kLen)) continue;

                    int entryIdx = baseIdx + count;
                    char* keys = d->keys;
                    char* values = d->values;
                    int kOff = entryIdx * MaxKeyLen;
                    int vOff = entryIdx * MaxValueLen;
                    for (int k = 0; k < kLen; k++) keys[kOff + k] = (char)text[kStart + k];
                    for (int k = 0; k < vLen; k++) values[vOff + k] = (char)text[vStart + k];
                    d->keyLens[entryIdx] = kLen;
                    d->valueLens[entryIdx] = vLen;
                    count++;
                }
                d->entryCounts[langIndex] = count;
            }
        }

        private static bool HasKey(CatalogData* d, int langIndex, int baseIdx, int count,
            byte* text, int keyStart, int kLen)
        {
            char* keys = d->keys;
            for (int e = 0; e < count; e++)
            {
                int idx = baseIdx + e;
                int elen = d->keyLens[idx];
                if (elen != kLen) continue;
                int off = idx * MaxKeyLen;
                bool match = true;
                for (int k = 0; k < kLen; k++)
                {
                    char a = keys[off + k];
                    char b = (char)text[keyStart + k];
                    if (a >= 'a' && a <= 'z') a -= (char)32;
                    if (b >= 'a' && b <= 'z') b -= (char)32;
                    if (a != b) { match = false; break; }
                }
                if (match) return true;
            }
            return false;
        }

        private static bool FindEntry(int langIndex, char* key, int keyLen,
            char* outBuf, int outCap, out int outLen)
        {
            outLen = 0;
            fixed (CatalogData* d = &_data)
            {
                int baseIdx = langIndex * MaxEntries;
                int count = d->entryCounts[langIndex];
                char* keys = d->keys;
                char* values = d->values;
                for (int e = 0; e < count; e++)
                {
                    int idx = baseIdx + e;
                    int elen = d->keyLens[idx];
                    if (elen != keyLen) continue;
                    int off = idx * MaxKeyLen;
                    bool match = true;
                    for (int k = 0; k < keyLen; k++)
                    {
                        char a = keys[off + k];
                        char b = key[k];
                        if (a >= 'a' && a <= 'z') a -= (char)32;
                        if (b >= 'a' && b <= 'z') b -= (char)32;
                        if (a != b) { match = false; break; }
                    }
                    if (!match) continue;

                    int vlen = d->valueLens[idx];
                    if (vlen >= outCap) vlen = outCap - 1;
                    int voff = idx * MaxValueLen;
                    for (int k = 0; k < vlen; k++) outBuf[k] = values[voff + k];
                    outLen = vlen;
                    return true;
                }
            }
            return false;
        }

        private static void PrintFormatted(char* tmpl, int tmplLen,
            char* fmtValue, int fmtValueLen)
        {
            int i = 0;
            while (i < tmplLen)
            {
                if (tmpl[i] == '{' && i + 2 < tmplLen &&
                    tmpl[i + 1] == '0' && tmpl[i + 2] == '}')
                {
                    Syscall.Print(fmtValue, fmtValueLen);
                    i += 3;
                }
                else
                {
                    Syscall.Print(tmpl + i, 1);
                    i++;
                }
            }
        }

        private static int CopyToBuf(string src, char* dst, int cap)
        {
            int n = src.Length;
            if (n > cap) n = cap;
            fixed (char* p = src)
            {
                for (int k = 0; k < n; k++) dst[k] = p[k];
            }
            return n;
        }

        private static void Narrow(char* src, byte* dst, int n)
        {
            for (int k = 0; k < n; k++) dst[k] = (byte)src[k];
        }

        private static int StrLen(char* s)
        {
            int n = 0;
            while (s[n] != '\0') n++;
            return n;
        }
    }
}
