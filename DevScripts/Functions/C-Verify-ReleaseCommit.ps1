function C-Verify-ReleaseCommit {
    <#
    .SYNOPSIS
    Verifies the pushed commit a release is to be made from: a CI run of it, and one verdict

    .DESCRIPTION
    Starts CI, .github/workflows/ci.yml, on the branch's pushed commit, which builds and runs every specification on Linux
    in Release and on Windows in Debug. Nothing runs on this machine.

    Waits quietly for the run, then reports it, each job that didn't succeed, and the warnings in every project, from the
    last line of each job's C-Build, of which a release has none. Throws unless the run passed with no warnings. Its pass is
    what publish.yml requires of the tagged commit.

    A failure of GitHub's API while waiting, such as an HTTP 502, doesn't end the wait.

    .PARAMETER Branch
    The pushed branch to verify. By default the branch of the checkout the module was imported from.

    .PARAMETER RunId
    A CI run already started, to wait for instead of starting one, such as after a wait that was interrupted. The verdict is
    for the commit that run tests.

    .EXAMPLE
    C-Verify-ReleaseCommit

    .EXAMPLE
    C-Verify-ReleaseCommit -RunId 50464005698
    #>
    [CmdletBinding(DefaultParameterSetName = 'Start')]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSUseApprovedVerbs', '')]
    param(
        [Parameter(ParameterSetName = 'Start')][string]$Branch,
        [Parameter(ParameterSetName = 'Resume', Mandatory)][ValidateRange(1, [long]::MaxValue)][long]$RunId
    )

    $ErrorActionPreference = 'Stop'
    $PSNativeCommandUseErrorActionPreference = $true
    if ($PSCmdlet.ParameterSetName -eq 'Resume') {
        $commit = Invoke-GitHubRead 'api', "repos/$script:GitHubRepository/actions/runs/$RunId", '--jq', '.head_sha'
    } else {
        if (-not $Branch) { $Branch = git -C $script:RepositoryRoot symbolic-ref --short HEAD }
        $pushedRef = git ls-remote --exit-code "https://github.com/$script:GitHubRepository.git" "refs/heads/$Branch"
        $commit = ($pushedRef -split "`t")[0]
        $RunId = Start-WorkflowRun -Workflow ci.yml -Branch $Branch -Commit $commit
    }
    $url = "https://github.com/$script:GitHubRepository/actions/runs/$RunId"
    Write-Host "Verifying release commit $commit, by CI run $url"

    Wait-ForCiRunToComplete -RunId $RunId
    $finished = Invoke-GitHubRead 'run', 'view', $RunId, '--repo', $script:GitHubRepository, '--json', 'conclusion,jobs' | ConvertFrom-Json
    foreach ($job in $finished.jobs) {
        if ($job.conclusion -notin 'success', 'skipped') { Write-Host "  $($job.name): $($job.conclusion)" }
    }
    $ciPassed = $finished.conclusion -eq 'success'
    Write-Host "CI $(if ($ciPassed) { 'passed' } else { "ended with '$($finished.conclusion)'" }) on commit $commit."
    $warnings = Get-WarningsInCiBuilds -Jobs $finished.jobs
    if (-not $ciPassed -or $warnings) { throw "Release commit $commit failed its verification: see above." }
    Write-Host "Release commit $commit is verified."
}
