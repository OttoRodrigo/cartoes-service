<#
.SYNOPSIS
Publica uma PropostaGerada invalida para forcar a falha permanente e a DLQ.

.DESCRIPTION
Publica na fila cartoes-proposta-gerada, pela API de gerenciamento do RabbitMQ
(POST /api/exchanges/%2F/amq.default/publish), uma PropostaGerada Aprovada com
quantidadeCartoes 3 (invalida). O consumidor lanca PropostaInvalidaException em
todas as tentativas e, apos as retentativas de 1 s, 2 s e 4 s, o MassTransit move
a mensagem para cartoes-proposta-gerada_error.

Credenciais vem das variaveis de ambiente RabbitMq__Username e RabbitMq__Password.
Host opcional em RabbitMq__Host (padrao localhost).
#>
[CmdletBinding()]
param(
    [guid] $ClienteId = [guid]::NewGuid(),
    [string] $ApiUrl = 'http://localhost:15672',
    [string] $Fila = 'cartoes-proposta-gerada'
)

$ErrorActionPreference = 'Stop'

$usuario = $env:RabbitMq__Username
$senha = $env:RabbitMq__Password
if ([string]::IsNullOrWhiteSpace($usuario) -or [string]::IsNullOrWhiteSpace($senha)) {
    throw 'Defina as variaveis de ambiente RabbitMq__Username e RabbitMq__Password.'
}

$envelope = [ordered]@{
    messageId   = [guid]::NewGuid().ToString()
    messageType = @('urn:message:Credito.Contratos:PropostaGerada')
    message     = [ordered]@{
        clienteId         = $ClienteId.ToString()
        score             = 720
        status            = 'Aprovado'
        limitePorCartao   = 5000.00
        quantidadeCartoes = 3
    }
}

$corpo = [ordered]@{
    properties       = [ordered]@{
        delivery_mode = 2
        content_type  = 'application/vnd.masstransit+json'
    }
    routing_key      = $Fila
    payload          = ($envelope | ConvertTo-Json -Depth 5 -Compress)
    payload_encoding = 'string'
} | ConvertTo-Json -Depth 5 -Compress

$token = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("${usuario}:${senha}"))
$headers = @{ Authorization = "Basic $token" }

$resposta = Invoke-RestMethod -Method Post -Uri "$ApiUrl/api/exchanges/%2F/amq.default/publish" `
    -Headers $headers -ContentType 'application/json' -Body $corpo

if (-not $resposta.routed) {
    throw "Mensagem nao roteada: a fila '$Fila' nao existe. Inicie o cartoes-service ao menos uma vez."
}

Write-Host "PropostaGerada invalida publicada em '$Fila'. ClienteId=$ClienteId"
Write-Host "Aguarde cerca de 7 s e verifique '${Fila}_error' em $ApiUrl (Queues)."
