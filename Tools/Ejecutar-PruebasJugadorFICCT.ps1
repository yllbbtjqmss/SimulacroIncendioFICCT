param([string]$Proyecto=(Split-Path $PSScriptRoot -Parent),[int]$TimeoutSegundos=380,[string]$Ejecutable='',[switch]$ConVentana)
$ErrorActionPreference='Stop'
$exe=if($Ejecutable) { $Ejecutable } else { Join-Path $Proyecto 'Builds/SimulacroIncendioFICCT/SimulacroIncendioFICCT.exe' }
if(!(Test-Path $exe)) { throw 'No hay ejecutable. Genere primero el build desde el Editor.' }
$destino=Join-Path $Proyecto 'Builds/Pruebas'
New-Item -ItemType Directory -Path $destino -Force | Out-Null
$marca=Get-Date -Format 'yyyyMMdd_HHmmss'
$informe=Join-Path $destino ("Partida_$marca.json")
$log=Join-Path $destino ("Player_$marca.log")
# No -nographics: la prueba Shader Graph necesita un dispositivo grafico real.
$argumentos=@('-screen-width','1280','-screen-height','720','-windowed','-ficct-autotest','-ficct-report',('"'+$informe+'"'),'-logFile',('"'+$log+'"'))
if(!$ConVentana) { $argumentos=@('-batchmode')+$argumentos }
$p=Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe) -ArgumentList $argumentos -PassThru
if(!$p.WaitForExit($TimeoutSegundos*1000)) {
    # Solo terminar el proceso de prueba que ESTE script acaba de crear.
    $p.Kill()
    throw "El player de prueba excedio el plazo. Informe/log: $destino"
}
$p.WaitForExit()
if(!(Test-Path $informe)) { throw "El player no produjo informe. Consulte $log" }
$resultado=Get-Content -Raw -Encoding UTF8 $informe | ConvertFrom-Json
$dll=Join-Path (Split-Path $exe) 'SimulacroIncendioFICCT_Data/Managed/Assembly-CSharp.dll'
@{ejecutable=$exe;sha256_exe=(Get-FileHash $exe -Algorithm SHA256).Hash;sha256_runtime=(Get-FileHash $dll -Algorithm SHA256).Hash;informe=$informe;correcto=$resultado.correcto;exitCode=$p.ExitCode} | ConvertTo-Json | Set-Content -Encoding UTF8 ($informe+'.ejecucion.json')
$resultado.pasos | Format-Table prueba,correcto,detalle -AutoSize -Wrap
Write-Output "Informe nativo: $informe"
Write-Output "Log completo: $log"
if(!$resultado.correcto) { throw 'La prueba de partida real fallo. No declarar exito; revisar el JSON y corregir.' }
Write-Output 'PARTIDA NATIVA AUTOMATIZADA: PASS. No equivale a un recorrido manual continuo.'
