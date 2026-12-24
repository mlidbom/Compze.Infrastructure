using module ../CompzeVersionLines.psm1

function C-Prepare-Release {
    <#
    .SYNOPSIS
    Raises one version line's version and prepares its packages' changelogs for release.

    .DESCRIPTION
    Run on the work branch after its last merge of main. Each line in src/Directory.Build.props has one version,
    and its packages are released together.

    The line's new version must exceed main's version of the line and every release tag of its packages. The next minor
    and patch versions keep main's prerelease label.

    A line that main doesn't have yet, or none of whose packages has a release tag, gets its first release at the version
    the branch's src/Directory.Build.props declares, not raised, unless given -Version. A line new on main is so until its
    first release is tagged, and a line that moved here with its packages' tags until main has it. Its changelog
    sections above its packages' newest release tag, if any, belong to that release.

    In each of the line's CHANGELOG.md, the top "## Unreleased" section becomes "## <version>", keeping its notes. Where
    there are no notes the command writes "No code changes." Review that wording for each package before committing.
    The release check refuses any remaining "## Unreleased" section or empty release notes.

    Running it again renames the sections prepared above main's version, keeping the notes. It returns each package,
    its version on main, the new version and the changelog to review.

    A release of the Sql line that needs something new in Logging releases Logging too: prepare both lines. The Sql
    packages require Logging at a minimum, the version they were built against.

    .PARAMETER Line
    The version line to raise, as listed in src/Directory.Build.props.

    .PARAMETER Patch
    Raise the patch version for fixes alone. By default the minor version rises and the patch resets to zero.

    .PARAMETER Version
    Set an explicit release version, including any prerelease label.

    .EXAMPLE
    C-Prepare-Release -Line Sql

    .EXAMPLE
    C-Prepare-Release -Line Logging -Patch

    .EXAMPLE
    C-Prepare-Release -Line Sql -Version 1.0.0-beta.1
    #>
    [CmdletBinding(DefaultParameterSetName = 'Raise')]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSUseApprovedVerbs', '')]
    param(
        [Parameter(Mandatory)]
        [ValidateSet([CompzeVersionLines], ErrorMessage = 'src/Directory.Build.props has no {0} line, only {1}. For a new line, add CompzeInternals{0}Version to its VersionLines, and a <Version Condition="''$(CompzeVersionLine)'' == ''{0}''"> line for it, first.')]
        [string]$Line,
        [Parameter(ParameterSetName = 'Raise')][switch]$Patch,
        [Parameter(ParameterSetName = 'Explicit', Mandatory)][semver]$Version
    )

    $ErrorActionPreference = 'Stop'
    $PSNativeCommandUseErrorActionPreference = $true

    $Line = ([CompzeVersionLines]::new().GetValidValues() -eq $Line)[0]
    $versionProperty = "CompzeInternals${Line}Version"

    function Get-MainVersion {
        $props = git -C $script:RepositoryRoot show origin/main:src/Directory.Build.props
        $versions = @([regex]::Matches(($props -join "`n"), "<$versionProperty>([^<]*)</$versionProperty>") | ForEach-Object { $_.Groups[1].Value })
        if ($versions.Count -gt 1) { throw "Expected at most one <$versionProperty> in src/Directory.Build.props on main. Found $($versions.Count)." }
        if ($versions.Count -eq 1) { [semver]$versions[0] }
    }

    function Get-DeclaredVersion {
        $declarations = $versionElement.Matches($propsText)
        if ($declarations.Count -ne 1) { throw "Expected one <$versionProperty> in $props." }
        [semver]$declarations[0].Groups['version'].Value
    }

    function Get-RaisedVersion([semver]$From) {
        $label = if ($From.PreReleaseLabel) { "-$($From.PreReleaseLabel)" }
        if ($Patch) { [semver]"$($From.Major).$($From.Minor).$($From.Patch + 1)$label" }
        else { [semver]"$($From.Major).$($From.Minor + 1).0$label" }
    }

    function Get-NewestReleasedVersion {
        git -C $script:RepositoryRoot tag --list '*/v*' |
            Where-Object { ($_ -split '/v')[0] -cin $packages.BaseName } |
            ForEach-Object {
                $released = $null
                if ([semver]::TryParse(($_ -split '/v')[1], [ref]$released)) { $released }
            } |
            Sort-Object |
            Select-Object -Last 1
    }

    function Test-PendingSection([string]$Heading) {
        if ($Heading -eq 'Unreleased') { return $true }
        $preparedVersion = $null
        if (-not [semver]::TryParse($Heading, [ref]$preparedVersion)) { return $false }
        $null -eq $versionBeforeThisRelease -or $preparedVersion -gt $versionBeforeThisRelease
    }

    function Get-PreparedChangelog([string]$Path) {
        $text = Get-TextFileContent -Path $Path
        $sections = [regex]::Matches($text, '(?m)^##[ \t]+(?<heading>.+?)[ \t]*$')
        $heading = "## $Version"
        $newSection = "$heading`n`n- No code changes.`n"
        if ($sections.Count -eq 0) { return $text.TrimEnd() + "`n`n$newSection" }

        $first = $sections[0]
        if ($sections | Select-Object -Skip 1 | Where-Object { Test-PendingSection $_.Groups['heading'].Value }) {
            throw "Combine all notes for $Version in one ## Unreleased section at the top of $Path."
        }

        if (-not (Test-PendingSection $first.Groups['heading'].Value)) {
            return $text.Insert($first.Index, "$newSection`n")
        }

        $end = if ($sections.Count -gt 1) { $sections[1].Index } else { $text.Length }
        $notesStart = $first.Index + $first.Length
        if ([string]::IsNullOrWhiteSpace($text.Substring($notesStart, $end - $notesStart))) {
            return $text.Remove($first.Index, $end - $first.Index).Insert($first.Index, "$newSection`n")
        }
        $text.Remove($first.Index, $first.Length).Insert($first.Index, $heading)
    }

    git -C $script:RepositoryRoot fetch --quiet --tags origin main
    if ((git -C $script:RepositoryRoot merge-base origin/main HEAD) -ne (git -C $script:RepositoryRoot rev-parse origin/main)) {
        throw 'Merge origin/main before preparing the release. The checkout lacks commits from main.'
    }

    $source = Join-Path $script:RepositoryRoot 'src'
    $packages = @(Get-ChildItem -Path (Join-Path $source '*/*.csproj') -File |
        Where-Object { $_.BaseName.Replace('Compze.Internals.', 'Compze.').Split('.')[1] -eq $Line })
    if (-not $packages) { throw "Found no package of the $Line line in $source." }

    $props = Join-Path $source 'Directory.Build.props'
    $propsText = Get-TextFileContent -Path $props
    $versionElement = [regex]"<$versionProperty>(?<version>[^<]+)</$versionProperty>"
    $declaredVersion = Get-DeclaredVersion

    $mainVersion = Get-MainVersion
    $newestReleased = Get-NewestReleasedVersion
    $isFirstRelease = $null -eq $mainVersion -or $null -eq $newestReleased
    if ($isFirstRelease -and $Patch) { throw "The $Line line has no release to raise: main has no such line, or none of its packages has a release tag. Its first release is at the version src/Directory.Build.props declares, $declaredVersion, or at -Version." }
    if (-not $Version) { $Version = if ($isFirstRelease) { $declaredVersion } else { Get-RaisedVersion $mainVersion } }
    if ($Version.BuildLabel) { throw "NuGet drops build metadata. Choose a version without +$($Version.BuildLabel)." }
    if (-not $isFirstRelease -and $Version -le $mainVersion) { throw "$Version must be above main's version of the $Line line, $mainVersion." }
    if ($newestReleased -and $Version -le $newestReleased) { throw "$Version must be above the $Line line's latest release, $newestReleased." }
    # A package that joins a released line brings release tags of its own, above main's version of the line.
    $versionBeforeThisRelease = if ($isFirstRelease) { $newestReleased } else { $mainVersion, $newestReleased | Sort-Object | Select-Object -Last 1 }

    # Prepare every edit before writing anything so a refusal leaves the checkout unchanged.
    $preparations = foreach ($package in $packages) {
        $changelog = Join-Path $package.DirectoryName 'CHANGELOG.md'
        [pscustomobject]@{
            Package   = $package.BaseName
            From      = "$mainVersion"
            To        = $Version.ToString()
            Changelog = $changelog
            Text      = Get-PreparedChangelog $changelog
        }
    }

    Set-TextFileContent -Path $props -Text ($versionElement.Replace($propsText, "<$versionProperty>$Version</$versionProperty>"))
    foreach ($preparation in $preparations) {
        Set-TextFileContent -Path $preparation.Changelog -Text $preparation.Text
    }

    if ($isFirstRelease) { Write-Host "This is the $Line line's first release, at ${Version}: main has no such line, or none of its packages has a release tag." }
    Write-Host "Review the $Line line's $($preparations.Count) changelogs, including each 'No code changes.' entry, before committing."
    $preparations | Select-Object Package, From, To, Changelog
}
