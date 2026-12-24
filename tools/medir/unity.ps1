# Compila en la copia de Unity (artifacts/prueba-unity67), sin tocar el proyecto original.
#   powershell -File tools/medir/unity.ps1 [-Metodo Clase.Metodo]
param([string]$Metodo = 'Frente.Editor.BuildTool.BuildWindows', [string]$Editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe')
$repo = (Resolve-Path "$PSScriptRoot\..\..").Path; $copia = "$repo\artifacts\prueba-unity67"
robocopy "$repo\game\Assets" "$copia\game\Assets" /E /XO /NFL /NDL /NJH /NJS | Out-Null
robocopy "$repo\src\Frente.Core" "$copia\src\Frente.Core" /E /XD bin obj /NFL /NDL /NJH /NJS | Out-Null
$inicio = Get-Date
& $Editor -batchmode -quit -buildTarget Win64 -projectPath "$copia\game" -executeMethod $Metodo -logFile "$copia\compilar2.log" | Out-Null
"Tiempo: $([int]((Get-Date) - $inicio).TotalSeconds) s"
Select-String "$copia\compilar2.log" -Pattern 'error CS|Shader error|^Build:|Exception' | Select-Object -Unique -First 20 | ForEach-Object Line
exit 0
