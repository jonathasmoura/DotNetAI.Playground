using ConsignedPayrollAI.Domain;
using ConsignedPayrollAI.Domain.Interfaces;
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

	}
}
