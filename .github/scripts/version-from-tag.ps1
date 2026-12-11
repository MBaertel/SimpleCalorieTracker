# Turns a release tag such as "v1.4.2" into MSBuild version properties for the app.
# A tag that is not a version (e.g. "beta") keeps the versions in App.csproj.
param(
    [Parameter(Mandatory)] [string] $Tag,
    [Parameter(Mandatory)] [int] $BuildNumber
)

$msbuildArgs = ""
if ($Tag -match '^v?(\d+)(\.\d+){0,2}$') {
    $display = $Tag.TrimStart('v')
    # ApplicationVersion must be a whole number that grows with every release (Android's versionCode).
    $msbuildArgs = "-p:ApplicationDisplayVersion=$display -p:ApplicationVersion=$BuildNumber"
    Write-Host "Version $display (build $BuildNumber)"
}
else {
    Write-Host "::notice::Tag '$Tag' is not a version like v1.2.3; using the version in App.csproj."
}

"msbuild_args=$msbuildArgs" >> $env:GITHUB_OUTPUT
