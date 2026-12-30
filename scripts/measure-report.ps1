# Measures the workload report. The API must be running and the sample data must be added.
param([string]$BaseUrl = "http://localhost:5164")

Add-Type -AssemblyName System.Net.Http
$client = [System.Net.Http.HttpClient]::new()
$client.DefaultRequestHeaders.Add("X-User-Id", "1")

function Get-Json([string]$path) {
    return $client.GetStringAsync("$BaseUrl$path").GetAwaiter().GetResult() | ConvertFrom-Json
}

$taskCount = (Get-Json "/api/tasks?pageSize=1").totalCount
Write-Host "Tasks in the database: $taskCount"

# The first requests are slower because .NET prepares the code on first use.
for ($i = 0; $i -lt 50; $i++) { Get-Json "/api/reports/workload" | Out-Null }

for ($round = 1; $round -le 3; $round++) {
    $times = for ($i = 0; $i -lt 200; $i++) {
        $watch = [System.Diagnostics.Stopwatch]::StartNew()
        $client.GetStringAsync("$BaseUrl/api/reports/workload").GetAwaiter().GetResult() | Out-Null
        $watch.Elapsed.TotalMilliseconds
    }
    $sorted = $times | Sort-Object
    $median = ($sorted[99] + $sorted[100]) / 2
    Write-Host ("Round {0}: 200 requests, median {1:N1} ms" -f $round, $median)
}

$client.Dispose()
