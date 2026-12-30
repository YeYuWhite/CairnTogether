#!/usr/bin/env python3
"""Build and run actual platform-independent production code on .NET 8.
Does not start Cairn; does not compile against the proprietary game bindings."""
import os, pathlib, subprocess, sys, json
root=pathlib.Path(__file__).resolve().parent
dotnet=pathlib.Path(sys.argv[1] if len(sys.argv)>1 else "dotnet")
sdkline=[line for line in subprocess.check_output([str(dotnet),"--list-sdks"],text=True).splitlines() if line.startswith("8.")][-1]
version,sdkbase=sdkline.split(" [",1);sdkbase=pathlib.Path(sdkbase[:-1])
pack=sorted((sdkbase.parent/"packs"/"Microsoft.NETCore.App.Ref").glob("8.*"))[-1]/"ref"/"net8.0"
refs=["/r:"+str(f) for f in pack.glob("*.dll")]
csc=sdkbase/version/"Roslyn/bincore/csc.dll"
out=root/"cloud-test-results"
out.mkdir(exist_ok=True)
cases={"HudRegression":["RescuePromptModel","SharedAnchorProtocol","RopeControls","WorldWire"],"AnchorRegression":["SharedAnchorProtocol","RopeControls"],"ChatCheck":["ChatLog","ChatChannel","AuthWire","WorldWire"],"AuthCheck":["AuthWire","WorldWire"],"WorldCheck":["WorldWire"],"MotionCheck":["Motion"],"RoomFlowCheck":["RoomFlow"],"RopeCheck":["RopeControls"],"RopeVisualCheck":["RopeVisualWire","AuthWire","WorldWire"],"RescueRegression":["RopeControls","TetherGeometry","RescueEligibility"],"ReceiverRegression":["RopeControls","TetherGeometry","RescueEligibility","ReceiverDrive"],"PresenceRegression":["PeerPresence","ChatLog","WorldWire","AuthWire"],"LinkRegression":["LinkWire","ChatChannel","ChatLog","AuthWire","WorldWire"]}
passes=0
for name,source in cases.items():
 dll=out/(name+".dll")
 cmd=[str(dotnet),str(csc),"/nologo","/nostdlib","/target:exe","/out:"+str(dll),*refs,*(str(root/"src"/(s+".cs")) for s in source),str(root/"tests"/(name+".cs"))]
 subprocess.run(cmd,check=True)
 (out/(name+".runtimeconfig.json")).write_text(json.dumps({"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}))
 result=subprocess.run([str(dotnet),str(dll)],text=True,capture_output=True,check=True)
 print(name+":");print(result.stdout,end="")
 (out/(name+".txt")).write_text(result.stdout)
 passes+=sum(line.startswith("PASS") for line in result.stdout.splitlines())
print(f"SUCCESS: {len(cases)} executable suites, {passes} PASS records.")
