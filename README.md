# fiap-autorepair-auth-function

Serverless function (Azure Functions) que autentica o cliente por CPF e emite o JWT aceito pela [API da oficina](https://github.com/fiap-soat-autorepair/fiap-autorepair-api). FIAP SOAT Tech Challenge, Fase 3.

## Sumário

- [O que faz](#o-que-faz)
- [Decisões](#decisões)
- [Estrutura](#estrutura)
- [Rodando localmente](#rodando-localmente)
- [Testes](#testes)
- [CI](#ci)

## O que faz

`POST /api/v1/auth/cpf` recebe o CPF do cliente, confere os dígitos, procura o cliente na tabela `Customers` do banco da API e, se ele existir e estiver ativo, devolve um JWT de 15 minutos.

O token segue o contrato definido no ticket 44 da API: mesma chave, issuer e audience da API, com as claims `sub` e `customer_id` (ambas com o id do cliente) e `role: "Customer"`. Com esse token o cliente usa as rotas `/api/v1/me/...` da API (consultar as próprias OS e aprovar ou recusar orçamento).

## Decisões

Decididas pelo usuário em 2026-12-26, no início do ticket 45:

1. **Mesma resposta (401) para CPF inexistente e para cliente inativo.** Assim a function não revela se um CPF tem cadastro, a mesma preocupação da consulta pública da API. Só os logs distinguem os dois casos. Rejeitado: 404 para inexistente e 403 para inativo, que daria mensagens mais claras ao cliente mas permitiria descobrir quais CPFs têm cadastro.
2. **Só CPF, sem senha.** É o que o enunciado pede. **Risco conhecido:** qualquer pessoa que saiba o CPF de um cliente consegue o token dele. A mitigação planejada é limitar requisições por IP no API Gateway (ticket 51) e registrar o risco num ADR (ticket 54). Rejeitado: pedir um segundo fator (placa do veículo, código por e-mail), que fugiria do escopo do enunciado.
3. **Token de 15 minutos, sem refresh token.** É o mesmo prazo do token de funcionário. Para renovar basta fazer login com o CPF de novo, então um refresh token só aumentaria a superfície sem ganho real.

Propostas pelo assistente na implementação, seguindo o padrão da API:

4. **CPF só com os 11 dígitos, sem pontuação**, como o campo `document` da API. Quem remove a máscara é o front. CNPJ não faz login: o ticket trata só de pessoa física.
5. **CPF mascarado nos logs** (`***25`, só os dois últimos dígitos). É dado pessoal (LGPD), e os dois últimos dígitos bastam para cruzar um log com uma reclamação.
6. **O mesmo padrão de código da API**, com as limitações do Azure Functions: Clean Architecture em quatro projetos, `Output` como resultado dos use cases, FluentValidation na entrada e o log no formato `[{CorrelationId}] | ...`. O `correlationId` vem no corpo da requisição, como em toda rota de escrita da API. As diferenças estão em [Estrutura](#estrutura).

Já fechadas no refinamento da Fase 3 (backlog da API, ticket 45):

- **O Terraform da Function App fica neste repo.** O deploy cria a infra e publica o código. Rejeitado: o repo `infra-k8s`, que é do cluster.
- **A chave do JWT é compartilhada pelo Azure Key Vault**, lida pela function e pelo pipeline da API. Rejeitado: um segredo da organização no GitHub copiado à mão a cada `apply`.

**Pendentes neste ticket:**

- Login próprio no banco, só com leitura na tabela `Customers`. Localmente a function usa o mesmo login da API.
- Retry na conexão com o banco. O Azure SQL free leva até cerca de 1 minuto para sair do auto-pause.

## Estrutura

```
src/
  Fiap.AutoRepair.Auth.Domain          modelo de leitura do cliente
  Fiap.AutoRepair.Auth.Application     use case, Output, interfaces de repositório e de token
  Fiap.AutoRepair.Auth.Infrastructure  acesso ao banco (Microsoft.Data.SqlClient) e emissão do JWT
  Fiap.AutoRepair.Auth.Function        HTTP trigger, validação e mapeamento da requisição, DI
tests/
  Fiap.AutoRepair.Auth.UnitTests
```

Diferenças em relação à API:

- **Sem EF Core.** A function só lê três colunas de uma tabela. Uma query parametrizada com `Microsoft.Data.SqlClient` evita o custo de inicialização do EF num ambiente com cold start. O schema continua sendo do `db/init.sql` da API, e este repo não cria nem altera tabelas.
- **Sem Serilog.** O host do Azure Functions já coleta o `ILogger` padrão. A observabilidade fica para o ticket 46.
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

## Testes

```bash
dotnet test Fiap.AutoRepair.Auth.slnx
```

## CI

Mesmo desenho da API:

- **`ci-tests.yml`**: workflow reutilizável com build e testes. Gera os checks `CI / Build` e `CI / Unit Tests`.
- **`ci-pull-request.yml`**: roda em todo PR para `develop` ou `main`.
- **`ci-develop.yml`**: roda no push na `develop` e, se passar, abre automaticamente o PR `develop` → `main`.

O deploy (`ci-main.yml`) chega com o Terraform da Function App.
