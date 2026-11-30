for (const editor of document.querySelectorAll("[data-edicao-form]")) {
    const resumo = editor.querySelector("[data-edicao-erros]");
    const confirmacaoEmail = editor.querySelector("[data-confirmar-email]");
    const senhas = Array.from(editor.querySelectorAll('input[type="password"]'));
    const nomesSenhas = new Set(senhas.map(campo => campo.name));

    function atualizarConfirmacaoEmail() {
        if (!confirmacaoEmail) return;

        const senha = editor.elements.namedItem("SenhaAtual");
        const emailMudou = editor.elements.namedItem("Email").value.trim() !== editor.dataset.emailSalvo;
        const exibir = emailMudou || confirmacaoEmail.querySelector(".field-validation-error") !== null;
        confirmacaoEmail.hidden = !exibir;
        senha.disabled = !exibir;
        senha.required = emailMudou;
        if (!exibir) senha.value = "";
    }

    function estado() {
        return JSON.stringify(Array.from(new FormData(editor))
            .filter(([nome, valor]) => !nomesSenhas.has(nome) && (typeof valor === "string" || valor.name))
            .map(([nome, valor]) => [nome, typeof valor === "string" ? valor : [valor.name, valor.size, valor.lastModified]]));
    }

    atualizarConfirmacaoEmail();
    const estadoInicial = estado();
    let saindo = false;

    function temAlteracoes() {
        return editor.dataset.edicaoPendente === "true" || estado() !== estadoInicial ||
            senhas.some(campo => !campo.disabled && campo.value !== "");
    }

    function avisarSaida(evento) {
        if (saindo || !temAlteracoes()) return;

        evento.preventDefault();
        evento.returnValue = true;
    }

    function atualizarAviso() {
        atualizarConfirmacaoEmail();
        if (temAlteracoes() && !saindo) window.addEventListener("beforeunload", avisarSaida);
        else window.removeEventListener("beforeunload", avisarSaida);
    }

    editor.addEventListener("input", atualizarAviso);
    editor.addEventListener("change", atualizarAviso);
    editor.addEventListener("submit", evento => {
        if (evento.defaultPrevented) return;
        saindo = true;
        window.removeEventListener("beforeunload", avisarSaida);
    });

    editor.querySelector("[data-edicao-cancelar]")?.addEventListener("click", evento => {
        if (evento.ctrlKey || evento.metaKey || evento.shiftKey || evento.altKey) return;
        if (temAlteracoes() && !window.confirm("Descartar as alterações que ainda não foram salvas?")) {
            evento.preventDefault();
            return;
        }
        saindo = true;
        window.removeEventListener("beforeunload", avisarSaida);
    });

    window.addEventListener("pageshow", () => {
        saindo = false;
        atualizarAviso();
    });

    for (const link of editor.querySelectorAll("[data-edicao-erro]")) {
        const campo = document.getElementById(link.hash.slice(1));
        if (!campo || !editor.contains(campo) || campo.type === "hidden") continue;

        const erro = editor.querySelector(`[data-valmsg-for="${CSS.escape(link.dataset.edicaoErro)}"]`);
        campo.setAttribute("aria-invalid", "true");
        if (erro) {
            erro.id ||= `${campo.id}-erro`;
            const descricao = campo.getAttribute("aria-describedby");
            campo.setAttribute("aria-describedby", descricao ? `${descricao} ${erro.id}` : erro.id);
        }

        link.addEventListener("click", evento => {
            evento.preventDefault();
            campo.focus({ preventScroll: true });
            campo.scrollIntoView({ block: "center" });
        });
    }

    resumo?.focus();
}
