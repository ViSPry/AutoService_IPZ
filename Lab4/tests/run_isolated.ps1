$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$project = Join-Path $root 'AutoService.Server\AutoService.Server.csproj'
$port = 5051
$temp = Join-Path ([System.IO.Path]::GetTempPath()) ('AutoService_LR4_' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp | Out-Null
$db = Join-Path $temp 'autoservice_test.db'
$log = Join-Path $temp 'server.log'
$server = $null
try {
    Write-Host 'AutoService: запуск окремого тестового сервера...' -ForegroundColor Cyan
    $server = Start-Process -FilePath 'dotnet' -ArgumentList @('run','--project',('"'+$project+'"'),'--','--port',"$port",'--db',('"'+$db+'"')) -WorkingDirectory $root -RedirectStandardOutput $log -RedirectStandardError (Join-Path $temp 'server-errors.log') -PassThru -WindowStyle Hidden
    $ready = $false
    for ($i=0; $i -lt 60; $i++) {
        Start-Sleep -Milliseconds 500
        if ($server.HasExited) { break }
        $client = New-Object System.Net.Sockets.TcpClient
        try { $client.Connect('127.0.0.1', $port); $ready = $true; break }
        catch { }
        finally { $client.Dispose() }
    }
    if (-not $ready) { throw 'Тестовий сервер не запустився. Перевірте dotnet SDK або чи вільний порт 5051.' }
    Write-Host 'Тестова база: тимчасова. Основна autoservice.db не змінюється.' -ForegroundColor Green
    $env:AUTOSERVICE_TEST_MODE = 'isolated'
    python (Join-Path $PSScriptRoot 'lab4_integration.py')
    if ($LASTEXITCODE -ne 0) { Write-Host "Тести завершилися з кодом $LASTEXITCODE" -ForegroundColor Yellow }
}
catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    if (Test-Path $log) { Get-Content $log -Tail 15 }
}
finally {
    Remove-Item Env:\AUTOSERVICE_TEST_MODE -ErrorAction SilentlyContinue
    if ($server -and -not $server.HasExited) {
        # dotnet run може запускати дочірній процес сервера: завершуємо дерево.
        taskkill.exe /PID $server.Id /T /F 2>$null | Out-Null
    }
    Start-Sleep -Milliseconds 300
    Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host 'Тестові дані очищено (якщо файли не заблоковані).' -ForegroundColor Cyan
}
