#requires -Version 7.4
# Copyright (C) 2026 GaoHuan93
# SPDX-License-Identifier: GPL-3.0-only
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Archive)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=Split-Path -Parent $PSScriptRoot
$r=Get-Content -Raw -LiteralPath (Join-Path $root 'Release.json') | ConvertFrom-Json -AsHashtable
$want=[Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
foreach ($table in $r.outputs,$r.configuration,$r.artwork,$r.locales) {
  foreach ($key in $table.Keys) {
    $want.Add(($key -creplace '^config/',''),$table[$key])
  }
}
if ($want.Count -ne 44) { throw 'Unexpected payload manifest' }
$zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Archive).ProviderPath)
try {
  foreach ($item in $zip.Entries) {
    $key=$item.FullName.Replace('\','/')
    if (!$item.Name -or $key -notmatch '^Mods/') {continue}
    if (!$want.ContainsKey($key)) {throw "Unexpected or duplicate payload entry $key"}
    $stream=$item.Open()
    try { $actual=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
    finally { $stream.Dispose() }
    if ($actual -ne $want[$key]) {throw "Payload mismatch $key"}
    [void]$want.Remove($key)
  }
  if ($want.Count) { throw "Missing payload entries $($want.Keys -join ', ')" }
  Write-Host 'All 44 Mods files match Market01 RC2.'
} finally { $zip.Dispose() }
