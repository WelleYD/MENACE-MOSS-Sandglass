#requires -Version 7.4
# Copyright (C) 2026 GaoHuan93
# SPDX-License-Identifier: GPL-3.0-only
[CmdletBinding()]
param(
  [string]$References = (Join-Path $PSScriptRoot 'local-refs'),
  [string]$MelonLoaderRoot,
  [string]$DotNetRoot = (Join-Path $env:ProgramFiles 'dotnet'),
  [switch]$VerifyFrozen
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
if (!$IsWindows -or ![Environment]::Is64BitProcess) {throw 'Use Windows x64 PowerShell 7.'}
function FullPath([string]$Value) { (Resolve-Path -LiteralPath $Value -ErrorAction Stop).ProviderPath }
function Digest([string]$Item) { (Get-FileHash -Algorithm SHA256 -LiteralPath $Item).Hash.ToLowerInvariant() }
function New-Folder([string]$Location) { [void][IO.Directory]::CreateDirectory($Location) }
function Read-Map([string]$Item) { (Get-Content -Raw -LiteralPath $Item | ConvertFrom-Json -AsHashtable) }
$root=$PSScriptRoot
$lock=Read-Map "$root\References.json"
$release=Read-Map "$root\Release.json"
if ($root.Contains(',') -or $root.Contains('=')) { throw 'Extract into a path without commas or equal signs for Roslyn path mapping.' }
$refsRoot=FullPath $References
if (!$MelonLoaderRoot) { $MelonLoaderRoot=Join-Path $refsRoot 'MelonLoader' }
$ml=FullPath $MelonLoaderRoot
$net=FullPath $DotNetRoot
$dotnet=FullPath "$net\dotnet.exe"
$csc=FullPath "$net\sdk\10.0.405\Roslyn\bincore\csc.dll"
$pw=$PSVersionTable.PSVersion.ToString()
$roslyn=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation].Assembly.GetName().Version.ToString()
if ($VerifyFrozen -and ($pw -ne $lock.pwsh -or $roslyn -ne $lock.roslyn)) {
  throw "Frozen toolchain requires PowerShell $($lock.pwsh), Roslyn $($lock.roslyn). Current versions $pw, $roslyn."
}
$observed=[ordered]@{}
foreach ($pair in $lock.inputs.GetEnumerator()) {
  $k=$pair.Key
  $f=if ($k.StartsWith('MelonLoader/')) { Join-Path $ml $k.Substring(12) } else { Join-Path $refsRoot $k }
  $observed[$k]=Digest $f
  if ($observed[$k] -ne $pair.Value) {
    if ($VerifyFrozen -or !$k.StartsWith('MelonLoader/Il2CppAssemblies/')) { throw "Reference mismatch $k" }
    Write-Warning "Local generated reference differs from RC2 $k"
  }
}
foreach ($pair in $lock.tools.GetEnumerator()) {
  if ((Digest (Join-Path $net $pair.Key)) -ne $pair.Value) { throw "Tool mismatch $($pair.Key)" }
}
$inputs=[ordered]@{}
foreach ($map in $release.sources,$release.configuration) {
  foreach ($k in $map.Keys) {
    $inputs[$k]=Digest (Join-Path $root $k)
    if ($VerifyFrozen -and $inputs[$k] -ne $map[$k]) { throw "Frozen input changed $k" }
  }
}
$out=Join-Path $root ('out\'+[Guid]::NewGuid().ToString('N').Substring(0,12))
$work=Join-Path $out 'private-references'
$sdk=Join-Path $work 'sdk'
$fx=Join-Path $work 'net6.0'
New-Folder $sdk
New-Folder $fx
$cli=[IO.Compression.ZipFile]::OpenRead("$refsRoot\jiangyu-cli-win-x64.zip")
try {
  foreach ($name in $lock.sdk.Keys) {
    $entry=$cli.GetEntry("sdk/$name")
    $to=Join-Path $sdk $name
    [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$to)
    if ((Digest $to) -ne $lock.sdk[$name]) {throw "SDK mismatch $name"}
  }
} finally { $cli.Dispose() }
$package=[IO.Compression.ZipFile]::OpenRead("$refsRoot\microsoft.netcore.app.ref.6.0.36.nupkg")
try {
  $framework=[string[]]@(foreach ($entry in $package.Entries) {
    if ($entry.FullName -cmatch '^ref/net6\.0/[^/\\]+\.dll$') {
      $to=Join-Path $fx $entry.Name
      [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$to)
      $to
    }
  })
} finally { $package.Dispose() }
if ($framework.Count -ne 159) {throw 'Expected 159 net6.0 framework references'}
$generated=Join-Path $ml 'Il2CppAssemblies'
$runtime=Join-Path $ml 'net6'
$targets=@{}
foreach ($file in $release.outputs.Keys) {
  $id=[IO.Path]::GetFileNameWithoutExtension($file)
  $targets[$id]=Join-Path $out $file
  New-Folder ([IO.Path]::GetDirectoryName($targets[$id]))
}
foreach ($k in $release.configuration.Keys) {
  $to=Join-Path $out $k.Substring(7)
  New-Folder ([IO.Path]::GetDirectoryName($to))
  [IO.File]::Copy((Join-Path $root $k),$to)
  if ((Digest $to) -ne $inputs[$k]) { throw "Configuration copy differs $k" }
  $null=Read-Map $to
}
$adjusted=[ordered]@{}
function Build-Library([string]$Name,[string]$Unit,[string[]]$Files,[string[]]$LoaderNames,[string[]]$GameNames) {
  $refs=[Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]]::new()
  $held=[Collections.Generic.List[IDisposable]]::new()
  $paths=@($framework)+@("$sdk\Jiangyu.Sdk.dll","$sdk\Jiangyu.Sdk.Menace.dll")
  foreach ($i in $LoaderNames) { $paths+=Join-Path $runtime $i }
  foreach ($i in $GameNames) { $paths+=Join-Path $generated $i }
  try {
    foreach ($refFile in $paths) {
      $stream=[IO.File]::OpenRead($refFile)
      try {
        $module=[Microsoft.CodeAnalysis.ModuleMetadata]::CreateFromStream($stream,[Reflection.PortableExecutable.PEStreamOptions]::PrefetchMetadata)
        $assembly=[Microsoft.CodeAnalysis.AssemblyMetadata]::Create($module)
        $held.Add($assembly)
        $refs.Add($assembly.GetReference())
      } finally { $stream.Dispose() }
    }
    $opt=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary).WithMetadataImportOptions([Microsoft.CodeAnalysis.MetadataImportOptions]::Public)
    $parse=[Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::Default.WithLanguageVersion([Microsoft.CodeAnalysis.CSharp.LanguageVersion]::CSharp10)
    $trees=[Microsoft.CodeAnalysis.SyntaxTree[]]@(foreach ($file in $Files) {
      $body=[IO.File]::ReadAllText((Join-Path "$root\src\$Unit" $file))
      if ($Unit -eq 'Host' -and $file -eq 'Source/Pinned.cs') {
        # Refresh the Fleet and configuration pins for this compile only.
        $pins=[regex]::Matches($body,'\{"([^"]+)","([0-9A-F]{64})"\}')
        if ($pins.Count -ne 20) { throw 'Check the edited release pin table.' }
        foreach ($match in $pins) {
          $key=$match.Groups[1].Value
          $path="Mods/$key"
          if ($path -eq 'Mods/YDFleet04/code/YD.Fleet04.dll' -or $release.configuration.Contains("config/$path")) {
            $hash=(Digest (Join-Path $out $path)).ToUpperInvariant()
            if ($match.Groups[2].Value -cne $hash) {
              if ($VerifyFrozen) {throw "Frozen host pin mismatch $key"}
              $body=$body.Replace($match.Value,$match.Value.Replace($match.Groups[2].Value,$hash))
              $adjusted[$key]=$hash
            }
          } elseif ($VerifyFrozen -and $release.artwork[$path] -ne $match.Groups[2].Value) {
            throw "Art manifest mismatch $key"
          }
        }
      }
      [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($body,$parse,$file,[Text.Encoding]::UTF8)
    })
    $opt=$opt.WithOptimizationLevel([Microsoft.CodeAnalysis.OptimizationLevel]::Release).WithDeterministic($true)
    $cc=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create($Name,$trees,$refs,$opt)
    $buf=[IO.MemoryStream]::new()
    try {
      $result=$cc.Emit($buf)
      $bad=@($result.Diagnostics | Where-Object {$_.Severity -in 'Error','Warning'})
      if (!$result.Success -or $bad.Count) { $bad | ForEach-Object { Write-Host $_.ToString() }; throw "Compilation failed $Name" }
      [IO.File]::WriteAllBytes($targets[$Name],$buf.ToArray())
    } finally { $buf.Dispose() }
  } finally { foreach ($item in $held) { $item.Dispose() } }
}
$baseLoader=@('Il2CppInterop.Runtime.dll','MelonLoader.dll')
$baseGame=@('Assembly-CSharp.dll','Il2Cppmscorlib.dll','UnityEngine.CoreModule.dll')
$tail=@('UnityEngine.UIElementsModule.dll','UnityEngine.IMGUIModule.dll','Il2CppSirenix.Serialization.dll')
Build-Library 'YD.Fleet04' 'Fleet' @('FleetSystem.cs','Armory.cs','Mobility.cs') $baseLoader ($baseGame+$tail)
$extra=@('UnityEngine.PhysicsModule.dll','UnityEngine.ParticleSystemModule.dll','UnityEngine.AssetBundleModule.dll','UnityEngine.AnimationModule.dll')
$hostFiles=@('NativePort.cs','ChassisColliders.cs','Linked/Registrar.cs','Linked/Witness.cs','Source/Catalog.cs','Source/Inventory.cs','Source/Ownership.cs','Source/Isolation.cs','Source/Receiver.cs','Source/CustomArt.cs','Source/FamilyUpper.cs','Source/Upper.cs','Source/Ledger.cs','Source/DisplayRecord.cs','Source/ReleaseGate.cs','Source/Pinned.cs','Source/Entry.cs','Source/ColorBank.cs','Source/AttachmentSurface.cs','Source/Plan.cs','Source/PairFactory.cs','Source/RootPlan.cs','Source/SubmitRules.cs','Source/Seam06.cs')
Build-Library 'YDPreCHost01' 'Host' $hostFiles ($baseLoader+@('UnityEngine.Il2CppAssetBundleManager.dll')) ($baseGame+$extra+$tail)

[Array]::Sort($framework,[StringComparer]::OrdinalIgnoreCase)
function Build-Accessory([string]$Name,[string[]]$Files,[switch]$WithSdk) {
  $unit=Join-Path $root 'src\Accessories'
  $options=@('/utf8output','/nologo','/nostdlib+','/langversion:latest','/deterministic+','/warnaserror+','/target:library',"/out:$($targets[$Name])","/pathmap:$unit=AC43\Author\YDAccessoryDisplay\code")
  foreach ($refFile in $framework) { $options+="/reference:$refFile" }
  if ($WithSdk) {
    $options+="/reference:$runtime\Il2CppInterop.Runtime.dll"
    $options+="/reference:$sdk\Jiangyu.Sdk.dll"
    foreach ($i in 'Il2Cppmscorlib.dll','UnityEngine.CoreModule.dll','Assembly-CSharp.dll','Il2CppSirenix.Serialization.dll') {
      $options+="/reference:$generated\$i"
    }
    $options+="/reference:$($targets['YD.K08.Data43'])"
    $options+="/analyzer:$sdk\Jiangyu.Sdk.Analyzers.dll"
  }
  foreach ($file in $Files) { $options+=Join-Path $unit $file }
  $proc=[Diagnostics.ProcessStartInfo]::new($dotnet)
  $proc.WorkingDirectory=$work
  $proc.UseShellExecute=$false
  $proc.CreateNoWindow=$true
  # Keep long directory names and spaces out of the process command line.
  $rsp=Join-Path $work "$Name.rsp"
  $rows=[string[]]@(foreach ($i in $options) { '"'+$i+'"' })
  [IO.File]::WriteAllLines($rsp,$rows,[Text.UTF8Encoding]::new($true))
  foreach ($i in $csc,'/noconfig',"@$rsp") { $proc.ArgumentList.Add($i) }
  foreach ($k in 'DOTNET_CLI_HOME','TEMP','TMP') { $proc.Environment[$k]=$work }
  foreach ($k in 'DOTNET_NOLOGO','DOTNET_CLI_TELEMETRY_OPTOUT','DOTNET_SKIP_FIRST_TIME_EXPERIENCE','DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE') { $proc.Environment[$k]='1' }
  $p=[Diagnostics.Process]::Start($proc)
  try {
    $p.WaitForExit()
    if ($p.ExitCode -ne 0) { throw "Compiler failed for $Name, exit $($p.ExitCode)" }
  } finally { $p.Dispose() }
}
Build-Accessory 'YD.K08.Data43' @('Smoke13.cs','Ledger43.cs')
Build-Accessory 'YD.K08.Handlers43' @('Handlers43.cs','Visual43.cs') -WithSdk
foreach ($k in $inputs.Keys) {
  if ((Digest (Join-Path $root $k)) -ne $inputs[$k]) {throw "File changed during build $k"}
}
$built=[ordered]@{}
foreach ($k in $release.outputs.Keys) {
  $built[$k]=Digest (Join-Path $out $k)
  Write-Host "$($built[$k])  $k"
}
$receipt=[ordered]@{
  release=$release.release
  verifyFrozen=[bool]$VerifyFrozen
  pwsh=$pw
  roslyn=$roslyn
  sdk=$lock.sdk
  tools=$lock.tools
  references=$observed
  inputs=$inputs
  adjustedPins=$adjusted
  outputs=$built
}
$receipt | ConvertTo-Json -Depth 6 | Set-Content -Encoding utf8NoBOM -LiteralPath "$out\Build.json"
Write-Host "Output $out"
if ($VerifyFrozen) {
  foreach ($k in $built.Keys) {
    if ($built[$k] -ne $release.outputs[$k]) {throw "Rebuild differs from RC2 $k"}
  }
  Write-Host 'All four assemblies match Market01 RC2.'
}
