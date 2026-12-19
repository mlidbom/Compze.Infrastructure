function C-Pack {
    <#
    .SYNOPSIS
    Packs every package at a trial version, for a consumer to try a build before its release

    .DESCRIPTION
    Builds in Release, unless given -NoBuild, and packs every package into artifacts/packages, which it empties first.
    Directory.Build.targets appends a trial suffix to each line's version in src/Directory.Build.props,
    dev.<yyyyMMddHHmmss> by default. Dependencies between the packages use that trial version too.

    A consumer restores them from a local NuGet source that names the folder.

    .PARAMETER Suffix
    The suffix for the lines' versions, such as trial.1. By default dev.<yyyyMMddHHmmss>.

    .PARAMETER NoBuild
    Packs what the last Release build built, without building.

    .PARAMETER MaxCpuCount
    How many MSBuild nodes dotnet pack uses, as C-Build's -MaxCpuCount: by default 8, or one for each logical processor on
    a machine with fewer.

    .EXAMPLE
    C-Pack

    .EXAMPLE
    C-Pack -Suffix trial.1
    #>
    [CmdletBinding()]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSUseApprovedVerbs', '')]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSAvoidGlobalVars', '')]
    param(
        [string]$Suffix = "dev.$(Get-Date -Format 'yyyyMMddHHmmss')",
        [switch]$NoBuild,
        [ValidateRange(1, [int]::MaxValue)][int]$MaxCpuCount = $script:DefaultMaxCpuCount
    )

    $packagesFolder = Join-Path (Join-Path $script:RepositoryRoot 'artifacts') 'packages'
    if (Test-Path -LiteralPath $packagesFolder) { Remove-Item -LiteralPath $packagesFolder -Recurse -Force }

    dotnet pack $script:SolutionPath --configuration Release --output $packagesFolder "-p:CompzeLocalPackSuffix=$Suffix" (Get-ArgumentsThatKeepABuildToItsShareOfTheMachine -MaxCpuCount $MaxCpuCount) @(if ($NoBuild) { '--no-build' })
    if ($LASTEXITCODE -ne 0) {
        Write-CommandFailure -Command $PSCmdlet -Message 'Packing failed.'
        return
    }

    Get-ChildItem -LiteralPath $packagesFolder -Filter '*.nupkg' | ForEach-Object Name
    Write-Host "In $packagesFolder"
    $global:LASTEXITCODE = 0
}
