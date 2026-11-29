using ConsignedPayrollAI.Domain;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Text;

namespace ConsignedPayrollAI.Infrastructure
{
	public class PayrollLoanContext : DbContext
	{
		public PayrollLoanContext(DbContextOptions<PayrollLoanContext> options) : base(options) { }

		public DbSet<PayrollLoanRule> PayrollLoanRules => Set<PayrollLoanRule>();

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			modelBuilder.Entity<PayrollLoanRule>(entity =>
			{
				entity.HasKey(e => e.Id);
				entity.Property(e => e.Agreement).HasMaxLength(100).IsRequired();
				entity.Property(e => e.Description).IsRequired();

				entity.Property(e => e.Vector)
					.HasColumnType("vector(768)")
					.IsRequired();
			});
		}
	}
}