using System;
using System.Security.Cryptography;
using System.Text;
static class AuthWire {
 public const int Tag=16, MinSecret=12;
 public static bool ValidSecret(string s)=>!string.IsNullOrWhiteSpace(s)&&s.Length>=MinSecret&&s.Length<=128;
 public static byte[] Key(string secret)=>SHA256.HashData(Encoding.UTF8.GetBytes("CairnTogether/room/v8:"+secret));
 public static string Generate()=>Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
 public static bool Sign(byte[] b,int length,byte[] key){
  if(key==null||b.Length!=length+Tag)return false;
  Span<byte> mac=stackalloc byte[32];HMACSHA256.HashData(key,b.AsSpan(0,length),mac);mac.Slice(0,Tag).CopyTo(b.AsSpan(length));return true;
 }
 public static bool Verify(byte[] b,int length,byte[] key){
  if(key==null||b.Length!=length+Tag)return false;
  Span<byte> mac=stackalloc byte[32];HMACSHA256.HashData(key,b.AsSpan(0,length),mac);
  return CryptographicOperations.FixedTimeEquals(b.AsSpan(length,Tag),mac.Slice(0,Tag));
 }
}
