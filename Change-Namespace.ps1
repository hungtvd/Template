<#
  Change-Namespace.ps1
  Preview and apply namespace (and simple project/folder name) replacement.

  Usage examples:
    # Preview replacements
    .\Change-Namespace.ps1 -Old "Template" -New "MyCompany" -Path . -WhatIf

    # Apply replacements
    .\Change-Namespace.ps1 -Old "Template" -New "MyCompany" -Path . -Apply
#>

param(
    [Parameter(Mandatory=$true)] [string] $Old,
    [Parameter(Mandatory=$true)] [string] $New,
    [string] $Path = ".",
    [switch] $Apply,
    [switch] $WhatIf
)

Write-Host "Scanning for files to replace namespace '$Old' => '$New' in path: $Path"

# file patterns to inspect
$patterns = @('*.cs','*.csproj','*.sln','*.config','*.json','*.xml','*.md')

# Exclude common build / VCS folders to avoid binary/obj files and large generated files
$excludeRegex = '\\(bin|obj|\.git|\.vs)\\'

$files = @()
foreach ($p in $patterns) {
    $files += Get-ChildItem -Path $Path -Include $p -File -Recurse -ErrorAction SilentlyContinue | Where-Object { $_.FullName -notmatch $excludeRegex }
}

$replacements = 0
foreach ($f in $files) {
    try {
        $text = Get-Content $f.FullName -Raw -ErrorAction Stop
    } catch { continue }
    $escapedOld = [regex]::Escape($Old)
    # use word boundaries for code identifiers; also replace plain occurrences in project files
    $newText = [regex]::Replace($text, "\b$escapedOld\b", $New)
    if ($newText -ne $text) {
        $matches = ([regex]::Matches($text, "\b$escapedOld\b")).Count
        Write-Host "$($f.FullName) : $matches occurrences"
        $replacements += $matches
        if ($Apply -and -not $WhatIf) {
            Set-Content -Path $f.FullName -Value $newText
        }
    }
}

if (-not $Apply) {
    Write-Host "Preview complete. Total occurrences: $replacements. Run with -Apply to perform changes."
    exit 0
}

Write-Host "Applied replacements in files. Now renaming project folders that start with '$Old'..."

# Rename directories whose name starts with Old (deepest first)
# When renaming directories, skip build/VCS folders
$dirs = Get-ChildItem -Path $Path -Directory -Recurse | Where-Object { $_.Name -like "$Old*" -and $_.FullName -notmatch $excludeRegex } | Sort-Object FullName -Descending
foreach ($d in $dirs) {
    # use regex-escaped Old for safe replace
    $escapedOldName = [regex]::Escape($Old)
    $newName = [regex]::Replace($d.Name, "^$escapedOldName", $New)
    $parent = Split-Path $d.FullName -Parent
    $dest = Join-Path $parent $newName
    if (-not (Test-Path $dest)) {
        Write-Host "Renaming folder '$($d.FullName)' -> '$dest'"
        if (-not $WhatIf -and $Apply) { Rename-Item -Path $d.FullName -NewName $newName }
    } else {
        Write-Host "Skipping rename for '$($d.FullName)' because destination exists: $dest"
    }
}

Write-Host "Namespace change complete. You may need to update .sln or re-open solution in IDE."
