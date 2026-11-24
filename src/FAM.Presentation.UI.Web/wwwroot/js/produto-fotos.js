const formulario = document.querySelector("[data-fotos-form]");
const arquivos = formulario.elements.namedItem("Arquivos");
const ordem = formulario.elements.namedItem("OrdemFotos");
const lista = formulario.querySelector("[data-fotos-lista]");
const statusFotos = formulario.querySelector("[data-fotos-status]");
const reenvioFotos = formulario.querySelector("[data-foto-reenvio]");
const fotos = Array.from(lista.children, item => ({ id: item.dataset.fotoId, url: item.querySelector("img").src }));

function botao(rotulo, nomeAcao, titulo, acao) {
    const elemento = document.createElement("button");
    elemento.type = "button";
    elemento.className = "photo-editor-button";
    elemento.textContent = rotulo;
    elemento.dataset.fotoAcao = nomeAcao;
    elemento.setAttribute("aria-describedby", titulo.id);
    elemento.addEventListener("click", acao);
    return elemento;
}

function atualizar(mensagem) {
    const arquivosAtuais = new DataTransfer();
    ordem.value = fotos.map(foto => {
        if (!foto.arquivo) return foto.id;
        const indice = arquivosAtuais.items.length;
        arquivosAtuais.items.add(foto.arquivo);
        return `nova-${indice}`;
    }).join(",");
    arquivos.files = arquivosAtuais.files;
    if (reenvioFotos) reenvioFotos.hidden = arquivosAtuais.files.length > 0;
    lista.replaceChildren();

    fotos.forEach((foto, indice) => {
        const item = document.createElement("li");
        const imagem = document.createElement("img");
        imagem.src = foto.url;
        imagem.alt = "";
        const titulo = document.createElement("strong");
        titulo.id = `foto-peca-${indice}`;
        titulo.tabIndex = -1;
        titulo.textContent = indice === 0 ? "Capa" : `Foto ${indice + 1}`;
        const controles = document.createElement("div");
        controles.className = "photo-editor-actions";
        if (indice > 0) {
            controles.append(botao("Usar como capa", "capa", titulo, () => {
                const [selecionada] = fotos.splice(indice, 1);
                fotos.unshift(selecionada);
                atualizar("Foto definida como capa.");
                lista.firstElementChild.querySelector("strong").focus();
            }));
        }
        if (fotos.length > 1) {
            const reordenar = document.createElement("div");
            reordenar.className = "photo-editor-order";
            reordenar.setAttribute("role", "group");
            reordenar.setAttribute("aria-label", "Ordem da foto");
            if (indice > 0) {
                reordenar.append(botao("Antes", "antes", titulo, () => mover(indice, -1, "antes", "depois")));
            }
            if (indice < fotos.length - 1) {
                reordenar.append(botao("Depois", "depois", titulo, () => mover(indice, 1, "depois", "antes")));
            }
            controles.append(reordenar);
        }
        const remover = botao("Remover foto", "remover", titulo, () => {
            if (foto.arquivo) URL.revokeObjectURL(foto.url);
            fotos.splice(indice, 1);
            atualizar("Foto removida.");
            const vizinho = lista.children[Math.min(indice, fotos.length - 1)];
            if (vizinho) vizinho.querySelector('[data-foto-acao="remover"]').focus();
            else arquivos.focus();
        });
        controles.append(remover);
        item.append(imagem, titulo, controles);
        lista.append(item);
    });
    statusFotos.textContent = [mensagem, `${fotos.length} de 5 fotos.`].filter(Boolean).join(" ");
    ordem.dispatchEvent(new Event("change", { bubbles: true }));
}

function mover(indice, delta, acao, alternativa) {
    const destino = indice + delta;
    [fotos[indice], fotos[destino]] = [fotos[destino], fotos[indice]];
    atualizar("Ordem das fotos atualizada.");
    const item = lista.children[destino];
    const botao = item.querySelector(`[data-foto-acao="${acao}"]`);
    (botao || item.querySelector(`[data-foto-acao="${alternativa}"]`)).focus();
}

arquivos.addEventListener("change", () => {
    const selecao = Array.from(arquivos.files);
    if (fotos.length + selecao.length > 5) {
        atualizar("Selecione no máximo cinco fotos.");
        return;
    }
    if (selecao.some(arquivo => !["image/jpeg", "image/png"].includes(arquivo.type) ||
        arquivo.size === 0 || arquivo.size > 5 * 1024 * 1024)) {
        atualizar("Use arquivos JPG ou PNG de até 5 MB.");
        return;
    }
    fotos.push(...selecao.map(arquivo => ({ arquivo, url: URL.createObjectURL(arquivo) })));
    atualizar();
});

formulario.addEventListener("submit", evento => {
    if (fotos.length > 0) return;

    evento.preventDefault();
    statusFotos.textContent = "Adicione pelo menos uma foto da peça.";
    arquivos.focus();
});

atualizar();
