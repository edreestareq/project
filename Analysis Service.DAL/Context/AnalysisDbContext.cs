using Analysis_Service.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Analysis_Service.DAL.Context;

public class AnalysisDbContext : DbContext
{
    public AnalysisDbContext(DbContextOptions<AnalysisDbContext> options) : base(options) { }
    public DbSet<AiQueryLog> AiQueryLogs => Set<AiQueryLog>();
}
