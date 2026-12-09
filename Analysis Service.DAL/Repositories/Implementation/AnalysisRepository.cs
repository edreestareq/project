using Analysis_Service.BL.Interfaces;
using Analysis_Service.DAL.Context;
using Analysis_Service.Domain.Entities;

namespace Analysis_Service.DAL.Repositories.Implementation;

public class AnalysisRepository : IAnalysisRepository
{
    private readonly AnalysisDbContext _context;
    public AnalysisRepository(AnalysisDbContext context) => _context = context;

    public async Task LogQueryAsync(AiQueryLog log)
    {
        _context.AiQueryLogs.Add(log);
        await _context.SaveChangesAsync();
    }
}
