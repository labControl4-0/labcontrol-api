# Notificações push — implementação unificada (BE-07)

Este documento explica como as notificações push funcionam depois de juntar as duas implementações que existiam, o que veio de cada uma e o que muda para quem usa a API (app mobile e web).

## 1. Por que houve uma unificação

O mesmo recurso (BE-07, push para o celular) foi implementado duas vezes, em paralelo:

| | Implementação do Carlos (branch `api`, já na `develop`) | Implementação do Gustavo (branch `feature/BE-07-expo-push`) |
|---|---|---|
| Aparelhos | tabela `UserDevices` (nome, plataforma, ativo/inativo, datas) | tabela `PushDevices` (token, plataforma, `RegistrationId`) |
| Envio | `PushNotificationService`: envia na hora, direto para o Expo | `ExpoPushWorker`: fila no banco (`PushDeliveries`), com nova tentativa e recibo |
| Quem dispara | alertas de limite do MQTT (temperatura, vibração, RPM, consumo) | eventos de máquina criados pela API |
| Cadastro | `POST /api/devices { deviceToken, platform, deviceName }` | `POST /api/devices { pushToken, platform }` |
| Remoção | `DELETE /api/devices?token=...` | `DELETE /api/devices { pushToken }` |

As duas usavam a **mesma rota** (`api/devices`) e uma classe com o **mesmo nome** (`DevicesController`). Por isso não podiam entrar juntas. Em vez de descartar uma delas, juntamos as duas: **tudo o que cada uma fazia continua funcionando**, e as notificações passam por um caminho só.

## 2. Como funciona agora

```
App mobile ──POST /api/devices──▶ UserDevices (1 linha por aparelho)
                                          │
Evento criado pela API ─┐                 │
(POST /api/machine-events)                │ aparelhos ativos do dono da planta
                        ├─▶ PushOutbox ───┴──▶ PushDeliveries (fila no banco)
Alerta do MQTT ─────────┘   (enfileira)                │
(leitura acima do limite)                              ▼
                                         ExpoPushWorker (a cada 5 s)
                                                       │
                                       envia ao Expo ──┴─▶ confere o recibo depois
                                                            e grava o resultado
```

1. **Cadastro:** o app registra o token Expo do aparelho em `POST /api/devices`, e ele fica em `UserDevices`.
2. **Evento:** quando surge um evento de máquina, seja pela API ou por um alerta do MQTT, o `PushOutbox` cria uma entrega em `PushDeliveries` para cada aparelho ativo do dono da planta. Isso acontece na mesma transação que grava o evento.
3. **Envio:** o `ExpoPushWorker` lê a fila a cada 5 segundos, envia ao Expo e, 15 minutos depois, consulta o recibo.
4. **Resultado:** cada entrega termina com um `Outcome` (ver seção 5). Quando o Expo responde `DeviceNotRegistered`, o aparelho é **desativado** em `UserDevices`.

## 3. O que veio de cada implementação

| Atividade | Origem |
|---|---|
| Tabela de aparelhos com nome, plataforma, ativo/inativo e datas | Carlos |
| `GET /api/devices` (listar meus aparelhos) | Carlos |
| `POST /api/devices/test-push` (push de teste) | Carlos |
| Alertas de limite do MQTT viram notificação | Carlos |
| Validação do formato do token Expo | Gustavo |
| Um token pertence a uma conta por vez (`RegistrationId`) | Gustavo |
| Fila durável com novas tentativas, recibo e limpeza de token inválido | Gustavo |
| Eventos criados pela API viram notificação | Gustavo |
| Os dois formatos de cadastro e remoção aceitos | junção |
| `PushOutbox`: um único ponto que enfileira, usado pela API e pelo MQTT | junção |

O commit original do Gustavo foi preservado no histórico (merge da branch dele), e as adaptações vieram em commits separados.

## 4. Contrato da rota `/api/devices`

Todas as chamadas exigem `Authorization: Bearer <token>`.

### `GET /api/devices`
Lista os aparelhos **ativos** do usuário. Resposta `200`:
```json
[{ "id": "…", "deviceToken": "ExponentPushToken[…]", "platform": "android", "deviceName": null, "isActive": true, "createdAt": "…", "updatedAt": "…" }]
```

### `POST /api/devices`
Registra ou atualiza o aparelho. **Aceita os dois formatos:**
```json
{ "pushToken": "ExponentPushToken[xxxx]", "platform": "android" }
{ "deviceToken": "ExponentPushToken[xxxx]", "platform": "ios", "deviceName": "Celular do turno" }
```
- O token precisa estar no formato Expo (`ExponentPushToken[...]` ou `ExpoPushToken[...]`). Se não estiver, a resposta é `400 { "message": "Token Expo inválido." }`.
- `platform` é opcional. Quando vem, precisa ser `android` ou `ios`; senão, `400`.
- Se o token já pertence a **outra conta** (o mesmo celular entrou com outro usuário), ele passa para a conta nova com um `RegistrationId` novo. As notificações pendentes da conta anterior deixam de ser entregues.
- Resposta `200` com o aparelho, no mesmo formato do `GET`.

### `DELETE /api/devices`
Desativa o aparelho. O token pode vir:
- na query: `DELETE /api/devices?token=ExponentPushToken[xxxx]`; ou
- no corpo: `{ "pushToken": "…" }` ou `{ "deviceToken": "…" }`.

A resposta é `204`. **É idempotente:** repetir a chamada, ou remover um token que não está cadastrado, também responde `204`.

### `POST /api/devices/test-push`
Envia uma notificação de teste para os aparelhos do usuário, **direto e sem passar pela fila**, pelo `PushNotificationService`. Corpo: `SendPushNotificationDto`.

## 5. Notificações de eventos

**Quais eventos notificam** (`Services/PushCategories.cs`):

| `EventType` do evento | Categoria enviada |
|---|---|
| `failure`, `warning`, `maintenance`, `note` | a própria |
| `ALERTA_TEMPERATURA`, `ALERTA_VIBRACAO`, `ALERTA_RPM`, `ALERTA_CONSUMO` (MQTT) | `warning` |
| qualquer outro | não notifica |

**Conteúdo:** título "Novo aviso no LabControl" e texto "Abra o app para consultar o evento.". O detalhe do alerta (máquina e valor medido) **não vai na notificação**, para não aparecer na tela bloqueada. O app busca o evento pelos dados enviados junto: `{ categoria, avisoId, machineId, origem: "LabControl" }`, no canal Android `machine-alerts`.

**Resultado de cada entrega** (`PushDeliveries.Outcome`):

| Outcome | Significado |
|---|---|
| `accepted_by_provider` | o Expo confirmou o envio no recibo |
| `device_not_registered` | token inválido ou app removido; o aparelho foi desativado |
| `cancelled` | o aparelho ou o evento não existe mais, ou o evento não notifica |
| `provider_rejected` / `invalid_provider_response` | o Expo recusou ou respondeu algo inesperado |
| `send_attempts_exhausted` / `receipt_unavailable` | 5 tentativas sem sucesso |
| vazio | ainda na fila |

A configuração opcional `ExpoPush:AccessToken` (no appsettings ou numa variável de ambiente) envia o token de acesso do Expo, para projetos com envio protegido.

## 6. Banco de dados

| Migration | O que faz |
|---|---|
| `20261125000000_AddExpoPush` (Gustavo) | cria `PushDevices` e `PushDeliveries` |
| `20261128223032_AddDeviceRegistrationId` | adiciona `RegistrationId` em `UserDevices` (um valor distinto por linha existente, gerado com `gen_random_uuid()`), torna o token **único** e indexa `UserId` |

Essas migrations só criam ou alteram estrutura e **não apagam dados**.

- Se houver o **mesmo token cadastrado em duas contas**, o índice único faz a migration falhar com uma mensagem clara. Os dados não são apagados automaticamente.
- **`PushDevices` fica vazia e sem uso.** Os aparelhos agora ficam em `UserDevices`. A tabela não foi apagada porque remover tabelas precisa de decisão da equipe; o modelo `PushDevice` está marcado no código como sem uso.

## 7. O que muda para quem usa a API

| Para | Mudança |
|---|---|
| App mobile (formato `{ pushToken }`) | continua funcionando; o `POST` agora responde `200` com o aparelho, em vez de `204`, e o cliente do app só confere `response.ok` |
| Quem usava `{ deviceToken }` | continua funcionando; o token agora precisa estar no formato Expo |
| Quem usava `DELETE ?token=` | continua funcionando; token não cadastrado responde `204` em vez de `404` |
| Alertas do MQTT | entram na fila: novas tentativas e recibo, sem envio duplicado |

## 8. Como testar localmente

Com a API rodando (`docker compose up -d --build` em `labcontrol-api`), entre e use o token JWT:

```bash
# cadastrar nos dois formatos
curl -X POST localhost:8080/api/devices -H "Authorization: Bearer $JWT" -H "Content-Type: application/json" \
  -d '{"pushToken":"ExponentPushToken[teste-1]","platform":"android"}'
curl -X POST localhost:8080/api/devices -H "Authorization: Bearer $JWT" -H "Content-Type: application/json" \
  -d '{"deviceToken":"ExponentPushToken[teste-2]","platform":"ios","deviceName":"Teste"}'

# evento pela API → entra na fila
curl -X POST localhost:8080/api/machine-events -H "Authorization: Bearer $JWT" -H "Content-Type: application/json" \
  -d '{"machineId":"<id da máquina>","eventType":"warning","message":"teste"}'

# alerta pelo MQTT (temperatura acima de 80 °C) → também entra na fila
docker exec labcontrol_mosquitto mosquitto_pub -h localhost -t lab/machine/metrics \
  -m '{"machineId":"<id da máquina>","temperature":85,"messageId":"teste-1"}'

# remover pelos dois formatos
curl -X DELETE "localhost:8080/api/devices?token=ExponentPushToken%5Bteste-2%5D" -H "Authorization: Bearer $JWT"
curl -X DELETE localhost:8080/api/devices -H "Authorization: Bearer $JWT" -H "Content-Type: application/json" \
  -d '{"pushToken":"ExponentPushToken[teste-1]"}'
```

Para conferir a fila: `select "Outcome", "Attempts" from "PushDeliveries";`. Com tokens de teste, o resultado esperado é `device_not_registered`, que é a resposta real do Expo para um token que não existe.

## 9. Pendências para a equipe

- Decidir se a tabela `PushDevices`, vazia e sem uso, deve ser removida.
- O `test-push` e o `SendPushToAllUsersAsync` ainda enviam direto, sem passar pela fila. Avaliar se devem usar a fila também.
- Confirmar se `warning` é a categoria certa para os alertas de limite do MQTT, ou se algum deve ser `failure`.
