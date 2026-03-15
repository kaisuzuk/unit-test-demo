namespace UnitTestDemo.Api.Dtos;

public sealed class UpsertProductRequest
{
    public string ProductCode { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public Guid SupplierId { get; set; }

    public decimal UnitPrice { get; set; }

    public bool IsActive { get; set; }
}

public sealed class ProductResponse
{
    public Guid ProductId { get; set; }

    public string ProductCode { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public Guid SupplierId { get; set; }

    public string SupplierName { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    public bool IsActive { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class UpsertWarehouseRequest
{
    public string WarehouseCode { get; set; } = string.Empty;

    public string WarehouseName { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}

public sealed class WarehouseResponse
{
    public Guid WarehouseId { get; set; }

    public string WarehouseCode { get; set; } = string.Empty;

    public string WarehouseName { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class UpsertSupplierRequest
{
    public string SupplierCode { get; set; } = string.Empty;

    public string SupplierName { get; set; } = string.Empty;

    public string ContactName { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;
}

public sealed class SupplierResponse
{
    public Guid SupplierId { get; set; }

    public string SupplierCode { get; set; } = string.Empty;

    public string SupplierName { get; set; } = string.Empty;

    public string ContactName { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class UpsertOrderReasonRequest
{
    public string ReasonCode { get; set; } = string.Empty;

    public string ReasonName { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}

public sealed class UpsertInventoryAdjustmentReasonRequest
{
    public string ReasonCode { get; set; } = string.Empty;

    public string ReasonName { get; set; } = string.Empty;

    public string AdjustmentType { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}

public sealed class ReasonResponse
{
    public Guid ReasonId { get; set; }

    public string ReasonCode { get; set; } = string.Empty;

    public string ReasonName { get; set; } = string.Empty;

    public string? AdjustmentType { get; set; }

    public int SortOrder { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}
