# Etapa 03: Busca Híbrida (Metadados + Vetor + Léxico) e Ajuste de Inferência Local

## Objetivo
Resolver a ambiguidade da busca puramente vetorial em regras regulatórias com códigos numéricos próximos (ex.: *Espécie 32* vs. *Espécie 87*) e otimizar a estabilidade e latência da inferência em modelos locais compactos (`qwen2.5:1.5b` via CPU).

## Problema Identificado (Baseline)
- **Ambiguidade Semântica:** Na consulta *"Quais são as regras e o prazo de reflexão para a espécie 32 do INSS?"*, tanto `VECTOR_DISTANCE` (k-NN) quanto `VECTOR_SEARCH` (ANN) retornaram os **IDs `6, 2, 7`** (misturando Espécie 32 e Espécie 87 no mesmo contexto).
- **Repetition Loop em CPU:** Modelos compactos (`1.5B`) com `Temperature = 0.1f` entravam em loop de repetição de tokens, estourando o timeout da requisição HTTP.

## Solução Arquitetural Implementada
1. **Busca Híbrida (`SearchHybridAsync`):**
   - **Pré-filtragem por Metadados:** Isola o convênio (`Agreement == "INSS"`) via `WHERE` antes do cálculo vetorial.
   - **Pontuação Léxica (Keyword Boosting):** Aplica bônus de `-0.15` por termo exato encontrado (`espécie`, `32`, `reflexão`) sobre a distância de cosseno (`EF.Functions.VectorDistance`).
2. **Estabilização de Inferência Local:**
   - Migração para o modelo `qwen2.5:1.5b` com **Streaming (`GetStreamingResponseAsync`)** e proteção `MaximumIterationsPerRequest = 2` no `UseFunctionInvocation`.
   - Ajuste de hiperparâmetros no `ChatOptions`: `Temperature = 0.3f`, `MaxOutputTokens = 300` e `FrequencyPenalty = 0.7f` para eliminar loops de repetição.

## Resultados Validados
- **Latência:** `HYBRID SEARCH` executado em **166ms** no SQL Server 2025.
- **Precisão:** Isolamento exclusivo do **ID `6`** (Espécie 32), com resposta direta, fiel ao contexto e zero alucinação.
