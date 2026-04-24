# ADR 0003 — Single-project organizado por features

- **Status**: Aceito
- **Data**: 2026-04-20

## Contexto

Projetos ASP.NET Core costumam adotar uma de três estratégias:

1. **Clean / Onion** com 4+ projetos: `Domain`, `Application`, `Infrastructure`, `Api`.
2. **N-Layer** com 3 projetos: `Api`, `Application/Services`, `Infrastructure/Data`.
3. **Single-project** organizado por features (Vertical Slice / "Features folder").

Para um projeto de estudo de ~15 arquivos de código, as opções 1 e 2 adicionam mais ritual do que valor.

## Decisão

Adotar **single-project** em `HangfireStudy.Api` com duas pastas-raiz:

- `Features/<area>/` — casos de uso (controllers + services + DTOs do mesmo domínio juntos).
- `Infrastructure/<capability>/` — implementações técnicas (EF, Hangfire, SignalR, Auth, Storage).
- `Common/` — infraestrutura cross-cutting (exceções, middleware).

Regra de dependência única: `Features` pode depender de `Infrastructure`; o contrário nunca.

## Justificativa

- **Localidade**: tudo que é "Jobs" mora em `Features/Jobs/`. Zero hunting entre projetos.
- **Baixo ritual**: não precisamos de MediatR, DTOs de "Application layer" vs "Api layer", etc.
- **Facilidade de refatoração**: se um feature crescer a ponto de justificar, promovemos ele para um projeto próprio sem dor.
- **Educacional**: quem estuda o código vê claramente "aqui entra uma requisição, aqui sai um job para o Hangfire".

## Consequências

**Positivas**:
- Menos arquivos/namespaces para navegar.
- Onboarding rápido.
- Compila e roda em segundos.

**Negativas / quando repensar**:
- Se o projeto crescer para múltiplos contextos (ex.: jobs **e** pagamentos **e** notificações), Vertical Slice ainda escala, mas fazer o isolamento virar projetos separados pode ajudar na disciplina.
- A regra "Features não importa Infrastructure concreta" tem que ser defendida no code review — não há um compilador separando camadas.

## Alternativas rejeitadas (para este escopo)

- **Clean Architecture completa**: útil em sistemas grandes com vários entry points; aqui só teríamos "anemic layers" que mapeiam 1:1 entre si.
- **N-Layer clássico**: separa `Services` de `Api`, mas para 2 casos de uso a camada de serviço só passa dados adiante.
