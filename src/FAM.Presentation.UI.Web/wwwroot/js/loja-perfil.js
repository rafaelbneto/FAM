document.querySelectorAll("[data-share-link]").forEach(botao => {
    const caixa = botao.nextElementSibling;
    const status = caixa.querySelector("[data-share-status]");
    const manual = caixa.querySelector("[data-share-manual]");
    const campo = caixa.querySelector("[data-share-value]");

    botao.hidden = false;
    botao.addEventListener("click", async () => {
        const url = new URL(botao.dataset.shareLink, window.location.origin).href;
        try {
            await navigator.clipboard.writeText(url);
            manual.hidden = true;
            status.textContent = "Link copiado.";
        } catch {
            status.textContent = "Selecione e copie o link abaixo.";
            manual.hidden = false;
            campo.value = url;
            campo.focus();
            campo.select();
        }
    });
});
