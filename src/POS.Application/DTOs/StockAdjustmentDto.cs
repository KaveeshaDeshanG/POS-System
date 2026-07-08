using POS.Domain.Enums;

namespace POS.Application.DTOs;

public record StockAdjustmentDto(int ProductId, int Quantity, StockMovementType MovementType, string? Notes, string? Reference);
public record StockMovementDto(int Id, int ProductId, string ProductName, string MovementType, int Quantity, int PreviousStock, int NewStock, string? Reference, DateTime CreatedAt);
