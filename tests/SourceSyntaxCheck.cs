using System;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
class SourceSyntaxCheck {
 static int Main(string[] args){
  string path=args.Length>0?args[0]:"src";int files=0,errors=0;
  foreach(var file in Directory.GetFiles(path,"*.cs")){
   foreach(string[] flags in new[]{new[]{"CAIRN"}}){
    var tree=CSharpSyntaxTree.ParseText(File.ReadAllText(file),new CSharpParseOptions(LanguageVersion.Latest,preprocessorSymbols:flags),file);
    var bad=tree.GetDiagnostics().Where(d=>d.Severity==DiagnosticSeverity.Error).ToArray();
    foreach(var d in bad){Console.WriteLine(d);errors++;}
    files++;
   }
  }
  Console.WriteLine($"{files} source/configuration parses; {errors} syntax errors");
  return errors==0?0:1;
 }
}
