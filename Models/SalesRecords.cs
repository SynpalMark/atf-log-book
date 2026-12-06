namespace AtfLogBook.Models;

public sealed class CustomerTypeOption
{
    public int CustomerTypeId { get; set; }
    public string CustomerTypeName { get; set; } = "";
}

public sealed class CustomerOption
{
    public long CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public string? Email { get; set; }
    public string? CityName { get; set; }
    public string? StateAbr { get; set; }

    public string Label =>
        string.IsNullOrWhiteSpace(CityName)
            ? $"{CustomerId} · {CustomerName}"
            : $"{CustomerId} · {CustomerName} · {CityName}, {StateAbr}";
}

public sealed class CustomerProfile
{
    public long CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public int CustomerTypeId { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Street01 { get; set; }
    public string? Street02 { get; set; }
    public string? CityName { get; set; }
    public string? StateAbr { get; set; }
    public string? ZipCode5 { get; set; }
}
