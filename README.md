# DotNetAI.Playground — ConsignedPayrollAI

Repositório de estudos práticos sobre **Engenharia de IA no ecossistema .NET**, explorando **RAG (Retrieval-Augmented Generation)**, **Embeddings**, **Agents** e **Tool Calling (Skills)** rodando 100% localmente, sem custo de APIs externas e com total privacidade de dados (LGPD).

O projeto principal (`ConsignedPayrollAI`) é um **Assistente Especialista em Crédito Consignado** (INSS, SIAPE e convênios estaduais) que combina busca vetorial nativa em banco de dados com cálculos financeiros determinísticos em C#.

---

## Arquitetura da Solução

A solução foi desenhada seguindo **Clean Architecture** e princípios **SOLID**, separando o raciocínio probabilístico da IA (interpretação de intenções) da execução determinística do código C# (cálculos financeiros exatos e persistência).

```text
[Pergunta do Usuário]
        │
        ▼
┌─────────────────────────────────────────────────────────────┐
│ 1. Embeddings (nomic-embed-text)                            │
│    Converte a pergunta em vetor de 768 dimensões            │
└───────┬─────────────────────────────────────────────────────┘
        │
        ▼
┌─────────────────────────────────────────────────────────────┐
│ 2. Busca Vetorial Nativa (SQL Server 2025 + EF Core 10)     │
│    Calcula VECTOR_DISTANCE('cosine') direto no banco        │
└───────┬─────────────────────────────────────────────────────┘
        │
        ▼
┌─────────────────────────────────────────────────────────────┐
│ 3. Agente LLM (llama3.2 + Microsoft.Extensions.AI)          │
│    Aplica guardrails e decide se aciona uma Skill C#        │
└───────┬─────────────────────────────────────────────────────┘
        │
        ├──► [Skill] CalculateAvailableMargin (Margem Livre)
        └──► [Skill] SimulatePriceLoan (Tabela Price)
```

---

## Estrutura do Projeto (`ConsignedPayrollAI`)

```text
DotNetAI.Playground/
├── docker-compose.yml         # Container do SQL Server 2025 Developer (porta 1434)
└── ConsignedPayrollAI/
    ├── Domain/
    │   ├── Entities/          # Entidade PayrollLoanRule com SqlVector<float>
    │   └── Interfaces/        # Contrato de repositório (IPayrollLoanRulesRepository)
    ├── Application/
    │   ├── Skills/            # Funções C# expostas ao agente (PayrollLoanSkills)
    │   └── Services/          # Orquestração de RAG + Guardrails + LLM
    ├── Infrastructure/
    │   └── Data/              # EF Core 10, DbContext e busca via VECTOR_DISTANCE
    └── Program.cs             # Composition Root (Injeção de Dependência e UI Console)
```

---

## Stack Tecnológica

* **Plataforma:** .NET 10 (C#)
* **Abstração de IA:** `Microsoft.Extensions.AI` & `OllamaSharp`
* **Modelos Locais (Ollama):**
  * `nomic-embed-text` (Geração de embeddings de 768 dimensões)
  * `llama3.2` (Chat, raciocínio e Function Calling)
* **Banco de Dados & ORM:** SQL Server 2025 (via Docker) + Entity Framework Core 10 com tipo nativo `vector(768)` e `EF.Functions.VectorDistance`

---

## Como Executar Localmente

### Pré-requisitos
* [.NET 10 SDK](https://microsoft.com)
* [Docker Desktop](https://docker.com)
* [Ollama](https://ollama.com) instalado e em execução

### Passo a passo
1. **Baixe os modelos locais no terminal:**
   ```bash
   ollama pull nomic-embed-text
   ollama pull llama3.2
   ```

2. **Clone o repositório e suba o SQL Server 2025 via Docker:**
   ```bash
   git clone https://github.com
   cd DotNetAI.Playground
   docker compose up -d
   ```

3. **Execute a aplicação:**
   ```bash
   cd ConsignedPayrollAI
   dotnet run
   ```
   *(O banco de dados, a tabela com coluna nativa `vector(768)` e a carga inicial de regras são criados automaticamente na primeira execução).*

---

## Exemplos de Testes (RAG + Skills)

* **Busca Vetorial (RAG):** *"Qual a margem e o prazo máximo para servidor federal SIAPE?"*
* **Acionamento de Skill (Cálculo de Margem):** *"Sou aposentado do INSS, ganho R$ 4.200 líquidos e já pago R$ 550 de parcela. Quanto tenho de margem livre?"*
* **Fluxo Combinado (RAG + Skills + Memória):** *"Simule um empréstimo de R$ 12.000 em 72 vezes a 1,66% ao mês e me diga se cabe na margem livre de R$ 920."*



- [01 - SQL Server 2025 via Docker e `VECTOR_DISTANCE` (k-NN)](./docs/01-sql2025-vector-distance.md)
- [02 - Índice DiskANN, `VECTOR_SEARCH` (ANN) e Benchmark](./docs/02-diskann-vector-search.md)
- [03 - Busca Híbrida: Metadados, Vetores e Pontuação Léxica](./docs/03-busca-hibrida.md)
