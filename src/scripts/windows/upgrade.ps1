param(
    [Parameter(Mandatory = $true)]
    [string]$InstallDir,
    [switch]$NoPause
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
} catch {
}

try {
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
} catch {
}

$repo = 'wq3333/new-trending'
$serviceName = 'NewTrending'
$appName = 'NewTrending'
$installDir = [System.IO.Path]::GetFullPath($InstallDir)
$tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ('NewTrending-upgrade-' + [Guid]::NewGuid().ToString('N'))
$proxyUrl = $null
$exitCode = 0
$serviceStoppedForUpdate = $false

foreach ($name in @('HTTPS_PROXY', 'https_proxy', 'HTTP_PROXY', 'http_proxy')) {
    $value = [Environment]::GetEnvironmentVariable($name)
    if ([string]::IsNullOrWhiteSpace($value)) { continue }
    try {
        $uri = [Uri]$value.Trim()
        if (($uri.Scheme -eq 'http' -or $uri.Scheme -eq 'https') -and -not [string]::IsNullOrWhiteSpace($uri.Host)) {
            $proxyUrl = $uri.AbsoluteUri.TrimEnd('/')
            break
        }
    } catch {
    }
}

function Get-FirstLine {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return '' }
    $line = Get-Content -LiteralPath $Path -Encoding UTF8 -TotalCount 1 -ErrorAction Stop
    if ($null -eq $line) { return '' }
    return ([string]$line).Trim().TrimStart([char]0xFEFF)
}

function Invoke-GitHubRequest {
    param(
        [string]$Uri,
        [hashtable]$Headers,
        [string]$OutFile
    )

    $params = @{
        Uri = $Uri
        Headers = $Headers
        TimeoutSec = 900
        ErrorAction = 'Stop'
    }
    if ($PSVersionTable.PSVersion.Major -le 5) {
        $params.UseBasicParsing = $true
    }
    if ($proxyUrl) {
        $params.Proxy = $proxyUrl
    }
    if ($OutFile) {
        $params.OutFile = $OutFile
        Invoke-WebRequest @params | Out-Null
    } else {
        return (Invoke-WebRequest @params).Content
    }
}

function Wait-ServiceStatus {
    param(
        [string]$Name,
        [string]$Status,
        [int]$TimeoutSeconds
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ($true) {
        $current = Get-Service -Name $Name -ErrorAction SilentlyContinue
        if ($null -eq $current) { return $false }
        $current.Refresh()
        if ([string]$current.Status -eq $Status) { return $true }
        if ((Get-Date) -ge $deadline) { return $false }
        Start-Sleep -Milliseconds 500
    }
}

try {
    $currentVersion = (Get-FirstLine -Path (Join-Path $installDir 'release.txt')) -replace '^[vV]', ''
    if ([string]::IsNullOrWhiteSpace($currentVersion)) {
        Write-Host '当前版本未知（未找到 release.txt），将直接更新到最新版本。' -ForegroundColor Yellow
        $currentVersion = 'unknown'
    }

    $headers = @{
        'User-Agent' = 'NewTrending-Updater'
        'Accept' = 'application/vnd.github+json'
    }

    if ($proxyUrl) {
        Write-Host '检测到 HTTPS_PROXY / HTTP_PROXY，将通过环境变量指定的代理访问 GitHub。'
    }

    Write-Host '正在检查 GitHub 最新 Release...'
    $apiUrl = "https://api.github.com/repos/$repo/releases/latest"
    try {
        $release = (Invoke-GitHubRequest -Uri $apiUrl -Headers $headers) | ConvertFrom-Json
    } catch {
        throw "无法获取 GitHub 最新 Release：$($_.Exception.Message)"
    }

    $tag = ([string]$release.tag_name).Trim()
    $latestVersion = $tag -replace '^[vV]', ''
    if ([string]::IsNullOrWhiteSpace($latestVersion)) {
        throw 'GitHub Release 缺少有效的版本号。'
    }

    if ($currentVersion -ine 'unknown' -and $currentVersion -ieq $latestVersion) {
        Write-Host "当前版本 v$currentVersion 已是最新 Release（$tag），无需更新。" -ForegroundColor Green
    } else {
        $assets = @($release.assets)
        $expectedAsset = "$appName-v$latestVersion-win-x64.zip"
        $asset = $assets | Where-Object { $_.name -eq $expectedAsset } | Select-Object -First 1
        if ($null -eq $asset) {
            $asset = $assets | Where-Object { $_.name -match "^$([regex]::Escape($appName))-v.*-win-x64\.zip$" } | Select-Object -First 1
        }
        if ($null -eq $asset) {
            $asset = $assets | Where-Object { $_.name -match '\.zip$' } | Select-Object -First 1
        }
        if ($null -eq $asset) {
            throw "Release $tag 中没有可用的 zip 发布包。"
        }

        $downloadUrl = [string]$asset.browser_download_url
        if (-not $downloadUrl.StartsWith('https://', [StringComparison]::OrdinalIgnoreCase)) {
            throw 'Release 发布包的下载地址无效。'
        }

        Write-Host "发现新版本：v$currentVersion  ->  v$latestVersion"
        Write-Host "正在下载 $($asset.name) ..."

        New-Item -ItemType Directory -Path $tempDir -Force | Out-Null
        $zipPath = Join-Path $tempDir 'package.zip'
        $extractDir = Join-Path $tempDir 'package'

        try {
            Invoke-GitHubRequest -Uri $downloadUrl -Headers @{ 'User-Agent' = 'NewTrending-Updater' } -OutFile $zipPath
        } catch {
            throw "下载发布包失败：$($_.Exception.Message)"
        }

        try {
            Add-Type -AssemblyName System.IO.Compression.FileSystem
            [System.IO.Compression.ZipFile]::ExtractToDirectory($zipPath, $extractDir)
        } catch {
            throw "解压发布包失败：$($_.Exception.Message)"
        }

        $newExe = Join-Path $extractDir "$appName.exe"
        if (-not (Test-Path -LiteralPath $newExe -PathType Leaf)) {
            throw '下载的发布包中缺少 NewTrending.exe，已中止更新。'
        }

        $packageVersion = (Get-FirstLine -Path (Join-Path $extractDir 'release.txt')) -replace '^[vV]', ''
        if ([string]::IsNullOrWhiteSpace($packageVersion)) {
            throw '下载的发布包中缺少有效的 release.txt，已中止更新。'
        }
        if ($packageVersion -ine $latestVersion) {
            throw "发布包版本（$packageVersion）与最新 Release 版本（$latestVersion）不一致，已中止更新。"
        }

        $service = Get-Service -Name $serviceName -ErrorAction SilentlyContinue
        if ($null -ne $service) {
            $service.Refresh()
            if ([string]$service.Status -ne 'Stopped') {
                Write-Host "正在停止服务 $serviceName ..."
                Stop-Service -Name $serviceName -Force -ErrorAction Stop
                if (-not (Wait-ServiceStatus -Name $serviceName -Status 'Stopped' -TimeoutSeconds 30)) {
                    throw "服务 $serviceName 未能在 30 秒内停止。"
                }
                $serviceStoppedForUpdate = $true
                Start-Sleep -Milliseconds 500
            }
        }

        if ($null -ne (Get-Process -Name $appName -ErrorAction SilentlyContinue)) {
            throw '检测到 NewTrending.exe 仍在运行（可能以控制台方式启动），请先关闭后再执行升级。'
        }

        Write-Host "正在更新文件到 $installDir ..."
        $sourceRoot = $extractDir.TrimEnd('\') + '\'
        foreach ($file in (Get-ChildItem -LiteralPath $extractDir -Recurse -File)) {
            $relative = $file.FullName.Substring($sourceRoot.Length)
            if ($relative -eq 'data' -or $relative.StartsWith('data\', [StringComparison]::OrdinalIgnoreCase)) { continue }

            $target = Join-Path $installDir $relative
            $targetDir = Split-Path -Parent $target
            if (-not (Test-Path -LiteralPath $targetDir -PathType Container)) {
                New-Item -ItemType Directory -Path $targetDir -Force | Out-Null
            }
            Copy-Item -LiteralPath $file.FullName -Destination $target -Force -ErrorAction Stop
        }

        if ($serviceStoppedForUpdate) {
            Write-Host "正在重新启动服务 $serviceName ..."
            Start-Service -Name $serviceName -ErrorAction Stop
            if (-not (Wait-ServiceStatus -Name $serviceName -Status 'Running' -TimeoutSeconds 30)) {
                throw "服务 $serviceName 未能在 30 秒内启动，请检查 data\logs 和 Windows 事件日志。"
            }
            Write-Host "服务已重新启动。" -ForegroundColor Green
        }

        Write-Host ''
        Write-Host "升级完成：v$currentVersion -> v$latestVersion" -ForegroundColor Green
        Write-Host "Web UI: http://localhost:5000"
        if ($null -eq $service) {
            Write-Host '未检测到已安装的 Windows 服务，请手动启动 NewTrending.exe。' -ForegroundColor Yellow
        }
    }
} catch {
    Write-Host ''
    Write-Host "升级失败：$($_.Exception.Message)" -ForegroundColor Red
    $exitCode = 1

    if ($serviceStoppedForUpdate) {
        Write-Host "正在尝试使用原有文件重新启动服务 $serviceName ..." -ForegroundColor Yellow
        try {
            Start-Service -Name $serviceName -ErrorAction Stop
            if (Wait-ServiceStatus -Name $serviceName -Status 'Running' -TimeoutSeconds 30) {
                Write-Host '服务已重新启动。' -ForegroundColor Yellow
            } else {
                Write-Host '服务未能在 30 秒内重新启动，请手动检查。' -ForegroundColor Red
            }
        } catch {
            Write-Host "重新启动服务失败：$($_.Exception.Message)" -ForegroundColor Red
        }
    }
} finally {
    if (Test-Path -LiteralPath $tempDir) {
        Remove-Item -LiteralPath $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
    if ($PSCommandPath -and $PSCommandPath -like '*\NewTrending-upgrade.ps1') {
        Remove-Item -LiteralPath $PSCommandPath -Force -ErrorAction SilentlyContinue
    }
}

if (-not $NoPause) {
    Write-Host ''
    Write-Host '按任意键关闭窗口...'
    try {
        [void][Console]::ReadKey($true)
    } catch {
    }
}

exit $exitCode
