using module ../CompzeVersionLines.psm1

function C-Pack {
    <#
    .SYNOPSIS
    Packs selected version lines at trial versions, for a consumer to try a build before its release

    .DESCRIPTION
    Builds in Release, unless given -NoBuild, and packs into artifacts/packages, which it empties first.
    Directory.Build.targets appends a trial suffix to each selected line's version in src/Directory.Build.props,
    dev.<yyyyMMddHHmmss> by default. Dependencies between the selected packages use their trial versions too.

    A consumer restores them from a local NuGet source that names the folder.

    .PARAMETER Suffix
    The suffix for the lines' versions, such as trial.1. By default dev.<yyyyMMddHHmmss>.

    .PARAMETER NoBuild
    Packs what the last Release build built, without building.

    .PARAMETER MaxCpuCount
    How many MSBuild nodes dotnet pack uses, as C-Build's -MaxCpuCount: by default 8, or one for each logical processor on
    a machine with fewer.

    .PARAMETER Line
    Pack only these version lines, keeping dependencies on the other lines at the versions in src/Directory.Build.props.
    Omit this to pack all lines.

    .EXAMPLE
    C-Pack

    .EXAMPLE
    C-Pack -Suffix trial.1

    .EXAMPLE
    C-Pack -Line Sql

    .EXAMPLE
    C-Pack -Line Serialization,Sql
    #>
    [CmdletBinding()]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSUseApprovedVerbs', '')]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSAvoidGlobalVars', '')]
    param(
        [string]$Suffix = "dev.$(Get-Date -Format 'yyyyMMddHHmmss')",
        [switch]$NoBuild,
        [ValidateRange(1, [int]::MaxValue)][int]$MaxCpuCount = $script:DefaultMaxCpuCount,
        [ValidateSet([CompzeVersionLines])][string[]]$Line
    )

    $packagesFolder = Join-Path (Join-Path $script:RepositoryRoot 'artifacts') 'packages'
    if (Test-Path -LiteralPath $packagesFolder) { Remove-Item -LiteralPath $packagesFolder -Recurse -Force }

    $buildArguments = Get-ArgumentsThatKeepABuildToItsShareOfTheMachine -MaxCpuCount $MaxCpuCount
    dotnet pack @buildArguments $script:SolutionPath --configuration Release --output $packagesFolder `
        "-p:CompzeLocalPackSuffix=$Suffix" "-p:CompzeLocalPackLines=$($Line -join ':')" @(if ($NoBuild) { '--no-build' })
    if ($LASTEXITCODE -ne 0) {
        Write-CommandFailure -Command $PSCmdlet -Message 'Packing failed.'
        return
    }

    Get-ChildItem -LiteralPath $packagesFolder -Filter '*.nupkg' | ForEach-Object Name
    Write-Host "In $packagesFolder"
    $global:LASTEXITCODE = 0
}
