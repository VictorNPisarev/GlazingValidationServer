param
(
    [ValidateSet("Development", "Production")]
    [string]$Environment = "Development"
)

$projectPath = Join-Path $PSScriptRoot "GlazingValidator.Api.csproj"
$publishPath = Join-Path $PSScriptRoot "publish\GlazingValidator"

$iisPath = if ($Environment -eq "Production")
{
    "C:\DEVelop\KG.MES.DeployTest\GlazingValidator"
}
else
{
    "C:\DEVelop\KG.MES.DeployTest\GlazingValidator"
}

Write-Host "Publishing GlazingValidator.Api ($Environment)..." -ForegroundColor Cyan

# Очистка предыдущей сборки
if (Test-Path $publishPath)
{
    Remove-Item -Recurse -Force $publishPath -ErrorAction SilentlyContinue
}

# Публикация
dotnet publish $projectPath -c Release -o $publishPath

if ($LASTEXITCODE -ne 0)
{
    Write-Host "Build failed with code $LASTEXITCODE" -ForegroundColor Red
    exit $LASTEXITCODE
}

Write-Host "Creating Web.config..." -ForegroundColor Yellow

# Web.config (с правильной DLL и без BOM)
$webConfig = @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <location path="." inheritInChildApplications="false">
    <system.webServer>
      <handlers>
        <add name="aspNetCore" path="*" verb="*" modules="AspNetCoreModuleV2" resourceType="Unspecified" />
      </handlers>
      <aspNetCore processPath="dotnet" arguments=".\GlazingValidator.Api.dll" stdoutLogEnabled="false" stdoutLogFile=".\logs\stdout" hostingModel="inprocess">
        <environmentVariables>
          <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="$Environment" />
        </environmentVariables>
      </aspNetCore>
    </system.webServer>
  </location>
</configuration>
"@

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText((Join-Path $publishPath "Web.config"), $webConfig, $utf8NoBom)

# Создаем целевую папку IIS, если её еще нет
if (-not (Test-Path $iisPath))
{
    New-Item -ItemType Directory -Path $iisPath -Force | Out-Null
}

$offlineFile = Join-Path $iisPath "app_offline.htm"
$disabledOfflineFile = Join-Path $iisPath "#app_offline.htm"

try
{
    # Активируем app_offline.htm (убираем #)
    if (Test-Path $disabledOfflineFile)
    {
        Rename-Item -Path $disabledOfflineFile -NewName "app_offline.htm"
        Write-Host "App offline mode activated" -ForegroundColor Yellow
        Start-Sleep -Seconds 3
    }

    # Зеркалируем файлы, не трогая app_offline.htm и папку logs
    Write-Host "Copying to $iisPath..." -ForegroundColor Yellow
    & robocopy $publishPath $iisPath /MIR /XF "app_offline.htm" /XD "logs" /NP /NDL /NJH /NJS

    if ($LASTEXITCODE -ge 8)
    {
        throw "Robocopy failed with exit code $LASTEXITCODE"
    }
}
finally
{
    # Гарантированно возвращаем приложение в онлайн, даже если копирование упало
    if (Test-Path $offlineFile)
    {
        Rename-Item -Path $offlineFile -NewName "#app_offline.htm"
        Write-Host "App online" -ForegroundColor Green
    }
}

Write-Host "Published successfully to $iisPath" -ForegroundColor Green
