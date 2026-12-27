# fiap-autorepair-auth-function

Serverless function (Azure Functions) que autentica o cliente por CPF e emite o JWT aceito pela [API da oficina](https://github.com/fiap-soat-autorepair/fiap-autorepair-api). FIAP SOAT Tech Challenge, Fase 3.

## Sumário

- [O que faz](#o-que-faz)
- [Decisões](#decisões)
- [Estrutura](#estrutura)
- [Rodando localmente](#rodando-localmente)
- [Observabilidade](#observabilidade)
- [Testes](#testes)
- [CI](#ci)
- [Infraestrutura e deploy](#infraestrutura-e-deploy)

## O que faz

`POST /api/v1/auth/cpf` recebe o CPF do cliente, confere os dígitos, procura o cliente na tabela `Customers` do banco da API e, se ele existir e estiver ativo, devolve um JWT de 15 minutos.

O token segue o contrato definido no ticket 44 da API: mesma chave, issuer e audience da API, com as claims `sub` e `customer_id` (ambas com o id do cliente) e `role: "Customer"`. Com esse token o cliente usa as rotas `/api/v1/me/...` da API (consultar as próprias OS e aprovar ou recusar orçamento).

### Contrato

```http
POST /api/v1/auth/cpf
Content-Type: application/json
x-functions-key: <chave da function, enviada pelo API Gateway; dispensada localmente>

{ "correlationId": "0d4c7a7e-...", "cpf": "12345678909" }
```

| Status | Quando | Corpo |
|---|---|---|
| 200 | cliente existe e está ativo | `Output` com `result.accessToken` (mesmo formato do login da API) |
| 400 | `correlationId` vazio, CPF ausente, com tamanho diferente de 11 ou com dígitos verificadores inválidos, ou JSON malformado | `Output` com `errorMessages` |
| 401 | CPF sem cadastro **ou** cliente inativo | vazio |
| 415 | `Content-Type` diferente de JSON | vazio |

## Decisões

Decididas pelo usuário em 2026-12-26, no início do ticket 45:

1. **Mesma resposta (401) para CPF inexistente e para cliente inativo.** Assim a function não revela se um CPF tem cadastro, a mesma preocupação da consulta pública da API. Só os logs distinguem os dois casos. Rejeitado: 404 para inexistente e 403 para inativo, que daria mensagens mais claras ao cliente mas permitiria descobrir quais CPFs têm cadastro.
2. **Só CPF, sem senha.** É o que o enunciado pede. **Risco conhecido:** qualquer pessoa que saiba o CPF de um cliente consegue o token dele. A mitigação planejada é limitar requisições por IP no API Gateway (ticket 51) e registrar o risco num ADR (ticket 54). Rejeitado: pedir um segundo fator (placa do veículo, código por e-mail), que fugiria do escopo do enunciado.
3. **Token de 15 minutos, sem refresh token.** É o mesmo prazo do token de funcionário. Para renovar basta fazer login com o CPF de novo, então um refresh token só aumentaria a superfície sem ganho real.

Propostas pelo assistente na implementação, seguindo o padrão da API:

4. **CPF só com os 11 dígitos, sem pontuação**, como o campo `document` da API. Quem remove a máscara é o front. CNPJ não faz login: o ticket trata só de pessoa física.
5. **CPF mascarado nos logs** (`***25`, só os dois últimos dígitos). É dado pessoal (LGPD), e os dois últimos dígitos bastam para cruzar um log com uma reclamação.
6. **O mesmo padrão de código da API**, com as limitações do Azure Functions: Clean Architecture em quatro projetos, `Output` como resultado dos use cases, FluentValidation na entrada e o log no formato `[{CorrelationId}] | ...`. O `correlationId` vem no corpo da requisição, como em toda rota de escrita da API. As diferenças estão em [Estrutura](#estrutura).
7. **Trigger com `AuthorizationLevel.Function`, não `Anonymous`.** Na Azure, a URL da Function App só responde a quem envia a chave da function, e quem a envia é o API Gateway. Com `Anonymous`, qualquer um chamaria a URL direta da Function App e escaparia do limite de requisições do gateway, que é a mitigação da decisão 2. Localmente o Core Tools não exige a chave. Rejeitado: `Anonymous` com restrição de IP de entrada na Function App, que depende de configuração de rede fora do código e é mais difícil de manter igual entre homologação e produção.

Já fechadas no refinamento da Fase 3 (backlog da API, ticket 45):

- **O Terraform da Function App fica neste repo.** O deploy cria a infra e publica o código. Rejeitado: o repo `infra-k8s`, que é do cluster.
- **A chave do JWT é compartilhada pelo Azure Key Vault**, lida pela function e pelo pipeline da API. Rejeitado: um segredo da organização no GitHub copiado à mão a cada `apply`.

**Login próprio no banco (etapa 4):** na Azure a function entra com o usuário `autorepair_auth`, criado pelo repo `fiap-autorepair-infra-database`, que só tem `SELECT` em `dbo.Customers (Id, Document, IsActive)`. A permissão é concedida pelo `db/init.sql` da API. Localmente a function continua usando o login da API.

## Estrutura

```
src/
  Fiap.AutoRepair.Auth.Domain          modelo de leitura do cliente
  Fiap.AutoRepair.Auth.Application     use case, Output, interfaces de repositório e de token
  Fiap.AutoRepair.Auth.Infrastructure  acesso ao banco (Microsoft.Data.SqlClient), emissão do JWT e métricas
  Fiap.AutoRepair.Auth.Function        HTTP trigger, validação e mapeamento da requisição, DI e OpenTelemetry
infra/                                 Terraform da Function App e da rota no API Gateway
tests/
  Fiap.AutoRepair.Auth.UnitTests         use case, token, métricas, validator, mapper, trigger HTTP e composição do DI
  Fiap.AutoRepair.Auth.IntegrationTests  repositório e use case contra SQL Server, com o schema da API
```

Diferenças em relação à API:

- **Sem EF Core.** A function só lê três colunas de uma tabela. Uma query parametrizada com `Microsoft.Data.SqlClient` evita o custo de inicialização do EF num ambiente com cold start. A conexão usa o retry configurável do SqlClient com os mesmos limites do `EnableRetryOnFailure` da API (até 6 novas tentativas, espera máxima de 30 s), o bastante para o Azure SQL free sair do auto-pause. O schema continua sendo do `db/init.sql` da API, e este repo não cria nem altera tabelas.
- **Sem Serilog.** O host do Azure Functions já coleta o `ILogger` padrão, e o OpenTelemetry exporta os mesmos logs por OTLP (ver [Observabilidade](#observabilidade)).
- **Prefixo de rota `api/v1`**, configurado no `host.json`, igual ao da API.

O guia de colaboração ([`CLAUDE.md`](CLAUDE.md)) e os padrões em [`docs/standards/`](docs/standards/) são cópias dos arquivos genéricos da API.

## Rodando localmente

Pré-requisitos: .NET 10 SDK e [Azure Functions Core Tools](https://learn.microsoft.com/azure/azure-functions/functions-run-local) v4.

```bash
cd src/Fiap.AutoRepair.Auth.Function
cp local.settings.example.json local.settings.json   # ajuste a connection string e a chave do JWT
func start
```

O `local.settings.json` fica fora do git porque guarda a connection string e a chave do JWT. As chaves seguem os nomes da configuração da API (`ConnectionStrings__DefaultConnection`, `Jwt__SecretKey`, `Jwt__Issuer`, `Jwt__Audience`, `Jwt__ExpirationInMinutes`). Para a API aceitar o token, `Jwt__*` precisa ter os mesmos valores do `appsettings` da API.

Com `AzureWebJobsStorage` vazio o host registra uma vez que o storage está "Unhealthy". Para um HTTP trigger isso não atrapalha nada; o aviso some com o [Azurite](https://learn.microsoft.com/azure/storage/common/storage-use-azurite) rodando e `UseDevelopmentStorage=true`.

## Observabilidade

Ticket 46, mesmo desenho da API: OpenTelemetry com export OTLP (destino previsto: New Relic), ligado só quando `OTEL_EXPORTER_OTLP_ENDPOINT` tem valor. Sem a variável, a function roda igual e não tenta exportar nada.

- **Traces**: o span da invocação (`function AuthenticateCustomer`, do pacote `Microsoft.Azure.Functions.Worker.OpenTelemetry`) e o da consulta SQL. O `traceparent` de quem chama (o API Gateway) é continuado: o mesmo trace id aparece no gateway, na function e nos logs.
- **Logs**: os do `ILogger`, com trace id, por OTLP. O CPF continua mascarado (`***25`). A consulta SQL é parametrizada, então o span do banco não carrega o CPF.
- **Métrica** `auth.customer.authentications` (meter `Fiap.AutoRepair.Auth`), com o atributo `result`: `success`, `customer_not_found` ou `customer_inactive`. Requisições que a validação rejeita (400) não chegam ao use case e não contam. Falhas do banco aparecem como erro no trace da invocação.

| Variável | Exemplo |
|---|---|
| `OTEL_SERVICE_NAME` | `fiap-autorepair-auth-function` (o padrão, se ausente) |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | `https://otlp.nr-data.net:4318` |
| `OTEL_EXPORTER_OTLP_PROTOCOL` | `http/protobuf` |
| `OTEL_EXPORTER_OTLP_HEADERS` | `api-key=<license key do New Relic>` |

Na Azure, essas variáveis viram app settings da Function App (o header com a chave vem do Key Vault). Para conferir localmente, suba o coletor do compose da API (`docker compose --profile observability up -d otel-collector`, no repo da API), coloque `"OTEL_EXPORTER_OTLP_ENDPOINT": "http://localhost:4318"` no `local.settings.json` e acompanhe `docker compose logs -f otel-collector`.

**Decisões (propostas pelo assistente, ainda não revisadas pelo usuário):**

8. **Só o worker exporta; o host fica no modo padrão** (sem `"telemetryMode": "OpenTelemetry"` no `host.json`). O worker já recebe do host o contexto do trace, então a continuidade do `traceparent` não depende do host (conferido localmente com um `traceparent` fixo). Rejeitado: ligar o modo OpenTelemetry do host também, que acrescenta spans do runtime mas reenvia os logs do worker que passam por ele, com risco de logs duplicados. Pode ser revisto quando houver um backend real para comparar.
9. **Uma métrica com `result` em vez de contar só as falhas.** A taxa de sucesso sai da mesma série, e um pico de `customer_not_found` é o sinal de alguém testando CPFs (o risco da decisão 2). Nenhum atributo leva o CPF ou o id do cliente: atributo de métrica com valor único por pessoa explode a cardinalidade e vaza dado pessoal.

## Testes

Unitários:

```bash
dotnet test tests/Fiap.AutoRepair.Auth.UnitTests
```

Integração: sobem um SQL Server próprio (porta `14331`, para não colidir com o `14330` dos testes da API) e aplicam o `db/init.sql` **da API**, que é a fonte única do schema. O caminho do arquivo vem da variável `API_SCHEMA_SCRIPT`; sem ela, os testes falham com uma mensagem explicando o que configurar.

```bash
docker compose -f docker-compose.tests.yml up -d
API_SCHEMA_SCRIPT=../fiap-autorepair-api/db/init.sql dotnet test tests/Fiap.AutoRepair.Auth.IntegrationTests
docker compose -f docker-compose.tests.yml down
```

Rejeitado: uma cópia da tabela `Customers` neste repo. Ela deixaria de acusar uma mudança de coluna feita na API, que é justamente o que o teste precisa pegar.

Não há testes funcionais como os da API (`WebApplicationFactory`), porque o host do Functions não tem equivalente em memória. A composição do DI é coberta por um teste unitário que monta os serviços e instancia a function, e o fluxo de ponta a ponta foi validado com o `func start` contra o SQL do docker-compose da API.

## CI

Mesmo desenho da API:

- **`ci-tests.yml`**: workflow reutilizável com build e testes. Gera os checks `CI / Build`, `CI / Unit Tests` e `CI / Integration Tests`. O job de integração baixa só o `db/init.sql` do repo da API, da branch de destino do PR (ou da própria branch, no push), para testar contra o schema do mesmo ambiente.
- **`ci-pull-request.yml`**: roda em todo PR para `develop` ou `main`.
- **`ci-develop.yml`**: roda no push na `develop` e, se passar, abre automaticamente o PR `develop` → `main`.

O deploy fica no `cd.yml` (ver [Infraestrutura e deploy](#infraestrutura-e-deploy)).

## Infraestrutura e deploy

Terraform em `infra/` (ticket 45, etapa 4), um estado por ambiente (`auth-function-hom.tfstate`, `auth-function-prod.tfstate`). Cria:

| Recurso | Nome | Observação |
|---|---|---|
| Resource group | `rg-autorepair-auth-<env>` | |
| Storage account | `stautorepairfn<env><sufixo>` | Pacote publicado (container `deployments`) e `AzureWebJobsStorage`, os dois por identidade gerenciada |
| Plano e Function App | `asp-autorepair-auth-<env>`, `func-autorepair-auth-<env>` | Flex Consumption (`FC1`), .NET 10 isolated, 2 GB, no máximo 5 instâncias |
| Papéis da identidade da function | `Storage Blob Data Owner` no storage, `Key Vault Secrets User` no Key Vault | Os dois papéis que a identidade dos pipelines pode atribuir |
| Rota no API Management | API `auth-<env>`, `POST /<env>/auth/cpf` | O gateway é do repo do cluster; a rota é daqui (decisão 12) |

A connection string, a chave do JWT e o export OTLP vêm do Key Vault compartilhado por Key Vault references (`@Microsoft.KeyVault(...)` nas app settings), lidas pela identidade da function. Nenhum segredo passa pelo GitHub.

`.github/workflows/cd.yml`:

| Evento | Jobs |
|---|---|
| PR para `develop` ou `main` | `Terraform Validate`, `Terraform Plan` (ambiente da branch de destino) |
| Push na `develop` / `main` | `Terraform Validate`, `Deploy` (environment `homologacao` / `producao`): `terraform apply`, `dotnet publish`, publicação no Flex Consumption e cadastro da chave do gateway na function |

Os jobs que entram na Azure só rodam depois do bootstrap. Pré-requisitos na Azure, nesta ordem: bootstrap, `fiap-autorepair-infra-database` (connection string) e `fiap-autorepair-infra-k8s` (chave do JWT e o API Management).

Decisões da etapa 4 (propostas pelo assistente, ainda não revisadas pelo usuário):

10. **Teto de 5 instâncias** (`maximum_instance_count`). O tier Consumption do API Management não limita requisições por IP (ver a decisão 10 do README do cluster), então a mitigação da decisão 2 perde o seu mecanismo principal. Um teto baixo limita a vazão total de tentativas de login, que ainda é a única barreira contra quem testa CPFs em massa, junto com o alerta sobre `customer_not_found` (ticket 53). Custo aceito: um pico legítimo acima disso fica mais lento, o que não acontece num projeto acadêmico. O padrão do Flex Consumption seria 100.
11. **A chave do gateway nasce no Terraform e é cadastrada pelo pipeline depois do deploy.** Ler a chave da function com um data source exige o host no ar, o que não acontece no primeiro `apply` (ainda sem código). Gerando o valor aqui, o gateway é configurado no mesmo `apply` e a chave entra na function com `az functionapp keys set` logo depois da publicação. Rejeitado: dois `apply` por deploy, ou o primeiro deploy falhar e precisar de nova execução.
12. **A rota `/auth` do gateway é criada aqui.** Este repo conhece a URL e a chave da function, e o cluster já é pré-requisito dela (chave do JWT). Se a rota ficasse no repo do cluster, os dois dependeriam um do outro. O API Management é encontrado pelo resource group (`rg-autorepair-aks`), sem copiar o nome à mão.
13. **OTLP só quando o segredo existe.** As variáveis `OTEL_EXPORTER_OTLP_*` só entram nas app settings se o repo do cluster gravou o endpoint no Key Vault (o que depende da license key do New Relic). Uma Key Vault reference para um segredo inexistente viraria o texto literal da referência, e o exporter quebraria ao tentar interpretá-lo como URL.
14. **Hotspot do Sonar `terraform:S6380` na API `auth-<env>` do gateway é aceito.** Ele pede `openid_authentication` na definição da API, mas a rota `POST /cpf` é justamente a que emite o token: ela é pública por definição. A proteção contra quem chama a function sem passar pelo gateway é a `x-functions-key` injetada pela policy (decisão 11). O storage da function ganhou identidade gerenciada só para fechar o `S6378`; nada usa essa identidade hoje.

**A conferir no primeiro `apply`** (não foi possível validar sem provisionar): se o provider do Flex Consumption já define `AzureWebJobsStorage` sozinho com a identidade (nesse caso, a app setting `AzureWebJobsStorage__accountName` daqui fica redundante e pode gerar diferença a cada `plan`), e se o `az functionapp keys set` funciona no Flex Consumption logo depois da publicação.
