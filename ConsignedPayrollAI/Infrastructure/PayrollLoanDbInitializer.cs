using ConsignedPayrollAI.Domain;
using ConsignedPayrollAI.Infrastructure;
using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace PayrollLoanAI.Infrastructure
{
	public static class PayrollLoanDbInitializer
	{
		public static async Task EnsureDiskAnnIndexAsync(this PayrollLoanContext dbContext)
		{
			await dbContext.Database.ExecuteSqlRawAsync(
				"ALTER DATABASE SCOPED CONFIGURATION SET PREVIEW_FEATURES = ON;");

			int currentCount = await dbContext.PayrollLoanRules.CountAsync();
			if (currentCount < 100)
			{
				var rng = new Random(42);
				var paddingRules = new List<PayrollLoanRule>();

				for (int i = currentCount; i < 100; i++)
				{
					var raw = new float[768];
					double sumSq = 0;
					for (int d = 0; d < 768; d++)
					{
						raw[d] = (float)(rng.NextDouble() * 2 - 1);
						sumSq += raw[d] * raw[d];
					}

					float norm = (float)Math.Sqrt(sumSq);
					for (int d = 0; d < 768; d++) raw[d] /= norm;

					paddingRules.Add(new PayrollLoanRule
					{
						Agreement = "DISKANN_NOISE",
						Description = $"Ruído vetorial sintético {i}",
						Vector = new SqlVector<float>(raw)
					});
				}

				dbContext.PayrollLoanRules.AddRange(paddingRules);
				await dbContext.SaveChangesAsync();
			}

			await dbContext.Database.ExecuteSqlRawAsync(@"
            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes 
                WHERE name = 'IX_PayrollLoanRules_Vector' 
                  AND object_id = OBJECT_ID('[dbo].[PayrollLoanRules]')
            )
            BEGIN
                CREATE VECTOR INDEX IX_PayrollLoanRules_Vector
                ON [dbo].[PayrollLoanRules]([Vector])
                WITH (METRIC = 'cosine');
            END");
		}
	}
}
