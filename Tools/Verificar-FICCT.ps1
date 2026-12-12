param([string]$Proyecto = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
# No inicia Unity ni escribe en Assets/Library. Reproduce los dos ensamblados
# predefinidos con el compilador, fuentes, defines y referencias del editor abierto.
$Proyecto = (Resolve-Path $Proyecto).Path
$salida = Join-Path $env:LOCALAPPDATA 'Temp/opencode/VerificacionFICCT'
New-Item -ItemType Directory -Path $salida -Force | Out-Null

Push-Location $Proyecto
try {
    $carpetas = @('Assets/Scripts/FICCT', 'Assets/Editor/FICCT')
    foreach ($carpeta in $carpetas) {
        foreach ($fuente in Get-ChildItem $carpeta -Filter '*.cs') {
            $meta = $fuente.FullName + '.meta'
            if (!(Test-Path $meta) -or [IO.File]::ReadAllText($meta) -cnotmatch '(?m)^guid: [0-9a-f]{32}\r?$') {
                throw "Meta ausente o GUID invalido (debe tener 32 hexadecimales): $meta. Unity puede ignorar este script aunque Roslyn lo compile desde disco."
            }
        }
    }

    $rsp = Get-ChildItem 'Library/Bee/artifacts' -Recurse -Filter 'Assembly-CSharp.rsp' |
        Where-Object { (Test-Path (Join-Path $_.DirectoryName 'Assembly-CSharp-Editor.rsp')) -and
            ([IO.File]::ReadAllText($_.FullName) -match '(?m)^-define:UNITY_EDITOR\r?$') } |
        Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
    if (!$rsp) { throw 'Faltan los .rsp de Unity para Editor. Vuelva al editor abierto y use Assets > Refresh; no se inicia otra instancia.' }
    $entradas = @($rsp.FullName, (Join-Path $rsp.DirectoryName 'Assembly-CSharp-Editor.rsp'))

    # No agregar automaticamente fuentes que Unity no haya importado: eso oculto
    # el GUID invalido de FICCTAuditorio en la verificacion anterior.
    for ($i = 0; $i -lt 2; $i++) {
        $contenido = [IO.File]::ReadAllText($entradas[$i])
        foreach ($fuente in Get-ChildItem $carpetas[$i] -Filter '*.cs') {
            $relativa = $carpetas[$i] + '/' + $fuente.Name
            if (!$contenido.Contains('"' + $relativa + '"')) {
                throw "Unity aun no incluye $relativa en $($entradas[$i]). Use Assets > Refresh y espere la recompilacion; no se falseara la lista de fuentes."
            }
        }
    }

    $contenidoRuntime = [IO.File]::ReadAllText($entradas[0])
    if ($contenidoRuntime -notmatch '"([^"\r\n]*/Editor/Data)/') { throw 'No se localizo la instalacion de Unity en sus referencias reales.' }
    $datosEditor = $Matches[1]
    $dotnet = Join-Path $datosEditor 'NetCoreRuntime/dotnet.exe'
    $csc = Join-Path $datosEditor 'DotNetSdkRoslyn/csc.dll'
    if (!(Test-Path $dotnet) -or !(Test-Path $csc)) { throw 'No se encontro el compilador de la instalacion de Unity.' }

    for ($i = 0; $i -lt 2; $i++) {
        $nombre = @('Assembly-CSharp', 'Assembly-CSharp-Editor')[$i]
        $lineas = @(Get-Content -Encoding UTF8 $entradas[$i])
        if (Test-Path ($entradas[$i] + '2')) { $lineas += @(Get-Content -Encoding UTF8 ($entradas[$i] + '2')) }
        $ajustadas = foreach ($linea in $lineas) {
            if ($linea -match '^[-/]out:') { '-out:"' + (Join-Path $salida ($nombre + '.dll')) + '"' }
            elseif ($linea -match '^[-/]refout:') { '-refout:"' + (Join-Path $salida ($nombre + '.ref.dll')) + '"' }
            elseif ($linea -match '^[-/]generatedfilesout:') { '-generatedfilesout:"' + $salida + '"' }
            elseif ($linea -match '^[-/]errorlog:') { '-errorlog:"' + (Join-Path $salida ($nombre + '.sarif')) + '"' }
            elseif ($i -eq 1 -and $linea -match '^[-/]r:"[^"\r\n]*[/\\]Assembly-CSharp(?:\.ref)?\.dll"$') {
                # Editor referencia SOLO el runtime recien compilado, nunca una DLL
                # vieja de Library ni una segunda copia de las clases del proyecto.
                '-r:"' + (Join-Path $salida 'Assembly-CSharp.ref.dll') + '"'
            }
            else { $linea }
        }
        $copiaRsp = Join-Path $salida ($nombre + '.rsp')
        $ajustadas | Set-Content -Encoding UTF8 $copiaRsp
        Write-Output "Compilando $nombre con fuentes y opciones de $($entradas[$i])"
        & $dotnet exec $csc /nostdlib /noconfig "@$copiaRsp" 2>&1 |
            Tee-Object -FilePath (Join-Path $salida ($nombre + '.log'))
        if ($LASTEXITCODE -ne 0) { throw "Fallo la compilacion real separada de $nombre. Revise $salida." }
    }
    Write-Output "Runtime y Editor compilados por separado con opciones de Unity. Informes y DLL temporales: $salida"
    Write-Output 'No inicia Unity, no ejecuta ILPostProcessing ni prueba menus cargados, escenas o jugabilidad.'
}
finally { Pop-Location }
