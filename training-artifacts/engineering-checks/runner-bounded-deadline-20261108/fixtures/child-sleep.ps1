# An artificial grandchild: it simply sleeps until it is stopped.
param([double] $SleepSeconds = 300)
# The sleep is deliberately longer than any time limit of the check, so it will not disappear by itself.
Start-Sleep -Seconds $SleepSeconds
# The grandchild reaches this line only if it was not stopped.
exit 0
