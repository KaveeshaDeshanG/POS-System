using POS.Application.DTOs;

namespace POS.Application.Interfaces;

public interface IAiProductAssistantService
{
    // Parses the prompt and generates a preview only — nothing is saved.
    Task<AiPromptAnalysisResultDto> AnalyzePromptAsync(string prompt);

    // Persists the admin-reviewed preview rows via the existing bulk-import pipeline
    // and records an audit log entry (admin, prompt, generated count, saved count).
    Task<AiGenerationSaveResultDto> ConfirmAndSaveAsync(
        string adminUserId, string? adminEmail, AiConfirmGenerationRequestDto request);
}
