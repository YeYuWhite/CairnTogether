using System;
using System.Security.Cryptography;

static class AuthWire {
 public const int Tag=16;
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
