# Etapa 02: Indexação DiskANN (`VECTOR_SEARCH`), Prefixos Assimétricos e Benchmark

## Objetivo
Preparar a arquitetura para escalar para grandes volumes de documentos regulatórios (portarias e convênios) e otimizar a precisão semântica dos embeddings.

## Conceitos Teóricos Aplicados
- **Embeddings Assimétricos (`nomic-embed-text`):** Uso obrigatório dos prefixos `search_document:` na indexação e `search_query:` na consulta para alinhar os vetores com o treinamento do modelo e melhorar a precisão do ranking.
- **k-NN (`VECTOR_DISTANCE`) vs. ANN (`VECTOR_SEARCH`):**
  - **k-NN (Exato):** Faz varredura completa (*Table Scan*) garantindo 100% de precisão, ideal para bases pequenas.
  - **ANN (Aproximado via DiskANN):** Utiliza grafo vetorial (`CREATE VECTOR INDEX`) para buscas em tempo quase constante mesmo com milhões de registros.

## Resultados do Benchmark (Base Inicial de 5 Regras)
- Medição via `Stopwatch` no C# e `SET STATISTICS IO/TIME ON` no T-SQL (arquivo `docs/sql-scripts/benchmark-knn-vs-ann.sql`).
- Com poucos registros, k-NN e ANN apresentam latência equivalente (poucos milissegundos), comprovando que o ganho real do índice DiskANN ocorre à medida que o volume de páginas de dados cresce.
