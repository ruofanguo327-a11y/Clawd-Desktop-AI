$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
$f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs='UIAutomationClient','UIAutomationTypes','WindowsBase' | ForEach-Object {"/r:$f\WPF\$_.dll"}
function Build-Tool($file,$sources) {
  & "$f\csc.exe" /nologo /target:winexe /codepage:65001 /r:System.Security.dll /r:System.Web.Extensions.dll /r:System.Net.Http.dll @refs "/out:build\$file.exe" @sources
  if($LASTEXITCODE){throw "Failed: $file"}
}
New-Item -ItemType Directory -Force build | Out-Null
Build-Tool PetModelCare @('PetModelCare.cs')
Build-Tool ClawdWindowGuard @('ClawdWindowGuard.cs')
Build-Tool ClawdTyping @('Typing.cs','Pet.cs')
Build-Tool DragCopy @('PetCopy.cs')
Build-Tool Demo @('Demo.cs','Read.cs')
} finally {Pop-Location}



