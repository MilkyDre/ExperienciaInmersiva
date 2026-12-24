param([string]$Guion, [string]$Salida, [string]$Voz = 'Laura', [double]$Ritmo = 1.0)
Add-Type -AssemblyName System.Runtime.WindowsRuntime
[void][Windows.Media.SpeechSynthesis.SpeechSynthesizer,Windows.Media,ContentType=WindowsRuntime]
$json = Get-Content $Guion -Raw -Encoding UTF8 | ConvertFrom-Json
$asTask = ([System.WindowsRuntimeSystemExtensions].GetMethods() | ? { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
$sy = New-Object Windows.Media.SpeechSynthesis.SpeechSynthesizer
foreach ($v in [Windows.Media.SpeechSynthesis.SpeechSynthesizer]::AllVoices) { if ($v.DisplayName -like "*$Voz*") { $sy.Voice = $v } }
if ($sy.Voice.DisplayName -notlike "*$Voz*") { throw "No se encontro la voz $Voz" }
"Voz: $($sy.Voice.DisplayName) $($sy.Voice.Gender)"
$sy.Options.SpeakingRate = $Ritmo
foreach ($l in $json) {
  $t = $asTask.MakeGenericMethod([Windows.Media.SpeechSynthesis.SpeechSynthesisStream]).Invoke($null, @($sy.SynthesizeTextToStreamAsync($l.texto)))
  $t.Wait(); $st = [System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($t.Result)
  $f = [IO.File]::Create((Join-Path $Salida "$($l.id).wav")); $st.CopyTo($f); $f.Close()
}
