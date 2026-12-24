namespace MiniContract.Models;

// ═══════════════════════════════════════════════════════════════════════
// TURBO-B WAVE 2 — DANH MỤC ĐỊA LÝ, ĐỐI TÁC, NHÓM NGƯỜI DÙNG & THÔNG BÁO
// Port 1:1 từ 2020.6.QContract/Dev/V10
// ═══════════════════════════════════════════════════════════════════════

// ── Danh mục Tỉnh / Thành phố (port 1:1 Mst_Province.cs — 5 cột nguồn) ──
public class ProvinceMaster : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ProvinceCode { get; set; } = "";               // Mã Tỉnh/Thành phố (:11)
    public string ProvinceName { get; set; } = "";               // Tên Tỉnh/Thành phố (:13)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:15)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:17)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:19)
}

// ── Danh mục Quận / Huyện (port 1:1 Mst_District.cs — 6 cột nguồn) ──────
public class DistrictMaster : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DistrictCode { get; set; } = "";               // Mã Quận/Huyện (:11)
    public string ProvinceCode { get; set; } = "";               // Mã Tỉnh/Thành phố trực thuộc (:13)
    public string DistrictName { get; set; } = "";               // Tên Quận/Huyện (:15)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:17)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:19)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:21)
}

// ── Danh mục Phường / Xã (port 1:1 Mst_Ward.cs — 8 cột nguồn) ───────────
public class WardMaster : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string WardCode { get; set; } = "";                   // Mã Phường/Xã (:11)
    public string? NetworkID { get; set; }                       // Mã mạng (:12)
    public string ProvinceCode { get; set; } = "";               // Mã Tỉnh/Thành phố (:13)
    public string DistrictCode { get; set; } = "";               // Mã Quận/Huyện (:14)
    public string WardName { get; set; } = "";                   // Tên Phường/Xã (:15)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:16)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:17)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:18)
}

// ── Danh mục Khu vực phân cấp (port 1:1 Mst_Area.cs — 12 cột nguồn) ──────
public class AreaMaster : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("sourceOrgId")] public string? OrgID { get; set; }                           // Mã tổ chức nguồn (:11)
    public string AreaCode { get; set; } = "";                   // Mã khu vực (:12)
    public string? NetworkID { get; set; }                       // Mã mạng (:13)
    public string? AreaCodeParent { get; set; }                  // Mã khu vực cha (:14)
    public string? AreaBUCode { get; set; }                      // Mã phân cấp BU (:15)
    public string? AreaBUPattern { get; set; }                   // Đường dẫn phân cấp BU (:16)
    public int AreaLevel { get; set; }                           // Cấp khu vực (0 = gốc) (:17)
    public string AreaName { get; set; } = "";                   // Tên khu vực (:18)
    public string? AreaDesc { get; set; }                        // Mô tả khu vực (:19)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:20)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:21)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:22)
}

// ── Khách hàng thuộc khu vực (port 1:1 Mst_CustomerInArea.cs — 6 cột nguồn) ──
public class CustomerInArea : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string CustomerCodeSys { get; set; } = "";            // Mã KH hệ thống (:11)
    [System.Text.Json.Serialization.JsonPropertyName("sourceOrgId")] public string? OrgID { get; set; }                           // Mã tổ chức nguồn (:12)
    public string AreaCode { get; set; } = "";                   // Mã khu vực (:13)
    public string? NetworkID { get; set; }                       // Mã mạng (:14)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:15)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:16)
}

// ── Danh mục Loại giấy tờ tùy thân (port 1:1 Mst_GovIDType.cs — 7 cột nguồn) ──
public class GovIdTypeMaster : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string GovIDType { get; set; } = "";                  // Mã loại giấy tờ (:11)
    public string? NetworkID { get; set; }                       // Mã mạng (:13)
    public string GovIDTypeName { get; set; } = "";              // Tên loại giấy tờ (:15)
    public string? Remark { get; set; }                          // Ghi chú (:17)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:19)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:21)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:23)
}

// ── Gán người dùng vào nhóm quyền (port 1:1 Sys_UserInGroup.cs — 5 cột DB + join) ──
public class SysUserInGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string GroupCode { get; set; } = "";                  // Mã nhóm người dùng (:11)
    public string UserCode { get; set; } = "";                   // Mã người dùng (:13)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:15)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:17)
    public string? MST { get; set; }                             // Mã số thuế đơn vị (:19)
}

// ── Danh sách người quản lý nhận thông báo (port 1:1 Mst_ManageNotify.cs — 4 cột nguồn) ──
public class ManageNotify : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string UserCode { get; set; } = "";                   // Mã / Email người dùng (:11)
    public string UserName { get; set; } = "";                   // Họ tên người dùng (:12)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:13)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:14)
}

// ── Danh mục loại thông báo (port 1:1 Mst_NotifyType.cs — 5 cột nguồn) ──
public class NotifyTypeMaster : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string NotifyType { get; set; } = "";                 // Mã loại thông báo (:11)
    public string NotifyDesc { get; set; } = "";                 // Mô tả loại thông báo (:12)
    public bool DefaultActive { get; set; }                      // Mặc định kích hoạt (:13)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:14)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:15)
}

// ── Phân quyền người dùng nhận thông báo (port 1:1 Map_UserInNotifyType.cs — 5 cột nguồn) ──
public class UserInNotifyType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string UserCode { get; set; } = "";                   // Mã / Email người dùng (:11)
    public string NotifyType { get; set; } = "";                 // Mã loại thông báo (:12)
    public string FlagNotify { get; set; } = "0";                // Cờ nhận thông báo ("1"/"0") (:13)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:14)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:15)
}
