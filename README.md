# Fintech Ledger API

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-4169E1?logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![License](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)

API de ledger financeiro construída com .NET 10, PostgreSQL e arquitetura
Vertical Slice. O projeto demonstra partidas dobradas, idempotência,
concorrência otimista, estornos append-only e testes de integração com banco
real via Testcontainers.

## Principais características

- Valores monetários armazenados como `decimal`/`numeric(21,2)`, nunca como ponto flutuante.
- Partidas dobradas: toda transação exige `SUM(DEBIT) = SUM(CREDIT)`.
- Ledger append-only: correções geram uma nova transação de estorno.
- Idempotência por `idempotencyKey`.
- Prevenção de overdraft em contas `LIABILITY`.
- Concorrência otimista nos saldos através da coluna `version`.
- Suporte multi-moeda com códigos ISO 4217.
- Respostas de erro no formato RFC 7807 ProblemDetails.
- OpenAPI 3.1 e documentação interativa com Scalar.

## Tecnologias

| Área | Tecnologia |
|---|---|
| Runtime | .NET 10 / C# 14 |
| API | ASP.NET Core Minimal APIs + Carter |
| Arquitetura | Vertical Slice Architecture |
| Mensageria interna | MediatR |
| Validação | FluentValidation |
| Result pattern | ErrorOr |
| Persistência | Entity Framework Core + Npgsql |
| Banco de dados | PostgreSQL 17 |
| Documentação | OpenAPI 3.1 + Scalar |
| Testes | xUnit, FluentAssertions, NSubstitute e Testcontainers |

## Arquitetura

Cada caso de uso é uma slice autocontida. Endpoints não acessam o banco
diretamente: enviam commands ou queries ao MediatR, passam pelo comportamento
de validação e recebem um `ErrorOr<T>` convertido em resposta HTTP.

```mermaid
flowchart LR
    Client["Cliente HTTP"] --> Endpoint["Carter Endpoint"]
    Endpoint --> Mediator["MediatR"]
    Mediator --> Validation["ValidationBehavior + FluentValidation"]
    Validation --> Handler["Slice Handler"]
    Handler --> EF["EF Core / Npgsql"]
    EF --> PostgreSQL[(PostgreSQL 17)]
    Handler --> Result["ErrorOr<T>"]
    Result --> Problem["JSON ou RFC 7807 ProblemDetails"]
```

Estrutura resumida:

```text
src/
  FintechLedger.Api/
    Features/
      Accounts/
      Transactions/
    Common/
    Database/
  FintechLedger.Domain/
    Entities/
    Enums/
tests/
  FintechLedger.Tests.Unit/
  FintechLedger.Tests.Integration/
docs/
  openapi.yaml
```

## Modelo de dados

```mermaid
erDiagram
    ACCOUNTS ||--|| BALANCES : possui
    ACCOUNTS ||--o{ ENTRIES : recebe
    TRANSACTIONS ||--|{ ENTRIES : contém

    ACCOUNTS {
        uuid id PK
        varchar external_id
        varchar name
        varchar type
        varchar currency
        varchar status
        jsonb metadata
        timestamptz created_at
        timestamptz updated_at
    }

    BALANCES {
        uuid account_id PK
        varchar currency
        numeric available
        numeric on_hold
        numeric total_debits
        numeric total_credits
        bigint version
        timestamptz updated_at
    }

    TRANSACTIONS {
        uuid id PK
        varchar idempotency_key UK
        varchar type
        text description
        varchar status
        jsonb metadata
        timestamptz created_at
        timestamptz committed_at
        timestamptz voided_at
    }

    ENTRIES {
        uuid id PK
        uuid transaction_id FK
        uuid account_id FK
        varchar direction
        numeric amount
        varchar currency
        timestamptz created_at
    }
```

## Partidas dobradas

Uma transação só é válida quando o total de débitos é igual ao total de
créditos. Os valores são sempre positivos; a direção é representada por
`DEBIT` ou `CREDIT`.

Cada transação precisa de **pelo menos duas entries**, mas não necessariamente
apenas duas. Uma entry representa um lançamento em uma conta. A API aceita
qualquer quantidade de entries desde que:

- exista pelo menos uma entry de débito e uma de crédito;
- `SUM(DEBIT) = SUM(CREDIT)`;
- todos os `amounts` sejam maiores que zero e tenham no máximo duas casas decimais;
- todas as entries usem a mesma moeda;
- a moeda de cada entry corresponda à moeda da respectiva conta;
- todas as contas envolvidas existam e estejam `ACTIVE`.

O débito não significa sempre "retirar dinheiro", e o crédito não significa
sempre "adicionar dinheiro". O efeito depende do tipo contábil da conta:

| Tipo de conta | Exemplo no ledger | Aumenta com | Diminui com |
|---|---|---|---|
| `ASSET` | Dinheiro da fintech no banco | `DEBIT` | `CREDIT` |
| `EXPENSE` | Tarifas e custos pagos | `DEBIT` | `CREDIT` |
| `LIABILITY` | Saldo que a fintech deve ao cliente | `CREDIT` | `DEBIT` |
| `REVENUE` | Receita de tarifas | `CREDIT` | `DEBIT` |
| `EQUITY` | Patrimônio líquido | `CREDIT` | `DEBIT` |

Por isso, a carteira de um cliente normalmente é uma conta `LIABILITY`: o
saldo nela representa uma obrigação da fintech com o cliente.

### Exemplo com duas entries: PIX recebido

Exemplo: entrada de R$ 150,50, representada como `150.50`:

| Conta | Direção | Amount |
|---|---:|---:|
| Conta de liquidação (`ASSET`) | `DEBIT` | `150.50` |
| Carteira do cliente (`LIABILITY`) | `CREDIT` | `150.50` |

```text
SUM(DEBIT)  = 150.50
SUM(CREDIT) = 150.50
```

O `DEBIT` aumenta o ativo mantido no banco, enquanto o `CREDIT` aumenta o
valor devido ao cliente. A transação registra simultaneamente os dois lados do
mesmo evento financeiro.

### Exemplo com três entries: pagamento com tarifa

Uma transação também pode dividir um dos lados entre várias contas. Neste
exemplo, o cliente paga R$ 102,00: R$ 100,00 são liquidados e R$ 2,00 viram
receita de tarifa.

| Conta | Direção | Amount |
|---|---:|---:|
| Carteira do cliente (`LIABILITY`) | `DEBIT` | `102.00` |
| Conta de liquidação (`ASSET`) | `CREDIT` | `100.00` |
| Receita de tarifas (`REVENUE`) | `CREDIT` | `2.00` |

```text
SUM(DEBIT)  = 102.00
SUM(CREDIT) = 100.00 + 2.00 = 102.00
```

### Como o saldo é calculado

Para cada conta afetada, a API acumula `totalDebits` e `totalCredits` e calcula
a alteração em `available` conforme o tipo da conta:

```text
ASSET e EXPENSE:                 available += debits - credits
LIABILITY, REVENUE e EQUITY:     available += credits - debits
```

`totalDebits` e `totalCredits` são totais históricos. Eles nunca diminuem,
inclusive após um estorno, pois o estorno adiciona novas entries na direção
oposta. O campo `onHold` faz parte do modelo de saldo, mas a versão atual da
API ainda não possui operações de bloqueio ou liberação de valores.

### Estornos e imutabilidade

Um estorno não apaga nem altera as entries originais. A API cria uma nova
transação `ADJUSTMENT` com as direções invertidas e marca a transação original
como `VOIDED`.

Esse comportamento mantém uma trilha de auditoria completa. Se o estorno
fizer uma conta `LIABILITY` ficar negativa, ele é rejeitado por saldo
insuficiente.

### Idempotência, atomicidade e concorrência

- `idempotencyKey` identifica unicamente uma criação de transação. Repetir a
  mesma chave retorna a transação existente sem duplicar entries ou saldos.
- A transação, suas entries e todas as alterações de saldo são persistidas
  atomicamente: ou tudo é confirmado, ou nada é aplicado.
- Cada saldo possui uma coluna `version`. Alterações concorrentes com uma
  versão desatualizada são rejeitadas com `409 Conflict`.
- Contas `LIABILITY` não podem ficar com saldo `available` negativo.

### Multi-moeda

Contas podem usar moedas diferentes, como `BRL`, `USD` e `EUR`, mas uma única
transação deve conter entries de apenas uma moeda. A API não realiza conversão
cambial; uma operação de câmbio precisa ser modelada por operações próprias
que preservem o balanceamento de cada moeda.

## Pré-requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) ou Docker Engine
- Opcional: `dotnet-ef` para operações manuais com migrations

```bash
dotnet tool install --global dotnet-ef
```

## Como rodar

1. Inicie o PostgreSQL:

```bash
docker compose up -d postgres
```

2. Restaure e execute a API:

```bash
dotnet restore
dotnet run --project src/FintechLedger.Api
```

Em Development, a aplicação executa automaticamente as migrations existentes.

Serviços locais:

- API: `http://localhost:5179`
- Scalar: `http://localhost:5179/scalar`
- OpenAPI gerado: `http://localhost:5179/openapi/v1.json`
- OpenAPI versionado: [`docs/openapi.yaml`](docs/openapi.yaml)

Para sobrescrever a conexão sem alterar arquivos:

```powershell
$env:ConnectionStrings__Database="Host=localhost;Port=5432;Database=fintechledger;Username=postgres;Password=postgres"
dotnet run --project src/FintechLedger.Api
```

## Endpoints

| Método | Rota | Descrição |
|---|---|---|
| `POST` | `/api/v1/accounts` | Criar conta e balance zerado |
| `GET` | `/api/v1/accounts` | Listar e filtrar contas |
| `GET` | `/api/v1/accounts/{id}` | Buscar conta por ID |
| `GET` | `/api/v1/accounts/{id}/balance` | Consultar saldo |
| `GET` | `/api/v1/accounts/{id}/statement` | Consultar extrato paginado |
| `PATCH` | `/api/v1/accounts/{id}/status` | Alterar status da conta |
| `POST` | `/api/v1/transactions` | Criar transação double-entry |
| `GET` | `/api/v1/transactions` | Listar e filtrar transações |
| `GET` | `/api/v1/transactions/{id}` | Buscar transação com entries |
| `POST` | `/api/v1/transactions/{id}/void` | Criar estorno |

## Exemplos de uso

Criar uma conta:

```bash
curl -X POST http://localhost:5179/api/v1/accounts \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Carteira do cliente",
    "type": "LIABILITY",
    "currency": "BRL",
    "externalId": "customer-123",
    "metadata": {
      "segment": "retail"
    }
  }'
```

Criar uma transação:

```bash
curl -X POST http://localhost:5179/api/v1/transactions \
  -H "Content-Type: application/json" \
  -d '{
    "idempotencyKey": "pix-e2e-20260611-0001",
    "type": "PIX_IN",
    "description": "PIX recebido",
    "entries": [
      {
        "accountId": "11111111-1111-1111-1111-111111111111",
        "direction": "DEBIT",
        "amount": 150.50,
        "currency": "BRL"
      },
      {
        "accountId": "22222222-2222-2222-2222-222222222222",
        "direction": "CREDIT",
        "amount": 150.50,
        "currency": "BRL"
      }
    ]
  }'
```

Listar transações de uma conta:

```bash
curl "http://localhost:5179/api/v1/transactions?accountId=22222222-2222-2222-2222-222222222222&page=1&pageSize=20"
```

Estornar uma transação:

```bash
curl -X POST http://localhost:5179/api/v1/transactions/33333333-3333-3333-3333-333333333333/void
```

## Testes

Os testes de integração iniciam um PostgreSQL 17 isolado via Testcontainers,
aplicam as migrations e encerram o container ao final.

```bash
dotnet test
```

Execução separada:

```bash
dotnet test tests/FintechLedger.Tests.Unit/FintechLedger.Tests.Unit.csproj
dotnet test tests/FintechLedger.Tests.Integration/FintechLedger.Tests.Integration.csproj
```

A suíte cobre validações, paginação, ProblemDetails, double-entry,
idempotência concorrente, optimistic concurrency, overdraft, imutabilidade e
estornos concorrentes.

## Decisões financeiras

- `amount`, `available`, `onHold`, `totalDebits` e `totalCredits` usam
  `numeric(21,2)` no PostgreSQL e `decimal` no C#.
- Valores monetários são enviados na unidade principal da moeda com no máximo
  duas casas decimais, por exemplo `150.50` para R$ 150,50.
- Timestamps são UTC e armazenados como `timestamptz`.
- Contas `LIABILITY` não podem ficar com `available` negativo.
- Toda atualização de saldo compara e incrementa `version`.
- Entries usam valores positivos; nunca se representa direção com sinal negativo.
- Metadata flexível é armazenada como `jsonb`.

## Roadmap

- [x] Features de Accounts
- [x] Features de Transactions
- [x] Double-entry, idempotência, concorrência e estornos
- [x] OpenAPI 3.1 e Scalar
- [x] Testes unitários e integração com PostgreSQL real
- [ ] Autenticação e autorização
- [ ] Observabilidade e métricas
- [ ] CI/CD

## Licença

Distribuído sob a licença MIT. Consulte [`LICENSE`](LICENSE).
