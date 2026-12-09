using System.ComponentModel.DataAnnotations;
using Analysis_Service.Domain.Common;

namespace Analysis_Service.BL.DTOs;

public class AiSearchRequestDto
{
    [Required]
    public string Query { get; set; } = string.Empty;
}

public class AssistantMessageRequest
{
    public string Message { get; set; } = string.Empty;
    public string? Context { get; set; }
}

public class AiSearchResponseDto
{
    public string NaturalQuery { get; set; } = string.Empty;
    public string ParsedIntent { get; set; } = string.Empty;
    public string AiAnalysisComment { get; set; } = string.Empty;
    public List<CarWithAiScoreDto> Results { get; set; } = new();
}

public class CarWithAiScoreDto
{
    public CarSnapshot Car { get; set; } = null!;
    public int MatchPercentage { get; set; }
    public string MatchReason { get; set; } = string.Empty;
    public decimal EstimatedMarketValue { get; set; }
    public double ReliabilityScore { get; set; }
    public string DemandLevel { get; set; } = "High";
}
