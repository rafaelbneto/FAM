const campoCep = document.querySelector("[data-cep-url]");
const statusCep = document.getElementById("cep-status");
const camposEndereco = {
    logradouro: campoCep.form.elements.namedItem("Logradouro"),
    bairro: campoCep.form.elements.namedItem("Bairro"),
    cidade: campoCep.form.elements.namedItem("Cidade"),
    uf: campoCep.form.elements.namedItem("Uf")
};
const campos = Object.entries(camposEndereco);
const ufs = new Set(Array.from(camposEndereco.uf.options, opcao => opcao.value));
let buscaAtual;
let agendamento;
let ultimoCep = normalizarCep();

function normalizarCep() {
    const cep = campoCep.value.trim();
    return /^[0-9]{5}-?[0-9]{3}$/.test(cep) ? cep.replace("-", "") : "";
}

campoCep.addEventListener("input", () => {
    const cep = normalizarCep();
    if (cep === ultimoCep) return;

    ultimoCep = cep;
    clearTimeout(agendamento);
    buscaAtual?.abort();
    statusCep.textContent = "";

    if (cep) {
        const antesDaBusca = campos.map(([, campo]) => campo.value);
        agendamento = setTimeout(() => consultarCep(cep, antesDaBusca), 250);
    }
});

async function consultarCep(cep, antesDaBusca) {
    const busca = new AbortController();
    buscaAtual = busca;
    statusCep.textContent = "Buscando endereço…";
    const url = new URL(campoCep.dataset.cepUrl, document.baseURI);
    url.searchParams.set("cep", cep);

    try {
        const resposta = await fetch(url, { signal: busca.signal });
        if (busca.signal.aborted || cep !== normalizarCep()) return;

        if (resposta.status === 404) {
            statusCep.textContent = "CEP não encontrado. Confira o CEP ou preencha o endereço manualmente.";
            return;
        }
        if (!resposta.ok || resposta.redirected) throw new Error();

        const endereco = await resposta.json();
        if (busca.signal.aborted || cep !== normalizarCep()) return;

        campos.forEach(([chave, campo], indice) => {
            const valor = endereco[chave];
            if (campo.value === antesDaBusca[indice] && valor && (chave !== "uf" || ufs.has(valor))) {
                campo.value = valor;
            }
        });
        campoCep.dispatchEvent(new Event("change", { bubbles: true }));
        statusCep.textContent = "Confira os dados do endereço e complete os campos restantes.";
    } catch {
        if (busca.signal.aborted || cep !== normalizarCep()) return;
        ultimoCep = "";
        statusCep.textContent = "Não foi possível consultar o CEP. Você pode preencher o endereço manualmente.";
    }
}
