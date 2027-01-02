# Lê os scripts sem executar: erros de escrita e parâmetros que o cmdlet não tem. Recebe a pasta e a lista de arquivos
param([string]$Pasta, [string]$Lista)
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
$ruim = 0
foreach ($nome in [IO.File]::ReadAllLines($Lista)) {
  $marcas = $null; $erros = $null
  $arvore = [Management.Automation.Language.Parser]::ParseFile((Join-Path $Pasta $nome), [ref]$marcas, [ref]$erros)
  foreach ($e in $erros) { $ruim = 1; "${nome}:$($e.Extent.StartLineNumber): $($e.Message)" }
  if ($erros) { continue }
  foreach ($a in $arvore.FindAll({ $args[0] -is [Management.Automation.Language.AttributeAst] }, $true)) {
    $tipo = $a.TypeName.GetReflectionAttributeType()
    foreach ($n in $a.NamedArguments) {
      $onde = [Reflection.BindingFlags]'Public,Instance,IgnoreCase'
      if ($tipo -and -not $tipo.GetProperty($n.ArgumentName, $onde) -and -not $tipo.GetField($n.ArgumentName, $onde)) {
        $ruim = 1
        "${nome}:$($n.Extent.StartLineNumber): [$($a.TypeName)] não tem $($n.ArgumentName)$(if ($n.ArgumentName -match 'default') { '. O valor padrão vai no próprio parâmetro: $Nome = valor' })"
      }
    }
  }
  foreach ($c in $arvore.FindAll({ $args[0] -is [Management.Automation.Language.CommandAst] -and $args[0].GetCommandName() -eq 'param' }, $true)) {
    $ruim = 1; "${nome}:$($c.Extent.StartLineNumber): param(...) precisa ser a primeira instrução do script ou da função: só comentários, #requires, using e [CmdletBinding()] podem vir antes"
  }
  foreach ($m in $arvore.FindAll({ $args[0] -is [Management.Automation.Language.MemberExpressionAst] -and "$($args[0].Member)" -in 'FullPath', 'FilePath', 'FileName', 'Size' }, $true)) {
    "AVISO ${nome}:$($m.Extent.StartLineNumber): $($m.Extent.Text): um arquivo do Get-ChildItem tem FullName, Name e Length, e não $($m.Member)"
  }
  foreach ($b in $arvore.FindAll({ $args[0] -is [Management.Automation.Language.BinaryExpressionAst] -and $args[0].Operator -in 'Minus', 'Plus' -and $args[0].Left.Extent.Text -match '^\(\s*Get-Date\s*\)$|^\[datetime\]::\w+$' -and $args[0].Right.Extent.Text -match '^(\[int\]\s*)?(\$\w+|\d+)$' }, $true)) {
    "AVISO ${nome}:$($b.Extent.StartLineNumber): $($b.Extent.Text): um número somado a uma data não conta dias. Para dias, use (Get-Date).AddDays(-N)"
  }
  foreach ($l in $arvore.FindAll({ $args[0] -is [Management.Automation.Language.PipelineAst] -and $args[0].PipelineElements[0] -is [Management.Automation.Language.CommandAst] -and $args[0].PipelineElements[0].GetCommandName() -in 'Get-ChildItem', 'gci', 'dir', 'ls' }, $true)) {
    foreach ($m in $l.PipelineElements[1..99] | ForEach-Object { $_.FindAll({ $args[0] -is [Management.Automation.Language.MemberExpressionAst] -and $args[0].Extent.Text -eq '$_.Path' }, $true) } | Sort-Object { $_.Extent.StartOffset } -Unique) {
      "AVISO ${nome}:$($m.Extent.StartLineNumber): `$_.Path: um arquivo ou pasta do Get-ChildItem tem FullName, e não Path"
    }
  }
  foreach ($w in $arvore.FindAll({ $args[0] -is [Management.Automation.Language.CommandParameterAst] -and $args[0].ParameterName -eq 'WhatIf' -and -not $args[0].Argument }, $true)) {
    "AVISO ${nome}:$($w.Extent.StartLineNumber): -WhatIf fixo no comando: ele nunca faz nada. Com SupportsShouldProcess, o -WhatIf de quem chama já vale; tire daqui"
  }
  $aceita = $arvore.Extent.Text -match 'SupportsShouldProcess'
  foreach ($v in $arvore.FindAll({ $args[0] -is [Management.Automation.Language.VariableExpressionAst] -and $args[0].VariablePath.UserPath -eq 'WhatIf' }, $true) | Select-Object -First 1) {
    if (-not $aceita -and -not $arvore.Find({ ($args[0] -is [Management.Automation.Language.ParameterAst] -and $args[0].Name.VariablePath.UserPath -eq 'WhatIf') -or ($args[0] -is [Management.Automation.Language.AssignmentStatementAst] -and $args[0].Left.Extent.Text -match '\$WhatIf$') }, $true)) {
      $ruim = 1
      "${nome}:$($v.Extent.StartLineNumber): `$WhatIf não existe neste script. Use [CmdletBinding(SupportsShouldProcess)] e if (`$PSCmdlet.ShouldProcess(`$caminho, 'Apagar')) { ... }"
    }
  }
  foreach ($v in $arvore.FindAll({ $args[0] -is [Management.Automation.Language.InvokeMemberExpressionAst] -and "$($args[0].Member)" -eq 'ShouldProcess' -and $args[0].Expression.Extent.Text -eq '$PSCmdlet' }, $true) | Select-Object -First 1) {
    if (-not $aceita) { $ruim = 1; "${nome}:$($v.Extent.StartLineNumber): ShouldProcess só funciona com [CmdletBinding(SupportsShouldProcess)] no começo do script" }
  }
  foreach ($m in $arvore.FindAll({ $args[0] -is [Management.Automation.Language.BinaryExpressionAst] -and $args[0].Extent.Text -match '\.(Type|ItemType)\s+-\w+\s+.(Directory|Container|File)\b' }, $true) | Select-Object -First 1) {
    "AVISO ${nome}:$($m.Extent.StartLineNumber): $($m.Extent.Text): arquivo e pasta não têm essa propriedade. Use Test-Path -LiteralPath caminho -PathType Container, ou PSIsContainer"
  }
  $daqui = @($arvore.FindAll({ $args[0] -is [Management.Automation.Language.FunctionDefinitionAst] }, $true) | ForEach-Object { $_.Name })
  foreach ($c in $arvore.FindAll({ $args[0] -is [Management.Automation.Language.CommandAst] }, $true)) {
    $qual = $c.GetCommandName()
    if (-not $qual -or $qual -notmatch '^[A-Za-z]+-[A-Za-z]\w*$' -or $daqui -contains $qual) { continue }
    $cmd = Get-Command $qual -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($cmd -is [Management.Automation.AliasInfo]) { $cmd = $cmd.ResolvedCommand }
    if (-not $cmd) { "AVISO ${nome}:$($c.Extent.StartLineNumber): $qual não existe neste computador. Confira o nome, ou diga no script de que módulo ele precisa"; continue }
    if (-not $cmd.Parameters -or $cmd.Parameters.Count -eq 0) { continue }
    # Alguns parâmetros dependem do lugar (arquivos, registro, certificados): aí é só um aviso
    $muda = @($cmd.Parameters.Values | Where-Object IsDynamic).Count -gt 0 -or ($cmd.ImplementingType -and [Management.Automation.IDynamicParameters].IsAssignableFrom($cmd.ImplementingType)) -or ($cmd.ScriptBlock -and $cmd.ScriptBlock.Ast.Body.DynamicParamBlock)
    $tem = @($cmd.Parameters.Keys) + @($cmd.Parameters.Values | ForEach-Object { $_.Aliases })
    foreach ($p in $c.CommandElements | Where-Object { $_ -is [Management.Automation.Language.CommandParameterAst] }) {
      if ($p.ParameterName -eq '-') { break }      # depois de -- tudo é valor
      if (-not ($tem -like "$($p.ParameterName)*")) {
        $frase = "${nome}:$($p.Extent.StartLineNumber): $qual não tem o parâmetro -$($p.ParameterName)"
        if ($muda) { "AVISO $frase" } else { $ruim = 1; $frase }
      }
    }
  }
}
exit $ruim
