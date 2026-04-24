# ADR 0001 — Substituir RabbitMQ por Hangfire + SignalR

- **Status**: Aceito
- **Data**: 2026-04-20
- **Contexto**: estudo arquitetural

## Contexto

A aplicação anterior usava RabbitMQ para:
1. Enfileirar processamentos pesados (geração de planilhas).
2. Gerenciar prioridades.
3. Retornar resultado ao usuário (a UI ficava fazendo polling).

RabbitMQ é poderoso, mas a complexidade não se justifica neste cenário:
- Um único serviço consumindo da fila.
- Sem necessidade de routing complexo (topic/fanout exchanges).
- A UI precisa de feedback em tempo real — ainda exigia uma segunda camada de comunicação.

## Decisão

Adotar **Hangfire + SignalR**:
- Hangfire para enfileirar jobs em background, gerenciar prioridade (via múltiplas queues), retry automático e observabilidade (Dashboard).
- SignalR para empurrar progresso e eventos ao cliente em tempo real, sem polling.

## Consequências

**Positivas**:
- Uma peça de infra a menos (sem Erlang/RabbitMQ rodando).
- Dashboard nativo com histórico, retries e estatísticas.
- Cancelamento cooperativo via `IJobCancellationToken`.
- SignalR oferece feedback UX imediato que não precisávamos implementar do zero.

**Negativas / trade-offs**:
- Hangfire roda no mesmo processo da API por default; escalar significa mais instâncias compartilhando o storage (precisa pensar em concorrência de workers).
- Para scale-out, SignalR exige **backplane** (Redis / Azure SignalR) — ponto que seria "de graça" se a UI escolhesse polling.
- A priorização é por ordem de queue; não há pesos. Cenários com "30% para low, 70% para default" exigem workarounds.

## Alternativas consideradas

- **Manter RabbitMQ + SignalR**: resolve o feedback, mas mantém a complexidade de infra.
- **Azure Service Bus / AWS SQS**: serviço gerenciado, evita operar broker, mas amarra a cloud e não tem dashboard nativo tão bom.
- **Coravel / Quartz.NET**: bibliotecas in-process, mas não têm dashboard rico nem as abstrações de Hangfire para retry/queueing.
