# Ideias e pendências

Cada linha guarda o estado atual. Antes de propor algo, procure aqui.

## Agora: acertar a série 30

| O quê | Estado |
|---|---|
| Programar em pasta nem sempre termina | Até a 1.5.0, trabalho comprido podia gravar `(já gravado)` dentro de um arquivo, e o modelo mudava o código sem poder conferir. Na 1.6.0, prova difícil de C# (23 testes, 10 minutos, raciocínio médio): 4 de 5 rodadas com 23 de 23, em 2 a 3 minutos. A que falhou (13 de 23) repetiu cinco vezes o mesmo erro de chave sobrando; por isso a conferência passou a mostrar o código em volta do erro (ainda não medido) |
| RTX 30 com 10 GB ou mais | O ajuste automático (64K, q8) não foi medido numa placa dessas. "Copiar diagnóstico" traz os números |
| Linux | Sem teste numa placa de verdade, nem da atualização com um clique |

## Depois: séries 10 e 20 (decidido em 2027-01-01: só quando a série 30 estiver acertada)

| O quê | O que se sabe |
|---|---|
| O aplicativo reconhecer a placa e baixar o motor certo | Primeiro passo: serve à série 10 e deve servir à 20. Marcar como experimental até alguém medir |
| Série 10 (`sm_61`) | O motor de origem (jan-bures e Michionlion) já foi feito para a GTX 1060 de 6 GB: 44 tokens/s medidos pelo autor. Levar `--copy-draft`; o kernel só de Q4, só medindo |
| Série 20 (`sm_75`) | O nosso motor não roda: o `mma.sync` `m16n8k32` exige `sm_80` (conferido no `ptxas`). O da série 10 deve rodar. Uma versão própria usaria `m8n8k16`, a conferir |
| Falta | Uma placa de 6 GB ou mais de cada série para medir. Na RTX 3060 Laptop os núcleos de IA deram 16% na escrita e 22% na leitura; na 20 espera-se menos |
