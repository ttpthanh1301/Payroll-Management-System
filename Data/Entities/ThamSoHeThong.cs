using System;
using System.ComponentModel.DataAnnotations;

public class ThamSoHeThong
{
    [Key]
    public string MaTS { get; set; } = string.Empty;

    public string TenThamSo { get; set; } = string.Empty;

    public string GiaTri { get; set; } = string.Empty;

    [Key]
    [DataType(DataType.Date)]
    public DateTime NgayApDung { get; set; }

    // Fluent API configuration trong DbContext nếu cần thêm custom rules
}
