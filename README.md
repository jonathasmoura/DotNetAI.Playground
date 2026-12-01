# DotNetAI.Playground — ConsignedPayrollAI

Repositório de estudos práticos sobre **Engenharia de IA no ecossistema .NET**, explorando **RAG (Retrieval-Augmented Generation)**, **Embeddings**, **Agents** e **Tool Calling (Skills)** rodando 100% localmente e sem custo de APIs externas.

O projeto principal (`ConsignedPayrollAI`) é um **Assistente Especialista em Crédito Consignado** (INSS, SIAPE e convênios estaduais) que combina busca semântica em regras operacionais com cálculos financeiros determinísticos em C#.

---

## Arquitetura da Solução

O projeto foi desenhado seguindo **Clean Architecture** e princípios **SOLID**, separando o raciocínio probabilístico da IA (interpretação de intenções) da execução determinística do código C# (cálculos financeiros exatos e persistência).

```text
[Pergunta do Usuário]
        │
        ▼
┌───────────────────────────────────────────────────────────┐
│ 1. Embeddings (nomic-embed-text)                          │
│    Converte a pergunta em vetor (float[])                 │
└───────┬───────────────────────────────────────────────────┘
        │
        ▼
┌───────────────────────────────────────────────────────────┐
│ 2. Busca Semântica / RAG (SQL Server + TensorPrimitives)  │
│    Calcula Similaridade de Cosseno e recupera regras      │
└───────┬───────────────────────────────────────────────────┘
        │
        ▼
┌───────────────────────────────────────────────────────────┐
│ 3. Agente LLM (llama3.2 + Microsoft.Extensions.AI)        │
│    Decide se responde direto ou aciona uma Skill C#       │
└───────┬───────────────────────────────────────────────────┘
        │
        ├──► [Skill] CalculateAvailableMargin (Margem Livre)
        └──► [Skill] SimulatePriceLoan (Tabela Price)
```

---

## Estrutura do Projeto (`ConsignedPayrollAI`)

```text
ConsignedPayrollAI/
├── Domain/
│   ├── Entities/          # Entidades puras (AgreementRule)
│   └── Interfaces/        # Contratos de repositório (IRulesRepository)
├── Application/
│   ├── Skills/            # Funções C# expostas ao agente (PayrollLoanSkills)
│   └── Services/          # Orquestração de RAG + Histórico + LLM (PayrollAgentService)
├── Infrastructure/
│   └── Data/              # EF Core 10, DbContext e acesso ao SQL Server
└── Program.cs             # Composition Root (Injeção de Dependência e UI Console)
```

---

## Stack Tecnológica

* **Plataforma:** .NET 10 (C#)
* **Abstração de IA:** `Microsoft.Extensions.AI` & `OllamaSharp`
* **Modelos Locais (Ollama):**
  * `nomic-embed-text` (Geração de embeddings)
  * `llama3.2` (Chat, raciocínio e Function Calling)
* **Banco de Dados & ORM:** SQL Server 2022 + Entity Framework Core 10
* **Cálculo Vetorial:** `System.Numerics.Tensors` (`TensorPrimitives.CosineSimilarity`)

---

## Como Executar Localmente

### Pré-requisitos
* [.NET 10 SDK](https://microsoft.com)
* [SQL Server](https://microsoft.com) (LocalDB, Express ou Developer)
* [Ollama](https://ollama.com) instalado e em execução

### Passo a passo
1. **Baixe os modelos locais no terminal:**
   ```bash
   ollama pull nomic-embed-text
   ollama pull llama3.2
   ```

2. **Clone o repositório:**
   ```bash
   git clone https://github.com
   cd DotNetAI.Playground/ConsignedPayrollAI
   ```

3. **Configure o banco de dados:**
   Ajuste a string de conexão no `Program.cs` conforme o nome da sua instância SQL Server (ex.: `.\SQLEXPRESS` ou `localhost`). O banco e a carga inicial de regras (*seed*) são criados automaticamente na primeira execução.

4. **Execute a aplicação:**
   ```bash
   dotnet run
   ```

---

## Exemplos de Testes (RAG + Skills)

* **Busca Semântica (RAG):** *"Qual o prazo máximo e a regra de idade para aposentado do INSS?"*
* **Acionamento de Skill (Cálculo de Margem):** *"Sou aposentado do INSS, ganho R$ 4.200 líquidos e já pago R$ 550 de parcela. Quanto tenho de margem livre?"*
* **Fluxo Combinado (RAG + Skills + Memória):** *"Simule um empréstimo de R$ 12.000 em 72 vezes a 1,66% ao mês e me diga se cabe na margem livre de R$ 920."*



- [01 - SQL Server 2025 via Docker e `VECTOR_DISTANCE` (k-NN)](./docs/01-sql2025-vector-distance.md)
- [02 - Índice DiskANN, `VECTOR_SEARCH` (ANN) e Benchmark](./docs/02-diskann-vector-search.md)
