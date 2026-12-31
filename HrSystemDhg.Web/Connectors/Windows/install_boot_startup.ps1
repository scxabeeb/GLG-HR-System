# Install only on the office Windows computer. No ERP/MySQL password is required.
$ErrorActionPreference = 'Stop'
$taskName = 'GaroweCityAttendanceBoot'
$root = Join-Path $env:ProgramData 'GaroweCity\AttendanceConnector'
try {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    if (-not ([Security.Principal.WindowsPrincipal]$identity).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { throw 'Run Install boot startup.cmd and approve administrator access.' }
    Add-Type -AssemblyName System.Windows.Forms
    $picker = New-Object System.Windows.Forms.OpenFileDialog
    $picker.Title = 'Select the current downloaded ProFace connector JSON'
    $picker.InitialDirectory = $PSScriptRoot
    $picker.Filter = 'Connector configuration (*.json)|*.json'
    if ($picker.ShowDialog() -ne 'OK') { return }
    $configPath = $picker.FileName
    $config = Get-Content -LiteralPath $configPath -Raw | ConvertFrom-Json
    if (-not (Get-NetIPAddress -AddressFamily IPv4 -IPAddress $config.listen -ErrorAction SilentlyContinue)) { throw 'First use Open Windows setup.cmd to select this computer IP and save the configuration, then close its connector before installing boot startup.' }
    # SYSTEM must never execute Python from a Downloads or user-writable directory.
    $candidates = @()
    if ($env:ProgramFiles) { $candidates += Get-ChildItem -Path (Join-Path $env:ProgramFiles 'Python*\python.exe') -ErrorAction SilentlyContinue }
    if (${env:ProgramFiles(x86)}) { $candidates += Get-ChildItem -Path (Join-Path ${env:ProgramFiles(x86)} 'Python*\python.exe') -ErrorAction SilentlyContinue }
    $python = $candidates | Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
    if (-not $python) { throw 'Install official Python 3 for ALL USERS in Program Files, including Tcl/Tk, then run this installer again. Boot startup cannot use a per-user Python installation.' }
    & $python -I -c 'import sys; assert sys.version_info >= (3, 9)'
    if ($LASTEXITCODE -ne 0) { throw 'Python 3.9 or newer is required.' }
    if (Get-NetTCPConnection -LocalPort ([int]$config.port) -State Listen -ErrorAction SilentlyContinue) { throw 'A connector is already listening. Close its console or end its Python connector process before installing boot startup. Disable the previous sign-in startup too.' }
    New-Item -ItemType Directory -Path $root -Force | Out-Null
    & icacls.exe $root /inheritance:r /grant:r '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-544:(OI)(CI)F' | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not protect the connector installation directory.' }
    $connectorSource = Join-Path $PSScriptRoot 'attendance_connector.py'
    if (-not (Test-Path $connectorSource)) { $connectorSource = Join-Path (Split-Path $PSScriptRoot) 'attendance_connector.py' }
    Copy-Item -LiteralPath $connectorSource -Destination $root -Force
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'windows_autostart.py') -Destination $root -Force
    $targetConfig = Join-Path $root 'connector.json'
    Copy-Item -LiteralPath $configPath -Destination $targetConfig -Force
    $queue = Join-Path (Split-Path $configPath) 'attendance-queue.sqlite3'
    if (Test-Path $queue) {
        if (Test-Path (Join-Path $root 'attendance-queue.sqlite3')) { throw 'An existing runtime attendance queue is present. Preserve both queues and have IT merge/replay them before reinstalling.' }
        Copy-Item -LiteralPath $queue -Destination $root
    }
    & $python -I (Join-Path $root 'attendance_connector.py') --config $targetConfig --check
    if ($LASTEXITCODE -ne 0) { throw 'Cloud configuration check failed. Review the error above; boot startup was not enabled.' }
    $addresses = @($config.terminals | ForEach-Object { $_.address })
    $ruleName = 'GaroweCityAttendanceConnector'
    Get-NetFirewallRule -Name $ruleName -ErrorAction SilentlyContinue | Remove-NetFirewallRule
    New-NetFirewallRule -Name $ruleName -DisplayName 'Garowe City attendance terminal to connector' -Direction Inbound -Action Allow -Protocol TCP -LocalAddress $config.listen -LocalPort ([int]$config.port) -RemoteAddress $addresses -Profile Private | Out-Null
    $action = New-ScheduledTaskAction -Execute $python -Argument ('-I "' + (Join-Path $root 'windows_autostart.py') + '" --run --config "' + $targetConfig + '"') -WorkingDirectory $root
    $trigger = New-ScheduledTaskTrigger -AtStartup
    $settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -RestartCount 999 -RestartInterval (New-TimeSpan -Minutes 1) -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances IgnoreNew -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
    $principal = New-ScheduledTaskPrincipal -UserId 'SYSTEM' -LogonType ServiceAccount -RunLevel Highest
    Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Settings $settings -Principal $principal -Force | Out-Null
    Start-ScheduledTask -TaskName $taskName
    Write-Host ('Installed and started. Task Scheduler: ' + $taskName) -ForegroundColor Green
    Write-Host ('Logs and offline queue: ' + $root)
    Write-Host ('Local status: http://' + $config.listen + ':' + $config.port + '/health')
    Write-Host 'Starts before sign-in after reboot. Keep the computer powered on and awake. Terminal online status requires a real ADMS contact.'
} catch { Write-Host $_.Exception.Message -ForegroundColor Red }
Read-Host 'Press Enter to close'
