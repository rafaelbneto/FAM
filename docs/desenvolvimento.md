# Desenvolvimento do FAM

## Estágio atual

A aplicação tem vitrine pública, perfis de vendedor, páginas de detalhe e autenticação com ASP.NET Core Identity. **Minha conta** permite alterar nome, e-mail de login e senha. **Meu espaço** reúne a edição do perfil e a gestão de produtos publicados e pausados. A solução ainda não inclui uma suíte de testes automatizados nem um pipeline de CI.

## Pré-requisitos

- Windows com SQL Server Express LocalDB para usar a configuração padrão de desenvolvimento.
- [SDK .NET 10 estável](https://dotnet.microsoft.com/download/dotnet/10.0). O `global.json` seleciona uma versão instalada da linha 10.0 a partir de 10.0.100.
- Acesso ao NuGet para restaurar pacotes e a ferramenta local `dotnet-ef`.

Se o Visual Studio informar que não conseguiu resolver o SDK do `global.json`, rode `dotnet --list-sdks`. Se a lista não tiver um SDK estável `10.0.x`, instale o **SDK .NET 10** para a arquitetura do seu Windows. Em Windows x64 com WinGet, use `winget install --id Microsoft.DotNet.SDK.10 --exact`. Reinicie o Visual Studio e confirme com `dotnet --version` na raiz do repositório. O runtime .NET 10 sozinho não fornece o SDK, e a presença do SDK 11 não atende à versão definida pelo projeto.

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

Abra [https://localhost:7193](https://localhost:7193). Crie uma conta de teste, entre e abra **Meu espaço**. Crie um perfil, publique um produto com fotos e confira a vitrine, o detalhe e o perfil em uma janela anônima. Pause o produto e confirme que o detalhe público e as fotos deixam de responder. O perfil HTTPS permite testar o cookie seguro usado na autenticação.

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

O perfil público está em `/lojas/{slug}`. Exibe cidade, UF e os contatos marcados para divulgação. O endereço completo fica na área autenticada. A conta pode ter um perfil por vez. Alterar o nome de exibição gera outro slug. Excluir o perfil também remove endereço, produtos e fotos.

Ao digitar um CEP completo no formulário da loja, o servidor consulta o [ViaCEP](https://viacep.com.br/) por HTTPS. A consulta exige acesso de saída a esse domínio. O lojista pode corrigir os campos sugeridos ou preencher o endereço manualmente em caso de indisponibilidade.

## Armazenamento de fotos

O aplicativo usa `App_Data/imagens` dentro do diretório de conteúdo por padrão. Em produção, configure `Imagens__Pasta` com o caminho absoluto de um volume persistente fora de `wwwroot`. Dê permissão de leitura e escrita à identidade do aplicativo e inclua esse volume no backup junto com o SQL Server. Se houver várias instâncias do aplicativo, elas precisam acessar os mesmos arquivos.

O servidor aceita JPG ou PNG de até 5 MB e 32 megapixels, redimensiona para até 1.200 px no lado maior e grava JPEG. O banco guarda as referências. Em caso de erro de limpeza de um arquivo excluído, consulte o log antes de remover arquivos do volume manualmente.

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
