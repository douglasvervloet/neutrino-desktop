// Posto pelo Neutrino na página aberta no navegador escondido: mede o que se vê e acha botões e campos como uma pessoa acharia
(() => {
  const FOLGA = 3;
  const limpo = t => (t || '').replace(/\s+/g, ' ').trim();
  const igual = t => limpo(t).normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase().replace(/[:*\s]+$/, '');
  const visivel = e => e.getClientRects().length > 0 && getComputedStyle(e).visibility !== 'hidden' && +getComputedStyle(e).opacity > 0.05;
  const nomeDe = e => limpo(e.innerText || e.value || e.getAttribute('aria-label') || e.title || e.alt);
  const BOTOES = 'button, a[href], input[type=submit], input[type=button], input[type=reset], summary, [role=button], [role=tab], [role=menuitem], [onclick], label';
  const CAMPOS = 'input:not([type=hidden]):not([type=submit]):not([type=button]):not([type=reset]), textarea, select, [contenteditable=true]';
  // Com um diálogo aberto, a pessoa só alcança o que está nele
  const onde = () => [...document.querySelectorAll('dialog[open]')].at(-1) || document.body;
  const todos = s => [...onde().querySelectorAll(s)].filter(visivel);

  const rotuloDe = e => {
    if (e.labels && e.labels.length) return limpo([...e.labels[0].childNodes].filter(n => !n.contains(e)).map(n => n.textContent).join(' ')) || limpo(e.labels[0].innerText);
    const por = e.getAttribute('aria-labelledby');
    if (por) return limpo(por.split(/\s+/).map(i => (document.getElementById(i) || {}).textContent).join(' '));
    if (e.getAttribute('aria-label')) return limpo(e.getAttribute('aria-label'));
    const antes = e.previousElementSibling || e.closest('td') && e.closest('td').previousElementSibling;
    if (antes && !antes.matches(CAMPOS + ', button') && limpo(antes.innerText) && limpo(antes.innerText).length < 40) return limpo(antes.innerText);
    return limpo(e.placeholder || e.name || e.id);
  };
  // Nada diz à pessoa o que escrever nele: nem rótulo, nem texto ao lado, nem exemplo
  const semRotulo = e => {
    const nome = e.name || e.id, antes = e.previousElementSibling, depois = e.nextElementSibling, dono = e.parentElement;
    const perto = [antes, depois, dono && dono.previousElementSibling, e.closest('td') && e.closest('td').previousElementSibling].some(x => x && !x.matches(CAMPOS + ', button') && !x.querySelector(CAMPOS) && limpo(x.innerText));
    const solto = dono && [...dono.childNodes].some(n => n.nodeType === 3 && limpo(n.data));
    return !perto && !solto && !e.placeholder && !e.title && !e.closest('th, td, [role=grid]') && (!rotuloDe(e) || rotuloDe(e) === limpo(nome));
  };
  const descrever = e => {
    const tipo = { A: 'link', SELECT: 'lista', TEXTAREA: 'campo', INPUT: /submit|button|reset/.test(e.type) ? 'botão' : 'campo', BUTTON: 'botão', IMG: 'imagem' }[e.tagName] || `<${e.tagName.toLowerCase()}>`;
    const nome = (e.matches(CAMPOS) ? rotuloDe(e) : nomeDe(e)).slice(0, 50);
    return nome ? `${tipo} "${nome}"` : tipo + (e.className && typeof e.className === 'string' ? ` .${e.className.trim().split(/\s+/)[0]}` : '');
  };
  // O que está por cima do meio do elemento, se não for ele mesmo
  const porCima = e => {
    const r = e.getBoundingClientRect(), x = r.left + r.width / 2, y = r.top + r.height / 2;
    if (x < 0 || y < 0 || x >= innerWidth || y >= innerHeight) return null;
    const topo = document.elementFromPoint(x, y);
    return !topo || topo === e || e.contains(topo) || topo.contains(e) || topo.closest('label') && topo.closest('label').control === e ? null : topo;
  };
  const resumir = l => [...new Set(l)].slice(0, 5).join(', ') + (new Set(l).size > 5 ? ` e mais ${new Set(l).size - 5}` : '');

  const medir = () => {
    const achados = [], tela = `Com ${innerWidth} px de largura`;
    if (!limpo(document.body.innerText) && !document.querySelector('canvas, svg, img, video')) return ['A página está em branco.'];
    const largura = document.documentElement.scrollWidth;
    if (largura > innerWidth + FOLGA) {
      const passam = [...document.body.querySelectorAll('*')].filter(e => visivel(e) && e.getBoundingClientRect().right > innerWidth + FOLGA);
      const culpados = passam.filter(e => !passam.some(o => o !== e && e.contains(o))).map(descrever);
      achados.push(`${tela}, a página fica com ${largura} px e a pessoa teria de rolar para o lado. Passam da borda: ${resumir(culpados)}.`);
    }
    if (document.characterSet !== 'UTF-8') achados.push('Os acentos saem trocados: falta <meta charset="utf-8"> no começo do head.');
    const cobertos = [], cortados = [];
    for (const e of todos('button, a[href], input:not([type=hidden]), select, textarea')) {
      if (getComputedStyle(e).pointerEvents === 'none') continue;
      e.scrollIntoView({ block: 'center', inline: 'nearest', behavior: 'instant' });
      const cima = porCima(e);
      if (cima) cobertos.push(`${descrever(e)} (por ${descrever(cima)})`);
    }
    scrollTo({ top: 0, behavior: 'instant' });
    for (const e of todos('button, a, label, h1, h2, h3, th, td, p, span, div')) {
      const s = getComputedStyle(e), some = v => v === 'hidden' || v === 'clip';
      if (![...e.childNodes].some(n => n.nodeType === 3 && limpo(n.data)) || s.textOverflow === 'ellipsis' || s.webkitLineClamp !== 'none') continue;
      // Menos de 3 px é o jeito comum de deixar um texto só para leitores de tela
      if (e.clientWidth > 2 && e.clientHeight > 2 && (some(s.overflowX) && e.scrollWidth > e.clientWidth + FOLGA || some(s.overflowY) && e.scrollHeight > e.clientHeight + FOLGA)) cortados.push(descrever(e));
    }
    const mudos = todos(CAMPOS).filter(semRotulo).map(e => descrever(e) + (e.name || e.id ? '' : ` (${e.type || e.tagName.toLowerCase()})`));
    if (mudos.length) achados.push(`Campo sem rótulo: a pessoa não sabe o que preencher. Ponha um label em: ${resumir(mudos)}.`);
    if (cobertos.length) achados.push(`${tela}, existe, mas ninguém alcança, porque outra parte está por cima: ${resumir(cobertos)}.`);
    if (cortados.length) achados.push(`${tela}, texto cortado: ${resumir(cortados)}.`);
    const quebradas = [...document.images].filter(i => i.complete && !i.naturalWidth && i.getAttribute('src')).map(i => i.getAttribute('src').slice(0, 80));
    if (quebradas.length) achados.push(`Imagem que não carrega: ${resumir(quebradas)}.`);
    return achados;
  };

  const melhor = (lista, texto, nome) => {
    const t = igual(texto);
    return lista.find(e => igual(nome(e)) === t) || lista.find(e => igual(nome(e)).startsWith(t)) || lista.find(e => igual(nome(e)).includes(t));
  };
  // O menor pedaço da página que tem o texto, como uma linha de tabela ou de lista
  const comTexto = texto => todos('*').filter(e => !/^(SCRIPT|STYLE|OPTION|SELECT)$/.test(e.tagName) && igual(e.innerText).includes(igual(texto))).sort((a, b) => a.innerText.length - b.innerText.length)[0];
  const existem = (s, nome) => resumir(todos(s).map(nome).filter(Boolean).map(n => `"${n.slice(0, 40)}"`)) || 'nenhum';
  const mostrar = e => {
    e.scrollIntoView({ block: 'center', inline: 'nearest', behavior: 'instant' });
    const cima = porCima(e), r = e.getBoundingClientRect();
    if (cima) return { erro: `está coberto por ${descrever(cima)}` };
    if (e.disabled) return { erro: 'está desligado' };
    return { x: r.left + r.width / 2, y: r.top + r.height / 2 };
  };

  const clicar = alvo => {
    let e = melhor(todos(BOTOES), alvo, nomeDe);
    // "clicar Eliminar em Ana": o botão que está na linha da Ana
    const partes = /^(.+?) em (.+)$/i.exec(alvo);
    if (!e && partes)
      for (let linha = comTexto(partes[2]); linha && linha !== document.body && !e; linha = linha.parentElement) e = melhor([...linha.querySelectorAll(BOTOES)].filter(visivel), partes[1], nomeDe);
    e = e || comTexto(alvo);
    return e ? mostrar(e) : { erro: `não achei. Botões na tela: ${existem(BOTOES, nomeDe)}` };
  };

  const por = (e, valor) => {
    Object.getOwnPropertyDescriptor(Object.getPrototypeOf(e), 'value').set.call(e, valor);
    e.dispatchEvent(new Event('input', { bubbles: true }));
    e.dispatchEvent(new Event('change', { bubbles: true }));
  };
  const escrever = (alvo, valor) => {
    const e = melhor(todos(CAMPOS), alvo, rotuloDe);
    if (!e) return { erro: `não achei o campo. Campos na tela: ${existem(CAMPOS, rotuloDe)}` };
    if (e.tagName === 'SELECT' || /checkbox|radio/.test(e.type)) return escolher(alvo, valor);
    const lugar = mostrar(e);
    if (lugar.erro) return lugar;
    if (e.readOnly) return { erro: 'o campo não deixa escrever' };
    if (/^(date|time|month|week|datetime-local|color|range)$/.test(e.type)) {
      const dia = /^(\d\d)\/(\d\d)\/(\d{4})$/.exec(valor);
      por(e, dia ? `${dia[3]}-${dia[2]}-${dia[1]}` : valor);
      return e.value || !valor ? { feito: true } : { erro: `o campo não aceita "${valor}"` };
    }
    e.focus();
    if (e.select) e.select(); else getSelection().selectAllChildren(e);
    window.__campo = e;
    return { digitar: valor };
  };
  // O que ficou no campo depois de digitar
  const escrito = valor => {
    const e = window.__campo, ficou = e.value ?? e.innerText;
    e.dispatchEvent(new Event('change', { bubbles: true }));
    return ficou === valor || e.type === 'number' && ficou !== '' && +ficou === +valor.replace(',', '.') ? { feito: true } : { erro: `o campo ficou com "${ficou}"` };
  };

  const escolher = (alvo, valor) => {
    const campo = melhor(todos(CAMPOS), alvo, rotuloDe);
    if (campo && campo.tagName === 'SELECT') {
      const opcao = melhor([...campo.options], valor, o => o.text);
      if (!opcao) return { erro: `não tem a opção. Opções: ${resumir([...campo.options].map(o => `"${o.text}"`))}` };
      const lugar = mostrar(campo);
      if (lugar.erro) return lugar;
      por(campo, opcao.value);
      return { feito: true };
    }
    if (campo && campo.type === 'checkbox') return campo.checked === /^(sim|ligado|marcado|true|x)$/i.test(valor) ? { feito: true } : mostrar(campo);
    const radio = melhor(todos('input[type=radio]'), valor, rotuloDe);
    if (radio) return mostrar(radio);
    const linha = comTexto(valor);
    return linha ? mostrar(linha) : { erro: `não achei "${valor}". Listas na tela: ${existem('select', rotuloDe)}` };
  };

  const mostrado = e => e.tagName === 'SELECT' ? (e.selectedOptions[0] || {}).text || '' : /checkbox|radio/.test(e.type) ? (e.checked ? 'marcado' : 'desmarcado') : e.type === 'password' ? '' : e.value || e.innerText || '';
  // As opções de uma lista fechada não aparecem para a pessoa, mas o innerText as traz
  const semListas = () => {
    const listas = [...document.querySelectorAll('select')], antes = listas.map(l => l.style.display);
    listas.forEach(l => l.style.display = 'none');
    const t = document.body.innerText;
    listas.forEach((l, i) => l.style.display = antes[i]);
    return t;
  };
  const campos = () => [...document.querySelectorAll(CAMPOS)].filter(visivel);
  const tem = t => igual(semListas() + ' ' + campos().map(mostrado).join(' ')).includes(igual(t));
  const resumo = () => {
    const dos = campos().slice(0, 20).map(e => `  ${rotuloDe(e)} = ${mostrado(e)}`), botoes = existem('button, input[type=submit], input[type=button]', nomeDe);
    return `Página "${document.title}" (${location.pathname})\n${semListas().replace(/[ \t]+/g, ' ').replace(/\s*\n\s*/g, '\n').trim().slice(0, 1500)}${dos.length ? '\nCampos:\n' + dos.join('\n') : ''}\nBotões: ${botoes}`;
  };
  // As outras páginas do mesmo site que esta mostra
  const paginas = () => [...new Set([...document.querySelectorAll('a[href]')].filter(a => a.origin === location.origin && !a.search && !a.hasAttribute('download')).map(a => a.origin + a.pathname))].filter(u => u !== location.origin + location.pathname);

  // O que está à vista e onde, para a pessoa apontar na foto
  const controles = () => todos(`${CAMPOS}, button, a[href], input, img, h1, h2, h3, label, th, td, p, li, section, form, table`).map(e => {
    const r = e.getBoundingClientRect();
    return { nome: descrever(e), x: Math.round(r.left), y: Math.round(r.top), largura: Math.round(r.width), altura: Math.round(r.height) };
  }).filter(c => c.y < innerHeight && c.y + c.altura > 0 && c.largura > 0).slice(0, 300);

  return { medir, clicar, escrever, escrito, escolher, tem, resumo, paginas, controles };
})()
