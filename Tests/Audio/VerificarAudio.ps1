param(
    [string]$UnityEditorPath,
    [ValidateSet('Componentes', 'Escenas')][string]$Modo = 'Componentes',
    [string]$ValidationDirectory = 'Builds\AudioValidation'
)

$ErrorActionPreference = 'Stop'
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$scratch = [IO.Path]::GetFullPath((Join-Path $repoRoot $ValidationDirectory))
$buildsRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot 'Builds')) + [IO.Path]::DirectorySeparatorChar
if (-not $scratch.StartsWith($buildsRoot, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'La copia de validación debe quedar dentro de Builds del repositorio.'
}
if (-not $UnityEditorPath) {
    $versionText = Get-Content -LiteralPath (Join-Path $repoRoot 'ProjectSettings\ProjectVersion.txt') -Raw
    $declaredVersion = [regex]::Match($versionText, '(?m)^m_EditorVersion: (.+)').Groups[1].Value.Trim()
    $UnityEditorPath = "C:\Program Files\Unity\Hub\Editor\$declaredVersion\Editor\Unity.exe"
}
if (-not (Test-Path -LiteralPath $UnityEditorPath -PathType Leaf)) {
    throw 'No se encontró ese Unity. Indica el ejecutable instalado con -UnityEditorPath.'
}
$validationVersion = Split-Path (Split-Path (Split-Path $UnityEditorPath -Parent) -Parent) -Leaf
New-Item -ItemType Directory -Force -Path $scratch | Out-Null

# Conservar escenas, prefabs, materiales, etiquetas y GUID sin abrir el original.
# Builds se ignora en Git y Unity no lo elimina como ocurre con Temp.
foreach ($folder in @('Assets', 'ProjectSettings')) {
    $destination = Join-Path $scratch $folder
    New-Item -ItemType Directory -Force -Path $destination | Out-Null
    Get-ChildItem -LiteralPath (Join-Path $repoRoot $folder) -Force | ForEach-Object {
        Copy-Item -LiteralPath $_.FullName -Destination $destination -Recurse -Force
    }
}
"m_EditorVersion: $validationVersion" | Set-Content -LiteralPath (Join-Path $scratch 'ProjectSettings\ProjectVersion.txt')
$sourceManifest = Get-Content -LiteralPath (Join-Path $repoRoot 'Packages\manifest.json') -Raw | ConvertFrom-Json
$dependencies = [ordered]@{}
foreach ($package in @('com.unity.render-pipelines.universal', 'com.unity.ugui', 'com.unity.timeline')) {
    $version = $sourceManifest.dependencies.$package
    if ($version) { $dependencies[$package] = $version }
}
foreach ($module in @('audio', 'physics', 'imgui', 'ui', 'animation', 'particlesystem', 'terrain', 'terrainphysics', 'jsonserialize', 'director', 'video', 'imageconversion')) {
    $dependencies["com.unity.modules.$module"] = '1.0.0'
}
New-Item -ItemType Directory -Force -Path (Join-Path $scratch 'Packages') | Out-Null
@{ dependencies = $dependencies } | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $scratch 'Packages\manifest.json')

$testRoot = Join-Path $scratch 'Assets\AudioSceneChecks'
foreach ($folder in @('Editor', 'Runtime')) {
    $destination = if ($folder -eq 'Editor') { Join-Path $testRoot 'Editor' } else { $testRoot }
    New-Item -ItemType Directory -Force -Path $destination | Out-Null
    Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot $folder) -File -Filter '*.cs' | ForEach-Object {
        Copy-Item -LiteralPath $_.FullName -Destination $destination -Force
    }
}
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
$log = Join-Path $scratch "audio-$Modo-$stamp.log"
$entryPoint = if ($Modo -eq 'Escenas') { 'IniciarRevisionAudio.Run' } else { 'ComprobarAudio.Run' }
$marker = if ($Modo -eq 'Escenas') { 'AUDIO_PLAYMODE_PASS' } else { 'AUDIO_VALIDATION_PASS' }
$unityArgs = @('-batchmode', '-nographics', '-projectPath', ('"' + $scratch + '"'), '-executeMethod', $entryPoint, '-logFile', ('"' + $log + '"'))
$audioValidationProcess = Start-Process -FilePath $UnityEditorPath -ArgumentList $unityArgs -WindowStyle Hidden -PassThru
$audioValidationProcess.WaitForExit()
if ($audioValidationProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $log -Pattern $marker -Quiet)) {
    throw "Falló la validación. Consulta $log"
}
$catalog = Get-Content -LiteralPath (Join-Path $repoRoot 'Assets\03_Compartidos\Audio\CatalogoAudio.json') -Raw | ConvertFrom-Json
Write-Output "$marker — Unity $validationVersion; $($catalog.archivos.Count) clips; modo $Modo. Registro: $log"
if ($Modo -eq 'Escenas') {
    $report = Get-Content -LiteralPath (Join-Path $scratch 'audio-scenes-result.json') -Raw | ConvertFrom-Json
    Write-Output "Comprobaciones superadas: $($report.checks.Count). Diagnósticos del editor: $($report.editorDiagnostics.Count)."
}
