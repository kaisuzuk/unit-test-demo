namespace UnitTestDemo.Api.ViewModels.Requests;

public sealed class UpsertProductRequestViewModel
{
    public string ProductCode { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public Guid SupplierId { get; set; }

    public decimal UnitPrice { get; set; }

    public bool IsActive { get; set; }
}

public sealed class UpsertWarehouseRequestViewModel
{
    public string WarehouseCode { get; set; } = string.Empty;

    public string WarehouseName { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}

public sealed class UpsertSupplierRequestViewModel
{
    public string SupplierCode { get; set; } = string.Empty;

    public string SupplierName { get; set; } = string.Empty;

    public string ContactName { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;
}

public sealed class UpsertOrderReasonRequestViewModel
{
    public string ReasonCode { get; set; } = string.Empty;

    public string ReasonName { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}

public sealed class UpsertInventoryAdjustmentReasonRequestViewModel
{
    public string ReasonCode { get; set; } = string.Empty;

    public string ReasonName { get; set; } = string.Empty;

    public string AdjustmentType { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}
