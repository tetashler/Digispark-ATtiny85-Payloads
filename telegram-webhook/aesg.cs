using System;
using System.Runtime.InteropServices;
using System.Text;

// AES-256-GCM through bcrypt.dll. Windows PowerShell 5.1 has no AesGcm type.
public static class AesG {
  [StructLayout(LayoutKind.Sequential)]
  struct Info {
    public uint cbSize, dwInfoVersion;
    public IntPtr pbNonce; public uint cbNonce;
    public IntPtr pbAuthData; public uint cbAuthData;
    public IntPtr pbTag; public uint cbTag;
    public IntPtr pbMacContext; public uint cbMacContext, cbAAD;
    public ulong cbData; public uint dwFlags;
  }

  [DllImport("bcrypt.dll", CharSet = CharSet.Unicode)]
  static extern int BCryptOpenAlgorithmProvider(out IntPtr h, string alg, string impl, int flags);
  [DllImport("bcrypt.dll", CharSet = CharSet.Unicode)]
  static extern int BCryptSetProperty(IntPtr h, string prop, byte[] val, int len, int flags);
  [DllImport("bcrypt.dll")]
  static extern int BCryptGenerateSymmetricKey(IntPtr h, out IntPtr k, IntPtr buf, int blen, byte[] secret, int slen, int flags);
  [DllImport("bcrypt.dll")]
  static extern int BCryptDecrypt(IntPtr k, byte[] input, int ilen, ref Info info, byte[] iv, int ivlen, byte[] output, int olen, out int rlen, int flags);
  [DllImport("bcrypt.dll")]
  static extern int BCryptDestroyKey(IntPtr k);

  static IntPtr Open(out IntPtr key, byte[] secret) {
    IntPtr h;
    if (BCryptOpenAlgorithmProvider(out h, "AES", null, 0) != 0) throw new Exception("bcrypt open");
    byte[] mode = Encoding.Unicode.GetBytes("ChainingModeGCM\0");
    BCryptSetProperty(h, "ChainingMode", mode, mode.Length, 0);
    if (BCryptGenerateSymmetricKey(h, out key, IntPtr.Zero, 0, secret, secret.Length, 0) != 0) throw new Exception("bcrypt key");
    return h;
  }

  static Info Make(IntPtr nonce, int nlen, IntPtr tag, int tlen, int clen) {
    var i = new Info();
    i.cbSize = (uint)Marshal.SizeOf(typeof(Info));
    i.dwInfoVersion = 1;
    i.pbNonce = nonce; i.cbNonce = (uint)nlen;
    i.pbTag = tag; i.cbTag = (uint)tlen;
    i.cbData = (ulong)clen;
    return i;
  }

  // Decrypts and verifies the tag; throws when the key is wrong.
  public static byte[] Dec(byte[] key, byte[] nonce, byte[] ct, byte[] tag) {
    IntPtr k;
    IntPtr h = Open(out k, key);
    var n = GCHandle.Alloc(nonce, GCHandleType.Pinned);
    var t = GCHandle.Alloc(tag, GCHandleType.Pinned);
    var info = Make(n.AddrOfPinnedObject(), nonce.Length, t.AddrOfPinnedObject(), tag.Length, ct.Length);
    byte[] outBuf = new byte[ct.Length + 16];
    int rlen;
    int r = BCryptDecrypt(k, ct, ct.Length, ref info, null, 0, outBuf, outBuf.Length, out rlen, 0);
    n.Free(); t.Free(); BCryptDestroyKey(k);
    if (r != 0) throw new Exception("bcrypt 0x" + r.ToString("X8"));
    Array.Resize(ref outBuf, rlen);
    return outBuf;
  }
}
