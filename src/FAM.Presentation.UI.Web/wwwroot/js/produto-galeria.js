const foto = document.getElementById("produto-foto");
const miniaturas = document.querySelectorAll("[data-galeria-url]");
const nomeProduto = foto.alt;

miniaturas.forEach((miniatura, indice) => {
    miniatura.addEventListener("click", () => {
        foto.src = miniatura.dataset.galeriaUrl;
        foto.alt = `${nomeProduto} — foto ${indice + 1}`;
        miniaturas.forEach(item => item.setAttribute("aria-pressed", String(item === miniatura)));
    });
});
