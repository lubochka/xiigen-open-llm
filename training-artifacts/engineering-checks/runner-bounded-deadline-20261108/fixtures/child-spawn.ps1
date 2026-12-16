# An artificial child that creates a grandchild and then hangs for a long time.
param([string] $PwshPath, [string] $GrandchildScript, [string] $HandoffPath, [double] $SleepSeconds = 120, [string] $CounterPath = '')
# The output encoding is set by THE CHILD ITSELF, otherwise the Cyrillic in the log becomes
# question marks because of the inherited code page of the console.
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
# The launch mark is needed to count the actual launches of the child.
# The line feed is set explicitly as LF, so that the file of marks is fit for a commit.
if ($CounterPath) { [System.IO.File]::AppendAllText($CounterPath, "start pid=$PID utc=$([datetimeoffset]::UtcNow.ToString('o'))`n", (New-Object System.Text.UTF8Encoding($false))) }
# A message into the ordinary stream confirms that the child reached the creation of the grandchild.
Write-Output "искусственный ребёнок с потомком: номер процесса $PID"
# The grandchild is created as a separate process of the shell with its own long sleep.
$grand = Start-Process -FilePath $PwshPath -ArgumentList @('-NoProfile', '-File', $GrandchildScript, '-SleepSeconds', '300') -PassThru -WindowStyle Hidden
# The start mark of the grandchild is read at once: it is exactly what makes its identification exact.
$startUtc = ''
try { $startUtc = $grand.StartTime.ToUniversalTime().ToString('o') } catch { $startUtc = '' }
# The identification of the grandchild is passed up as one JSON line with the LF line feed.
$json = '{"child_pid": ' + $PID + ', "grandchild_pid": ' + $grand.Id + ', "grandchild_start_utc": "' + $startUtc + '"}'
[System.IO.File]::WriteAllText($HandoffPath, $json + "`n", (New-Object System.Text.UTF8Encoding($false)))
# The message about the grandchild gets into the child's log as partial evidence.
Write-Output "внук создан: номер процесса $($grand.Id), отметка старта $startUtc"
# The long sleep guarantees that the time limit of the check fires before the child exits.
Start-Sleep -Seconds $SleepSeconds
# This line is unreachable when the time limit works correctly.
exit 0
