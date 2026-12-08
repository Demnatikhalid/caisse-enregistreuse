namespace MercaPOS.Domain.Enums;

public enum PaymentMethod
{
    Cash = 1,
    Card = 2,
    Other = 3,
    Mixed = 4
}

public enum SaleStatus
{
    Completed = 1,
    Cancelled = 2,
    Refunded = 3
}

public enum StockMovementType
{
    Initial = 1,
    Entry = 2,
    Exit = 3,
    Sale = 4,
    Adjustment = 5,
    Loss = 6,
    Return = 7
}

public enum TicketPaperWidth
{
    Mm58 = 58,
    Mm80 = 80
}
