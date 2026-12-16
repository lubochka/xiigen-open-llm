# An artificial child: prints into both streams and exits with the given code.
param([int] $Code = 0, [double] $SleepSeconds = 0, [string] $CounterPath = '')
# The output encoding is set by THE CHILD ITSELF. The inherited code page of the console
# does not know Cyrillic and would replace it with question marks even before leaving the process.
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
# The launch mark is needed to prove how many times the child really started.
# The appending goes directly with the LF line feed: Add-Content would give CRLF,
# while the file of marks must be fit for a commit too.
if ($CounterPath) { [System.IO.File]::AppendAllText($CounterPath, "start pid=$PID utc=$([datetimeoffset]::UtcNow.ToString('o'))`n", (New-Object System.Text.UTF8Encoding($false))) }
# The ordinary output stream: from it one sees that the log is saved and not empty.
Write-Output "искусственный ребёнок: номер процесса $PID, запрошенный код выхода $Code"
# The error stream is written separately: the helper must capture both.
[Console]::Error.WriteLine("искусственный ребёнок: поток ошибок, номер процесса $PID")
# The pause makes it possible to control whether the child fits into the time limit.
if ($SleepSeconds -gt 0) { Start-Sleep -Seconds $SleepSeconds }
# The exit code is set by the input: it must not be replaced from outside.
exit $Code
