namespace MathWorldAPI.DTOs;

// Returned only inside the already-authorized problem/answer response.
public sealed record ProblemVisualDto(int ProblemId, string Scope, string Locale,
    string PngBase64, string AltText, int Width, int Height);
