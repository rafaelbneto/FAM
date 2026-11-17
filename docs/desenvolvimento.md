# Desenvolvimento do FAM

## Estágio atual

A aplicação tem página inicial, cadastro, login e logout com ASP.NET Core Identity. O contexto EF Core inclui `Loja` e `Endereco`, e a migration `InitialDomain` já está versionada. O próximo incremento é o formulário autenticado de criação do perfil da loja. A solução ainda não inclui uma suíte de testes automatizados nem um pipeline de CI.

## Pré-requisitos

- Windows com SQL Server Express LocalDB para usar a configuração padrão de desenvolvimento.
- SDK .NET 10 estável. O `global.json` seleciona uma versão instalada da linha 10.0 a partir de 10.0.100.
- Acesso ao NuGet para restaurar pacotes e a ferramenta local `dotnet-ef`.

## Executar localmente

Execute na raiz do repositório, em PowerShell.

```powershell
dotnet --version
dotnet tool restore
dotnet restore FAM.slnx
dotnet build FAM.slnx --no-restore
SqlLocalDB start MSSQLLocalDB
dotnet ef database update --project src/FAM.Infra.Data --startup-project src/FAM.Presentation.UI.Web --context ApplicationDbContext -- --environment Development
dotnet dev-certs https --trust
dotnet run --project src/FAM.Presentation.UI.Web --launch-profile https
```

Abra [https://localhost:7193](https://localhost:7193). Confira a página inicial, crie uma conta de teste, entre e saia. O perfil HTTPS permite testar o cookie seguro usado na autenticação.

Em `Development`, a configuração padrão usa a instância `MSSQLLocalDB` e o banco `FAM_Development_V2`. O banco legado `FAM_Development` fica separado. Em outros ambientes, forneça a conexão por configuração, por exemplo pela variável `ConnectionStrings__DefaultConnection`. Mantenha credenciais fora do Git. A aplicação exige uma conexão configurada para iniciar e as migrations são aplicadas explicitamente pelo comando de atualização.

## Arquitetura

| Projeto | Responsabilidade |
| --- | --- |
| `FAM.Presentation.UI.Web` | Host MVC, controllers, view models, views e arquivos estáticos. |
| `FAM.Application` | Contratos e coordenação dos casos de uso, como o contrato `IContaService`. |
| `FAM.Domain` | Entidades e regras de negócio, incluindo `Loja` e `Endereco`. |
| `FAM.Infra.Data` | Persistência com EF Core, migrations e implementação do serviço de conta com Identity. |
| `FAM.Infra.CrossCutting.IoC` | Composição das dependências e configuração de EF Core e Identity. |

Use serviços de aplicação para coordenar casos de uso. Controllers tratam entrada e resposta HTTP. Entidades protegem as regras de negócio. Implementações de persistência ficam em `Infra.Data`, que referencia `Application` para implementar seus contratos. Faça projeções explícitas para DTOs e view models.

Ao implementar o perfil da loja, obtenha o proprietário da sessão autenticada, valide os dados de acordo com as regras de domínio e os limites do banco e grave loja e endereço juntos. Trate colisões de slug e tentativas concorrentes de criar uma segunda loja para a mesma conta.

## Migrations

Use a ferramenta local do manifesto. Gere uma migration quando o modelo persistido mudar, usando um nome que descreva a alteração. Versione a migration, o designer e o snapshot juntos.

```powershell
dotnet ef migrations add NomeDaAlteracao --project src/FAM.Infra.Data --startup-project src/FAM.Presentation.UI.Web --context ApplicationDbContext --output-dir Persistence/Migrations -- --environment Development
dotnet ef migrations has-pending-model-changes --project src/FAM.Infra.Data --startup-project src/FAM.Presentation.UI.Web --context ApplicationDbContext -- --environment Development
```

Antes de rodar `database update`, confira o ambiente e o banco de destino. Valide migrations em um banco de desenvolvimento descartável.

## Commits, branches e PRs

Use [Conventional Commits 1.0.0](https://www.conventionalcommits.org/pt-br/v1.0.0/). Escreva uma descrição curta em português, com escopo opcional. Use `feat` para funcionalidades, `fix` para correções, `refactor` para mudanças internas, `docs` para documentação e tipos como `build`, `test` e `ci` quando corresponderem à mudança.

```text
docs: atualiza guia de desenvolvimento
refactor(arquitetura): remove mediação sem uso
```

Crie a branch de trabalho a partir de `homolog` atualizada. Use `<tipo>/<descricao-em-kebab-case>`, por exemplo `refactor/prepara-base-do-perfil`. Abra o PR de trabalho para `homolog`, descreva as mudanças e informe as verificações realizadas. Promova o código de `homolog` para `master` via PR.
