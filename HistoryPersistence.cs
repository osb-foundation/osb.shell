using OsbKT;

namespace Osb.Shell.Userspace
{
    // Persistent history storage for OSB Shell.
    //
    // File format (HISTORY.LOG):
    //   One entry per line: TIMESTAMP|COMMAND
    //   TIMESTAMP = yyyy-MM-dd HH:mm:ss (19 chars, fixed)
    //   COMMAND = command text with '|' escaped as '||'
    //   Empty lines and malformed lines are skipped on load.
    //
    // Path: A:\OSB\<USER>\HISTORY.LOG
    // Max entries retained: 1000 (oldest dropped first).
    //
    // Persistence policy: the complete ring is committed synchronously after
    // every accepted command (History.Push returns whether an entry was added),
    // on logout, and before reboot. The commit writes HISTORY.LOG~TMP first and
    // only replaces HISTORY.LOG after the temp is fully written and sized, so a
    // failed write never destroys the last committed file. The kernel's Rename
    // does not overwrite an existing destination (EEXIST), so the replace is
    // Delete(target) + Rename(temp, target); RecoverTemp handles the tiny
    // window between those two calls at the next login.
    internal static unsafe class HistoryPersistence
    {
        public const int MaxEntries = 1000;
        public const int TimestampLen = 19; // "yyyy-MM-dd HH:mm:ss"
        public const int LineCap = 256;     // max chars per line in file (timestamp + | + command)
        public const int PathCap = 260;

        private static bool _enabled = false;
        private static bool _saveFailed = false;

        // Call after login to activate persistence for the current user.
        public static void Enable(char* userName, int userNameLen)
        {
            if (userNameLen <= 0 || userNameLen > 64) return;
            _enabled = true;
            var path = stackalloc byte[PathCap];
            int plen = BuildHistoryPath(userName, userNameLen, path, PathCap);
            RecoverTemp(path, plen);
            History.Reset();   // fresh ring before loading the persisted entries
            LoadHistory(path, plen);
            // Ensure the history file exists so it's visible in directory listings.
            if (!EnsureHistoryFile(path, plen))
                PrintSaveFailure();
        }

        // Call on logout to save and disable persistence.
        public static void Disable()
        {
            if (!_enabled) return;
            bool ok = SaveCurrent();
            _enabled = false;
            if (!ok) PrintSaveFailure();
        }

        // Save the current ring for the logged-in user. Returns false on a
        // filesystem error; on a failed temp write the target file is left as
        // the last committed state.
        public static bool SaveCurrent()
        {
            if (!_enabled) return true;
            var userName = stackalloc char[64];
            int n = ConfigPersistence.GetCurrentUser(userName, 64);
            if (n <= 0) { _saveFailed = true; return false; }
            var path = stackalloc byte[PathCap];
            int plen = BuildHistoryPath(userName, n, path, PathCap);
            return SaveHistory(path, plen);
        }

        // Save after an accepted command, surfacing a failed write instead of
        // silently pretending the history is persisted.
        public static void SaveCurrentOrWarn()
        {
            if (!_enabled) return;
            if (!SaveCurrent()) PrintSaveFailure();
        }

        private static void PrintSaveFailure()
        {
            int effLang = I18nCatalog.GetEffectiveLanguage();
            fixed (char* key = "shell.history.save_failed")
                I18nCatalog.PrintKey(effLang, key, 0);
            Syscall.PutChar('\r');
            Syscall.PutChar('\n');
        }

        // Builds the history file path: A:\OSB\<USER>\HISTORY.LOG
        private static int BuildHistoryPath(char* userName, int userNameLen, byte* dst, int cap)
        {
            int n = 0;
            fixed (char* prefix = "A:\\OSB\\")
            {
                for (int k = 0; prefix[k] != '\0' && n < cap; k++) dst[n++] = (byte)prefix[k];
            }
            for (int k = 0; k < userNameLen && n < cap; k++)
            {
                char c = userName[k];
                if (c >= 'a' && c <= 'z') c -= (char)32;
                dst[n++] = (byte)c;
            }
            fixed (char* suffix = "\\HISTORY.LOG")
            {
                for (int k = 0; suffix[k] != '\0' && n < cap; k++) dst[n++] = (byte)suffix[k];
            }
            return n;
        }

        // Loads history from file into the in-memory ring.
        private static void LoadHistory(byte* path, int pathLen)
        {
            int h = Syscall.Open(path, pathLen);
            if (h < 0) return; // missing file is normal first-use

            const int ChunkSize = 4096;
            var chunk = stackalloc byte[ChunkSize];
            var lineBuf = stackalloc byte[LineCap];
            int lineLen = 0;

            for (;;)
            {
                int got = Syscall.Read(h, chunk, ChunkSize);
                if (got <= 0) break;

                int p = 0;
                while (p < got)
                {
                    byte b = chunk[p++];
                    if (b == (byte)'\n' || b == (byte)'\r')
                    {
                        if (lineLen > 0)
                        {
                            ParseHistoryLine(lineBuf, lineLen);
                            lineLen = 0;
                        }
                        // Skip consecutive \r\n
                        while (p < got && (chunk[p] == (byte)'\n' || chunk[p] == (byte)'\r')) p++;
                    }
                    else if (lineLen < LineCap - 1)
                    {
                        lineBuf[lineLen++] = b;
                    }
                }
            }

            // Process last line if no trailing newline
            if (lineLen > 0)
            {
                ParseHistoryLine(lineBuf, lineLen);
            }

            Syscall.Close(h);
        }

        // True when the last save attempt hit a filesystem error (the write
        // failed or a partial write occurred); callers must not treat a save
        // as successful while this is set.
        public static bool SaveFailed => _saveFailed;

        // Ensures the history file exists (creates it if missing, with current history).
        private static bool EnsureHistoryFile(byte* path, int pathLen)
        {
            _saveFailed = false;
            // Check if file already exists
            uint ino; ushort mode, uid; ulong size;
            if (Syscall.ResolvePath(path, pathLen, out ino, out mode, out uid, out size))
            {
                return true; // File exists, nothing to do
            }
            return SaveHistory(path, pathLen);
        }

        // Recovers the temp-file commit window after an unexpected reset:
        // if the target is gone but a complete temp exists, promote it;
        // otherwise drop a stale temp. The loader also skips a partial tail.
        private static void RecoverTemp(byte* path, int pathLen)
        {
            byte* tmp = stackalloc byte[PathCap];
            int tmpLen = BuildTempPath(path, pathLen, tmp, PathCap);
            if (tmpLen <= 0) return;

            uint ti; ushort tm, tu; ulong ts;
            bool hasTarget = Syscall.ResolvePath(path, pathLen, out ti, out tm, out tu, out ts);
            bool hasTemp = Syscall.ResolvePath(tmp, tmpLen, out ti, out tm, out tu, out ts);
            if (hasTemp && !hasTarget)
            {
                // Crash between deleting the old target and renaming the temp
                // into place: the temp holds the complete new history.
                if (Syscall.Rename(tmp, tmpLen, path, pathLen) < 0)
                    Syscall.Delete(tmp, tmpLen);
            }
            else if (hasTemp)
            {
                // Target is the committed state; the temp is stale.
                Syscall.Delete(tmp, tmpLen);
            }
        }

        // Parses a single history line: TIMESTAMP|COMMAND
        private static void ParseHistoryLine(byte* lineBuf, int lineLen)
        {
            if (lineLen == 0) return;

            // Find first '|' separator
            int sep = -1;
            for (int k = 0; k < lineLen; k++)
            {
                if (lineBuf[k] == (byte)'|') { sep = k; break; }
            }
            if (sep < TimestampLen) return; // malformed: timestamp too short or missing

            // Extract command (after separator)
            int cmdStart = sep + 1;
            int cmdLen = lineLen - cmdStart;
            if (cmdLen <= 0) return;

            // Unescape '||' -> '|' in command
            var cmd = stackalloc char[LineCap];
            int clen = 0;
            for (int k = 0; k < cmdLen && clen < LineCap - 1; k++)
            {
                char c = (char)lineBuf[cmdStart + k];
                if (c == '|' && k + 1 < cmdLen && lineBuf[cmdStart + k + 1] == (byte)'|')
                {
                    cmd[clen++] = '|';
                    k++; // skip escaped pipe
                }
                else
                {
                    cmd[clen++] = c;
                }
            }
            if (clen > 0)
            {
                History.Push(cmd, clen);
            }
        }

        // Writes the visible ring to an open handle. Returns the byte count or
        // -1 on a short/write error.
        private static int WriteRing(int h)
        {
            int total = 0;
            int count = History.Count;
            var lineBuf = stackalloc byte[LineCap];
            var cmdBuf = stackalloc char[History.LineCap];
            var tsBuf = stackalloc char[History.TimestampCap];

            for (int idx = 0; idx < count; idx++)
            {
                int clen;
                History.CopyVisible(idx, cmdBuf, out clen);
                if (clen <= 0) continue;

                int tlen;
                History.CopyTimestamp(idx, tsBuf, out tlen);
                if (tlen != History.TimestampLen) continue;

                // Build line: TIMESTAMP|COMMAND (with '|' -> '||')
                int n = 0;
                for (int k = 0; k < History.TimestampLen && n < LineCap - 1; k++) lineBuf[n++] = (byte)tsBuf[k];
                if (n < LineCap - 1) lineBuf[n++] = (byte)'|';

                for (int k = 0; k < clen && n < LineCap - 1; k++)
                {
                    char c = cmdBuf[k];
                    if (c == '|')
                    {
                        if (n + 1 < LineCap - 1) { lineBuf[n++] = (byte)'|'; lineBuf[n++] = (byte)'|'; }
                        else break;
                    }
                    else
                    {
                        lineBuf[n++] = (byte)c;
                    }
                }
                if (n < LineCap - 1) lineBuf[n++] = (byte)'\n';

                int w = Syscall.WriteFile(h, lineBuf, n);
                if (w != n) return -1;
                total += n;
            }
            return total;
        }

        // Commits the complete ring: write HISTORY.LOG~TMP, verify it, then
        // replace HISTORY.LOG. A failed temp write leaves the old file intact.
        private static bool SaveHistory(byte* path, int pathLen)
        {
            _saveFailed = false;
            EnsureParent(path, pathLen);

            byte* tmp = stackalloc byte[PathCap];
            int tmpLen = BuildTempPath(path, pathLen, tmp, PathCap);
            if (tmpLen <= 0) { _saveFailed = true; return false; }

            int h = Syscall.CreateFile(tmp, tmpLen);
            if (h < 0) { _saveFailed = true; return false; }

            int total = WriteRing(h);
            Syscall.Close(h);

            if (total < 0)
            {
                Syscall.Delete(tmp, tmpLen);
                _saveFailed = true;
                return false;
            }

            // Verify the committed temp size before replacing the target;
            // this also catches a failed close/flush.
            uint ti; ushort tm, tu; ulong tsize;
            if (!Syscall.ResolvePath(tmp, tmpLen, out ti, out tm, out tu, out tsize)
                || tsize != (ulong)total)
            {
                Syscall.Delete(tmp, tmpLen);
                _saveFailed = true;
                return false;
            }

            // Rename does not overwrite (EEXIST); remove the old target only
            // after the complete new content is staged in the temp.
            bool targetExisted = Syscall.ResolvePath(path, pathLen, out ti, out tm, out tu, out tsize);
            if (targetExisted)
            {
                if (Syscall.Delete(path, pathLen) < 0)
                {
                    // The old target is intact; the temp is a redundant
                    // failed attempt and must not be left behind.
                    Syscall.Delete(tmp, tmpLen);
                    _saveFailed = true;
                    return false;
                }
            }
            if (Syscall.Rename(tmp, tmpLen, path, pathLen) < 0)
            {
                _saveFailed = true;
                return false; // target removed, temp is the complete new content
            }
            return true;
        }

        private static void EnsureParent(byte* path, int pathLen)
        {
            byte* dirPath = stackalloc byte[PathCap];
            int slash = pathLen - 1;
            while (slash >= 0 && path[slash] != (byte)'\\') slash--;
            if (slash <= 0) return;
            for (int k = 0; k < slash && k < PathCap; k++) dirPath[k] = path[k];
            EnsureDir(dirPath, slash);
        }

        private static int BuildTempPath(byte* path, int pathLen, byte* dst, int cap)
        {
            if (pathLen > cap - 4) return 0;
            int n = 0;
            for (int k = 0; k < pathLen; k++) dst[n++] = path[k];
            fixed (char* suffix = "~TMP")
            {
                for (int k = 0; suffix[k] != '\0' && n < cap; k++) dst[n++] = (byte)suffix[k];
            }
            return n;
        }

        // Ensures all directories in path exist (mkdir -p).
        private static void EnsureDir(byte* dirPath, int dirLen)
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
                    Syscall.Mkdir(tmp, n);
                }
            }
        }
    }
}