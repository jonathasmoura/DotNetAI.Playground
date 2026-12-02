using ConsignedPayrollAI.Domain;
using ConsignedPayrollAI.Domain.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ConsignedPayrollAI.Infrastructure
{
	public class PayrollLoanRulesRepository : IPayrollLoanRulesRepository
	{
		private readonly PayrollLoanContext _context;

		public PayrollLoanRulesRepository(PayrollLoanContext context)
		{
			_context = context;
		}

		public async Task<bool> HasRulesAsync() =>
			await _context.PayrollLoanRules.AnyAsync();

		public async Task AddAsync(PayrollLoanRule rule) =>
			await _context.PayrollLoanRules.AddAsync(rule);

		public async Task SaveChangesAsync() =>
			await _context.SaveChangesAsync();

		public async Task<List<PayrollLoanRule>> GetAllAsync() =>
			await _context.PayrollLoanRules.AsNoTracking().ToListAsync();

		public async Task<List<PayrollLoanRule>> SearchSimilarAsync(ReadOnlyMemory<float> queryVector, int topK = 2)
		{
			var sqlVector = new SqlVector<float>(queryVector);
			return await _context.PayrollLoanRules
				.AsNoTracking()
				.OrderBy(r => EF.Functions.VectorDistance("cosine", r.Vector, sqlVector))
				.Take(topK)
				.ToListAsync();
		}

		public async Task<List<PayrollLoanRule>> SearchSimilarApproxAsync(ReadOnlyMemory<float> queryVector, int topK = 2)
		{
			var vectorParam = new SqlParameter("@QueryVector", new SqlVector<float>(queryVector));
			var topNParam = new SqlParameter("@TopN", topK);


			return await _context.PayrollLoanRules
		.FromSqlRaw(@"
            SELECT 
                r.[Id], 
                r.[Agreement], 
                r.[Description], 
                r.[Vector]
            FROM VECTOR_SEARCH(
                TABLE = [dbo].[PayrollLoanRules] AS r,
                COLUMN = [Vector],
                SIMILAR_TO = @QueryVector,
                METRIC = 'cosine',
                TOP_N = @TopN
            ) AS s
            ORDER BY s.distance ASC", vectorParam, topNParam)
		.AsNoTracking()
		.ToListAsync();
		}

		public async Task<List<PayrollLoanRule>> SearchHybridAsync(ReadOnlyMemory<float> queryVector, string rawQueryText, string? agreementFilter = null, int topK = 2)
		{
			var sqlVector = new SqlVector<float>(queryVector);
			var query = _context.PayrollLoanRules.AsNoTracking();

			// 1. Pré-filtro estruturado (Metadados): isola o convênio se identificado
			if (!string.IsNullOrWhiteSpace(agreementFilter))
			{
				query = query.Where(r => r.Agreement == agreementFilter);
			}

			// 2. Extrai palavras-chave significativas da pergunta (ex: "espécie", "32", "87", "siape")
			var keywords = rawQueryText
				.Split([' ', '?', '.', ',', ':', ';', '(', ')'], StringSplitOptions.RemoveEmptyEntries)
				.Where(w => w.Length >= 2 && !new[] { "de", "da", "do", "as", "os", "em", "na", "no", "para", "com", "que", "quais", "qual" }
					.Contains(w.ToLowerInvariant()))
				.Distinct()
				.Take(5)
				.ToList();

			// 3. Busca Híbrida: Distância Vetorial (Semântica) - Bônus Lexical (Correspondência Exata)
			// Quanto MENOR o score final, mais relevante é o documento
			return await query
				.OrderBy(r => EF.Functions.VectorDistance("cosine", r.Vector, sqlVector)
					- (keywords.Count(k => r.Description.Contains(k)) * 0.15)
				)
				.Take(topK)
				.ToListAsync();
		}
	}
}
