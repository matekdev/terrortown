#Requires -Version 7
<#
.SYNOPSIS
	Compiles the project through the s&box editor and fails on errors. Used by CI and runnable locally.

.DESCRIPTION
	Attaches to this project's open editor, or opens one (closed again on exit), via sbox-cli's MCP
	stdio mode. Waits for compilation, then prints diagnostics for this project's assemblies.
	Exit codes: 0 = clean, 1 = compile errors (or warnings with -WarningsAsErrors), 2 = could not run.
#>
param(
	[string] $Engine = $env:FACEPUNCH_ENGINE,
	[int] $TimeoutSeconds = 600,
	[switch] $WarningsAsErrors
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

if ( -not $Engine ) { $Engine = [Environment]::GetEnvironmentVariable( 'FACEPUNCH_ENGINE', 'User' ) }
if ( -not $Engine ) { $Engine = 'C:\Program Files (x86)\Steam\steamapps\common\sbox' }
$cli = Join-Path $Engine 'bin\managed\sbox-cli.exe'
if ( -not ( Test-Path $cli ) ) { Write-Error "sbox-cli not found at $cli (set FACEPUNCH_ENGINE)"; exit 2 }

$sbproj = Get-ChildItem $root -Filter *.sbproj | Select-Object -First 1
$ident = ( Get-Content $sbproj.FullName -Raw | ConvertFrom-Json ).Ident

$psi = [System.Diagnostics.ProcessStartInfo]::new( $cli )
$psi.ArgumentList.Add( '--project' ); $psi.ArgumentList.Add( $sbproj.FullName )
$psi.ArgumentList.Add( '--startup-timeout' ); $psi.ArgumentList.Add( "$TimeoutSeconds" )
$psi.RedirectStandardInput = $true
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $false # diagnostics go straight to our console; stdout carries only protocol
$psi.UseShellExecute = $false
$psi.StandardInputEncoding = [System.Text.UTF8Encoding]::new( $false ) # no BOM, see sbox-cli protocol docs
$proc = [System.Diagnostics.Process]::Start( $psi )

$script:nextId = 1
function Send-Request( [string] $method, $params ) {
	$id = $script:nextId++
	$msg = @{ jsonrpc = '2.0'; id = $id; method = $method; params = $params } | ConvertTo-Json -Depth 20 -Compress
	$proc.StandardInput.WriteLine( $msg )
	$proc.StandardInput.Flush()
	while ( $true ) {
		$line = $proc.StandardOutput.ReadLine()
		if ( $null -eq $line ) { throw "sbox-cli exited (code $($proc.ExitCode))" }
		$reply = $line | ConvertFrom-Json -Depth 50
		if ( $reply.PSObject.Properties.Name -notcontains 'id' ) { continue } # notification
		if ( $null -eq $reply.id ) { throw "protocol error: $line" }
		if ( $reply.id -ne $id ) { continue }
		if ( $reply.error ) { throw "$method failed: $($reply.error.message)" }
		return $reply.result
	}
}

function Invoke-Tool( [string] $name, $arguments = @{} ) {
	$result = Send-Request 'tools/call' @{ name = $name; arguments = $arguments }
	if ( $result.isError ) { throw "$name failed: $($result.content[0].text)" }
	if ( $result.structuredContent ) { return $result.structuredContent }
	return $result.content[0].text | ConvertFrom-Json -Depth 50
}

try {
	Send-Request 'initialize' @{ protocolVersion = '2025-11-25'; capabilities = @{}; clientInfo = @{ name = 'compile-check'; version = '1' } } | Out-Null
	$proc.StandardInput.WriteLine( '{"jsonrpc":"2.0","method":"notifications/initialized"}' )

	$deadline = ( Get-Date ).AddSeconds( $TimeoutSeconds )
	do {
		Start-Sleep -Seconds 2
		$status = Invoke-Tool 'compile_status'
		$ours = @( $status.Compilers | Where-Object { $_.Name -like "*$ident*" } )
		$busy = $status.IsBuilding -or ( $ours | Where-Object { $_.IsBuilding -or $_.NeedsBuild } )
	} while ( ( $busy -or $ours.Count -eq 0 ) -and ( Get-Date ) -lt $deadline )

	if ( $ours.Count -eq 0 ) { Write-Error "no compilers for '$ident' after ${TimeoutSeconds}s"; exit 2 }

	$errors = 0; $warnings = 0
	foreach ( $c in $ours ) {
		foreach ( $d in $c.Diagnostics ) {
			$file = if ( $d.File ) { [IO.Path]::GetRelativePath( $root, $d.File ) } else { '' }
			Write-Host "$($d.Severity) $($d.Id) ${file}:$($d.Line) $($d.Message)"
		}
		$errors += $c.Errors; $warnings += $c.Warnings
	}
	Write-Host "Compile: $errors error(s), $warnings warning(s)"
	if ( $errors -gt 0 -or ( $WarningsAsErrors -and $warnings -gt 0 ) ) { exit 1 }
	exit 0
}
catch {
	Write-Error $_
	exit 2
}
finally {
	# EOF disconnects; an editor this script opened closes with it
	$proc.StandardInput.Close()
	if ( -not $proc.WaitForExit( 30000 ) ) { $proc.Kill() }
}
