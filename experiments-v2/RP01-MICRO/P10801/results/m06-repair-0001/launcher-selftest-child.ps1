# A fake child for checking the launcher of the hundred and eighth experiment.
#
# WHY IT IS NEEDED, IN SIMPLE WORDS. An enforceable time limit cannot be checked on the
# experiment itself: that would cost one more training. Therefore the launcher is checked on
# a fake child that can do only three things: exit at once, sleep for long and
# spawn a grandchild that outlives the parent. There is no training, no model and no
# quality measurement here at all.
#
# THE LIMIT. The ability to stop such a child does NOT prove native
# training and says nothing about the quality of the trained memory. It proves
# exactly one thing: the time limit is enforced by the launcher and not described after the event.

param(
    # What to do: exit-now, sleep-long or spawn-grandchild.
    [string]$Behaviour = 'exit-now',
    # Where to write the identification of the grandchild, so that it can be checked whether it is alive.
    [string]$PidFile = ''
)

$ErrorActionPreference = 'Stop'

switch ($Behaviour) {
    # A normal exit within the time limit: the launcher must see code 0.
    'exit-now' {
        Write-Output 'подставной ребёнок: вышел сразу с кодом 0'
        exit 0
    }

    # A long sleep: the launcher must interrupt the wait by the time limit and save
    # the partial outcome BEFORE the process tree is stopped.
    'sleep-long' {
        Write-Output 'подставной ребёнок: засыпаю надолго, ожидаю прерывания сроком'
        Start-Sleep -Seconds 120
        exit 0
    }

    # A grandchild that outlives the parent: it is checked that the whole
    # process tree is stopped and not only the child itself.
    'spawn-grandchild' {
        $shell = if (Get-Command pwsh -ErrorAction SilentlyContinue) { 'pwsh' } else { 'powershell' }
        $grandchild = Start-Process -FilePath $shell -ArgumentList @('-NoProfile', '-Command', 'Start-Sleep -Seconds 120') -PassThru -NoNewWindow
        if ($PidFile -ne '') {
            [System.IO.File]::WriteAllBytes($PidFile, (New-Object System.Text.UTF8Encoding $false).GetBytes([string]$grandchild.Id + "`n"))
        }
        Write-Output ('подставной ребёнок: родил внука с опознанием ' + $grandchild.Id + ' и засыпаю надолго')
        Start-Sleep -Seconds 120
        exit 0
    }

    default {
        Write-Output "подставной ребёнок: неизвестное поведение '$Behaviour'"
        exit 2
    }
}
