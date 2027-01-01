# Gera o junior.ico (os tamanhos que o Windows usa) e o junior.png a partir do junior.svg. Precisa do Edge
Add-Type -AssemblyName System.Drawing
$raiz = (Resolve-Path "$PSScriptRoot\..").Path
$trabalho = Join-Path ([System.IO.Path]::GetTempPath()) "icone-$PID"
New-Item -ItemType Directory $trabalho | Out-Null
$pagina = "$trabalho\pagina.html"
"<body style='margin:0'><img src='file:///$($raiz -replace '\\', '/')/junior.svg' width=1024>" | Set-Content $pagina
$edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
Start-Process $edge -Wait -ArgumentList '--headless', '--disable-gpu', "--user-data-dir=$trabalho\edge", '--default-background-color=00000000', '--window-size=1024,1024', "--screenshot=$trabalho\grande.png", "file:///$($pagina -replace '\\', '/')"
$grande = [System.Drawing.Image]::FromFile("$trabalho\grande.png")
$imagens = foreach ($lado in 16, 24, 32, 48, 64, 256) {
    $imagem = [System.Drawing.Bitmap]::new($lado, $lado)
    $g = [System.Drawing.Graphics]::FromImage($imagem)
    $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
    $g.DrawImage($grande, 0, 0, $lado, $lado)
    $g.Dispose()
    $memoria = [System.IO.MemoryStream]::new(); $imagem.Save($memoria, [System.Drawing.Imaging.ImageFormat]::Png)
    , @($lado, $memoria.ToArray())
}
$grande.Dispose()
[System.IO.File]::WriteAllBytes("$raiz\junior.png", $imagens[-1][1])
$saida = [System.IO.BinaryWriter]::new([System.IO.File]::Create("$raiz\junior.ico"))
$saida.Write([uint16]0); $saida.Write([uint16]1); $saida.Write([uint16]$imagens.Count)
$posicao = 6 + 16 * $imagens.Count
foreach ($i in $imagens) {
    $saida.Write([byte]($i[0] % 256)); $saida.Write([byte]($i[0] % 256)); $saida.Write([uint16]0)
    $saida.Write([uint16]1); $saida.Write([uint16]32); $saida.Write([uint32]$i[1].Length); $saida.Write([uint32]$posicao)
    $posicao += $i[1].Length
}
foreach ($i in $imagens) { $saida.Write([byte[]]$i[1]) }
$saida.Dispose()
