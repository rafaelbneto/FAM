const campoFoto = document.getElementById("FotoPerfil");
const previa = document.querySelector("[data-perfil-previa]");
const remover = document.getElementById("RemoverFoto");
const statusFoto = document.querySelector("[data-perfil-foto-status]");
const reenvioFoto = document.querySelector("[data-foto-reenvio]");
let urlLocal;

function atualizarPrevia() {
    if (urlLocal) URL.revokeObjectURL(urlLocal);
    const arquivo = campoFoto.files[0];
    if (reenvioFoto) reenvioFoto.hidden = Boolean(arquivo);
    urlLocal = arquivo ? URL.createObjectURL(arquivo) : null;
    const origem = urlLocal || (!remover?.checked ? previa.dataset.perfilPrevia : "");
    previa.hidden = !origem;
    if (origem) previa.src = origem;
    else previa.removeAttribute("src");
}

campoFoto.addEventListener("change", () => {
    statusFoto.textContent = "";
    const arquivo = campoFoto.files[0];
    if (arquivo && (!["image/jpeg", "image/png"].includes(arquivo.type) ||
        arquivo.size === 0 || arquivo.size > 5 * 1024 * 1024)) {
        campoFoto.value = "";
        statusFoto.textContent = "Selecione uma foto JPG ou PNG de até 5 MB.";
        atualizarPrevia();
        return;
    }

    if (campoFoto.files.length && remover) remover.checked = false;
    atualizarPrevia();
});
remover?.addEventListener("change", () => {
    if (remover.checked) campoFoto.value = "";
    statusFoto.textContent = "";
    atualizarPrevia();
});
