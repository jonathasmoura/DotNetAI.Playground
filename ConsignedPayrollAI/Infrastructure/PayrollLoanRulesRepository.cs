using ConsignedPayrollAI.Domain;
using ConsignedPayrollAI.Domain.Interfaces;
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
			await _context.PayrollLoanRule.AnyAsync();

		public async Task AddAsync(PayrollLoanRule rule) =>
			await _context.PayrollLoanRule.AddAsync(rule);

		public async Task SaveChangesAsync() =>
			await _context.SaveChangesAsync();

		public async Task<List<PayrollLoanRule>> GetAllAsync() =>
			await _context.PayrollLoanRule.AsNoTracking().ToListAsync();
	}
}
