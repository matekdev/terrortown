#Requires -Version 7
<#
.SYNOPSIS
	Fetches the original GMod TTT (and the base gamemode it derives from) into reference/gmod/.
	Pinned so every agent and contributor reads the same source. Bump $GmodCommit deliberately.
#>
$ErrorActionPreference = 'Stop'

$GmodCommit = '48bccb31365af42b231b329ad0a53e94a6846790'
$root = Split-Path -Parent $PSScriptRoot
$dest = Join-Path $root 'reference/gmod'

if ( -not ( Test-Path ( Join-Path $dest '.git' ) ) ) {
	git clone --filter=blob:none --no-checkout --sparse https://github.com/Facepunch/garrysmod.git $dest
	if ( $LASTEXITCODE ) { exit $LASTEXITCODE }
}

git -C $dest sparse-checkout set garrysmod/gamemodes/terrortown garrysmod/gamemodes/base
git -C $dest fetch --depth 1 origin $GmodCommit
git -C $dest checkout --quiet --detach $GmodCommit
if ( $LASTEXITCODE ) { exit $LASTEXITCODE }

Write-Host "TTT source: $dest/garrysmod/gamemodes/terrortown (commit $GmodCommit)"
