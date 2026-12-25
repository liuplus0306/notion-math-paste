$ErrorActionPreference = "Stop"
Push-Location $PSScriptRoot
try {
    & .\build.cmd
    if ($LASTEXITCODE -ne 0) { throw "Build or checks failed" }
    $stage = Join-Path $PSScriptRoot "dist"
    New-Item -ItemType Directory -Force -Path $stage | Out-Null
    $name = "NotionMathPaste-Windows.zip"
    $out = Join-Path $stage $name
    $files = @('NotionMathPaste.exe','hotkey.txt','README.md','LICENSE','tests/samples.html','icons/128.png','icons/NotionMathPaste.ico')
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $fileStream = [IO.File]::Open($out,[IO.FileMode]::Create)
    try {
        $zip = [IO.Compression.ZipArchive]::new($fileStream,[IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach ($entry in $files) {
                $path = Join-Path $PSScriptRoot $entry
                [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$path,$entry) | Out-Null
            }
        } finally { $zip.Dispose() }
    } finally { $fileStream.Dispose() }
    $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $out).Hash.ToLowerInvariant()
    "$hash  $name" | Set-Content -Encoding ASCII -LiteralPath "$out.sha256"
    Write-Output "Created $name ($hash)"
} finally { Pop-Location }
