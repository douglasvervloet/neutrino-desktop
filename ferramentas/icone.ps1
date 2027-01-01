# Desenha o neutrino.ico (três órbitas sobre a cor da marca) nos tamanhos que o Windows usa
Add-Type -AssemblyName System.Drawing
$imagens = foreach ($lado in 16, 24, 32, 48, 64, 256) {
    $imagem = [System.Drawing.Bitmap]::new($lado, $lado)
    $g = [System.Drawing.Graphics]::FromImage($imagem)
    $g.SmoothingMode = 'AntiAlias'
    $r = [single]($lado * 0.44)
    $forma = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $ultimo = [single]($lado - $r)
    $forma.AddArc(0, 0, $r, $r, 180, 90); $forma.AddArc($ultimo, 0, $r, $r, 270, 90)
    $forma.AddArc($ultimo, $ultimo, $r, $r, 0, 90); $forma.AddArc(0, $ultimo, $r, $r, 90, 90); $forma.CloseFigure()
    $g.FillPath([System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#c6613f')), $forma)
    $caneta = [System.Drawing.Pen]::new([System.Drawing.Color]::White, [single][Math]::Max(1.2, $lado * 0.055))
    foreach ($angulo in 0, 60, 120) {
        $g.ResetTransform(); $g.TranslateTransform($lado / 2, $lado / 2); $g.RotateTransform($angulo)
        $g.DrawEllipse($caneta, [single](-$lado * 0.36), [single](-$lado * 0.145), [single]($lado * 0.72), [single]($lado * 0.29))
    }
    $g.Dispose()
    $memoria = [System.IO.MemoryStream]::new(); $imagem.Save($memoria, [System.Drawing.Imaging.ImageFormat]::Png)
    , @($lado, $memoria.ToArray())
}
$saida = [System.IO.BinaryWriter]::new([System.IO.File]::Create("$PSScriptRoot\..\neutrino.ico"))
$saida.Write([uint16]0); $saida.Write([uint16]1); $saida.Write([uint16]$imagens.Count)
$posicao = 6 + 16 * $imagens.Count
foreach ($i in $imagens) {
    $saida.Write([byte]($i[0] % 256)); $saida.Write([byte]($i[0] % 256)); $saida.Write([uint16]0)
    $saida.Write([uint16]1); $saida.Write([uint16]32); $saida.Write([uint32]$i[1].Length); $saida.Write([uint32]$posicao)
    $posicao += $i[1].Length
}
foreach ($i in $imagens) { $saida.Write([byte[]]$i[1]) }
$saida.Dispose()
