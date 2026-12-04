using System.ComponentModel.DataAnnotations;
using EduCheck.Domain.Enums;

namespace EduCheck.Application.DTOs.Ai;

public sealed record AiFeedbackDto(
    Guid Id,
    AiFeedbackStatus Status,
    string Provider,
    string Model,
    string Language,
    string? Explanation,
    IReadOnlyList<string> Suggestions,
    string? ErrorMessage,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc);

/// <summary>Urinish bo'yicha AI tushuntirishlari va yangi so'rov yuborish mumkinligi.</summary>
public sealed record AiFeedbackListDto(
    bool Enabled,
    bool CanRequest,
    string? CannotRequestReason,
    int RemainingToday,
    IReadOnlyList<AiFeedbackDto> Items);

public sealed record RequestAiFeedbackRequest(
    [RegularExpression("^(uz|ru|en)$", ErrorMessage = "Til uz, ru yoki en bo'lishi kerak.")]
    string? Language);
