#requires -Version 7.4
# Copyright (C) 2026 GaoHuan93. SPDX-License-Identifier: GPL-3.0-only
[CmdletBinding()]
param([string]$SourceRoot=(Split-Path -Parent $PSScriptRoot),[switch]$Baseline)
$ErrorActionPreference='Stop'
$hostSrc=Join-Path $SourceRoot 'src/Host'
$files=@("$hostSrc/Source/Catalog.cs","$hostSrc/Source/Inventory.cs","$hostSrc/Linked/Registrar.cs","$hostSrc/Source/Ledger.cs","$hostSrc/Linked/Witness.cs","$PSScriptRoot/Doubles.cs","$PSScriptRoot/Scenarios.cs")
Add-Type -Path $files -CompilerOptions '/langversion:10','/warnaserror+'
[PreC.Unified.Scenarios]::Run([bool]$Baseline) | ConvertTo-Json -Depth 5
