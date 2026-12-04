using MiniContract.Models;

namespace MiniContract.Services;

/// <summary>Helper hiển thị: nhãn + màu badge cho trạng thái/vai trò/phương thức ký/trạng thái thực hiện.</summary>
public static class Ui
{
    public static (string text, string css) Status(ContractStatus s) => s switch
    {
        ContractStatus.Draft => ("Bản nháp", "secondary"),
        ContractStatus.Sent => ("Đang xử lý (Đã gửi)", "info"),
        ContractStatus.PartiallySigned => ("Đang xử lý (Ký một phần)", "warning"),
        ContractStatus.Completed => ("Đã ký (Hoàn tất)", "success"),
        ContractStatus.Cancelled => ("Đã hủy", "dark"),
        _ => (s.ToString(), "secondary")
    };

    /// <summary>Mã trạng thái canonical theo Const.Main.BE.cs:1017-1026.</summary>
    public static string QContractStatusCode(ContractStatus s) => s switch
    {
        ContractStatus.Draft => "PENDING",
        ContractStatus.Sent or ContractStatus.PartiallySigned => "ONPROCESS",
        ContractStatus.Completed => "CONFIRMED",
        ContractStatus.Cancelled => "CANCELED",
        _ => "PENDING"
    };

    public static (string text, string css) Eff(EffStatus e) => e switch
    {
        EffStatus.Processing => ("Đang thực hiện", "primary"),
        EffStatus.Finished => ("Đã kết thúc", "success"),
        _ => (e.ToString(), "secondary")
    };

    public static string Role(PartyRole r) => r switch
    {
        PartyRole.PartyA => "Bên A",
        PartyRole.PartyB => "Bên B",
        PartyRole.Witness => "Người làm chứng",
        _ => r.ToString()
    };

    public static string Method(SignMethod m) => m switch
    {
        SignMethod.DigitalCertificate => "Ký số (CKS)",
        SignMethod.Otp => "OTP",
        _ => m.ToString()
    };

    public static string SignTypeLabel(string? t) => (t ?? "").ToUpperInvariant() switch
    {
        "USBTOKEN" => "USB Token",
        "SERVER" => "Ký số Server (HSM)",
        "REMOTE" => "Ký số từ xa (Remote)",
        _ => string.IsNullOrWhiteSpace(t) ? "USB Token" : t
    };

    public static string ElementTypeLabel(string? t) => (t ?? "").ToUpperInvariant() switch
    {
        "DIGITAL" => "Ký số",
        "ELECTRONIC" => "Ký điện tử",
        "SHORT" => "Ký tắt",
        "CONTRACTNO" => "Số HĐ/TL",
        "CONTRACTDATE" => "Ngày HĐ/TL",
        "TEXT" => "Chuỗi văn bản",
        "DATE" => "Ngày",
        "NUMBER" => "Số",
        _ => t ?? ""
    };

    public static string PartyStatusLabel(string? s) => (s ?? "").ToUpperInvariant() switch
    {
        "PENDING" => "Chờ ký",
        "ONPROCESS" => "Đang xử lý",
        "APPROVED" => "Đã duyệt",
        "CONFIRMED" => "Đã ký",
        "CANCELED" => "Đã hủy",
        "FINISHED" => "Kết thúc",
        _ => string.IsNullOrWhiteSpace(s) ? "Chờ ký" : s
    };
}
