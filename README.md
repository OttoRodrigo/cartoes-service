# cartoes-service

## Responsabilidade do serviço

O `cartoes-service` emite os cartões de crédito de um cliente a partir de uma proposta já calculada. Ele consome o evento `PropostaGerada` da fila `cartoes-proposta-gerada`, grava os cartões no banco `cartoes_db` (PostgreSQL) e expõe a consulta `GET /api/v1/cartoes/{clienteId}`. Ele não publica nenhum evento. O serviço faz parte de um fluxo de três serviços (`clientes-service`, `propostas-service` e `cartoes-service`) descrito no fluxograma abaixo.

## Fluxograma

![Fluxograma da solução](docs/fluxograma.png)

O arquivo editável está em [`docs/fluxograma.drawio`](docs/fluxograma.drawio) (abra em https://app.diagrams.net). A imagem acima é a exportação do mesmo diagrama.

## Pré-requisitos

| Ferramenta | Versão | Observação |
|---|---|---|
| SDK .NET | 10.0 | Versão usada: 10.0.404 (`dotnet --version`). |
| PostgreSQL | 18 (obrigatória) | Porta **5433** neste ambiente (a 5432 está ocupada pelo PostgreSQL 17). |
| RabbitMQ Server + Erlang/OTP | RabbitMQ 3.13 com Erlang/OTP compatível | Plugin `rabbitmq_management` habilitado (painel em http://localhost:15672). |

A instalação nativa do PostgreSQL e do RabbitMQ, o script `infra/init-db.sql` (que cria `cartoes_db`) e a verificação dos serviços do Windows estão no README do `clientes-service`. Este README assume que essa infraestrutura já está ativa.

## Execução local

1. Confirme que PostgreSQL e RabbitMQ estão ativos e que o banco `cartoes_db` existe:

   ```powershell
   Get-Service postgresql*, RabbitMQ
   Test-NetConnection localhost -Port 5433
   Test-NetConnection localhost -Port 5672
   ```

2. Crie a configuração local a partir do exemplo (o arquivo `appsettings.Development.json` está no `.gitignore` e não deve ser versionado):

   ```powershell
   Copy-Item src/Cartoes.Api/appsettings.Development.json.example src/Cartoes.Api/appsettings.Development.json
   ```

3. Edite `src/Cartoes.Api/appsettings.Development.json` e troque `<usuario>` e `<senha>` pelas credenciais do seu PostgreSQL e do seu RabbitMQ. Como alternativa, use variáveis de ambiente (veja a tabela abaixo), por exemplo na sessão atual:

   ```powershell
   $env:ConnectionStrings__Postgres = "Host=localhost;Port=5433;Database=cartoes_db;Username=<usuario>;Password=<senha>"
   $env:RabbitMq__Username = "<usuario-rabbitmq>"
   $env:RabbitMq__Password = "<senha-rabbitmq>"
   ```

4. Compile a solução:

   ```powershell
   dotnet build
   ```

5. Inicie a API. No ambiente `Development` as migrations do EF Core são aplicadas automaticamente na inicialização:

   ```powershell
   $env:ASPNETCORE_ENVIRONMENT = "Development"
   $env:ASPNETCORE_URLS = "http://localhost:5003"
   dotnet run --project src/Cartoes.Api --no-launch-profile
   ```

6. Em outro terminal, verifique que o serviço responde. Um cliente sem cartões retorna `200` com lista vazia:

   ```powershell
   Invoke-RestMethod http://localhost:5003/api/v1/cartoes/00000000-0000-0000-0000-000000000001
   ```

   O Swagger fica em http://localhost:5003/swagger.

## Variáveis de ambiente

O serviço usa a configuração do ASP.NET Core. Em variáveis de ambiente, `:` é escrito como `__`. Os valores abaixo são exemplos; nenhum é um segredo real.

| Variável | Finalidade | Obrigatória | Exemplo |
|---|---|---|---|
| `ConnectionStrings__Postgres` | Connection string do banco `cartoes_db`. | Sim | `Host=localhost;Port=5433;Database=cartoes_db;Username=<usuario>;Password=<senha>` |
| `RabbitMq__Host` | Host do RabbitMQ. | Não (padrão `localhost`) | `localhost` |
| `RabbitMq__Username` | Usuário de conexão ao RabbitMQ. | Sim | `<usuario-rabbitmq>` |
| `RabbitMq__Password` | Senha do usuário do RabbitMQ. | Sim | `<senha-rabbitmq>` |
| `ASPNETCORE_ENVIRONMENT` | Ambiente da aplicação. Em `Development` aplica as migrations ao iniciar e o `launchSettings.json` usa `Development`. | Não | `Development` |
| `ASPNETCORE_URLS` | URL de escuta. Fixa a porta (use `http://localhost:5003`). | Não | `http://localhost:5003` |

Se `ConnectionStrings__Postgres`, `RabbitMq__Username` ou `RabbitMq__Password` estiverem ausentes, o serviço falha na inicialização com `InvalidOperationException`.

## Endpoints

### GET /api/v1/cartoes/{clienteId}

Lista os cartões emitidos para o cliente, ordenados por `sequencia`. Retorna lista vazia quando não há cartões (cliente Negado ou proposta ainda não processada).

Requisição:

```powershell
Invoke-RestMethod http://localhost:5003/api/v1/cartoes/3f2b8c1e-5d4a-4b7e-9a10-2c6f1e8d7a55
```

Resposta de sucesso (`200 OK`):

```json
[
  { "id": "b1e0c9a2-7f64-4f0e-8a31-5d9c2e4f6a01", "sequencia": 1, "limite": 5000.00, "emitidoEm": "2026-12-08T18:30:12.114Z" },
  { "id": "0d7a4e55-91c2-4b8f-a6d3-3e1f7b2c9a02", "sequencia": 2, "limite": 5000.00, "emitidoEm": "2026-12-08T18:30:12.114Z" }
]
```

Resposta de erro de validação (`400 Bad Request`, `clienteId` que não é GUID):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Requisicao invalida.",
  "status": 400,
  "errors": { "clienteId": ["O clienteId informado nao e um GUID valido."] }
}
```

Outros erros: `503 Service Unavailable` (ProblemDetails) quando o banco está inacessível e `500` (ProblemDetails) para falhas inesperadas.

## Eventos

### Consumidos

| Evento | Direção | Fila | Observação |
|---|---|---|---|
| `PropostaGerada` | Consumido | `cartoes-proposta-gerada` | DLQ: `cartoes-proposta-gerada_error`. Publicado pelo `propostas-service`. |

Payload (o contrato é o record `Credito.Contratos.PropostaGerada`; o MassTransit o envia dentro de um envelope e a exchange se chama `Credito.Contratos:PropostaGerada`):

```json
{
  "clienteId": "3f2b8c1e-5d4a-4b7e-9a10-2c6f1e8d7a55",
  "score": 720,
  "status": "Aprovado",
  "limitePorCartao": 5000.00,
  "quantidadeCartoes": 2
}
```

### Publicados

nenhum

Cada serviço mantém sua própria cópia do contrato em `src/Cartoes.Infrastructure/Mensageria/Contratos/PropostaGerada.cs`. A desserialização casa por nome de propriedade e a exchange é nomeada por `Namespace:NomeDoTipo`. Por isso o namespace `Credito.Contratos` e o nome do record precisam ser iguais em todos os serviços; alterar o contrato exige atualizar as três cópias. Propriedades opcionais novas são compatíveis, pois campos desconhecidos são ignorados.

## Decisões técnicas

- **MassTransit/RabbitMQ.** A comunicação entre os serviços é assíncrona por eventos, o que desacopla a emissão de cartões do cadastro. O MassTransit cria exchange, fila e DLQ por convenção, e a fila `cartoes-proposta-gerada` é durável: se o serviço estiver parado, as mensagens ficam retidas e são entregues na volta.
- **PostgreSQL com EF Core.** Cada serviço tem seu próprio banco (`cartoes_db`), sem acesso a dados de outros serviços. O EF Core com Npgsql fornece migrations versionadas (`src/Cartoes.Infrastructure/Migrations`) aplicadas automaticamente em `Development`.
- **Retry.** O consumidor usa `UseMessageRetry` com 3 retentativas e intervalos de 1 s, 2 s e 4 s. Isso absorve falhas transitórias (por exemplo, banco indisponível por alguns segundos) sem intervenção manual.
- **DLQ.** Se as 3 retentativas falharem, o MassTransit move a mensagem para a fila `cartoes-proposta-gerada_error`, preservando o corpo original e a exceção nos headers. Nenhuma mensagem é perdida e é possível reprocessá-la depois de corrigir a causa.
- **Idempotência.** Antes de emitir, o handler verifica se já existem cartões para o `ClienteId` e, se existirem, não faz nada. Além disso, o índice único (`ClienteId`, `Sequencia`) em `Cartoes` impede a duplicidade em caso de corrida. Assim, reprocessar a mesma mensagem não aumenta a quantidade de cartões.
- **Premissa: emissão de cartões.** O enunciado diz "até 2 cartões". O serviço emite exatamente o número informado na proposta, e a faixa de score 501 a 1000 do `propostas-service` sempre informa 2 cartões de R$ 5.000,00. A faixa 101 a 500 informa 1 cartão de R$ 1.000,00. Quantidade fora de 1 a 2 ou limite menor ou igual a zero em uma proposta Aprovada gera `PropostaInvalidaException`, que segue para retry e DLQ.
- **Proposta Negada.** Status `Negado` (faixa 0 a 100) não emite cartão algum e a mensagem é considerada processada com sucesso, sem retry nem DLQ. Um status desconhecido é inválido e vai para a DLQ.
- **Premissas de score.** O cálculo do score, as faixas e os dados simulados (`DadosScore`, derivados do CPF) pertencem ao `propostas-service` e estão documentados no README dele. Este serviço apenas recebe o resultado na `PropostaGerada`. Em produção, os dados de score viriam de um serviço externo.

## Testes

A partir da raiz do repositório:

```powershell
dotnet test
```

Resultado esperado: código de saída 0, 0 falhos e 0 ignorados. Na última execução: `Aprovado! – Com falha: 0, Aprovado: 24, Ignorado: 0, Total: 24`. Os testes cobrem quantidade e limite por faixa, proposta Negada, idempotência da emissão e o endpoint de consulta, e não exigem PostgreSQL nem RabbitMQ ativos.

## Inspecionar filas e DLQ no RabbitMQ

1. Abra http://localhost:15672 e entre com o usuário do RabbitMQ (por exemplo `<usuario-rabbitmq>`; o usuário padrão de instalação é `guest`, que só funciona a partir de `localhost`) e a senha que você definiu.
2. Abra a aba **Queues and Streams**. As filas deste serviço são:
   - `cartoes-proposta-gerada`: fila de entrada. A coluna **Ready** deve voltar a 0 em poucos segundos.
   - `cartoes-proposta-gerada_error`: a DLQ, onde ficam as mensagens mortas.
3. Clique em `cartoes-proposta-gerada_error`, abra **Get messages**, escolha `Ack mode: Nack message requeue true` e clique em **Get Message(s)**. O corpo é o JSON original e os headers `MT-Fault-*` trazem a exceção e a mensagem de erro.
4. Para reprocessar, corrija a causa e use **Move messages** (shovel) na DLQ de volta para a fila `cartoes-proposta-gerada`, ou publique a mensagem de novo.

### Roteiro de falha permanente

O roteiro `scripts/forcar-falha-permanente.ps1` publica na fila `cartoes-proposta-gerada`, pela API de gerenciamento do RabbitMQ, uma `PropostaGerada` Aprovada com `quantidadeCartoes` igual a 3 (inválida). Ele lê as credenciais de variáveis de ambiente:

```powershell
$env:RabbitMq__Username = "<usuario-rabbitmq>"
$env:RabbitMq__Password = "<senha-rabbitmq>"
pwsh scripts/forcar-falha-permanente.ps1   # ou: powershell -File scripts/forcar-falha-permanente.ps1
```

Resultado esperado: com o serviço em execução, após cerca de 7 s (1 s + 2 s + 4 s) a fila `cartoes-proposta-gerada_error` tem exatamente 1 mensagem e os logs do serviço mostram quatro avisos `Falha ao processar PropostaGerada` (a execução inicial e as 3 retentativas), com `Tentativa` de 1 a 4.

O script aceita o parâmetro opcional `-ClienteId <guid>` (padrão: um GUID novo) e a fila precisa existir, ou seja, o serviço deve ter sido iniciado ao menos uma vez. Em Windows PowerShell 5.1, use `powershell -File scripts/forcar-falha-permanente.ps1`.

Para verificar: abra http://localhost:15672, aba **Queues and Streams**, e confirme que `cartoes-proposta-gerada_error` tem 1 mensagem (em **Get messages**, o corpo é o JSON original e o header `MT-Fault-Message` traz a exceção) e que `cartoes-proposta-gerada` tem 0. A tabela `Cartoes` não deve ter linhas do `clienteId` informado. Depois, descarte a mensagem de teste com **Purge Messages** na DLQ.

### Roteiro de serviço parado (retenção das mensagens)

O roteiro `scripts/testar-retencao-cartoes-parado.ps1` mostra que a fila durável `cartoes-proposta-gerada` retém as `PropostaGerada` enquanto o `cartoes-service` está parado. Pré-requisitos: PostgreSQL, RabbitMQ, `clientes-service` (porta 5001) e `propostas-service` (porta 5002) em execução, e o `cartoes-service` iniciado ao menos uma vez (a fila precisa existir e estar vazia).

```powershell
$env:RabbitMq__Username = "<usuario-rabbitmq>"
$env:RabbitMq__Password = "<senha-rabbitmq>"
pwsh scripts/testar-retencao-cartoes-parado.ps1   # ou: powershell -File scripts/testar-retencao-cartoes-parado.ps1
```

Passos: o roteiro pede para parar o `cartoes-service`, cadastra 3 clientes com CPFs válidos gerados na hora, lê `messages_ready` da fila pela API de gerenciamento (espera 3), pede para reiniciar o serviço e mede o tempo até a fila esvaziar (limite de 30 s). Por fim compara `GET /api/v1/cartoes/{clienteId}` com a quantidade e o limite da proposta de cada cliente. O código de saída é 0 quando tudo confere.

Para rodar sem intervenção manual, informe `-ProjetoCartoes <caminho do Cartoes.Api.csproj>` (o serviço já deve estar compilado). O roteiro para o processo na porta 5003 e o reinicia com `dotnet run --no-build --no-launch-profile`, herdando as variáveis de ambiente da sessão; pare esse processo ao terminar. Parâmetros opcionais: `-ClientesUrl`, `-PropostasUrl`, `-CartoesUrl`, `-ApiUrl`, `-QuantidadeClientes` e `-LimiteEsvaziarSegundos`.

Os clientes, propostas e cartões criados ficam nos bancos; remova-os ao terminar o teste.

## Próximos passos

Itens ainda não implementados, que podem ser a evolução do serviço:

- Health checks (`/health`) para banco e broker.
- Correlation id nas requisições e logging estruturado.
- `Dockerfile`, `docker-compose` e pipeline de CI.
- Testes de integração com Testcontainers.
- Fixar as versões dos pacotes NuGet.
- O Swagger fica ativo em todos os ambientes, e as migrations automáticas rodam só em `Development`.
