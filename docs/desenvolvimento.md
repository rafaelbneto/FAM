# Desenvolvimento local do FAM

O FAM usa .NET 10 e ASP.NET Core MVC. A solução contém a base para definir as entidades antes de implementar os fluxos de negócio.

## Projetos

| Projeto | Responsabilidade | Referências diretas na solução |
| --- | --- | --- |
| FAM.Domain.Core | Contratos de commands e do mediador | Nenhuma |
| FAM.Domain | Entidades, regras, commands concretos e handlers | Domain.Core |
| FAM.Application | Serviços de aplicação, DTOs e perfis do AutoMapper | Domain.Core, Domain |
| FAM.Infra.Data | Contexto EF Core, configurações de entidades e migrations | Domain |
| FAM.Infra.CrossCutting.Bus | Envio de commands em memória via MediatR | Domain.Core |
| FAM.Infra.CrossCutting.IoC | Composição e registro de serviços | Application, Domain, Infra.Data, Infra.CrossCutting.Bus |
| FAM.Presentation.UI.Web | Host MVC, controllers e views | Application, Infra.CrossCutting.IoC |

Defina as entidades em Domain e mapeie a persistência em Infra.Data. Para cada fluxo de escrita, implemente um command derivado de `Command` e um `IRequestHandler<TCommand, ValidationResult>` em Domain. Envie o command por `IMediatorHandler.SendCommandAsync` e propague o token de cancelamento. Defina os perfis do AutoMapper em Application. O registro central descobre handlers e perfis pelos assemblies dos respectivos projetos.

## Executar

Na raiz, com o SDK .NET 10 e acesso ao NuGet:

```powershell
dotnet tool restore
dotnet restore FAM.slnx
dotnet build FAM.slnx --no-restore
dotnet run --project src/FAM.Presentation.UI.Web --launch-profile https
```

Abra https://localhost:7193. Se necessário, confie no certificado local com `dotnet dev-certs https --trust`. A página inicial funciona sem acessar o banco.

MediatR 12.5.0 usa Apache-2.0 e FluentValidation 12.2.0 usa Apache-2.0. O AutoMapper 16.2.0 usa o licenciamento da Lucky Penny Software. Consulte os termos do fornecedor para escolher a licença aplicável e forneça a chave via `AutoMapper__LicenseKey` ou outro provedor de configuração. Sem chave, o AutoMapper registra um aviso em tempo de execução. Mantenha a chave fora do Git.

## Persistência

Em Development, a conexão aponta para o SQL Server Express LocalDB na instância `MSSQLLocalDB`, com o banco `FAM_Development_V2`. O banco legado `FAM_Development` fica separado. Em outros ambientes, forneça a conexão por configuração, por exemplo com a variável `ConnectionStrings__DefaultConnection`. A inicialização exige esse valor.

O contexto começa vazio e a aplicação não aplica migrations na inicialização. Depois de definir as primeiras entidades, prepare o LocalDB e execute:

```powershell
SqlLocalDB start MSSQLLocalDB
dotnet ef migrations add InitialDomain --project src/FAM.Infra.Data --startup-project src/FAM.Presentation.UI.Web --context ApplicationDbContext --output-dir Persistence/Migrations -- --environment Development
dotnet ef database update --project src/FAM.Infra.Data --startup-project src/FAM.Presentation.UI.Web --context ApplicationDbContext -- --environment Development
```

Versione a migration, o designer e o snapshot juntos.
