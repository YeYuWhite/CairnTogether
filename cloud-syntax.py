#!/usr/bin/env python3
"""Roslyn parse check of all production C# under Windows CAIRN build flag."""
import json, pathlib, shutil, subprocess, sys
root=pathlib.Path(__file__).resolve().parent
dotnet=sys.argv[1] if len(sys.argv)>1 else "dotnet"
sdkline=[line for line in subprocess.check_output([dotnet,"--list-sdks"],text=True).splitlines() if line.startswith("8.")][-1]
version,sdkbase=sdkline.split(" [",1);sdkbase=pathlib.Path(sdkbase[:-1])
pack=sorted((sdkbase.parent/"packs"/"Microsoft.NETCore.App.Ref").glob("8.*"))[-1]/"ref"/"net8.0"
out=root/"cloud-test-results"/"syntax";out.mkdir(parents=True,exist_ok=True)
roslyn=sdkbase/version/"Roslyn/bincore"
libs=["Microsoft.CodeAnalysis.dll","Microsoft.CodeAnalysis.CSharp.dll"]
refs=["/r:"+str(f) for f in pack.glob("*.dll")]+["/r:"+str(roslyn/f) for f in libs]
dll=out/"SourceSyntaxCheck.dll"
subprocess.run([dotnet,str(roslyn/"csc.dll"),"/nologo","/nostdlib","/target:exe","/out:"+str(dll),*refs,str(root/"tests"/"SourceSyntaxCheck.cs")],check=True)
for f in libs:shutil.copyfile(roslyn/f,out/f)
(out/"SourceSyntaxCheck.runtimeconfig.json").write_text(json.dumps({"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}))
result=subprocess.run([dotnet,str(dll),str(root/"src")],text=True,capture_output=True,check=True)
print(result.stdout.strip())
(root/"cloud-test-results"/"SourceSyntaxCheck.txt").write_text(result.stdout)
