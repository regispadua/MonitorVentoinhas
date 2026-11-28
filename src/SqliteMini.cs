using System;
using System.Runtime.InteropServices;
using System.Text;

namespace MonitorVentoinhas
{
    internal sealed class SqliteMini : IDisposable
    {
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_open_v2(byte[] filename, out IntPtr db, int flags, IntPtr vfs);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_close(IntPtr db);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_exec(IntPtr db, byte[] sql, IntPtr cb, IntPtr arg, out IntPtr err);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_free(IntPtr ptr);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int nByte, out IntPtr stmt, out IntPtr tail);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_step(IntPtr stmt);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_finalize(IntPtr stmt);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_bind_text(IntPtr stmt, int idx, byte[] text, int n, IntPtr destructor);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_bind_double(IntPtr stmt, int idx, double val);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_bind_int64(IntPtr stmt, int idx, long val);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sqlite3_column_text(IntPtr stmt, int idx);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern double sqlite3_column_double(IntPtr stmt, int idx);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern long sqlite3_column_int64(IntPtr stmt, int idx);

        private IntPtr db;
        private static readonly IntPtr SQLITE_TRANSIENT = new IntPtr(-1);
        public bool IsOpen { get { return db != IntPtr.Zero; } }

        public static SqliteMini Open(string path)
        {
            SqliteMini s = new SqliteMini();
            byte[] fn = Utf8(path);
            int rc = sqlite3_open_v2(fn, out s.db, 6, IntPtr.Zero); // READWRITE|CREATE
            if (rc != 0) { try { s.Dispose(); } catch { } return null; }
            s.Exec("PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL;");
            return s;
        }

        public void Exec(string sql)
        {
            if (db == IntPtr.Zero) return;
            IntPtr err;
            sqlite3_exec(db, Utf8(sql), IntPtr.Zero, IntPtr.Zero, out err);
            if (err != IntPtr.Zero) sqlite3_free(err);
        }

        public IntPtr Prepare(string sql)
        {
            if (db == IntPtr.Zero) return IntPtr.Zero;
            IntPtr stmt; IntPtr tail;
            int rc = sqlite3_prepare_v2(db, Utf8(sql), -1, out stmt, out tail);
            return rc == 0 ? stmt : IntPtr.Zero;
        }

        public bool Step(IntPtr stmt) { return sqlite3_step(stmt) == 100; } // ROW
        public void Done(IntPtr stmt) { sqlite3_step(stmt); }
        public void Finalize(IntPtr stmt) { if (stmt != IntPtr.Zero) sqlite3_finalize(stmt); }
        public void BindText(IntPtr stmt, int idx, string val) { byte[] b = Utf8(val ?? ""); sqlite3_bind_text(stmt, idx, b, b.Length - 1, SQLITE_TRANSIENT); }
        public void BindDouble(IntPtr stmt, int idx, double val) { sqlite3_bind_double(stmt, idx, val); }
        public void BindLong(IntPtr stmt, int idx, long val) { sqlite3_bind_int64(stmt, idx, val); }
        public string ColText(IntPtr stmt, int idx) { IntPtr p = sqlite3_column_text(stmt, idx); return p == IntPtr.Zero ? "" : PtrToUtf8(p); }
        public double ColDouble(IntPtr stmt, int idx) { return sqlite3_column_double(stmt, idx); }
        public long ColLong(IntPtr stmt, int idx) { return sqlite3_column_int64(stmt, idx); }

        public void Dispose() { if (db != IntPtr.Zero) { sqlite3_close(db); db = IntPtr.Zero; } }

        private static byte[] Utf8(string s) { return Encoding.UTF8.GetBytes((s ?? "") + "\0"); }
        private static string PtrToUtf8(IntPtr p)
        {
            int len = 0; while (Marshal.ReadByte(p, len) != 0) len++;
            byte[] buf = new byte[len]; Marshal.Copy(p, buf, 0, len);
            return Encoding.UTF8.GetString(buf);
        }
    }
}
