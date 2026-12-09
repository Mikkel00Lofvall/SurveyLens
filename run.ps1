$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

$project = Get-ChildItem -Filter *.csproj | Select-Object -First 1
if (-not $project) {
    Write-Host "No .csproj file found in $PSScriptRoot" -ForegroundColor Red
    exit 1
}

$content = Get-Content $project.FullName -Raw
$match = [regex]::Match($content, "net\d+\.\d+-windows\d+(\.\d+)*")
if (-not $match.Success) {
    Write-Host "No Windows target framework found in $($project.Name)" -ForegroundColor Red
    exit 1
}
$framework = $match.Value

Write-Host "Building $($project.BaseName) ($framework)..." -ForegroundColor Cyan
dotnet build $project.FullName -f $framework -p:WindowsPackageType=None
if ($LASTEXITCODE -ne 0) {
    Write-Host "Build failed. See the errors above." -ForegroundColor Red
    exit $LASTEXITCODE
}

$exe = Get-ChildItem -Path "bin\Debug\$framework" -Recurse -Filter "$($project.BaseName).exe" |
       Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $exe) {
    Write-Host "Could not find $($project.BaseName).exe under bin\Debug\$framework" -ForegroundColor Red
    exit 1
}

Write-Host "Starting $($exe.FullName)..." -ForegroundColor Cyan
$proc = Start-Process -FilePath $exe.FullName -WorkingDirectory $exe.DirectoryName -PassThru -Wait
if ($proc.ExitCode -ne 0) {
    Write-Host "App exited with code $($proc.ExitCode)." -ForegroundColor Red
    Write-Host "Check Event Viewer > Windows Logs > Application for details." -ForegroundColor Yellow
    exit $proc.ExitCode
}