# Requires PowerShell 7 and the API running against a disposable/development SQL Server database.
# Creates uniquely named demo records and keeps enrolment/result history for inspection.
param([string]$BaseUrl = 'https://localhost:7248', [switch]$SkipCertificateCheck)
$ErrorActionPreference = 'Stop'
$checks = 0
function Invoke-Check {
    param([string]$Method, [string]$Path, [int]$Expected, $Body, $Session)
    $parameters = @{ Uri = "$BaseUrl$Path"; Method = $Method; SkipHttpErrorCheck = $true; SkipCertificateCheck = $SkipCertificateCheck.IsPresent }
    if ($Session) { $parameters.WebSession = $Session }
    if ($null -ne $Body) { $parameters.ContentType = 'application/json'; $parameters.Body = $Body | ConvertTo-Json -Depth 5 }
    $response = Invoke-WebRequest @parameters
    if ([int]$response.StatusCode -ne $Expected) { throw "$Method $Path expected $Expected, got $($response.StatusCode): $($response.Content)" }
    $script:checks++
    Write-Host "PASS $Method $Path -> $Expected"
    if ($response.Content) { return $response.Content | ConvertFrom-Json }
}
function New-Account {
    param([string]$Role)
    $session = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
    $email = "smoke-$([guid]::NewGuid().ToString('N'))@example.com"
    $registration = @{ firstName = 'Jarred'; lastName = 'Smoke Test'; email = $email; password = 'DemoPass123!'; role = $Role; phoneNumber = '0812345678' }
    $null = Invoke-Check POST '/api/auth/register' 201 $registration
    $null = Invoke-Check POST '/api/auth/register' 409 $registration
    $null = Invoke-Check POST '/api/auth/login' 401 @{ email = $email; password = 'IncorrectPassword' } $session
    $null = Invoke-Check POST '/api/auth/login' 200 @{ email = $email; password = 'DemoPass123!' } $session
    return $session
}
$null = Invoke-Check GET '/api/events' 200
$null = Invoke-Check GET '/api/users/me' 401
$organiser = New-Account Organiser
$otherOrganiser = New-Account Organiser
$participant = New-Account Participant
$otherParticipant = New-Account Participant
$null = Invoke-Check GET '/api/users/me' 200 $null $organiser
$null = Invoke-Check PUT '/api/users/me' 200 @{ firstName = 'Jarred'; lastName = 'Updated'; phoneNumber = '0821111111' } $participant
$event = @{ name = "Smoke Race $([guid]::NewGuid().ToString('N'))"; description = 'SQL Server end-to-end verification'; eventDate = [DateTime]::UtcNow.AddDays(30).ToString('o'); location = 'Durban'; distanceKm = 10; eventTypeId = 1 }
$null = Invoke-Check POST '/api/events' 403 $event $participant
$created = Invoke-Check POST '/api/events' 201 $event $organiser
$id = $created.eventId
$null = Invoke-Check GET "/api/events/$id" 200
$null = Invoke-Check GET '/api/events?type=1&location=Durban' 200
$null = Invoke-Check PUT "/api/events/$id" 403 $event $otherOrganiser
$null = Invoke-Check DELETE "/api/events/$id" 403 $null $otherOrganiser
$categoryBody = @{ name = 'Open'; minAge = 18; maxAge = 99; distanceKm = 10 }
$category = Invoke-Check POST "/api/events/$id/categories" 201 $categoryBody $organiser
$categoryId = $category.categoryId
$null = Invoke-Check GET "/api/events/$id/categories" 200
$null = Invoke-Check PUT "/api/categories/$categoryId" 200 $categoryBody $organiser
$null = Invoke-Check POST "/api/events/$id/enrolments" 403 @{ categoryId = $categoryId } $organiser
$entry = Invoke-Check POST "/api/events/$id/enrolments" 201 @{ categoryId = $categoryId } $participant
$entryId = $entry.enrolmentId
$null = Invoke-Check POST "/api/events/$id/enrolments" 409 @{ categoryId = $categoryId } $participant
$null = Invoke-Check GET '/api/enrolments/me' 200 $null $participant
$null = Invoke-Check GET "/api/events/$id/enrolments" 200 $null $organiser
$null = Invoke-Check GET "/api/events/$id/enrolments" 403 $null $otherOrganiser
$null = Invoke-Check DELETE "/api/events/$id" 409 $null $organiser
$null = Invoke-Check DELETE "/api/categories/$categoryId" 409 $null $organiser
$cancelEntry = Invoke-Check POST "/api/events/$id/enrolments" 201 @{ categoryId = $categoryId } $otherParticipant
$null = Invoke-Check DELETE "/api/enrolments/$($cancelEntry.enrolmentId)" 403 $null $participant
$null = Invoke-Check DELETE "/api/enrolments/$($cancelEntry.enrolmentId)" 204 $null $otherParticipant
$resultBody = @{ finishTime = '00:45:12'; finishPosition = 5; totalFinishers = 100 }
$null = Invoke-Check POST "/api/enrolments/$entryId/results" 400 $resultBody $organiser
$event.eventDate = [DateTime]::UtcNow.AddDays(-1).ToString('o')
$null = Invoke-Check PUT "/api/events/$id" 200 $event $organiser
$result = Invoke-Check POST "/api/enrolments/$entryId/results" 201 $resultBody $organiser
$null = Invoke-Check POST "/api/enrolments/$entryId/results" 409 $resultBody $organiser
$resultBody.finishPosition = 4
$null = Invoke-Check PUT "/api/results/$($result.resultId)" 200 $resultBody $organiser
$null = Invoke-Check GET '/api/results/me' 200 $null $participant
$null = Invoke-Check GET "/api/events/$id/results" 200
$empty = Invoke-Check POST '/api/events' 201 $event $organiser
$emptyCategory = Invoke-Check POST "/api/events/$($empty.eventId)/categories" 201 $categoryBody $organiser
$null = Invoke-Check DELETE "/api/categories/$($emptyCategory.categoryId)" 204 $null $organiser
$null = Invoke-Check DELETE "/api/events/$($empty.eventId)" 204 $null $organiser
$null = Invoke-Check GET "/api/events/$($empty.eventId)" 404
$null = Invoke-Check POST '/api/auth/logout' 200 $null $participant
$null = Invoke-Check GET '/api/enrolments/me' 401 $null $participant
Write-Host "All $checks SQL Server HTTP checks passed. Retained event ID: $id."
