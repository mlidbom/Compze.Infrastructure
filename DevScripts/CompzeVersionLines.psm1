# C-Pack and C-Prepare-Release offer the same choices, including for tab completion.
class CompzeVersionLines : System.Management.Automation.IValidateSetValuesGenerator {
    [string[]] GetValidValues() {
        $props = [xml][IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/Directory.Build.props'))
        return $props.SelectNodes('/Project/PropertyGroup[@Label="VersionLines"]/*').LocalName -replace '^CompzeInternals(.+)Version$', '$1'
    }
}
