#requires -Version 7.0
<#
.SYNOPSIS
    Публикует собранный архив build/sourcegit_vX.X.X.N.zip в релизы форка на GitHub.
.DESCRIPTION
    Версия берётся из VERSION.fork. Релиз сначала создаётся черновиком и становится виден только после загрузки и
    проверки архива. Вход в GitHub тот же, что у `git push`; можно задать свой токен в переменной GH_TOKEN.
.PARAMETER Notes
    Что изменилось. Одна строка публикуется как есть, несколько строк через запятую становятся списком.
.PARAMETER NotesFile
    Файл с описанием изменений (UTF-8, Markdown). Используется вместо -Notes.
.PARAMETER DryRun
    Только проверить всё и показать, что будет опубликовано.
.EXAMPLE
    ./build/scripts/publish-release.ps1 -Notes "Исправлена версия в меню", "Быстрее обновляются статусы"
#>
[CmdletBinding()]
param(
    [string[]]$Notes,
    [string]$NotesFile,
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$repo = 'diemonic1/sourcegit'
$api = "https://api.github.com/repos/$repo"
$root = [IO.Path]::GetFullPath("$PSScriptRoot/../..")

function Invoke-Git {
    $out = & git -C $root @args
    if ($LASTEXITCODE -ne 0) { throw "Ошибка команды: git $args" }
    return $out
}

function Get-Token {
    if ($env:GH_TOKEN) { return $env:GH_TOKEN }

    $answer = "protocol=https`nhost=github.com`n`n" | & git -C $root credential fill
    foreach ($line in $answer) {
        if ($line.StartsWith('password=')) { return $line.Substring(9) }
    }
    throw 'Нет входа в GitHub. Выполни один раз git push или задай токен в переменной GH_TOKEN.'
}

function Invoke-GitHub([string]$Method, [string]$Url, $Body) {
    $request = @{ Method = $Method; Uri = $Url; Headers = $headers }
    if ($Body) {
        $request.Body = [Text.Encoding]::UTF8.GetBytes((ConvertTo-Json $Body))
        $request.ContentType = 'application/json; charset=utf-8'
    }
    return Invoke-RestMethod @request
}

# Возвращает $null, если такого адреса нет.
function Find-GitHub([string]$Url) {
    try {
        return Invoke-GitHub GET $Url
    }
    catch {
        if ($_.Exception.Response -and [int]$_.Exception.Response.StatusCode -eq 404) { return $null }
        throw
    }
}

# --- Описание изменений ---
if ($Notes -and $NotesFile) { throw 'Укажи что-то одно: -Notes или -NotesFile.' }
if ($NotesFile) {
    $text = [IO.File]::ReadAllText((Resolve-Path -LiteralPath $NotesFile).ProviderPath)
}
else {
    if (-not $Notes -and -not [Console]::IsInputRedirected) {
        Write-Host 'Что изменилось? По одному пункту в строке, пустая строка - конец.'
        $Notes = @(while ($line = Read-Host '-') { $line })
    }
    if ($Notes.Count -gt 1) { $text = ($Notes | ForEach-Object { "- $_" }) -join "`n" }
    else { $text = "$Notes" }
}
$text = $text.Trim()
if (-not $text) { throw 'Нет описания изменений. Передай его в -Notes или -NotesFile.' }

# --- Архив ---
$version = [IO.File]::ReadAllText("$root/VERSION.fork").Trim()
$tag = "v$version"
$zipName = "sourcegit_$tag.zip"
$zip = Join-Path $root "build/$zipName"
if (-not (Test-Path -LiteralPath $zip)) { throw "Нет архива build/$zipName. Сначала собери релизный билд." }

Add-Type -AssemblyName System.IO.Compression.FileSystem
$tempExe = [IO.Path]::GetTempFileName()
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    $entry = $archive.GetEntry('SourceGit/SourceGit.exe')
    if (-not $entry) { throw "В архиве $zipName нет SourceGit/SourceGit.exe." }
    [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $tempExe, $true)
    $exeVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo($tempExe).FileVersion
}
finally {
    $archive.Dispose()
    Remove-Item -LiteralPath $tempExe -Force
}
if ($exeVersion -ne $version) { throw "В архиве exe версии $exeVersion, а в VERSION.fork $version. Собери билд заново." }

# --- Git: тег ставится на коммит, в котором появилась эта версия ---
if (Invoke-Git status --porcelain -- src depends VERSION.fork) {
    throw 'Есть незакоммиченные изменения в src, depends или VERSION.fork. Сначала закоммить и запушь их.'
}
Invoke-Git fetch --quiet origin master
$commit = Invoke-Git log -1 --format=%H -- VERSION.fork
& git -C $root merge-base --is-ancestor $commit origin/master
if ($LASTEXITCODE -ne 0) { throw "Коммит с версией $version ещё не запушен в origin/master." }
if (Invoke-Git diff --name-only $commit HEAD -- src depends) {
    Write-Warning "После сборки $version код менялся. Этих изменений в архиве нет."
}

# --- GitHub ---
$headers = @{
    Authorization          = "Bearer $(Get-Token)"
    Accept                 = 'application/vnd.github+json'
    'X-GitHub-Api-Version' = '2022-11-28'
    'User-Agent'           = 'SourceGit'
}
if (-not (Invoke-GitHub GET $api).permissions.push) { throw "У этого аккаунта GitHub нет права публиковать в $repo." }
if (Find-GitHub "$api/git/ref/tags/$tag") { throw "Тег $tag на GitHub уже есть. Собери новую версию." }

$latest = Find-GitHub "$api/releases/latest"
if ($latest -and [Version]$latest.tag_name.TrimStart('v', 'V') -ge [Version]$version) {
    throw "Последний релиз $($latest.tag_name) не старше $tag. Приложение не увидит такое обновление."
}

$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
$size = [Math]::Round((Get-Item -LiteralPath $zip).Length / 1MB, 1)
Write-Host "Релиз:   $tag ($repo)"
Write-Host "Архив:   $zipName, $size МБ"
Write-Host "Коммит:  $(Invoke-Git log -1 '--format=%h %s' $commit)"
Write-Host "Описание:`n$text`n"
if ($DryRun) {
    Write-Host 'Проверка пройдена, ничего не опубликовано.'
    return
}

$release = Invoke-GitHub POST "$api/releases" @{
    tag_name         = $tag
    target_commitish = "$commit"
    name             = "sourcegit_$tag"
    body             = $text
    draft            = $true
}
try {
    Write-Host 'Загружаю архив...'
    $uploadUrl = $release.upload_url -replace '\{.*$', ''
    $asset = Invoke-RestMethod -Method POST -Uri "${uploadUrl}?name=$zipName" -Headers $headers -InFile $zip -ContentType 'application/zip'
    if ($asset.digest -and $asset.digest -ne "sha256:$hash") { throw 'Архив загрузился с ошибкой: не совпала контрольная сумма.' }

    $published = Invoke-GitHub PATCH $release.url @{ draft = $false; make_latest = 'true' }
}
catch {
    # Публикация могла пройти, даже если ответ не дошёл. Готовый релиз не удаляем.
    $state = try { Invoke-GitHub GET $release.url } catch { $null }
    if ($state -and $state.draft) {
        Invoke-GitHub DELETE $release.url | Out-Null
        Write-Warning 'Релиз не опубликован, черновик удалён.'
    }
    else {
        Write-Warning "Проверь релиз вручную: https://github.com/$repo/releases"
    }
    throw
}

Write-Host "Опубликовано: $($published.html_url)"
