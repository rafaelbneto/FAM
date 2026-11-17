const campoFoto = document.getElementById("fotoPerfil");
const previa = document.querySelector("[data-perfil-previa]");
const remover = document.getElementById("removerFoto");
let urlLocal;

function atualizarPrevia() {
    if (urlLocal) URL.revokeObjectURL(urlLocal);
    const arquivo = campoFoto.files[0];
    urlLocal = arquivo ? URL.createObjectURL(arquivo) : null;
    const origem = urlLocal || (!remover?.checked ? previa.dataset.perfilPrevia : "");
    previa.hidden = !origem;
    if (origem) previa.src = origem;
    else previa.removeAttribute("src");
}

campoFoto.addEventListener("change", () => {
    if (campoFoto.files.length && remover) remover.checked = false;
    atualizarPrevia();
});
remover?.addEventListener("change", () => {
    if (remover.checked) campoFoto.value = "";
    atualizarPrevia();
});
