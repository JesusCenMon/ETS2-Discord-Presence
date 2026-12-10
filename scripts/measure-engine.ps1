param(
    [Parameter(Mandatory)][int]$ProcessId,
    [Parameter(Mandatory)]
    [ValidateSet('JuegoCerrado', 'Conduccion', 'Bandeja', 'DiarioGrande')]
    [string]$Scenario,
    [ValidateRange(2, 3600)][int]$Seconds = 60,
    [string]$OutputFile
)

$ErrorActionPreference = 'Stop'

function Read-ProcessSample {
    $process = Get-Process -Id $ProcessId
    [pscustomobject]@{
        Started = $process.StartTime
        CpuSeconds = $process.TotalProcessorTime.TotalSeconds
        PrivateBytes = $process.PrivateMemorySize64
        WorkingSetBytes = $process.WorkingSet64
        Handles = $process.HandleCount
        Threads = $process.Threads.Count
    }
}

$clock = [Diagnostics.Stopwatch]::StartNew()
$initial = $previous = Read-ProcessSample
$previousTime = $clock.Elapsed.TotalSeconds
$samples = for ($index = 1; $index -le $Seconds; $index++) {
    $sleepMs = [math]::Max(0, ($index - $clock.Elapsed.TotalSeconds) * 1000)
    Start-Sleep -Milliseconds ([int]$sleepMs)
    $current = Read-ProcessSample
    $currentTime = $clock.Elapsed.TotalSeconds
    if ($current.Started -ne $initial.Started) { throw 'El identificador ahora corresponde a otro proceso.' }

    [pscustomobject]@{
        seconds = [math]::Round($currentTime, 3)
        cpuPercent = [math]::Round(
            100 * ($current.CpuSeconds - $previous.CpuSeconds) /
            (($currentTime - $previousTime) * [Environment]::ProcessorCount), 3)
        privateBytes = $current.PrivateBytes
        workingSetBytes = $current.WorkingSetBytes
        handles = $current.Handles
        threads = $current.Threads
    }
    $previous = $current
    $previousTime = $currentTime
}

$result = [ordered]@{
    scenario = $Scenario
    elapsedSeconds = [math]::Round($clock.Elapsed.TotalSeconds, 3)
    logicalProcessors = [Environment]::ProcessorCount
    cpuAveragePercent = [math]::Round(100 * ($previous.CpuSeconds - $initial.CpuSeconds) /
        ($clock.Elapsed.TotalSeconds * [Environment]::ProcessorCount), 3)
    privateBytesPeak = ($samples | Measure-Object -Property privateBytes -Maximum).Maximum
    workingSetBytesPeak = ($samples | Measure-Object -Property workingSetBytes -Maximum).Maximum
    handlesChange = $previous.Handles - $initial.Handles
    threadsChange = $previous.Threads - $initial.Threads
    samples = @($samples)
}
$json = $result | ConvertTo-Json -Depth 4
if ($OutputFile) { $json | Set-Content -LiteralPath $OutputFile -Encoding utf8 }
$json
