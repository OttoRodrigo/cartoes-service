<#
.SYNOPSIS
Verifica que o RabbitMQ retem as PropostaGerada enquanto o cartoes-service esta parado.

.DESCRIPTION
1. Pede para parar o cartoes-service (ou, com -ProjetoCartoes, para o processo na porta do servico).
2. Cadastra 3 clientes (CPFs validos e novos) pelo clientes-service. O propostas-service gera as
   propostas e publica PropostaGerada em cartoes-proposta-gerada.
3. Le messages_ready da fila pela API de gerenciamento do RabbitMQ e espera 3 mensagens.
4. Aguarda o reinicio do cartoes-service (manual, ou automatico com -ProjetoCartoes) e mede o tempo
   ate a fila esvaziar (limite de 30 s).
5. Confere GET /api/v1/cartoes/{clienteId} contra a proposta de cada cliente.

Pre-requisitos: RabbitMQ, PostgreSQL, clientes-service e propostas-service em execucao, e a fila
cartoes-proposta-gerada ja criada (cartoes-service iniciado ao menos uma vez e sem mensagens nela).

Credenciais do RabbitMQ vem de RabbitMq__Username e RabbitMq__Password (variaveis de ambiente).
Com -ProjetoCartoes, o servico reiniciado herda as variaveis de ambiente desta sessao
(ConnectionStrings__Postgres, RabbitMq__*).
#>
[CmdletBinding()]
param(
    [string] $ClientesUrl = 'http://localhost:5001',
    [string] $PropostasUrl = 'http://localhost:5002',
    [string] $CartoesUrl = 'http://localhost:5003',
    [string] $ApiUrl = 'http://localhost:15672',
    [string] $Fila = 'cartoes-proposta-gerada',
    [int] $QuantidadeClientes = 3,
    [int] $LimiteEsvaziarSegundos = 30,
    # Caminho do Cartoes.Api.csproj. Se informado, o roteiro para e reinicia o servico sozinho.
    [string] $ProjetoCartoes
)

$ErrorActionPreference = 'Stop'

$usuario = $env:RabbitMq__Username
$senha = $env:RabbitMq__Password
if ([string]::IsNullOrWhiteSpace($usuario) -or [string]::IsNullOrWhiteSpace($senha)) {
    throw 'Defina as variaveis de ambiente RabbitMq__Username e RabbitMq__Password.'
}
$token = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("${usuario}:${senha}"))
$headers = @{ Authorization = "Basic $token" }
$portaCartoes = ([uri] $CartoesUrl).Port
$filaUrl = "$ApiUrl/api/queues/%2F/$Fila"

function Get-FilaStatus {
    Invoke-RestMethod -Uri $filaUrl -Headers $headers
}

function Novo-CpfValido {
    $d = 1..9 | ForEach-Object { Get-Random -Minimum 0 -Maximum 10 }
    if (($d | Select-Object -Unique).Count -eq 1) { $d[0] = ($d[0] + 1) % 10 }
    foreach ($tam in 9, 10) {
        $soma = 0
        for ($i = 0; $i -lt $tam; $i++) { $soma += $d[$i] * ($tam + 1 - $i) }
        $resto = ($soma * 10) % 11
        if ($resto -eq 10) { $resto = 0 }
        $d += $resto
    }
    $d -join ''
}

function Parar-Cartoes {
    $conexoes = Get-NetTCPConnection -State Listen -LocalPort $portaCartoes -ErrorAction SilentlyContinue
    foreach ($c in $conexoes) { Stop-Process -Id $c.OwningProcess -Force }
    $limite = (Get-Date).AddSeconds(15)
    while ((Get-NetTCPConnection -State Listen -LocalPort $portaCartoes -ErrorAction SilentlyContinue) -and (Get-Date) -lt $limite) {
        Start-Sleep -Milliseconds 300
    }
}

$processoCartoes = $null

# Passo 0: a fila precisa existir e estar vazia
$estado = Get-FilaStatus
if ($estado.messages -ne 0) {
    throw "A fila '$Fila' ja tem $($estado.messages) mensagem(ns). Esvazie antes de rodar o roteiro."
}

# Passo 1: parar o cartoes-service
if ($ProjetoCartoes) {
    Write-Host "Parando o cartoes-service (porta $portaCartoes)..."
    Parar-Cartoes
} else {
    Read-Host "Pare o cartoes-service (porta $portaCartoes) e pressione Enter"
}
$aindaNoAr = $false
try { Invoke-WebRequest -Uri "$CartoesUrl/swagger/v1/swagger.json" -UseBasicParsing -TimeoutSec 3 | Out-Null; $aindaNoAr = $true } catch { }
if ($aindaNoAr) { throw 'O cartoes-service ainda responde. Pare o servico e rode de novo.' }

# Passo 2: cadastrar os clientes
$clientes = @()
for ($i = 1; $i -le $QuantidadeClientes; $i++) {
    $cpf = Novo-CpfValido
    $corpo = @{ nome = "Cliente Retencao $i"; cpf = $cpf; email = "retencao$i@exemplo.com" } | ConvertTo-Json
    $resp = Invoke-RestMethod -Method Post -Uri "$ClientesUrl/api/v1/clientes" -ContentType 'application/json' -Body $corpo
    $clientes += [pscustomobject]@{ Id = $resp.id; Cpf = $cpf }
    Write-Host "Cliente $i cadastrado: $($resp.id) (CPF $cpf)"
}

# Passo 3: esperar as mensagens na fila (a API de gerenciamento atualiza as estatisticas a cada ~5 s)
$limite = (Get-Date).AddSeconds(40)
do {
    Start-Sleep -Seconds 1
    $estado = Get-FilaStatus
} while ($estado.messages_ready -lt $QuantidadeClientes -and (Get-Date) -lt $limite)
Write-Host "Fila '$Fila' com servico parado: messages_ready=$($estado.messages_ready) consumers=$($estado.consumers)"
$retidas = $estado.messages_ready
$ok = ($retidas -eq $QuantidadeClientes)

# Passo 4: reiniciar o servico e medir o esvaziamento
if ($ProjetoCartoes) {
    Write-Host 'Reiniciando o cartoes-service...'
    $env:ASPNETCORE_URLS = $CartoesUrl
    if (-not $env:ASPNETCORE_ENVIRONMENT) { $env:ASPNETCORE_ENVIRONMENT = 'Development' }
    $processoCartoes = Start-Process -FilePath 'dotnet' -ArgumentList @('run', '--no-build', '--no-launch-profile', '--project', "`"$ProjetoCartoes`"") `
        -PassThru -WindowStyle Hidden
} else {
    Read-Host 'Inicie o cartoes-service e pressione Enter assim que o comando for disparado'
}
$inicio = Get-Date
do {
    Start-Sleep -Seconds 1
    $estado = Get-FilaStatus
    $esvaziou = ($estado.messages -eq 0 -and $estado.consumers -ge 1)
} while (-not $esvaziou -and ((Get-Date) - $inicio).TotalSeconds -lt $LimiteEsvaziarSegundos)
$tempo = [math]::Round(((Get-Date) - $inicio).TotalSeconds, 1)
Write-Host "Fila esvaziada: $esvaziou em $tempo s (limite $LimiteEsvaziarSegundos s)"
if (-not $esvaziou) { $ok = $false }

# Passo 5: conferir cartoes de cada cliente contra a proposta
foreach ($c in $clientes) {
    $proposta = Invoke-RestMethod -Uri "$PropostasUrl/api/v1/propostas/$($c.Id)"
    # O pipe desfaz o array unico que o Windows PowerShell 5.1 devolve para listas JSON.
    $cartoes = @(Invoke-RestMethod -Uri "$CartoesUrl/api/v1/cartoes/$($c.Id)" | ForEach-Object { $_ })
    $esperado = [int] $proposta.quantidadeCartoes
    $limitesOk = @($cartoes | Where-Object { [decimal] $_.limite -ne [decimal] $proposta.limitePorCartao }).Count -eq 0
    $situacao = ($cartoes.Count -eq $esperado -and $limitesOk)
    if (-not $situacao) { $ok = $false }
    Write-Host "Cliente $($c.Id): status=$($proposta.status) esperado=$esperado cartoes=$($cartoes.Count) limite=$($proposta.limitePorCartao) -> $(if ($situacao) {'OK'} else {'FALHOU'})"
}

if ($processoCartoes) { Write-Host "cartoes-service iniciado pelo roteiro (PID $($processoCartoes.Id)). Pare-o ao terminar." }
if ($ok) { Write-Host 'RESULTADO: OK'; exit 0 } else { Write-Host 'RESULTADO: FALHOU'; exit 1 }
