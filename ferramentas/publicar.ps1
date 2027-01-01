# Gera o Neutrino.exe na pasta indicada. Uso: pwsh ferramentas\publicar.ps1 [-Destino D:\IA\Aplicativo] [-Completo]
# -Completo: leva o .NET junto, para computadores que não o têm
param([string]$Destino = "$PSScriptRoot\..\saida\windows", [switch]$Completo)
$erros = dotnet publish "$PSScriptRoot\.." -c Release -r win-x64 --self-contained $($Completo.ToString().ToLower()) -p:PublishSingleFile=true -p:EnableSingleFileAnalyzer=false -p:DebugType=none -o $Destino -v q 2>&1 | Select-String 'error|warn'
if ($LASTEXITCODE) { $erros | Sort-Object -Unique; exit 1 }
Remove-Item "$Destino\*.pdb" -ErrorAction SilentlyContinue
Get-Item "$Destino\Neutrino.exe" | Select-Object FullName, Length
