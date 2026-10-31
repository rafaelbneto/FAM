# Desenvolvimento local do FAM

## Pré-requisitos

- Windows com SDK .NET 10 e SQL Server Express LocalDB instalado.
- Instância LocalDB `MSSQLLocalDB`, pertencente ao usuário que executa a aplicação.
- Acesso ao NuGet para restaurar os pacotes e a ferramenta local.

Os comandos abaixo devem ser executados em PowerShell, na raiz do repositório.

## Arquitetura

| Projeto | Referências diretas | Responsabilidade |
| --- | --- | --- |
| FAM.Domain | Nenhuma | Entidades e regras de negócio independentes de frameworks |
| FAM.Application | Domain | Casos de uso e contratos de persistência e integrações |
| FAM.Infrastructure | Application e Domain | EF Core, Identity e implementações técnicas |
| FAM.Presentation.UI.Web | Application e Infrastructure | MVC e composição dos serviços |

Web é o único executável; os outros projetos são bibliotecas .NET 10.
Domain ainda não possui classes. Application define o contrato `IAccountService` e
resultados de acesso independentes de frameworks. A referência da Web à Infrastructure
serve para registrar serviços no `Program.cs`; futuros controllers devem consumir
contratos da Application, sem acessar diretamente o contexto.

`ApplicationDbContext` fica na Infrastructure e deriva de
`IdentityDbContext<ApplicationUser>`. O usuário usa a chave `string` padrão e não
possui campos adicionais. O contexto único receberá os modelos de negócio nas
próximas entregas. As migrations e o snapshot ficam em `Persistence/Migrations`.

`AddInfrastructure` registra SQL Server, Identity com roles, cookies, stores do EF
e provedores de token. E-mail único está habilitado na validação do Identity;
o índice de e-mail permanece no formato padrão, não exclusivo. As futuras rotinas
de cadastro devem usar `UserManager`, não gravar usuários diretamente no contexto.
Login não exige confirmação de e-mail nesta etapa. As regras padrão de senha foram
preservadas. Autenticação precede autorização no pipeline, mas nenhuma página atual
exige login. As telas MVC de acesso usam `IAccountService`, implementado na
Infrastructure com `UserManager` e `SignInManager`. Não há usuários/roles iniciais ou envio de e-mail.

EF Core, Identity e `dotnet-ef` estão fixados em 10.0.13. A Infrastructure também fixa
`System.Security.Cryptography.Pkcs` em 10.0.13 para substituir a versão transitiva
9.0.11 trazida pelo SqlClient, sinalizada pelo NuGet com NU1902/NU1903.
O pacote Design é privado da Web; a Infrastructure referencia o framework
`Microsoft.AspNetCore.App` para registrar o Identity completo.

## Restaurar e compilar

```powershell
dotnet tool restore
dotnet restore FAM.slnx
dotnet build FAM.slnx --no-restore
dotnet sln FAM.slnx list
```

## Preparar o banco

```powershell
SqlLocalDB info
# Execute somente se MSSQLLocalDB não existir:
# SqlLocalDB create MSSQLLocalDB
SqlLocalDB start MSSQLLocalDB

dotnet ef database update --project src/FAM.Infrastructure --startup-project src/FAM.Presentation.UI.Web --context ApplicationDbContext -- --environment Development
```

A migration `InitialIdentity` já está incluída no repositório: não a gere novamente
ao configurar outra máquina. O comando cria `FAM_Development`, as sete tabelas
`AspNet*`, seus índices e relacionamentos e `__EFMigrationsHistory`.
Reexecutá-lo com o banco atualizado não aplica novas alterações. Não há seed,
`EnsureCreated` ou atualização automática na inicialização da aplicação.

A conexão está somente em `appsettings.Development.json`:

```text
Server=(localdb)\MSSQLLocalDB;Database=FAM_Development;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True
```

Para sobrescrevê-la no processo atual, use
`$env:ConnectionStrings__DefaultConnection = '<sua conexão>'`.
Não versione credenciais. Fora de Development, configure a conexão explicitamente;
não existe fallback para LocalDB. Conexão ausente ou vazia gera a mensagem
`Configure ConnectionStrings:DefaultConnection antes de iniciar a aplicação.`

Se `SqlLocalDB info` falhar por acesso ao registro em um ambiente restrito, execute
os comandos em um terminal normal da sua conta Windows. O mesmo usuário deve criar
e acessar a instância. Erros de acesso ao cache `.dotnet` também precisam ser
resolvidos no ambiente de execução, sem mudar a arquitetura da aplicação.

## Iniciar a Web

```powershell
dotnet run --project src/FAM.Presentation.UI.Web --launch-profile https
```

Acesse `https://localhost:7193`. Se necessário, confie no certificado local usando
`dotnet dev-certs https --trust`. O perfil configura Development automaticamente.

## Migrations futuras e verificações

Para uma alteração futura do modelo, substitua `NomeDaAlteracao` por um nome descritivo:

```powershell
dotnet ef migrations add NomeDaAlteracao --project src/FAM.Infrastructure --startup-project src/FAM.Presentation.UI.Web --context ApplicationDbContext --output-dir Persistence/Migrations -- --environment Development
dotnet ef database update --project src/FAM.Infrastructure --startup-project src/FAM.Presentation.UI.Web --context ApplicationDbContext -- --environment Development
dotnet ef dbcontext info --project src/FAM.Infrastructure --startup-project src/FAM.Presentation.UI.Web --context ApplicationDbContext -- --environment Development
dotnet ef migrations has-pending-model-changes --project src/FAM.Infrastructure --startup-project src/FAM.Presentation.UI.Web --context ApplicationDbContext -- --environment Development
```

O host Web fornece a configuração também às ferramentas de design time; não há
fábrica de contexto separada. Revise e versione migration, designer e snapshot juntos.

Para verificar a falha por configuração ausente, em um terminal sem a variável de
conexão definida, execute:

```powershell
dotnet run --no-launch-profile --project src/FAM.Presentation.UI.Web -- --environment Production
```

Esse comando deve encerrar com a mensagem de configuração indicada acima.

## Validação realizada nesta entrega

- Solução com quatro projetos; build com zero erros e zero avisos.
- Contexto identificado como `ApplicationDbContext`, provider SQL Server e banco `FAM_Development`.
- Migration `20261019025958_InitialIdentity` aplicada a um banco novo, incluindo tabelas, índices, chaves estrangeiras e histórico.
- Segunda execução de `database update`: banco já atualizado, sem novas migrations.
- Verificação de modelo: nenhuma alteração pendente desde a última migration.
- Web em Development: `/`, `/Home/Privacy` e `/css/site.css` responderam HTTP 200 em uma execução temporária na porta 5089.
- Web em Production sem conexão: falha explícita com a mensagem esperada.

A validação desta etapa usa compilação, ferramentas do EF e requisições HTTP;
nenhum projeto de testes foi adicionado.

## Acesso: cadastro, login e logout

- `/Account/Register`: e-mail, senha e confirmação; sucesso cria a sessão automaticamente
  e redireciona à área do vendedor com boas-vindas.
- `/Account/Login`: e-mail e senha; sessão não persistente, sem opção de lembrar.
  Um `returnUrl` só é aceito se for local; destinos externos retornam à área do vendedor.
- `/Account/Logout`: somente POST autenticado com antiforgery; encerra a sessão.
- Todos os POSTs de acesso exigem antiforgery. Usuários autenticados não podem criar
  outra conta nem iniciar outro login sem sair primeiro.
- E-mails têm espaços externos removidos e são usados também como nome de usuário.
  O Identity normaliza a capitalização; seu índice único `UserNameIndex` garante
  que cadastros simultâneos não criem contas repetidas. Somente a violação SQL
  desse índice na tabela `dbo.AspNetUsers` é convertida em erro de duplicidade.
- Senhas mantêm os padrões do Identity: seis caracteres, maiúscula, minúscula,
  número e caractere especial. Não são aparadas nem reapresentadas após falhas.
- Cinco falhas de senha bloqueiam a conta por cinco minutos. Senha incorreta e
  conta inexistente apresentam a mesma mensagem. O bloqueio possui mensagem própria.
- O e-mail continua não confirmado após cadastro; isso não impede login nesta etapa.

### Roteiro reproduzível

1. Prepare o banco e execute o perfil HTTPS conforme as seções anteriores.
2. Abra Cadastrar. Use um e-mail novo e uma senha como `Exemplo1!` nos dois campos.
   Confirme boas-vindas, e-mail no menu e botão Sair. Navegue entre páginas: a sessão permanece.
3. Enquanto autenticado, abra `/Account/Register` e `/Account/Login`: ambos retornam
   à área do vendedor. O mesmo deve ocorrer nos POSTs válidos dessas telas.
4. Clique Sair. Confirme os links Cadastrar e Entrar. Cadastre novamente o e-mail,
   inclusive com maiúsculas e espaços externos: espere “Este e-mail já está cadastrado”.
5. Envie campos vazios, e-mail inválido, senha `abcdef` e senhas divergentes.
   Repita sem JavaScript para verificar o servidor. Os campos de senha devem ficar vazios.
6. Em duas sessões anônimas, envie simultaneamente o mesmo cadastro: uma deve entrar
   e a outra deve receber duplicidade, sem erro 500 e sem duas contas no banco.
7. Entre com a conta criada, mesmo sem confirmar o e-mail. Depois saia, teste conta
   inexistente e senha errada e confira a mensagem genérica. Faça cinco falhas
   consecutivas na conta existente: deve aparecer bloqueio temporário, inclusive
   ao tentar a senha correta durante os cinco minutos.
8. Teste login com `returnUrl=/Home/Privacy` e com `returnUrl=https://example.org`:
   o primeiro retorna à privacidade, o segundo à área do vendedor. Teste também `//example.org`.
9. Via cliente HTTP, envie POST sem token para Register, Login e Logout (este último
   com cookie autenticado): espere HTTP 400. GET em Logout não deve encerrar a sessão.
   Para POSTs válidos, obtenha token e cookie na página do formulário na mesma sessão.
10. Execute o build e `has-pending-model-changes` conforme os comandos acima.

### Resultados da validação de acesso

Em 19/10/2026, o build terminou sem avisos ou erros. Requisições HTTP sem JavaScript
validaram cadastro com entrada automática, cookie sem expiração persistente,
navegação, redirecionamento de usuários autenticados, logout, validações, duplicidade
normalizada e simultânea, mensagens genéricas de login, bloqueio após cinco falhas,
antiforgery e redirecionamentos locais/externos. As páginas públicas continuaram
respondendo HTTP 200. As senhas não apareceram nos valores HTML retornados após erro.

A consulta ao LocalDB confirmou contas persistidas com hash de senha e
`EmailConfirmed = false`, sem duplicatas. As quatro contas temporárias da validação
foram removidas ao final. O EF confirmou ausência de mudanças pendentes no modelo;
não foram adicionados pacotes ou migrations. A validação foi HTTP e de banco;
o acabamento visual e a validação cliente podem ser conferidos pelo roteiro no navegador.

Confirmação/reenvio de e-mail, recuperação de senha e perfil permanecem para as próximas etapas.

## Conclusão da etapa 1: área do vendedor

`/Seller` exige autenticação, sem role específica. Consulta a conta atual por
`IAccountService.GetAccountAsync`, usando o identificador das claims, e apresenta
boas-vindas, e-mail e Sair. Se a conta não existir mais, encerra a sessão e encaminha
para login. A resposta não é armazenada em cache.

Cadastro e login usam `/Seller` como destino padrão. O login preserva `returnUrl`
local válido. Usuários autenticados que acessarem cadastro ou login também vão à
área. Logout continua por POST com antiforgery e retorna à página pública.

**Confirmação de e-mail foi adiada integralmente e não é critério de conclusão da
etapa 1.** Não há caixa de saída, links, confirmação, reenvio ou indicadores na UI.

### Demonstração

1. Execute os comandos de restauração, LocalDB e migrations descritos acima.
2. Execute `dotnet run --project src/FAM.Presentation.UI.Web --launch-profile https`.
3. Cadastre uma conta e observe a entrada automática na área do vendedor.
4. Confira e-mail e boas-vindas; clique Sair.
5. Acesse `/Seller`: será encaminhado ao login com endereço de retorno.
6. Entre novamente e confira o retorno à área. Saia ao concluir.

### Resultados desta entrega

- Build sem erros ou avisos; EF sem alterações pendentes no modelo.
- Regressão HTTP de cadastro, duplicidade normalizada e simultânea, validação sem
  JavaScript, credenciais inválidas, bloqueio, antiforgery, logout e returnUrl passou.
- Área anônima encaminha ao login; cadastro e login padrão levam a `/Seller`.
- Conta removida com cookie ativo é desconectada ao acessar a área.
- Revisão no navegador em viewport de 1028 px: validação cliente de campos obrigatórios,
  cadastro, boas-vindas, e-mail, área e logout conferidos.
- A revisão visual em tela estreita permanece pendente. A validação sem JavaScript
  foi feita por HTTP, não pela desativação de JavaScript no navegador.
- Contas temporárias foram removidas. Nenhum pacote, migration ou projeto de testes novo.

Nesta execução, a resolução de `(localdb)\MSSQLLocalDB` falhou, embora um processo
estivesse ativo. O banco foi acessado pelo named pipe informado no log da instância,
via `ConnectionStrings__DefaultConnection` somente no processo de validação.
A configuração versionada permanece com o nome padrão. Se ocorrer novamente,
confira `SqlLocalDB info MSSQLLocalDB` e o `error.log` em
`%LOCALAPPDATA%\Microsoft\Microsoft SQL Server Local DB\Instances\MSSQLLocalDB`.
Não versione um pipe temporário nem o reutilize após reiniciar a instância.
