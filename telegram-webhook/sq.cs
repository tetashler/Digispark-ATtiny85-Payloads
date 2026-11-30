using System;
using System.Runtime.InteropServices;
using System.Text;

// Minimal SQLite reader over the inbox winsqlite3.dll.
public static class Sq {
  [DllImport("winsqlite3.dll", CharSet = CharSet.Ansi)]
  public static extern int sqlite3_open(string f, out IntPtr d);
  [DllImport("winsqlite3.dll")]
  public static extern int sqlite3_prepare_v2(IntPtr d, byte[] s, int n, out IntPtr st, IntPtr t);
  [DllImport("winsqlite3.dll")]
  public static extern int sqlite3_step(IntPtr st);
  [DllImport("winsqlite3.dll")]
  public static extern IntPtr sqlite3_column_text(IntPtr st, int i);
  [DllImport("winsqlite3.dll")]
  public static extern int sqlite3_column_bytes(IntPtr st, int i);
  [DllImport("winsqlite3.dll")]
  public static extern void sqlite3_finalize(IntPtr st);
  [DllImport("winsqlite3.dll")]
  public static extern int sqlite3_close(IntPtr d);

  // Row ceiling, so one huge table cannot exhaust RAM.
  public static int Max = 20000;

  public static string[] Rows(string file, string sql) {
    var rows = new System.Collections.Generic.List<string>();
    IntPtr db, st;
    if (sqlite3_open(file, out db) != 0) return rows.ToArray();
    if (sqlite3_prepare_v2(db, Encoding.UTF8.GetBytes(sql), -1, out st, IntPtr.Zero) != 0) return rows.ToArray();
    while (rows.Count < Max && sqlite3_step(st) == 100) {
      int n = sqlite3_column_bytes(st, 0);
      IntPtr p = sqlite3_column_text(st, 0);
      if (p == IntPtr.Zero || n <= 0) continue;
      byte[] buf = new byte[n];
      Marshal.Copy(p, buf, 0, n);
      rows.Add(Encoding.UTF8.GetString(buf));
    }
    sqlite3_finalize(st);
    sqlite3_close(db);
    return rows.ToArray();
  }
}
