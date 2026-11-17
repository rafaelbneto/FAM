# Instruções para agentes no FAM

O Feito à Mão é um monólito ASP.NET Core MVC para artesãos independentes apresentarem seu trabalho. O [README](README.md) apresenta o produto. O [guia de desenvolvimento](docs/desenvolvimento.md) reúne o estado atual, o setup, os comandos de migration e as convenções de Git.

## Organização do código

- Em `FAM.Presentation.UI.Web`, mantenha controllers, validação de entrada HTTP, view models e views.
- Em `FAM.Application`, coordene casos de uso e defina os contratos de que eles precisam.
- Em `FAM.Domain`, concentre entidades e regras de negócio.
- Em `FAM.Infra.Data`, implemente persistência, mapeamento EF e integração com Identity.
- Em `FAM.Infra.CrossCutting.IoC`, registre as implementações e componha a aplicação.

## Validação

- Use o SDK selecionado por `global.json`. Na raiz, rode `dotnet restore FAM.slnx` e `dotnet build FAM.slnx --no-restore`.
- Para mudanças no modelo persistido, restaure a ferramenta com `dotnet tool restore` e siga os comandos do guia. Versione migration, designer e snapshot em conjunto.
- Aplique migrations explicitamente em um banco de desenvolvimento apropriado. Confirme o destino antes de atualizar o banco. Mantenha credenciais fora do Git.
- Ao entregar, informe as verificações realizadas e as que ficaram pendentes.

Use Conventional Commits. Quando criar uma branch de trabalho para contribuição, siga o padrão e os destinos de PR descritos no guia.
