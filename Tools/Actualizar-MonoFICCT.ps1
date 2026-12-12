param([string]$Proyecto=(Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference='Stop'
$Proyecto=(Resolve-Path $Proyecto).Path
Push-Location $Proyecto
try {
    if(Get-Process -Name SimulacroIncendioFICCT -ErrorAction SilentlyContinue) { throw 'Cierre el player antes de actualizar su ensamblado.' }
    if([IO.File]::ReadAllText((Join-Path $Proyecto 'Assets/Scripts/FICCT/Jugabilidad/PartidaFICCT.cs')) -match '(?m)^\s*public\s+Transform\s+pasoPlantaBaja\s*;') {
        throw 'El punto PB debe ser una propiedad/cache, no un campo serializado nuevo incompatible con el nivel binario anterior.'
    }
    $rsp='Library/Bee/artifacts/1900b0aPDevDbg.dag/Assembly-CSharp.rsp'
    $raw='Library/Bee/artifacts/1900b0aPDevDbg.dag/Assembly-CSharp.dll'
    $managed='Builds/SimulacroIncendioFICCT/SimulacroIncendioFICCT_Data/Managed'
    $dll=Join-Path $managed 'Assembly-CSharp.dll'
    $original='C9F2841459CEA9CAD492EDF268CCBDD1F7560600077229E6F4E0067A68A2513F'
    if((Get-FileHash $dll -Algorithm SHA256).Hash -ne $original -or (Get-FileHash $raw -Algorithm SHA256).Hash -ne $original) {
        throw 'El build base no es el build nativo 3 comprobado o ya fue actualizado. No sobrescribir a ciegas.'
    }
    $text=[IO.File]::ReadAllText((Join-Path $Proyecto $rsp))
    if($text -match '(?m)^-define:UNITY_EDITOR\r?$' -or $text -notmatch '(?m)^-define:DEVELOPMENT_BUILD\r?$' -or $text -notmatch '(?m)^-define:UNITY_STANDALONE_WIN\r?$') {
        throw 'Se necesitan las opciones verdaderas del player Windows Development, NO las de Editor.'
    }
    foreach($f in Get-ChildItem Assets/Scripts -Filter '*.cs' -Recurse) {
        $rel=$f.FullName.Substring($Proyecto.Length+1).Replace('\','/')
        if(!$text.Contains('"'+$rel+'"')) { throw "Fuente no importada en el build original: $rel" }
        if(!(Test-Path ($f.FullName+'.meta'))) { throw "Meta ausente: $rel" }
    }
    $stamp=Get-Date -Format yyyyMMdd_HHmmss
    $backup=Join-Path $Proyecto ('Respaldos/Jugabilidad_HotfixMono_'+$stamp)
    $salida=Join-Path $env:LOCALAPPDATA ('Temp/opencode/PlayerMonoFICCT_'+$stamp)
    New-Item -ItemType Directory -Path $backup,$salida -Force | Out-Null
    Copy-Item (Join-Path $managed 'Assembly-CSharp.*') $backup
    Copy-Item $rsp $backup
    if($text -notmatch '"([^"\r\n]*/Editor/Data)/') { throw 'Instalacion de compilador no encontrada en opciones nativas.' }
    $datos=$Matches[1]
    $lineas=@(Get-Content -Encoding UTF8 $rsp)
    if(Test-Path ($rsp+'2')) { $lineas+=@(Get-Content -Encoding UTF8 ($rsp+'2')) }
    $ajustadas=foreach($linea in $lineas) {
        if($linea -match '^[-/]out:') { '-out:"'+(Join-Path $salida 'Assembly-CSharp.dll')+'"' }
        elseif($linea -match '^[-/]refout:') { '-refout:"'+(Join-Path $salida 'Assembly-CSharp.ref.dll')+'"' }
        elseif($linea -match '^[-/]generatedfilesout:') { '-generatedfilesout:"'+$salida+'"' }
        elseif($linea -match '^[-/]errorlog:') { '-errorlog:"'+(Join-Path $salida 'Player.sarif')+'"' }
        else { $linea }
    }
    $nuevoRsp=Join-Path $salida 'Player.rsp'
    $ajustadas | Set-Content -Encoding UTF8 $nuevoRsp
    & (Join-Path $datos 'NetCoreRuntime/dotnet.exe') exec (Join-Path $datos 'DotNetSdkRoslyn/csc.dll') /nostdlib /noconfig "@$nuevoRsp" 2>&1 | Tee-Object (Join-Path $backup 'CompilacionPlayer.txt')
    if($LASTEXITCODE -ne 0) { throw 'Compilacion PLAYER fallida; no se modifica el ejecutable.' }
    Copy-Item (Join-Path $salida 'Assembly-CSharp.dll') $dll
    if(Test-Path (Join-Path $salida 'Assembly-CSharp.pdb')) { Copy-Item (Join-Path $salida 'Assembly-CSharp.pdb') $managed }
    $sources=@{}
    foreach($f in Get-ChildItem Assets/Scripts -Filter '*.cs' -Recurse) { $sources[$f.FullName.Substring($Proyecto.Length+1)]=(Get-FileHash $f.FullName -Algorithm SHA256).Hash }
    $record=@{tipo='Build nativo 3 + actualizacion administrada Mono, NO nuevo BuildPipeline completo';motivo='Reinicio cerro Editor; nueva apertura solicita activacion de licencia. No se alteran licencias.';base_runtime_sha256=$original;runtime_sha256=(Get-FileHash $dll -Algorithm SHA256).Hash;compilador=$datos;opciones_player=$rsp;respaldo=$backup;fuentes_sha256=$sources;prueba_player='PENDIENTE: ejecutar prueba real antes de entregar'}
    $record | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 'Builds/SimulacroIncendioFICCT/ACTUALIZACION_MONO.json'
    Copy-Item 'Builds/SimulacroIncendioFICCT/ACTUALIZACION_MONO.json' $backup
    Write-Output "Actualizacion Mono compilada con opciones PLAYER reales. Respaldo: $backup. NO se declara probada ni build nativo completo."
}
finally { Pop-Location }
