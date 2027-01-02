// O que a pessoa faz durante e depois do trabalho do modelo: orientar, pôr pedidos na fila, corrigir o plano, comentar as mudanças e as telas, e editar os arquivos

// ---------- orientar e fila ----------

const podeOrientar = c => !!L.resposta && !L.resposta.compactando && L.resposta.conversa === c && !!(c.pasta || c.internet);      // só o trabalho com ferramentas tem um próximo passo

// Com uma resposta em andamento: entra no próximo passo dela ou espera a vez
function esperar(c, texto, anexos, direto, depois) {
  const pedido = { conversa: c, texto, anexos, direto };
  if (!depois && podeOrientar(c)) (L.resposta.recados = L.resposta.recados || []).push(pedido); else L.pedidos.push(pedido);
  mostrarEspera();
}

// Um pedido que não veio da caixa de escrever: de um comentário, de uma foto ou do editor
function mandarAoModelo(texto, anexos = []) {
  const c = L.atual || novaConversa(texto);
  if (L.resposta) esperar(c, texto, anexos, true); else perguntar(c, texto, anexos, true);
}

function mostrarEspera() {
  const ficha = (p, desenho, lista, i) => `<div class="esperando" data-lista="${lista}" data-i="${i}">${icone(desenho)}<span class="corta" translate="no" title="${esc(p.texto)}">${esc(p.texto || p.anexos[0].name)}</span>`
    + (p.conversa === L.atual ? '' : `<small class="corta" translate="no">${esc(p.conversa.titulo)}</small>`) + botao('tirar', 'nao', 'Tirar') + '</div>';
  const recados = L.resposta && L.resposta.recados || [];
  $('espera').innerHTML = recados.map((p, i) => ficha(p, 'lapis', 'recados', i)).join('') + L.pedidos.map((p, i) => ficha(p, 'relogio', 'pedidos', i)).join('')
    + (L.pedidos.length && !L.resposta ? `<button class="ligado seguir">${icone('tocar')}Seguir a fila</button>` : '');
}
$('espera').addEventListener('click', e => {
  const b = e.target.closest('button');
  if (!b) return;
  if (b.classList.contains('seguir')) return seguirFila();
  const { lista, i } = b.parentElement.dataset;
  const [tirado] = (lista === 'recados' ? L.resposta && L.resposta.recados || [] : L.pedidos).splice(i, 1);
  // A conversa criada só para esperar não fica vazia na lista
  if (tirado && !tirado.conversa.mensagens.length && !L.pedidos.some(p => p.conversa === tirado.conversa)) apagar(tirado.conversa);
  mostrarEspera();
});

function seguirFila() {
  const p = L.pedidos.shift();
  mostrarEspera();
  if (p) perguntar(p.conversa, p.texto, p.anexos, p.direto);
}

// O que a pessoa escreveu desde o último passo, como mensagens para o modelo
function recadosDaPessoa(m) {
  const andamento = L.resposta;
  if (!andamento || andamento.mensagem !== m || !(andamento.recados || []).length) return [];
  const recados = andamento.recados.splice(0);
  for (const r of recados) m.passos.push({ nome: 'orientar', oque: r.texto || r.anexos[0].name, ok: true, saida: '' });
  m.orientacoes = [...(m.orientacoes || []), ...recados.map(r => r.texto).filter(Boolean)];
  mostrarEspera();
  return recados.map(r => paraOModelo({ role: 'user', content: 'Recado da pessoa no meio do trabalho. Siga-o a partir de agora, sem refazer o que já serve:\n' + r.texto, attachments: r.anexos }));
}
// As etapas seguintes e o revisor começam conversas novas: o que a pessoa disse vai junto com o pedido
const asOrientacoes = m => (m.orientacoes || []).length ? '\n\nDurante o trabalho, a pessoa também disse:\n' + m.orientacoes.map(o => '- ' + o).join('\n') : '';

// ---------- plano ----------

const escreverPlano = m => m.etapas.map((e, i) => `${i + 1}. ${e.texto.replace(/\s*\n\s*/g, ' ')}\n${e.itens.map(n => '- ' + m.itens[n].texto).join('\n')}`).join('\n\n');

// "1. etapa" e, embaixo, os itens dela com "-"; uma linha sem marca continua a de cima
function lerPlano(texto) {
  const itens = [], etapas = [];
  let ultimo = null;
  for (const linha of texto.split('\n').map(l => l.trim()).filter(Boolean)) {
    const item = linha.match(/^[-*•]\s*(.+)/), etapa = linha.match(/^\d+\s*[.)]\s*(.+)/);
    if (etapa) etapas.push(ultimo = { texto: etapa[1], itens: [], feita: false, nota: '' });
    else if (item && etapas.length) {
      let n = itens.findIndex(x => x.texto === item[1]);
      if (n < 0) n = itens.push({ texto: item[1], situacao: 'falta', falta: '' }) - 1;
      if (!etapas.at(-1).itens.includes(n)) etapas.at(-1).itens.push(n);
      ultimo = itens[n];
    } else if (ultimo) ultimo.texto += ' ' + linha;
  }
  return { itens, etapas };
}

// A caixa de texto de um trabalho em andamento: some se ele for parado
async function perguntarNoTrabalho(sinal, aviso, ...caixa) {
  while ($('janelinha').open) await new Promise(r => setTimeout(r, 300));
  sinal.throwIfAborted();
  if (window.invokeCSharpAction) invokeCSharpAction('pronta:' + t(aviso));
  const fechar = () => $('janelinha').close();
  sinal.addEventListener('abort', fechar, { once: true });
  const texto = await pedirTexto(...caixa);
  sinal.removeEventListener('abort', fechar);
  sinal.throwIfAborted();
  return texto;
}

async function mostrarPlano(m, sinal) {
  let texto = escreverPlano(m);
  while (true) {
    texto = await perguntarNoTrabalho(sinal, 'Veja o plano', 'Plano', texto, 18, 'Começar');
    if (texto === null) {
      delete m.etapas;
      delete m.itens;
      throw new Error('O trabalho não começou.');
    }
    const plano = lerPlano(texto);
    if (plano.itens.length) { Object.assign(m, plano, { planoVisto: true }); return; }
    recado('O plano precisa de uma etapa, como "1. Dados", com itens começando por "-".', true);
  }
}

// ---------- regras da pasta, Git e menu ----------

async function mudarRegras() {
  const pasta = pastaAtual().caminho, pedir = (nome, dados) => mandar('/api/projeto/' + nome, { pasta, pedido: 'editor', ...dados });
  const { arquivos: [caminho] } = await pedir('regras');
  const atual = await pedir('texto', { caminho }), antigo = atual.ok ? atual.texto : '';
  const texto = await pedirTexto('Regras desta pasta (' + caminho + ')', antigo, 12);
  if (texto === null || texto === antigo.trim()) return;
  const r = await pedir('gravar', { caminho, antigo, texto: texto + '\n' });
  recado(r.ok ? '' : r.texto, !r.ok);
}

async function gravarNoGit(c, m, titulo, sinal) {
  if (!c.pasta.git) return;
  const texto = titulo.replace(/\s+/g, ' ').trim().slice(0, 72) || 'Mudanças do DevJR';
  const r = await mandar('/api/projeto/git_gravar', { pasta: c.pasta.caminho, pedido: m.pedido, texto }, sinal);
  if (r.ok && r.texto === 'nada') return;
  m.passos.push({ nome: 'git', oque: texto, ok: r.ok, saida: r.ok ? '' : r.texto });
}

async function ligarGit() {
  const pasta = pastaAtual();
  if (!pasta.git) {
    const r = await mandar('/api/projeto/git_iniciar', { pasta: pasta.caminho, pedido: 'editor' });
    if (!r.ok) return recado(r.texto, true);
  }
  await mudarConferencia({ git: !pasta.git });
}

$('btnMais').onclick = () => {
  const pasta = pastaAtual(), parado = fazer => () => L.resposta ? recado('Espere a resposta terminar.') : fazer().catch(e => recado(e.message, true));
  menu($('btnMais'), [
    { nome: 'Mudar o comando', desenho: 'lapis', fazer: parado(mudarComando) },
    { nome: 'Regras da pasta', desenho: 'folha', fazer: () => mudarRegras().catch(e => recado(e.message, true)) },
    { nome: 'Ver o plano antes', desenho: pasta.verPlano ? 'sim' : '', fazer: parado(() => mudarConferencia({ verPlano: !pasta.verPlano })) },
    { nome: 'Gravar no Git', desenho: pasta.git ? 'sim' : '', fazer: parado(ligarGit) },
    { nome: 'Enviar ao GitHub', desenho: 'enviar', fazer: parado(enviarAoGitHub) }]);
};

// ---------- GitHub ----------

async function baixarDoGitHub() {
  const endereco = await pedirTexto('Endereço no GitHub', '', 1, 'Baixar');
  if (!endereco) return;
  recado('Baixando do GitHub…');
  const r = await mandar('/api/github/baixar', { conteudo: endereco });
  recado(r.motivo, !r.ok);
  if (r.pasta) usarPasta(r.pasta);
}

// Mostra tudo o que vai sair; só envia com o sim da pessoa, e só o que ela viu
async function enviarAoGitHub() {
  const pasta = pastaAtual().caminho, conversa = L.atual;
  recado('Vendo o que falta no GitHub…');
  let r = await mandar('/api/github/ver', { pasta });
  if (r.semGitHub) {
    recado('');
    const projeto = await pedirTexto('Endereço no GitHub', '', 1, 'Continuar');
    if (!projeto) return;
    r = await mandar('/api/github/ver', { pasta, projeto });
  }
  recado(r.motivo, !r.ok);
  if (!r.ok) return;
  const d = $('envio'), vazio = !r.base, titulo = conversa ? conversa.titulo : r.gravacoes[0];
  $('envioProjeto').textContent = r.projeto;
  $('envioPublico').hidden = !r.publico;
  $('envioRamo').value = r.ramo || 'devjr/' + (simples(titulo).replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 40).replace(/-+$/, '') || 'trabalho');
  $('envioRamo').disabled = vazio;
  $('envioPedido').hidden = vazio;
  $('envioLista').textContent = `${t('Gravações')}: ${r.gravacoes.length}\n${r.gravacoes.map(g => '  ' + g).join('\n')}\n\n${t('Arquivos')}: ${r.arquivos.length}\n${r.arquivos.map(a => '  ' + a).join('\n')}`;
  $('envioAviso').textContent = $('envioAviso').title = r.segredos.length ? `Pode ter senha ou chave: ${r.segredos.join(', ')}` : r.foraDoGit ? `${r.foraDoGit} fora do Git, não vão` : '';
  d.returnValue = '';
  d.onclose = async () => {
    if (d.returnValue !== 'sim') return;
    const ramo = $('envioRamo').value.trim();
    recado('Enviando ao GitHub…');
    try {
      const e = await mandar('/api/github/enviar', { pasta, projeto: r.projeto, ramo, topo: r.topo });
      recado(e.ok ? 'Enviado ao GitHub.' : e.texto, !e.ok);
      if (!e.ok || vazio || !$('envioPedido').querySelector('input').checked) return;
      const corpo = r.gravacoes.slice(0, 40).map(g => '- ' + g).join('\n').slice(0, 1500);
      window.open(`https://github.com/${r.projeto}/compare/${encodeURI(r.base)}...${encodeURI(ramo)}?expand=1&title=${encodeURIComponent(titulo.slice(0, 100))}&body=${encodeURIComponent(corpo)}`, '_blank', 'noopener');
    } catch (x) { recado(x.message, true); }
  };
  d.showModal();
}

// ---------- relatório e fotos ----------

const TEMPO = ms => ms < 60000 ? Math.max(1, Math.round(ms / 1000)) + ' s' : ms < 3600000 ? Math.round(ms / 60000) + ' min' : `${Math.floor(ms / 3600000)} h ${Math.round(ms % 3600000 / 60000)} min`;

// Só o que foi medido: itens revisados, tempo, arquivos e a última conferência, o último teste e o último uso das telas
function relatorio(m, agora) {
  const fotos = (m.fotos || []).map((f, i) => `<button class="foto-da-tela" data-i="${i}" title="Apontar um defeito" aria-label="Apontar um defeito na tela ${i + 1}"><img src="${esc(f.url)}" alt=""></button>`).join('');
  const mostra = fotos ? `<div class="fotos">${fotos}</div>` : '';
  if (agora || !m.tempo) return mostra;
  const passos = m.passos || [], itens = m.semRevisao ? [] : m.itens || [], mudados = arquivosMudados(m).length;
  const ultimo = (nome, passou, falhou) => { const p = passos.findLast(x => x.nome === nome); return p && (p.ok ? passou : (p.saida || '').startsWith('INCONCLUSIVO') ? 'script não provado' : falhou); };
  const texto = [itens.length && `${itens.filter(x => x.situacao === 'pronto').length} de ${itens.length} itens`, mudados && `${mudados} ${mudados === 1 ? 'arquivo' : 'arquivos'}`,
    ultimo('conferir', 'conferência passou', 'conferência falhou'), ultimo('testar', 'teste passou', 'teste falhou'), ultimo('rodar', 'programa rodou certo', 'programa rodou errado'), ultimo('usar_telas', 'telas passaram', 'telas falharam'), TEMPO(m.tempo)].filter(Boolean).join(' · ');
  const lista = itens.map(x => `<div class="passo${x.situacao === 'pronto' ? '' : ' falhou'}">${icone(x.situacao === 'pronto' ? 'sim' : 'nao')}<span><span translate="no">${esc(x.texto)}</span>${x.situacao === 'pronto' ? '' : `<span>: ${esc(x.falta || 'não conferido')}</span>`}</span></div>`).join('');
  return (lista ? `<details class="relatorio"><summary>${esc(texto)}</summary>${lista}</details>` : `<div class="relatorio">${esc(texto)}</div>`) + mostra;
}

// A pessoa clica no defeito: o modelo recebe a foto marcada e o nome do controle que está ali
function apontar(foto) {
  const d = $('apontar'), imagem = d.querySelector('img'), marca = d.querySelector('.marca-da-foto'), campo = d.querySelector('textarea'), onde = d.querySelector('small');
  let ponto = null;
  imagem.src = foto.url;
  marca.hidden = true;
  campo.value = '';
  onde.textContent = 'Clique no defeito';
  imagem.onclick = e => {
    const r = imagem.getBoundingClientRect(), x = e.clientX - r.left, y = e.clientY - r.top, escala = imagem.naturalWidth / r.width;
    const achado = foto.controles.filter(c => x * escala >= c.x && y * escala >= c.y && x * escala <= c.x + c.largura && y * escala <= c.y + c.altura).sort((a, b) => a.largura * a.altura - b.largura * b.altura)[0];
    ponto = { x: Math.round(x * escala), y: Math.round(y * escala), nome: achado ? achado.nome : '' };
    Object.assign(marca.style, { left: imagem.offsetLeft + x + 'px', top: imagem.offsetTop + y + 'px' });
    marca.hidden = false;
    onde.textContent = ponto.nome;
    campo.focus();
  };
  d.returnValue = '';
  d.onclose = async () => {
    const texto = campo.value.trim();
    if (d.returnValue !== 'sim' || !texto) return;
    const tela = foto.controles[0] ? foto.controles[0].nome : 'tela', lugar = !ponto ? '' : ponto.nome && ponto.nome !== tela ? `, ${ponto.nome}` : `, no ponto ${ponto.x}, ${ponto.y} de ${imagem.naturalWidth} x ${imagem.naturalHeight}`;
    mandarAoModelo(`Na ${tela}${lugar}: ${texto}`, L.fotos ? [await fotoMarcada(imagem, ponto)] : []);
  };
  d.showModal();
}

async function fotoMarcada(imagem, ponto) {
  const tela = document.createElement('canvas'), desenho = tela.getContext('2d');
  tela.width = imagem.naturalWidth;
  tela.height = imagem.naturalHeight;
  desenho.drawImage(imagem, 0, 0);
  if (ponto) {
    desenho.strokeStyle = '#e0301e';
    desenho.lineWidth = 4;
    desenho.beginPath();
    desenho.arc(ponto.x, ponto.y, 22, 0, 2 * Math.PI);
    desenho.stroke();
  }
  return lerFoto(new File([await new Promise(r => tela.toBlob(r, 'image/jpeg', .9))], 'tela.jpg', { type: 'image/jpeg' }));
}

// ---------- comentar uma linha das mudanças ----------

async function comentarLinha(linha) {
  if (String(getSelection())) return;      // estava só selecionando o texto
  const arquivo = linha.closest('.mudanca').dataset.arquivo, n = linha.dataset.n, saiu = linha.classList.contains('saiu');
  const texto = await pedirTexto(`${arquivo}, linha ${n}`, '', 3, 'Enviar');
  if (texto) mandarAoModelo(`Em ${arquivo}, linha ${n}${saiu ? ' de antes da mudança (ela saiu)' : ''}:\n\`\`\`\n${linha.textContent.slice(2)}\n\`\`\`\n${texto}\n\nMude só isso.`);
}

// ---------- editor ----------

const E = { pasta: '', arquivo: '', original: '', arquivos: [] };
const LETRAS_COM_CORES = 60000;
const noEditor = (nome, dados) => mandar('/api/projeto/' + nome, { pasta: E.pasta, pedido: 'editor', caminho: E.arquivo, ...dados });
const mexido = () => !!E.arquivo && $('edicao').value !== E.original;

function pintar() {
  const texto = $('edicao').value;
  $('cores').innerHTML = (texto.length > LETRAS_COM_CORES ? esc(texto) : colorir(texto, E.arquivo.split('.').pop())) + '\n';      // a última linha vazia também ocupa lugar
  $('numeros').textContent = texto.split('\n').map((_, i) => i + 1).join('\n');
  $('btnSalvar').disabled = !mexido();
  $('nomeDoArquivo').textContent = (mexido() ? '• ' : '') + (E.arquivo || 'Arquivos');
}

// Antes de trocar ou fechar o que está mexido, a pessoa decide
function semPerder(dono, fazer) {
  if (!mexido()) return fazer();
  menu(dono, [{ nome: 'Salvar', desenho: 'salvar', fazer: async () => { if (await salvarArquivo()) fazer(); } }, { nome: 'Descartar', desenho: 'lixo', perigo: true, fazer }]);
}

async function abrirEditor() {
  const { caminho } = pastaAtual();
  if (E.pasta !== caminho && mexido()) { $('editor').hidden = false; return recado('Salve ou feche o arquivo de antes.', true); }
  if (E.pasta !== caminho) { Object.assign(E, { pasta: caminho, arquivo: '', original: '' }); $('edicao').value = ''; }
  $('previa').hidden = true;
  $('editor').hidden = false;
  pintar();
  if (!E.arquivo) await escolherArquivo();
}

async function escolherArquivo() {
  const r = await noEditor('arquivos');
  if (!r.ok) return recado(r.texto, true);
  E.arquivos = r.arquivos;
  $('escolher').hidden = false;
  $('procurar').value = '';
  listarArquivos();
  $('procurar').focus();
}
function listarArquivos() {
  const busca = simples($('procurar').value.trim());
  $('arquivos').innerHTML = E.arquivos.filter(a => simples(a).includes(busca)).slice(0, 300).map(a => `<button class="corta" translate="no" title="${esc(a)}">${esc(a)}</button>`).join('') || '<span>Nada encontrado</span>';
}

async function abrirArquivo(caminho) {
  const r = await noEditor('texto', { caminho });
  if (!r.ok) return recado(`${caminho}: ${r.texto}`, true);
  Object.assign(E, { arquivo: caminho, original: r.texto });
  $('edicao').value = r.texto;
  $('escolher').hidden = true;
  $('codigo').scrollTop = $('codigo').scrollLeft = 0;
  pintar();
}

// O modelo mudou o arquivo aberto: sem mudança da pessoa nele, mostra o novo
async function recarregarArquivo() {
  if ($('editor').hidden || !E.arquivo || mexido()) return;
  const arquivo = E.arquivo, r = await noEditor('texto');
  if (!r.ok || r.texto === E.original || mexido() || arquivo !== E.arquivo) return;
  E.original = $('edicao').value = r.texto;
  pintar();
}

async function salvarArquivo() {
  if (!mexido()) return true;
  const texto = $('edicao').value, r = await noEditor('gravar', { antigo: E.original, texto });
  recado(r.ok ? '' : r.texto, !r.ok);
  if (!r.ok) return false;
  E.original = texto;
  pintar();
  avisarDaMudanca(E.pasta, E.arquivo);
  return true;
}

// O modelo leu o arquivo antes: no trabalho em andamento ele fica sabendo agora; senão, no próximo pedido
function avisarDaMudanca(pasta, arquivo) {
  const c = L.resposta && L.resposta.conversa;
  if (!c || !c.pasta || c.pasta.caminho !== pasta) { (L.mexidos[pasta] = L.mexidos[pasta] || new Set()).add(arquivo); return; }
  const texto = `Mudei ${arquivo} à mão. Leia de novo antes de mexer nele e mantenha o que escrevi.`;
  if (!(L.resposta.recados || []).some(r => r.texto === texto)) esperar(c, texto, [], true);
}

async function mudarTrecho() {
  const campo = $('edicao'), { selectionStart: de, selectionEnd: ate } = campo;
  if (de === ate) return recado('Selecione o trecho antes.', true);
  if (!pastaAtual() || pastaAtual().caminho !== E.pasta) return recado('O arquivo é de outra pasta.', true);
  const linha = n => campo.value.slice(0, n).split('\n').length, trecho = campo.value.slice(de, ate), lugar = `${E.arquivo}, linhas ${linha(de)} a ${linha(ate - 1)}`;
  const texto = await pedirTexto(lugar, '', 3, 'Enviar');
  if (texto && await salvarArquivo()) mandarAoModelo(`Em ${lugar}:\n\`\`\`\n${trecho}\n\`\`\`\n${texto}\n\nMude só este trecho.`);
}

$('btnArquivos').onclick = () => abrirEditor().catch(e => recado(e.message, true));
$('nomeDoArquivo').onclick = () => semPerder($('nomeDoArquivo'), escolherArquivo);
$('procurar').oninput = listarArquivos;
$('procurar').onkeydown = e => { if (e.key === 'Enter' && $('arquivos').querySelector('button')) $('arquivos').querySelector('button').click(); };
$('arquivos').onclick = e => { const b = e.target.closest('button'); if (b) abrirArquivo(b.title); };
$('btnSalvar').onclick = salvarArquivo;
$('btnTrecho').onclick = mudarTrecho;
$('btnFora').onclick = async () => {
  if (!E.arquivo || !await salvarArquivo()) return;
  const r = await noEditor('abrir_fora', { linha: $('edicao').value.slice(0, $('edicao').selectionStart).split('\n').length });
  recado(r.texto, !r.ok);
};
$('btnFecharEditor').onclick = () => semPerder($('btnFecharEditor'), () => { E.arquivo = E.original = $('edicao').value = ''; $('editor').hidden = true; });
$('edicao').oninput = pintar;
$('edicao').onfocus = recarregarArquivo;
$('editor').onkeydown = e => {
  if (e.ctrlKey && e.key.toLowerCase() === 's') { e.preventDefault(); salvarArquivo(); }
  else if (e.key === 'Escape') e.stopPropagation();      // no editor, Esc não para o trabalho
  else if (e.key === 'Tab' && !e.shiftKey && e.target === $('edicao')) { e.preventDefault(); document.execCommand('insertText', false, '    '); }
};
