# Etapa 01: SQL Server 2025 via Docker e Busca Vetorial Nativa (`VECTOR_DISTANCE`)

## Objetivo
Eliminar o gargalo de carregar todos os vetores na memória da aplicação C# (abordagem inicial do SQL 2022), empurrando o processamento matemático da busca semântica diretamente para o motor do banco de dados.

## Evoluções Implementadas
- **Infraestrutura Containerizada:** Adição do `docker-compose.yml` executando o **SQL Server 2025 Developer** na porta `1434`.
- **Tipo Nativo `VECTOR(768)`:** Atualização da entidade `PayrollLoanRule` e do `EF Core 10` para utilizar `SqlVector<float>`, alinhado às 768 dimensões geradas pelo modelo `nomic-embed-text`.
- **Busca Exata no Banco (k-NN):** Implementação do método `SearchSimilarAsync` utilizando `EF.Functions.VectorDistance("cosine", ...)`, delegando o cálculo de distância e a ordenação `TOP K` ao SQL Server.
- **Guardrails no System Prompt:** Adição de restrições negativas estritas para evitar que modelos compactos inventem órgãos ou regras ausentes no contexto recuperado.
