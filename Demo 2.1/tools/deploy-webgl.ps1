<#
.SYNOPSIS
  Kopjon Builds/WebGL te objektivi i hostimit. Nuk bën push pa -Push.

.DESCRIPTION
  ghpages (parazgjedhur): pasqyron ndërtimin në degën "gh-pages" (degë më vete, pa historinë e projektit),
  në një dosje worktree pranë repo-s, shton .nojekyll dhe bën commit lokal. Me -Push e dërgon edhe në GitHub.
  itch: krijon Builds/PokerDemo-WebGL.zip (index.html në rrënjë të zip-it) për ta ngarkuar në itch.io.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File tools\deploy-webgl.ps1
  powershell -ExecutionPolicy Bypass -File tools\deploy-webgl.ps1 -Push
  powershell -ExecutionPolicy Bypass -File tools\deploy-webgl.ps1 -Target itch
#>
param(
    [ValidateSet('ghpages', 'itch')] [string]$Target = 'ghpages',
    [string]$Worktree = '',
    [switch]$Push
)

function Invoke-Git {
    & git @args
    if ($LASTEXITCODE -ne 0) { throw "git $($args -join ' ') deshtoi (kodi $LASTEXITCODE)." }
}

$project = Split-Path -Parent $PSScriptRoot
$build = Join-Path $project 'Builds\WebGL'
if (-not (Test-Path (Join-Path $build 'index.html')) -or -not (Test-Path (Join-Path $build 'Build'))) {
    throw "Nuk u gjet nje ndertim WebGL ne $build. Ne Unity: Demo > Ndërto për shfletues (WebGL)."
}

if ($Target -eq 'itch') {
    $zip = Join-Path $project 'Builds\PokerDemo-WebGL.zip'
    if (Test-Path $zip) { Remove-Item $zip -Force }
    # not Compress-Archive: in Windows PowerShell 5.1 it writes "Build\x" paths, and a zip needs "Build/x" for Linux hosts like itch.io
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::Open($zip, 'Create')
    try {
        Get-ChildItem $build -Recurse -File | ForEach-Object {
            $name = $_.FullName.Substring($build.Length + 1).Replace('\', '/')
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName, $name)
        }
    }
    finally { $archive.Dispose() }
    Write-Host "Gati: $zip"
    Write-Host "itch.io: Kind of project = HTML, ngarko zip-in, shëno 'This file will be played in the browser'."
    return
}

$repo = (& git -C $project rev-parse --show-toplevel).Trim()
if ($LASTEXITCODE -ne 0) { throw "$project nuk eshte brenda nje repo git." }
if (-not $Worktree) { $Worktree = Join-Path (Split-Path -Parent $repo) ((Split-Path -Leaf $repo) + '-gh-pages') }

if (-not (Test-Path (Join-Path $Worktree '.git'))) {
    & git -C $repo show-ref --verify --quiet refs/heads/gh-pages
    $haveLocal = $LASTEXITCODE -eq 0
    $null = & git -C $repo ls-remote --exit-code --heads origin gh-pages
    $haveRemote = $LASTEXITCODE -eq 0
    if ($haveLocal) { Invoke-Git -C $repo worktree add $Worktree gh-pages }
    elseif ($haveRemote) {
        Invoke-Git -C $repo fetch origin gh-pages:gh-pages
        Invoke-Git -C $repo worktree add $Worktree gh-pages
    }
    else { Invoke-Git -C $repo worktree add --orphan -b gh-pages $Worktree }     # git 2.42+: a branch with no history
}

# the branch holds exactly the build: robocopy /MIR deletes what the new build no longer has (the worktree's .git file stays)
robocopy $build $Worktree /MIR /XF .git /XD .git /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw "robocopy deshtoi (kodi $LASTEXITCODE)." }
# no Jekyll on GitHub Pages: serve the files as they are
New-Item -ItemType File -Force (Join-Path $Worktree '.nojekyll') | Out-Null

Invoke-Git -C $Worktree add -A
& git -C $Worktree diff --cached --quiet
if ($LASTEXITCODE -eq 0) { Write-Host "Asnje ndryshim nga publikimi i fundit." }
else { Invoke-Git -C $Worktree commit -q -m ("Publikim WebGL " + (Get-Date -Format 'yyyy-MM-dd HH:mm')) }

$url = ''
$origin = (& git -C $repo remote get-url origin).Trim()
if ($origin -match 'github\.com[:/]([^/]+)/(.+?)(\.git)?$') { $url = "https://$($Matches[1]).github.io/$($Matches[2])/" }

if ($Push) {
    Invoke-Git -C $Worktree push -u origin gh-pages
    Write-Host "U dergua. Pas 1-2 minutash: $url"
}
else {
    Write-Host "Commit lokal ne gh-pages ($Worktree). Per ta publikuar:"
    Write-Host "  git -C `"$Worktree`" push -u origin gh-pages"
    Write-Host "Adresa (pasi te aktivizohet Pages nga dega gh-pages): $url"
}
