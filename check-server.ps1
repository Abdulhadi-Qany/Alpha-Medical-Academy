param()
Start-Sleep -Seconds 20
try {
  $r = Invoke-RestMethod -Uri http://localhost:5555/health -ErrorAction Stop
  "health status: $($r.status)"
} catch {
  "request failed: $($_.Exception.Message)"
}
