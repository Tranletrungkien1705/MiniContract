// Danh mục 104 màn hình nghiệp vụ QContract chuyển đổi sang React SPA thuần (đã loại bỏ trình quản lý tệp legacy & bản sao trùng).
export const SCREENS_110 = [
  {
    "index": 1,
    "loai": "cshtml",
    "tenMan": "detail",
    "exactFile": "Detail.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Detail.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Detail.cshtml",
    "spaRoute": "/contracts",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Quản lý danh sách, tạo mới, cập nhật và chi tiết Hợp đồng điện tử.",
    "entityName": "Hợp đồng điện tử",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề hợp đồng"
      },
      {
        "key": "type",
        "label": "Loại hợp đồng"
      },
      {
        "key": "value",
        "label": "Giá trị"
      },
      {
        "key": "signed",
        "label": "Tiến độ ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 2,
    "loai": "cshtml",
    "tenMan": "index",
    "exactFile": "Index.cshtml",
    "folder": "Home",
    "rawFolder": "Home",
    "provenance": "port 1:1 Index.cshtml",
    "sourcePath": "2020.6.QContract/Dev/ToolGenNetWork/V11/idn.Skycic.QContract.Biz.Web/Views/Home/Index.cshtml",
    "spaRoute": "/",
    "apiUrl": "/api/v1/dashboard/analytics",
    "description": "Trang chủ điều hành tổng quan QContract eSign Pro.",
    "entityName": "Tổng quan điều hành Hợp đồng",
    "domainColumns": [
      {
        "key": "total",
        "label": "Tổng hợp đồng"
      },
      {
        "key": "awaitingSign",
        "label": "Đang chờ ký"
      },
      {
        "key": "completed",
        "label": "Đã hoàn tất"
      },
      {
        "key": "totalValue",
        "label": "Tổng giá trị"
      },
      {
        "key": "byType",
        "label": "Phân bổ loại HĐ"
      }
    ]
  },
  {
    "index": 3,
    "loai": "cshtml",
    "tenMan": "sign",
    "exactFile": "Sign.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Sign.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Sign.cshtml",
    "spaRoute": "/contracts/sign-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Màn hình ký số đơn lẻ / ký nhiều hợp đồng (USB Token, Server HSM, Remote Signing).",
    "entityName": "Ký số & Gửi nhiều Hợp đồng",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề"
      },
      {
        "key": "signType",
        "label": "Kiểu ký số"
      },
      {
        "key": "signed",
        "label": "Đã ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 4,
    "loai": "cshtml",
    "tenMan": "about",
    "exactFile": "About.cshtml",
    "folder": "Home",
    "rawFolder": "Home",
    "provenance": "port 1:1 About.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Home/About.cshtml",
    "spaRoute": "/surveys",
    "apiUrl": "/api/v1/home/about",
    "description": "Giới thiệu nền tảng hợp đồng điện tử QContract eSign Pro.",
    "entityName": "Khảo sát Đại lý & Mẫu Email",
    "domainColumns": [
      {
        "key": "dealerCode",
        "label": "Mã đại lý / Mẫu"
      },
      {
        "key": "title",
        "label": "Tiêu đề nội dung"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "score",
        "label": "Điểm đánh giá"
      },
      {
        "key": "flagActive",
        "label": "Hiệu lực"
      }
    ]
  },
  {
    "index": 5,
    "loai": "cshtml",
    "tenMan": "additionalinformation",
    "exactFile": "AdditionalInformation.cshtml",
    "folder": "Mst_Customer",
    "rawFolder": "Mst_Customer",
    "provenance": "port 1:1 AdditionalInformation.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Customer/AdditionalInformation.cshtml",
    "spaRoute": "/catalog/mst-customers",
    "apiUrl": "/api/v1/master/customers?page=0&pageSize=50",
    "description": "Thông tin chính & bổ sung Khách hàng.",
    "entityName": "Khách hàng & Đối tác",
    "domainColumns": [
      {
        "key": "customerCode",
        "label": "Mã khách hàng"
      },
      {
        "key": "customerName",
        "label": "Tên khách hàng"
      },
      {
        "key": "customerType",
        "label": "Loại KH"
      },
      {
        "key": "mst",
        "label": "MST / CCCD"
      },
      {
        "key": "customerMobilePhone",
        "label": "ĐT di động"
      },
      {
        "key": "contactEmail",
        "label": "Email liên hệ"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 6,
    "loai": "cshtml",
    "tenMan": "binddata_savedraft_multicontract_process",
    "exactFile": "BindData_SaveDraft_MultiContract_Process.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 BindData_SaveDraft_MultiContract_Process.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/BindData_SaveDraft_MultiContract_Process.cshtml",
    "spaRoute": "/contracts/create-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Xử lý lập hợp đồng hàng loạt, lưu nháp & kết quả xử lý lô hợp đồng.",
    "entityName": "Lập Hợp đồng hàng loạt",
    "domainColumns": [
      {
        "key": "batchGuid",
        "label": "Mã lô"
      },
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "customerName",
        "label": "Khách hàng / Đối tác"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "flagResult",
        "label": "Kết quả xử lý"
      }
    ]
  },
  {
    "index": 7,
    "loai": "cshtml",
    "tenMan": "binddata_savedraft_multicontract_result",
    "exactFile": "BindData_SaveDraft_MultiContract_Result.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 BindData_SaveDraft_MultiContract_Result.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/BindData_SaveDraft_MultiContract_Result.cshtml",
    "spaRoute": "/contracts/create-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Xử lý lập hợp đồng hàng loạt, lưu nháp & kết quả xử lý lô hợp đồng.",
    "entityName": "Lập Hợp đồng hàng loạt",
    "domainColumns": [
      {
        "key": "batchGuid",
        "label": "Mã lô"
      },
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "customerName",
        "label": "Khách hàng / Đối tác"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "flagResult",
        "label": "Kết quả xử lý"
      }
    ]
  },
  {
    "index": 8,
    "loai": "cshtml",
    "tenMan": "binddata_signandsend_multicontract_process",
    "exactFile": "BindData_SignAndSend_MultiContract_Process.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 BindData_SignAndSend_MultiContract_Process.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/BindData_SignAndSend_MultiContract_Process.cshtml",
    "spaRoute": "/contracts/create-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Xử lý lập hợp đồng hàng loạt, lưu nháp & kết quả xử lý lô hợp đồng.",
    "entityName": "Lập Hợp đồng hàng loạt",
    "domainColumns": [
      {
        "key": "batchGuid",
        "label": "Mã lô"
      },
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "customerName",
        "label": "Khách hàng / Đối tác"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "flagResult",
        "label": "Kết quả xử lý"
      }
    ]
  },
  {
    "index": 9,
    "loai": "cshtml",
    "tenMan": "binddatacontract_contract",
    "exactFile": "BindDataContract_Contract.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 BindDataContract_Contract.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/BindDataContract_Contract.cshtml",
    "spaRoute": "/contracts",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Quản lý danh sách, tạo mới, cập nhật và chi tiết Hợp đồng điện tử.",
    "entityName": "Hợp đồng điện tử",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề hợp đồng"
      },
      {
        "key": "type",
        "label": "Loại hợp đồng"
      },
      {
        "key": "value",
        "label": "Giá trị"
      },
      {
        "key": "signed",
        "label": "Tiến độ ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 10,
    "loai": "cshtml",
    "tenMan": "binddatacontract_tempcontract",
    "exactFile": "BindDataContract_TempContract.cshtml",
    "folder": "Contract_TempContract",
    "rawFolder": "Contract_TempContract",
    "provenance": "port 1:1 BindDataContract_TempContract.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_TempContract/BindDataContract_TempContract.cshtml",
    "spaRoute": "/temp-contracts",
    "apiUrl": "/api/v1/temp-contracts?page=0&pageSize=30",
    "description": "Quản lý Mẫu hợp đồng chuẩn (Contract_TempContract) và áp dụng sinh hợp đồng.",
    "entityName": "Mẫu Hợp đồng chuẩn",
    "domainColumns": [
      {
        "key": "tContractCode",
        "label": "Mã mẫu"
      },
      {
        "key": "tContracName",
        "label": "Tên mẫu HĐ"
      },
      {
        "key": "contractType",
        "label": "Loại HĐ"
      },
      {
        "key": "partiesCount",
        "label": "Số bên mặc định"
      },
      {
        "key": "flagCheckOrderSign",
        "label": "Ký tuần tự"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 11,
    "loai": "cshtml",
    "tenMan": "binddatacontractrefno",
    "exactFile": "BindDataContractRefNo.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 BindDataContractRefNo.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/BindDataContractRefNo.cshtml",
    "spaRoute": "/contracts",
    "apiUrl": "/api/v1/contracts/ref-no?page=0&pageSize=30",
    "description": "Tra cứu số hợp đồng tham chiếu & phụ lục hợp đồng.",
    "entityName": "Hợp đồng điện tử",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề hợp đồng"
      },
      {
        "key": "type",
        "label": "Loại hợp đồng"
      },
      {
        "key": "value",
        "label": "Giá trị"
      },
      {
        "key": "signed",
        "label": "Tiến độ ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 12,
    "loai": "cshtml",
    "tenMan": "binddatamap_userinnotifytype",
    "exactFile": "BindDataMap_UserInNotifyType.cshtml",
    "folder": "Map_UserInNotifyType",
    "rawFolder": "Map_UserInNotifyType",
    "provenance": "port 1:1 BindDataMap_UserInNotifyType.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Map_UserInNotifyType/BindDataMap_UserInNotifyType.cshtml",
    "spaRoute": "/catalog/user-notify-maps",
    "apiUrl": "/api/v1/master/user-notify-maps?page=0&pageSize=50",
    "description": "Phân quyền người dùng nhận thông báo hệ thống.",
    "entityName": "Phân quyền Thông báo",
    "domainColumns": [
      {
        "key": "userCode",
        "label": "Tài khoản nhận"
      },
      {
        "key": "notifyType",
        "label": "Loại thông báo"
      },
      {
        "key": "flagNotify",
        "label": "Kích hoạt nhận"
      },
      {
        "key": "logLUDTimeUTC",
        "label": "Cập nhật cuối"
      }
    ]
  },
  {
    "index": 13,
    "loai": "cshtml",
    "tenMan": "binddatamst_channelemail",
    "exactFile": "BindDataMst_ChannelEmail.cshtml",
    "folder": "Mst_Channel",
    "rawFolder": "Mst_Channel",
    "provenance": "port 1:1 BindDataMst_ChannelEmail.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Channel/BindDataMst_ChannelEmail.cshtml",
    "spaRoute": "/catalog/mst-channels",
    "apiUrl": "/api/v1/master/channels?channelType=EMAIL&page=0&pageSize=50",
    "description": "Danh mục cấu hình Kênh gửi (EMAIL).",
    "entityName": "Danh mục Kênh gửi",
    "domainColumns": [
      {
        "key": "channelCode",
        "label": "Mã kênh"
      },
      {
        "key": "channelType",
        "label": "Loại kênh"
      },
      {
        "key": "channelName",
        "label": "Tên kênh gửi"
      },
      {
        "key": "providerName",
        "label": "Nhà cung cấp"
      },
      {
        "key": "accountOrSender",
        "label": "Tài khoản / BrandName"
      },
      {
        "key": "flagActive",
        "label": "Hoạt động"
      }
    ]
  },
  {
    "index": 14,
    "loai": "cshtml",
    "tenMan": "binddatamst_channelsms",
    "exactFile": "BindDataMst_ChannelSMS.cshtml",
    "folder": "Mst_Channel",
    "rawFolder": "Mst_Channel",
    "provenance": "port 1:1 BindDataMst_ChannelSMS.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Channel/BindDataMst_ChannelSMS.cshtml",
    "spaRoute": "/catalog/mst-channels",
    "apiUrl": "/api/v1/master/channels?channelType=SMS&page=0&pageSize=50",
    "description": "Danh mục cấu hình Kênh gửi (SMS).",
    "entityName": "Danh mục Kênh gửi",
    "domainColumns": [
      {
        "key": "channelCode",
        "label": "Mã kênh"
      },
      {
        "key": "channelType",
        "label": "Loại kênh"
      },
      {
        "key": "channelName",
        "label": "Tên kênh gửi"
      },
      {
        "key": "providerName",
        "label": "Nhà cung cấp"
      },
      {
        "key": "accountOrSender",
        "label": "Tài khoản / BrandName"
      },
      {
        "key": "flagActive",
        "label": "Hoạt động"
      }
    ]
  },
  {
    "index": 15,
    "loai": "cshtml",
    "tenMan": "binddatamst_channelzalo",
    "exactFile": "BindDataMst_ChannelZalo.cshtml",
    "folder": "Mst_Channel",
    "rawFolder": "Mst_Channel",
    "provenance": "port 1:1 BindDataMst_ChannelZalo.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Channel/BindDataMst_ChannelZalo.cshtml",
    "spaRoute": "/catalog/mst-channels",
    "apiUrl": "/api/v1/master/channels?channelType=ZALO&page=0&pageSize=50",
    "description": "Danh mục cấu hình Kênh gửi (ZALO).",
    "entityName": "Danh mục Kênh gửi",
    "domainColumns": [
      {
        "key": "channelCode",
        "label": "Mã kênh"
      },
      {
        "key": "channelType",
        "label": "Loại kênh"
      },
      {
        "key": "channelName",
        "label": "Tên kênh gửi"
      },
      {
        "key": "providerName",
        "label": "Nhà cung cấp"
      },
      {
        "key": "accountOrSender",
        "label": "Tài khoản / BrandName"
      },
      {
        "key": "flagActive",
        "label": "Hoạt động"
      }
    ]
  },
  {
    "index": 16,
    "loai": "cshtml",
    "tenMan": "binddatamst_columnconfiggroup",
    "exactFile": "BindDataMst_ColumnConfigGroup.cshtml",
    "folder": "Mst_ColumnConfigGroup",
    "rawFolder": "Mst_ColumnConfigGroup",
    "provenance": "port 1:1 BindDataMst_ColumnConfigGroup.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_ColumnConfigGroup/BindDataMst_ColumnConfigGroup.cshtml",
    "spaRoute": "/catalog/column-config-groups",
    "apiUrl": "/api/v1/column-config-groups?page=0&pageSize=50",
    "description": "Cấu hình hiển thị số thập phân cột.",
    "entityName": "Cấu hình số thập phân",
    "domainColumns": [
      {
        "key": "columnConfigGrpCode",
        "label": "Mã nhóm"
      },
      {
        "key": "columnGrpName",
        "label": "Tên nhóm cấu hình"
      },
      {
        "key": "columnGrpFormat",
        "label": "Số thập phân"
      },
      {
        "key": "columnGrpDesc",
        "label": "Mô tả"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 17,
    "loai": "cshtml",
    "tenMan": "binddatamst_contracttype",
    "exactFile": "BindDataMst_ContractType.cshtml",
    "folder": "Mst_ContractType",
    "rawFolder": "Mst_ContractType",
    "provenance": "port 1:1 BindDataMst_ContractType.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_ContractType/BindDataMst_ContractType.cshtml",
    "spaRoute": "/catalog/contract-types",
    "apiUrl": "/api/v1/contract-types?page=0&pageSize=50",
    "description": "Danh mục Loại hợp đồng.",
    "entityName": "Danh mục Loại hợp đồng",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã loại HĐ"
      },
      {
        "key": "name",
        "label": "Tên loại hợp đồng"
      },
      {
        "key": "typefixCode",
        "label": "Kiểu mã"
      },
      {
        "key": "typefixInput",
        "label": "Tiền/Hậu tố"
      },
      {
        "key": "flagGenContractNo",
        "label": "Tự sinh số"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 18,
    "loai": "cshtml",
    "tenMan": "binddatamst_customer",
    "exactFile": "BindDataMst_Customer.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 BindDataMst_Customer.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/BindDataMst_Customer.cshtml",
    "spaRoute": "/contract-parties",
    "apiUrl": "/api/v1/contract-parties",
    "description": "Quản lý các bên tham gia hợp đồng & gán khách hàng vào bên ký.",
    "entityName": "Các bên tham gia & Người ký",
    "domainColumns": [
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "partyCode",
        "label": "Mã bên"
      },
      {
        "key": "partyName",
        "label": "Tên bên / Khách hàng"
      },
      {
        "key": "mst",
        "label": "MST / CCCD"
      },
      {
        "key": "customerEmail",
        "label": "Email"
      },
      {
        "key": "contractPartyStatus",
        "label": "Trạng thái ký"
      }
    ]
  },
  {
    "index": 19,
    "loai": "cshtml",
    "tenMan": "binddatamst_customersearch",
    "exactFile": "BindDataMst_CustomerSearch.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 BindDataMst_CustomerSearch.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/BindDataMst_CustomerSearch.cshtml",
    "spaRoute": "/contract-parties",
    "apiUrl": "/api/v1/contract-parties",
    "description": "Quản lý các bên tham gia hợp đồng & gán khách hàng vào bên ký.",
    "entityName": "Các bên tham gia & Người ký",
    "domainColumns": [
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "partyCode",
        "label": "Mã bên"
      },
      {
        "key": "partyName",
        "label": "Tên bên / Khách hàng"
      },
      {
        "key": "mst",
        "label": "MST / CCCD"
      },
      {
        "key": "customerEmail",
        "label": "Email"
      },
      {
        "key": "contractPartyStatus",
        "label": "Trạng thái ký"
      }
    ]
  },
  {
    "index": 20,
    "loai": "cshtml",
    "tenMan": "binddatamst_finishedcontractreason",
    "exactFile": "BindDataMst_FinishedContractReason.cshtml",
    "folder": "Mst_FinishedContractReason",
    "rawFolder": "Mst_FinishedContractReason",
    "provenance": "port 1:1 BindDataMst_FinishedContractReason.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_FinishedContractReason/BindDataMst_FinishedContractReason.cshtml",
    "spaRoute": "/catalog/finished-reasons",
    "apiUrl": "/api/v1/finished-contract-reasons?page=0&pageSize=50",
    "description": "Danh mục Lý do kết thúc hợp đồng.",
    "entityName": "Lý do kết thúc hợp đồng",
    "domainColumns": [
      {
        "key": "contractFinishReasonCode",
        "label": "Mã lý do"
      },
      {
        "key": "contractFinishReasonName",
        "label": "Tên lý do kết thúc"
      },
      {
        "key": "finishType",
        "label": "Phân loại"
      },
      {
        "key": "finishDescription",
        "label": "Mô tả chi tiết"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 21,
    "loai": "cshtml",
    "tenMan": "binddatamst_product",
    "exactFile": "BindDataMst_Product.cshtml",
    "folder": "Mst_Product",
    "rawFolder": "Mst_Product",
    "provenance": "port 1:1 BindDataMst_Product.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Product/BindDataMst_Product.cshtml",
    "spaRoute": "/catalog/mst-products",
    "apiUrl": "/api/v1/master/products?page=0&pageSize=50",
    "description": "Danh mục Hàng hóa, Dịch vụ & Thông tin chi tiết.",
    "entityName": "Hàng hóa & Dịch vụ",
    "domainColumns": [
      {
        "key": "productCodeUser",
        "label": "Mã hàng"
      },
      {
        "key": "productName",
        "label": "Tên hàng hóa"
      },
      {
        "key": "productType",
        "label": "Loại hàng"
      },
      {
        "key": "unitCode",
        "label": "Đơn vị"
      },
      {
        "key": "upBuy",
        "label": "Giá mua"
      },
      {
        "key": "upSell",
        "label": "Giá bán"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 22,
    "loai": "cshtml",
    "tenMan": "binddatamst_submissionform",
    "exactFile": "BindDataMst_SubmissionForm.cshtml",
    "folder": "Mst_SubmissionForm",
    "rawFolder": "Mst_SubmissionForm",
    "provenance": "port 1:1 BindDataMst_SubmissionForm.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_SubmissionForm/BindDataMst_SubmissionForm.cshtml",
    "spaRoute": "/catalog/submission-forms",
    "apiUrl": "/api/v1/submission-forms?page=0&pageSize=50",
    "description": "Mẫu nội dung gửi Email / SMS / Zalo ZNS.",
    "entityName": "Mẫu gửi Email / SMS / ZNS",
    "domainColumns": [
      {
        "key": "subFormCode",
        "label": "Mã mẫu"
      },
      {
        "key": "subFormName",
        "label": "Tên mẫu gửi"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "idzns",
        "label": "ID mẫu ZNS"
      },
      {
        "key": "bulletinType",
        "label": "Loại bản tin"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 23,
    "loai": "cshtml",
    "tenMan": "binddataord_ord_orderpo",
    "exactFile": "BindDataOrd_Ord_OrderPO.cshtml",
    "folder": "Mst_Product",
    "rawFolder": "Mst_Product",
    "provenance": "port 1:1 BindDataOrd_Ord_OrderPO.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Product/BindDataOrd_Ord_OrderPO.cshtml",
    "spaRoute": "/catalog/order-pos",
    "apiUrl": "/api/v1/order-pos?page=0&pageSize=50",
    "description": "Danh sách Đơn hàng PO đại lý.",
    "entityName": "Đơn hàng PO đại lý",
    "domainColumns": [
      {
        "key": "orderPONo",
        "label": "Số đơn hàng"
      },
      {
        "key": "dealerCode",
        "label": "Đại lý"
      },
      {
        "key": "customerCode",
        "label": "Khách hàng"
      },
      {
        "key": "productName",
        "label": "Hàng hóa"
      },
      {
        "key": "totalValOrdActual",
        "label": "Tổng tiền"
      },
      {
        "key": "totalValPaid",
        "label": "Đã trả"
      },
      {
        "key": "ordStatus",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 24,
    "loai": "cshtml",
    "tenMan": "binddatazalocustomerinfo",
    "exactFile": "BindDataZaloCustomerInfo.cshtml",
    "folder": "Mst_Customer",
    "rawFolder": "Mst_Customer",
    "provenance": "port 1:1 BindDataZaloCustomerInfo.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Customer/BindDataZaloCustomerInfo.cshtml",
    "spaRoute": "/catalog/zalo-customers",
    "apiUrl": "/api/v1/master/zalo-customers?page=0&pageSize=50",
    "description": "Danh sách Khách hàng Zalo OA.",
    "entityName": "Liên kết Khách hàng Zalo OA",
    "domainColumns": [
      {
        "key": "userId",
        "label": "ZaloUserID"
      },
      {
        "key": "displayName",
        "label": "Họ tên Zalo"
      },
      {
        "key": "phone",
        "label": "Số điện thoại"
      },
      {
        "key": "customerCodeSys",
        "label": "Mã KH liên kết"
      },
      {
        "key": "logLUDTimeUTC",
        "label": "Cập nhật cuối"
      }
    ]
  },
  {
    "index": 25,
    "loai": "cshtml",
    "tenMan": "changepassword",
    "exactFile": "ChangePassword.cshtml",
    "folder": "Sys_User",
    "rawFolder": "Sys_User",
    "provenance": "port 1:1 ChangePassword.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Sys_User/ChangePassword.cshtml",
    "spaRoute": "/catalog/sys-users",
    "apiUrl": "/api/v1/master/sys-users?page=0&pageSize=50",
    "description": "Quản lý Người dùng & Đổi mật khẩu (Sys_User).",
    "entityName": "Người dùng hệ thống",
    "domainColumns": [
      {
        "key": "userCode",
        "label": "Mã người dùng"
      },
      {
        "key": "userName",
        "label": "Họ tên"
      },
      {
        "key": "eMail",
        "label": "Email"
      },
      {
        "key": "phoneNo",
        "label": "Điện thoại"
      },
      {
        "key": "departmentName",
        "label": "Phòng ban"
      },
      {
        "key": "userType",
        "label": "Loại user"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 26,
    "loai": "cshtml",
    "tenMan": "contact",
    "exactFile": "Contact.cshtml",
    "folder": "Home",
    "rawFolder": "Home",
    "provenance": "port 1:1 Contact.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Home/Contact.cshtml",
    "spaRoute": "/surveys",
    "apiUrl": "/api/v1/home/contact",
    "description": "Trang thông tin liên hệ và tiếp nhận yêu cầu hỗ trợ doanh nghiệp.",
    "entityName": "Khảo sát Đại lý & Mẫu Email",
    "domainColumns": [
      {
        "key": "dealerCode",
        "label": "Mã đại lý / Mẫu"
      },
      {
        "key": "title",
        "label": "Tiêu đề nội dung"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "score",
        "label": "Điểm đánh giá"
      },
      {
        "key": "flagActive",
        "label": "Hiệu lực"
      }
    ]
  },
  {
    "index": 27,
    "loai": "cshtml",
    "tenMan": "contract_contract_info_detail",
    "exactFile": "Contract_Contract_Info_Detail.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Contract_Contract_Info_Detail.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Contract_Contract_Info_Detail.cshtml",
    "spaRoute": "/contracts",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Quản lý danh sách, tạo mới, cập nhật và chi tiết Hợp đồng điện tử.",
    "entityName": "Hợp đồng điện tử",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề hợp đồng"
      },
      {
        "key": "type",
        "label": "Loại hợp đồng"
      },
      {
        "key": "value",
        "label": "Giá trị"
      },
      {
        "key": "signed",
        "label": "Tiến độ ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 28,
    "loai": "cshtml",
    "tenMan": "contract_contract_info_sign",
    "exactFile": "Contract_Contract_Info_Sign.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Contract_Contract_Info_Sign.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Contract_Contract_Info_Sign.cshtml",
    "spaRoute": "/contracts/sign-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Màn hình ký số đơn lẻ / ký nhiều hợp đồng (USB Token, Server HSM, Remote Signing).",
    "entityName": "Ký số & Gửi nhiều Hợp đồng",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề"
      },
      {
        "key": "signType",
        "label": "Kiểu ký số"
      },
      {
        "key": "signed",
        "label": "Đã ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 29,
    "loai": "cshtml",
    "tenMan": "create",
    "exactFile": "Create.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Create.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Create.cshtml",
    "spaRoute": "/contracts",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Quản lý danh sách, tạo mới, cập nhật và chi tiết Hợp đồng điện tử.",
    "entityName": "Hợp đồng điện tử",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề hợp đồng"
      },
      {
        "key": "type",
        "label": "Loại hợp đồng"
      },
      {
        "key": "value",
        "label": "Giá trị"
      },
      {
        "key": "signed",
        "label": "Tiến độ ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 30,
    "loai": "cshtml",
    "tenMan": "createmulti",
    "exactFile": "CreateMulti.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 CreateMulti.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/CreateMulti.cshtml",
    "spaRoute": "/contracts/create-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Xử lý lập hợp đồng hàng loạt, lưu nháp & kết quả xử lý lô hợp đồng.",
    "entityName": "Lập Hợp đồng hàng loạt",
    "domainColumns": [
      {
        "key": "batchGuid",
        "label": "Mã lô"
      },
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "customerName",
        "label": "Khách hàng / Đối tác"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "flagResult",
        "label": "Kết quả xử lý"
      }
    ]
  },
  {
    "index": 31,
    "loai": "cshtml",
    "tenMan": "customersign",
    "exactFile": "CustomerSign.cshtml",
    "folder": "ESign",
    "rawFolder": "ESign",
    "provenance": "port 1:1 CustomerSign.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/ESign/CustomerSign.cshtml",
    "spaRoute": "/esign-portal",
    "apiUrl": "/api/v1/esign/customer-sign",
    "description": "Cổng ký điện tử dành cho khách hàng/đối tác (CustomerSign / RemoteSigning / Success).",
    "entityName": "Cổng Ký đối tác ESign",
    "domainColumns": [
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "partyCode",
        "label": "Mã bên ký"
      },
      {
        "key": "userNameSign",
        "label": "Người ký"
      },
      {
        "key": "signType",
        "label": "Phương thức ký"
      },
      {
        "key": "otpCode",
        "label": "Xác thực OTP"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 32,
    "loai": "cshtml",
    "tenMan": "dashboardlicense",
    "exactFile": "DashboardLicense.cshtml",
    "folder": "Dashboard",
    "rawFolder": "Dashboard",
    "provenance": "port 1:1 DashboardLicense.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Dashboard/DashboardLicense.cshtml",
    "spaRoute": "/system-ops",
    "apiUrl": "/api/v1/dashboard/license",
    "description": "Theo dõi hạn mức License phát hành & sử dụng hợp đồng theo MST.",
    "entityName": "License, Thông báo & Tài khoản",
    "domainColumns": [
      {
        "key": "mst",
        "label": "MST đơn vị"
      },
      {
        "key": "packageId",
        "label": "Gói License"
      },
      {
        "key": "totalQty",
        "label": "Tổng số lượng"
      },
      {
        "key": "totalQtyUsed",
        "label": "Đã sử dụng"
      },
      {
        "key": "qtyRemain",
        "label": "Còn lại"
      },
      {
        "key": "licStatus",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 33,
    "loai": "cshtml",
    "tenMan": "dashboardsummary",
    "exactFile": "DashboardSummary.cshtml",
    "folder": "Dashboard",
    "rawFolder": "Dashboard",
    "provenance": "port 1:1 DashboardSummary.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Dashboard/DashboardSummary.cshtml",
    "spaRoute": "/",
    "apiUrl": "/api/v1/dashboard/summary",
    "description": "Bảng tổng hợp sản lượng, giá trị hợp đồng và trạng thái chờ ký.",
    "entityName": "Tổng quan điều hành Hợp đồng",
    "domainColumns": [
      {
        "key": "total",
        "label": "Tổng hợp đồng"
      },
      {
        "key": "awaitingSign",
        "label": "Đang chờ ký"
      },
      {
        "key": "completed",
        "label": "Đã hoàn tất"
      },
      {
        "key": "totalValue",
        "label": "Tổng giá trị"
      },
      {
        "key": "byType",
        "label": "Phân bổ loại HĐ"
      }
    ]
  },
  {
    "index": 34,
    "loai": "cshtml",
    "tenMan": "detailothertemplate",
    "exactFile": "DetailOtherTemplate.cshtml",
    "folder": "Mst_SubmissionForm",
    "rawFolder": "Mst_SubmissionForm",
    "provenance": "port 1:1 DetailOtherTemplate.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_SubmissionForm/DetailOtherTemplate.cshtml",
    "spaRoute": "/catalog/submission-forms",
    "apiUrl": "/api/v1/submission-forms?page=0&pageSize=50",
    "description": "Mẫu nội dung gửi Email / SMS / Zalo ZNS.",
    "entityName": "Mẫu gửi Email / SMS / ZNS",
    "domainColumns": [
      {
        "key": "subFormCode",
        "label": "Mã mẫu"
      },
      {
        "key": "subFormName",
        "label": "Tên mẫu gửi"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "idzns",
        "label": "ID mẫu ZNS"
      },
      {
        "key": "bulletinType",
        "label": "Loại bản tin"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 35,
    "loai": "cshtml",
    "tenMan": "detailznstemplate",
    "exactFile": "DetailZNSTemplate.cshtml",
    "folder": "Mst_SubmissionForm",
    "rawFolder": "Mst_SubmissionForm",
    "provenance": "port 1:1 DetailZNSTemplate.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_SubmissionForm/DetailZNSTemplate.cshtml",
    "spaRoute": "/catalog/submission-forms",
    "apiUrl": "/api/v1/submission-forms?page=0&pageSize=50",
    "description": "Mẫu nội dung gửi Email / SMS / Zalo ZNS.",
    "entityName": "Mẫu gửi Email / SMS / ZNS",
    "domainColumns": [
      {
        "key": "subFormCode",
        "label": "Mã mẫu"
      },
      {
        "key": "subFormName",
        "label": "Tên mẫu gửi"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "idzns",
        "label": "ID mẫu ZNS"
      },
      {
        "key": "bulletinType",
        "label": "Loại bản tin"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 36,
    "loai": "cshtml",
    "tenMan": "esign",
    "exactFile": "ESign.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 ESign.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/ESign.cshtml",
    "spaRoute": "/contracts/sign-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Màn hình ký số đơn lẻ / ký nhiều hợp đồng (USB Token, Server HSM, Remote Signing).",
    "entityName": "Ký số & Gửi nhiều Hợp đồng",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề"
      },
      {
        "key": "signType",
        "label": "Kiểu ký số"
      },
      {
        "key": "signed",
        "label": "Đã ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 37,
    "loai": "cshtml",
    "tenMan": "esign_multi",
    "exactFile": "ESign_Multi.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 ESign_Multi.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/ESign_Multi.cshtml",
    "spaRoute": "/contracts/sign-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Màn hình ký số đơn lẻ / ký nhiều hợp đồng (USB Token, Server HSM, Remote Signing).",
    "entityName": "Ký số & Gửi nhiều Hợp đồng",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề"
      },
      {
        "key": "signType",
        "label": "Kiểu ký số"
      },
      {
        "key": "signed",
        "label": "Đã ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 38,
    "loai": "cshtml",
    "tenMan": "esign_multiremote",
    "exactFile": "ESign_MultiRemote.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 ESign_MultiRemote.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/ESign_MultiRemote.cshtml",
    "spaRoute": "/contracts/sign-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Màn hình ký số đơn lẻ / ký nhiều hợp đồng (USB Token, Server HSM, Remote Signing).",
    "entityName": "Ký số & Gửi nhiều Hợp đồng",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề"
      },
      {
        "key": "signType",
        "label": "Kiểu ký số"
      },
      {
        "key": "signed",
        "label": "Đã ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 39,
    "loai": "cshtml",
    "tenMan": "esignremote",
    "exactFile": "ESignRemote.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 ESignRemote.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/ESignRemote.cshtml",
    "spaRoute": "/contracts/sign-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Màn hình ký số đơn lẻ / ký nhiều hợp đồng (USB Token, Server HSM, Remote Signing).",
    "entityName": "Ký số & Gửi nhiều Hợp đồng",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề"
      },
      {
        "key": "signType",
        "label": "Kiểu ký số"
      },
      {
        "key": "signed",
        "label": "Đã ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 40,
    "loai": "cshtml",
    "tenMan": "esignserver",
    "exactFile": "ESignServer.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 ESignServer.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/ESignServer.cshtml",
    "spaRoute": "/contracts/sign-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Màn hình ký số đơn lẻ / ký nhiều hợp đồng (USB Token, Server HSM, Remote Signing).",
    "entityName": "Ký số & Gửi nhiều Hợp đồng",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề"
      },
      {
        "key": "signType",
        "label": "Kiểu ký số"
      },
      {
        "key": "signed",
        "label": "Đã ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 41,
    "loai": "cshtml",
    "tenMan": "getbom",
    "exactFile": "GetBOM.cshtml",
    "folder": "Mst_Product",
    "rawFolder": "Mst_Product",
    "provenance": "port 1:1 GetBOM.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Product/GetBOM.cshtml",
    "spaRoute": "/catalog/prd-boms",
    "apiUrl": "/api/v1/master/product-boms?page=0&pageSize=50",
    "description": "Định mức thành phần BOM hàng hóa.",
    "entityName": "Định mức thành phần (BOM)",
    "domainColumns": [
      {
        "key": "productCodeParent",
        "label": "Mã hàng cha"
      },
      {
        "key": "productCode",
        "label": "Mã thành phần"
      },
      {
        "key": "productName",
        "label": "Tên thành phần"
      },
      {
        "key": "qty",
        "label": "Số lượng"
      },
      {
        "key": "mpUpBuy",
        "label": "Giá mua"
      },
      {
        "key": "mpUpSell",
        "label": "Giá bán"
      }
    ]
  },
  {
    "index": 42,
    "loai": "cshtml",
    "tenMan": "getfunction",
    "exactFile": "GetFunction.cshtml",
    "folder": "Sys_Access",
    "rawFolder": "Sys_Access",
    "provenance": "port 1:1 GetFunction.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Sys_Access/GetFunction.cshtml",
    "spaRoute": "/catalog/sys-access",
    "apiUrl": "/api/v1/master/sys-access?page=0&pageSize=50",
    "description": "Phân quyền Nhóm người dùng - Chức năng (Sys_Access).",
    "entityName": "Phân quyền Chức năng",
    "domainColumns": [
      {
        "key": "groupCode",
        "label": "Mã nhóm"
      },
      {
        "key": "objectCode",
        "label": "Mã chức năng"
      },
      {
        "key": "objectName",
        "label": "Tên chức năng"
      },
      {
        "key": "objectType",
        "label": "Loại Object"
      },
      {
        "key": "serviceCode",
        "label": "Dịch vụ"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 43,
    "loai": "cshtml",
    "tenMan": "getsysobject",
    "exactFile": "GetSysObject.cshtml",
    "folder": "Sys_Group",
    "rawFolder": "Sys_Group",
    "provenance": "port 1:1 GetSysObject.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Sys_Group/GetSysObject.cshtml",
    "spaRoute": "/catalog/sys-groups",
    "apiUrl": "/api/v1/sys-groups?page=0&pageSize=50",
    "description": "Quản lý Nhóm người dùng & gán Object/User.",
    "entityName": "Nhóm người dùng",
    "domainColumns": [
      {
        "key": "groupCode",
        "label": "Mã nhóm"
      },
      {
        "key": "groupName",
        "label": "Tên nhóm người dùng"
      },
      {
        "key": "mst",
        "label": "Mã đơn vị (MST)"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 44,
    "loai": "cshtml",
    "tenMan": "getsysuser",
    "exactFile": "GetSysUser.cshtml",
    "folder": "Sys_Group",
    "rawFolder": "Sys_Group",
    "provenance": "port 1:1 GetSysUser.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Sys_Group/GetSysUser.cshtml",
    "spaRoute": "/catalog/sys-groups",
    "apiUrl": "/api/v1/sys-groups?page=0&pageSize=50",
    "description": "Quản lý Nhóm người dùng & gán Object/User.",
    "entityName": "Nhóm người dùng",
    "domainColumns": [
      {
        "key": "groupCode",
        "label": "Mã nhóm"
      },
      {
        "key": "groupName",
        "label": "Tên nhóm người dùng"
      },
      {
        "key": "mst",
        "label": "Mã đơn vị (MST)"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 45,
    "loai": "cshtml",
    "tenMan": "guidoitac",
    "exactFile": "GuiDoiTac.cshtml",
    "folder": "EmailContent",
    "rawFolder": "EmailContent",
    "provenance": "port 1:1 GuiDoiTac.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/EmailContent/GuiDoiTac.cshtml",
    "spaRoute": "/surveys",
    "apiUrl": "/api/v1/email-contents/GuiDoiTac",
    "description": "Biên tập & gửi mẫu Email hệ thống.",
    "entityName": "Khảo sát Đại lý & Mẫu Email",
    "domainColumns": [
      {
        "key": "dealerCode",
        "label": "Mã đại lý / Mẫu"
      },
      {
        "key": "title",
        "label": "Tiêu đề nội dung"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "score",
        "label": "Điểm đánh giá"
      },
      {
        "key": "flagActive",
        "label": "Hiệu lực"
      }
    ]
  },
  {
    "index": 46,
    "loai": "cshtml",
    "tenMan": "guiotp",
    "exactFile": "GuiOTP.cshtml",
    "folder": "EmailContent",
    "rawFolder": "EmailContent",
    "provenance": "port 1:1 GuiOTP.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/EmailContent/GuiOTP.cshtml",
    "spaRoute": "/surveys",
    "apiUrl": "/api/v1/email-contents/GuiOTP",
    "description": "Biên tập & gửi mẫu Email hệ thống.",
    "entityName": "Khảo sát Đại lý & Mẫu Email",
    "domainColumns": [
      {
        "key": "dealerCode",
        "label": "Mã đại lý / Mẫu"
      },
      {
        "key": "title",
        "label": "Tiêu đề nội dung"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "score",
        "label": "Điểm đánh giá"
      },
      {
        "key": "flagActive",
        "label": "Hiệu lực"
      }
    ]
  },
  {
    "index": 47,
    "loai": "cshtml",
    "tenMan": "idealerdonganhsurvey",
    "exactFile": "IdealerDongAnhSurvey.cshtml",
    "folder": "Idealer",
    "rawFolder": "Idealer",
    "provenance": "port 1:1 IdealerDongAnhSurvey.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/Igoss/2022.9.Igoss/Views/Idealer/IdealerDongAnhSurvey.cshtml",
    "spaRoute": "/surveys",
    "apiUrl": "/api/v1/idealer/surveys/DONGANH",
    "description": "Khảo sát chất lượng dịch vụ đại lý DONGANH.",
    "entityName": "Khảo sát Đại lý & Mẫu Email",
    "domainColumns": [
      {
        "key": "dealerCode",
        "label": "Mã đại lý / Mẫu"
      },
      {
        "key": "title",
        "label": "Tiêu đề nội dung"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "score",
        "label": "Điểm đánh giá"
      },
      {
        "key": "flagActive",
        "label": "Hiệu lực"
      }
    ]
  },
  {
    "index": 48,
    "loai": "cshtml",
    "tenMan": "idealerhaiphongsurvey",
    "exactFile": "IdealerHaiPhongSurvey.cshtml",
    "folder": "Idealer",
    "rawFolder": "Idealer",
    "provenance": "port 1:1 IdealerHaiPhongSurvey.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/Igoss/2022.9.Igoss/Views/Idealer/IdealerHaiPhongSurvey.cshtml",
    "spaRoute": "/surveys",
    "apiUrl": "/api/v1/idealer/surveys/HAIPHONG",
    "description": "Khảo sát chất lượng dịch vụ đại lý HAIPHONG.",
    "entityName": "Khảo sát Đại lý & Mẫu Email",
    "domainColumns": [
      {
        "key": "dealerCode",
        "label": "Mã đại lý / Mẫu"
      },
      {
        "key": "title",
        "label": "Tiêu đề nội dung"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "score",
        "label": "Điểm đánh giá"
      },
      {
        "key": "flagActive",
        "label": "Hiệu lực"
      }
    ]
  },
  {
    "index": 49,
    "loai": "cshtml",
    "tenMan": "idealerlamkinhsurvey",
    "exactFile": "IdealerLamKinhSurvey.cshtml",
    "folder": "Idealer",
    "rawFolder": "Idealer",
    "provenance": "port 1:1 IdealerLamKinhSurvey.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/Igoss/2022.9.Igoss/Views/Idealer/IdealerLamKinhSurvey.cshtml",
    "spaRoute": "/surveys",
    "apiUrl": "/api/v1/idealer/surveys/LAMKINH",
    "description": "Khảo sát chất lượng dịch vụ đại lý LAMKINH.",
    "entityName": "Khảo sát Đại lý & Mẫu Email",
    "domainColumns": [
      {
        "key": "dealerCode",
        "label": "Mã đại lý / Mẫu"
      },
      {
        "key": "title",
        "label": "Tiêu đề nội dung"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "score",
        "label": "Điểm đánh giá"
      },
      {
        "key": "flagActive",
        "label": "Hiệu lực"
      }
    ]
  },
  {
    "index": 50,
    "loai": "cshtml",
    "tenMan": "idealerninhbinhsurvey",
    "exactFile": "IdealerNinhBinhSurvey.cshtml",
    "folder": "Idealer",
    "rawFolder": "Idealer",
    "provenance": "port 1:1 IdealerNinhBinhSurvey.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/Igoss/2022.9.Igoss/Views/Idealer/IdealerNinhBinhSurvey.cshtml",
    "spaRoute": "/surveys",
    "apiUrl": "/api/v1/idealer/surveys/NINHBINH",
    "description": "Khảo sát chất lượng dịch vụ đại lý NINHBINH.",
    "entityName": "Khảo sát Đại lý & Mẫu Email",
    "domainColumns": [
      {
        "key": "dealerCode",
        "label": "Mã đại lý / Mẫu"
      },
      {
        "key": "title",
        "label": "Tiêu đề nội dung"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "score",
        "label": "Điểm đánh giá"
      },
      {
        "key": "flagActive",
        "label": "Hiệu lực"
      }
    ]
  },
  {
    "index": 51,
    "loai": "cshtml",
    "tenMan": "ketthuchd",
    "exactFile": "KetThucHD.cshtml",
    "folder": "EmailContent",
    "rawFolder": "EmailContent",
    "provenance": "port 1:1 KetThucHD.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/EmailContent/KetThucHD.cshtml",
    "spaRoute": "/surveys",
    "apiUrl": "/api/v1/email-contents/KetThucHD",
    "description": "Biên tập & gửi mẫu Email hệ thống.",
    "entityName": "Khảo sát Đại lý & Mẫu Email",
    "domainColumns": [
      {
        "key": "dealerCode",
        "label": "Mã đại lý / Mẫu"
      },
      {
        "key": "title",
        "label": "Tiêu đề nội dung"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "score",
        "label": "Điểm đánh giá"
      },
      {
        "key": "flagActive",
        "label": "Hiệu lực"
      }
    ]
  },
  {
    "index": 52,
    "loai": "cshtml",
    "tenMan": "loadcontract_contractparty",
    "exactFile": "LoadContract_ContractParty.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 LoadContract_ContractParty.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/LoadContract_ContractParty.cshtml",
    "spaRoute": "/contract-parties",
    "apiUrl": "/api/v1/contract-parties",
    "description": "Quản lý các bên tham gia hợp đồng & gán khách hàng vào bên ký.",
    "entityName": "Các bên tham gia & Người ký",
    "domainColumns": [
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "partyCode",
        "label": "Mã bên"
      },
      {
        "key": "partyName",
        "label": "Tên bên / Khách hàng"
      },
      {
        "key": "mst",
        "label": "MST / CCCD"
      },
      {
        "key": "customerEmail",
        "label": "Email"
      },
      {
        "key": "contractPartyStatus",
        "label": "Trạng thái ký"
      }
    ]
  },
  {
    "index": 53,
    "loai": "cshtml",
    "tenMan": "loaddata",
    "exactFile": "LoadData.cshtml",
    "folder": "Mst_Product",
    "rawFolder": "Mst_Product",
    "provenance": "port 1:1 LoadData.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Product/LoadData.cshtml",
    "spaRoute": "/catalog/mst-products",
    "apiUrl": "/api/v1/master/products?page=0&pageSize=50",
    "description": "Danh mục Hàng hóa, Dịch vụ & Thông tin chi tiết.",
    "entityName": "Hàng hóa & Dịch vụ",
    "domainColumns": [
      {
        "key": "productCodeUser",
        "label": "Mã hàng"
      },
      {
        "key": "productName",
        "label": "Tên hàng hóa"
      },
      {
        "key": "productType",
        "label": "Loại hàng"
      },
      {
        "key": "unitCode",
        "label": "Đơn vị"
      },
      {
        "key": "upBuy",
        "label": "Giá mua"
      },
      {
        "key": "upSell",
        "label": "Giá bán"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 54,
    "loai": "cshtml",
    "tenMan": "loadmst_area",
    "exactFile": "LoadMst_Area.cshtml",
    "folder": "LoadDataCustomer",
    "rawFolder": "LoadDataCustomer",
    "provenance": "port 1:1 LoadMst_Area.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/LoadDataCustomer/LoadMst_Area.cshtml",
    "spaRoute": "/catalog/areas",
    "apiUrl": "/api/v1/loaddata/areas?page=0&pageSize=50",
    "description": "Tra cứu Khu vực phân cấp.",
    "entityName": "Khu vực phân cấp",
    "domainColumns": [
      {
        "key": "areaCode",
        "label": "Mã khu vực"
      },
      {
        "key": "areaName",
        "label": "Tên khu vực"
      },
      {
        "key": "areaCodeParent",
        "label": "Khu vực cha"
      },
      {
        "key": "areaDesc",
        "label": "Mô tả"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 55,
    "loai": "cshtml",
    "tenMan": "loadmst_contracttype",
    "exactFile": "LoadMst_ContractType.cshtml",
    "folder": "LoadData",
    "rawFolder": "LoadData",
    "provenance": "port 1:1 LoadMst_ContractType.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/LoadData/LoadMst_ContractType.cshtml",
    "spaRoute": "/catalog/loaddata-contract-types",
    "apiUrl": "/api/v1/loaddata/contract-types?page=0&pageSize=50",
    "description": "Tra cứu danh mục Loại hợp đồng.",
    "entityName": "Tra cứu Loại hợp đồng",
    "domainColumns": [
      {
        "key": "contractType",
        "label": "Mã loại HĐ"
      },
      {
        "key": "contractTypeName",
        "label": "Tên loại hợp đồng"
      },
      {
        "key": "description",
        "label": "Mô tả"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 56,
    "loai": "cshtml",
    "tenMan": "loadmst_customer",
    "exactFile": "LoadMst_Customer.cshtml",
    "folder": "LoadDataCustomer",
    "rawFolder": "LoadDataCustomer",
    "provenance": "port 1:1 LoadMst_Customer.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/LoadDataCustomer/LoadMst_Customer.cshtml",
    "spaRoute": "/catalog/mst-customers",
    "apiUrl": "/api/v1/loaddata/customers?page=0&pageSize=50",
    "description": "Tra cứu Khách hàng theo khu vực.",
    "entityName": "Khách hàng & Đối tác",
    "domainColumns": [
      {
        "key": "customerCode",
        "label": "Mã khách hàng"
      },
      {
        "key": "customerName",
        "label": "Tên khách hàng"
      },
      {
        "key": "customerType",
        "label": "Loại KH"
      },
      {
        "key": "mst",
        "label": "MST / CCCD"
      },
      {
        "key": "customerMobilePhone",
        "label": "ĐT di động"
      },
      {
        "key": "contactEmail",
        "label": "Email liên hệ"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 57,
    "loai": "cshtml",
    "tenMan": "loadmst_customergroup",
    "exactFile": "LoadMst_CustomerGroup.cshtml",
    "folder": "LoadDataCustomer",
    "rawFolder": "LoadDataCustomer",
    "provenance": "port 1:1 LoadMst_CustomerGroup.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/LoadDataCustomer/LoadMst_CustomerGroup.cshtml",
    "spaRoute": "/catalog/customer-groups",
    "apiUrl": "/api/v1/loaddata/customer-groups?page=0&pageSize=50",
    "description": "Tra cứu Nhóm khách hàng.",
    "entityName": "Nhóm khách hàng",
    "domainColumns": [
      {
        "key": "customerGrpCode",
        "label": "Mã nhóm KH"
      },
      {
        "key": "customerGrpName",
        "label": "Tên nhóm KH"
      },
      {
        "key": "customerGrpCodeParent",
        "label": "Nhóm cha"
      },
      {
        "key": "customerGrpDesc",
        "label": "Mô tả"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 58,
    "loai": "cshtml",
    "tenMan": "loadmst_customersource",
    "exactFile": "LoadMst_CustomerSource.cshtml",
    "folder": "LoadDataCustomer",
    "rawFolder": "LoadDataCustomer",
    "provenance": "port 1:1 LoadMst_CustomerSource.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/LoadDataCustomer/LoadMst_CustomerSource.cshtml",
    "spaRoute": "/catalog/customer-sources",
    "apiUrl": "/api/v1/loaddata/customer-sources?page=0&pageSize=50",
    "description": "Tra cứu Nguồn khách hàng.",
    "entityName": "Nguồn khách hàng",
    "domainColumns": [
      {
        "key": "customerSourceCode",
        "label": "Mã nguồn KH"
      },
      {
        "key": "customerSourceName",
        "label": "Tên nguồn KH"
      },
      {
        "key": "customerSourceCodeParent",
        "label": "Nguồn cha"
      },
      {
        "key": "customerSourceDesc",
        "label": "Mô tả"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 59,
    "loai": "cshtml",
    "tenMan": "loadmst_district",
    "exactFile": "LoadMst_District.cshtml",
    "folder": "LoadData",
    "rawFolder": "LoadData",
    "provenance": "port 1:1 LoadMst_District.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/LoadData/LoadMst_District.cshtml",
    "spaRoute": "/catalog/districts",
    "apiUrl": "/api/v1/loaddata/districts?page=0&pageSize=50",
    "description": "Tra cứu danh mục Quận / Huyện.",
    "entityName": "Quận / Huyện",
    "domainColumns": [
      {
        "key": "districtCode",
        "label": "Mã quận/huyện"
      },
      {
        "key": "provinceCode",
        "label": "Mã tỉnh"
      },
      {
        "key": "districtName",
        "label": "Tên quận/huyện"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 60,
    "loai": "cshtml",
    "tenMan": "loadmst_govidtype",
    "exactFile": "LoadMst_GovIDType.cshtml",
    "folder": "LoadDataCustomer",
    "rawFolder": "LoadDataCustomer",
    "provenance": "port 1:1 LoadMst_GovIDType.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/LoadDataCustomer/LoadMst_GovIDType.cshtml",
    "spaRoute": "/catalog/gov-id-types",
    "apiUrl": "/api/v1/loaddata/gov-id-types?page=0&pageSize=50",
    "description": "Tra cứu Loại giấy tờ định danh.",
    "entityName": "Loại giấy tờ định danh",
    "domainColumns": [
      {
        "key": "govIDType",
        "label": "Mã giấy tờ"
      },
      {
        "key": "govIDTypeName",
        "label": "Tên loại giấy tờ"
      },
      {
        "key": "remark",
        "label": "Ghi chú"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 61,
    "loai": "cshtml",
    "tenMan": "loadmst_province",
    "exactFile": "LoadMst_Province.cshtml",
    "folder": "LoadDataCustomer",
    "rawFolder": "LoadDataCustomer",
    "provenance": "port 1:1 LoadMst_Province.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/LoadDataCustomer/LoadMst_Province.cshtml",
    "spaRoute": "/catalog/provinces",
    "apiUrl": "/api/v1/loaddata/provinces?page=0&pageSize=50",
    "description": "Tra cứu Tỉnh / Thành phố.",
    "entityName": "Tỉnh / Thành phố",
    "domainColumns": [
      {
        "key": "provinceCode",
        "label": "Mã tỉnh"
      },
      {
        "key": "provinceName",
        "label": "Tên tỉnh / thành phố"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 62,
    "loai": "cshtml",
    "tenMan": "loadmst_ward",
    "exactFile": "LoadMst_Ward.cshtml",
    "folder": "LoadData",
    "rawFolder": "LoadData",
    "provenance": "port 1:1 LoadMst_Ward.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/LoadData/LoadMst_Ward.cshtml",
    "spaRoute": "/catalog/wards",
    "apiUrl": "/api/v1/loaddata/wards?page=0&pageSize=50",
    "description": "Tra cứu danh mục Phường / Xã.",
    "entityName": "Phường / Xã",
    "domainColumns": [
      {
        "key": "wardCode",
        "label": "Mã phường/xã"
      },
      {
        "key": "provinceCode",
        "label": "Mã tỉnh"
      },
      {
        "key": "districtCode",
        "label": "Mã huyện"
      },
      {
        "key": "wardName",
        "label": "Tên phường/xã"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 63,
    "loai": "cshtml",
    "tenMan": "maininformation",
    "exactFile": "MainInformation.cshtml",
    "folder": "Mst_Customer",
    "rawFolder": "Mst_Customer",
    "provenance": "port 1:1 MainInformation.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Customer/MainInformation.cshtml",
    "spaRoute": "/catalog/mst-customers",
    "apiUrl": "/api/v1/master/customers?page=0&pageSize=50",
    "description": "Thông tin chính & bổ sung Khách hàng.",
    "entityName": "Khách hàng & Đối tác",
    "domainColumns": [
      {
        "key": "customerCode",
        "label": "Mã khách hàng"
      },
      {
        "key": "customerName",
        "label": "Tên khách hàng"
      },
      {
        "key": "customerType",
        "label": "Loại KH"
      },
      {
        "key": "mst",
        "label": "MST / CCCD"
      },
      {
        "key": "customerMobilePhone",
        "label": "ĐT di động"
      },
      {
        "key": "contactEmail",
        "label": "Email liên hệ"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 64,
    "loai": "cshtml",
    "tenMan": "modal",
    "exactFile": "Modal.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Modal.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Modal.cshtml",
    "spaRoute": "/contracts",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Quản lý danh sách, tạo mới, cập nhật và chi tiết Hợp đồng điện tử.",
    "entityName": "Hợp đồng điện tử",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề hợp đồng"
      },
      {
        "key": "type",
        "label": "Loại hợp đồng"
      },
      {
        "key": "value",
        "label": "Giá trị"
      },
      {
        "key": "signed",
        "label": "Tiến độ ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 65,
    "loai": "cshtml",
    "tenMan": "modal_20221102",
    "exactFile": "Modal_20221102.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Modal_20221102.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Modal_20221102.cshtml",
    "spaRoute": "/contracts",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Quản lý danh sách, tạo mới, cập nhật và chi tiết Hợp đồng điện tử.",
    "entityName": "Hợp đồng điện tử",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề hợp đồng"
      },
      {
        "key": "type",
        "label": "Loại hợp đồng"
      },
      {
        "key": "value",
        "label": "Giá trị"
      },
      {
        "key": "signed",
        "label": "Tiến độ ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 66,
    "loai": "cshtml",
    "tenMan": "modal_mst_customer",
    "exactFile": "Modal_Mst_Customer.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Modal_Mst_Customer.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Modal_Mst_Customer.cshtml",
    "spaRoute": "/contract-parties",
    "apiUrl": "/api/v1/contract-parties",
    "description": "Quản lý các bên tham gia hợp đồng & gán khách hàng vào bên ký.",
    "entityName": "Các bên tham gia & Người ký",
    "domainColumns": [
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "partyCode",
        "label": "Mã bên"
      },
      {
        "key": "partyName",
        "label": "Tên bên / Khách hàng"
      },
      {
        "key": "mst",
        "label": "MST / CCCD"
      },
      {
        "key": "customerEmail",
        "label": "Email"
      },
      {
        "key": "contractPartyStatus",
        "label": "Trạng thái ký"
      }
    ]
  },
  {
    "index": 67,
    "loai": "cshtml",
    "tenMan": "modal_process_multicontract",
    "exactFile": "Modal_Process_MultiContract.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Modal_Process_MultiContract.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Modal_Process_MultiContract.cshtml",
    "spaRoute": "/contracts/create-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Xử lý lập hợp đồng hàng loạt, lưu nháp & kết quả xử lý lô hợp đồng.",
    "entityName": "Lập Hợp đồng hàng loạt",
    "domainColumns": [
      {
        "key": "batchGuid",
        "label": "Mã lô"
      },
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "customerName",
        "label": "Khách hàng / Đối tác"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "flagResult",
        "label": "Kết quả xử lý"
      }
    ]
  },
  {
    "index": 68,
    "loai": "cshtml",
    "tenMan": "modal_sendmulti",
    "exactFile": "Modal_SendMulti.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Modal_SendMulti.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Modal_SendMulti.cshtml",
    "spaRoute": "/contracts/sign-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Theo dõi lịch sử gửi hợp đồng và gửi hàng loạt đến các bên ký.",
    "entityName": "Ký số & Gửi nhiều Hợp đồng",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề"
      },
      {
        "key": "signType",
        "label": "Kiểu ký số"
      },
      {
        "key": "signed",
        "label": "Đã ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 69,
    "loai": "cshtml",
    "tenMan": "modal_signmulti",
    "exactFile": "Modal_SignMulti.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Modal_SignMulti.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Modal_SignMulti.cshtml",
    "spaRoute": "/contracts/sign-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Màn hình ký số đơn lẻ / ký nhiều hợp đồng (USB Token, Server HSM, Remote Signing).",
    "entityName": "Ký số & Gửi nhiều Hợp đồng",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề"
      },
      {
        "key": "signType",
        "label": "Kiểu ký số"
      },
      {
        "key": "signed",
        "label": "Đã ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 70,
    "loai": "cshtml",
    "tenMan": "modals",
    "exactFile": "Modals.cshtml",
    "folder": "Mst_Customer",
    "rawFolder": "Mst_Customer",
    "provenance": "port 1:1 Modals.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Customer/Modals.cshtml",
    "spaRoute": "/catalog/mst-customers",
    "apiUrl": "/api/v1/mst-customers/dynamic-fields",
    "description": "Trường động & kiểm tra trùng khách hàng.",
    "entityName": "Khách hàng & Đối tác",
    "domainColumns": [
      {
        "key": "customerCode",
        "label": "Mã khách hàng"
      },
      {
        "key": "customerName",
        "label": "Tên khách hàng"
      },
      {
        "key": "customerType",
        "label": "Loại KH"
      },
      {
        "key": "mst",
        "label": "MST / CCCD"
      },
      {
        "key": "customerMobilePhone",
        "label": "ĐT di động"
      },
      {
        "key": "contactEmail",
        "label": "Email liên hệ"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 71,
    "loai": "cshtml",
    "tenMan": "mst_channel_info",
    "exactFile": "Mst_Channel_Info.cshtml",
    "folder": "Mst_Channel",
    "rawFolder": "Mst_Channel",
    "provenance": "port 1:1 Mst_Channel_Info.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Channel/Mst_Channel_Info.cshtml",
    "spaRoute": "/catalog/mst-channels",
    "apiUrl": "/api/v1/master/channels?page=0&pageSize=50",
    "description": "Danh mục cấu hình Kênh gửi (Tất cả Email/SMS/Zalo).",
    "entityName": "Danh mục Kênh gửi",
    "domainColumns": [
      {
        "key": "channelCode",
        "label": "Mã kênh"
      },
      {
        "key": "channelType",
        "label": "Loại kênh"
      },
      {
        "key": "channelName",
        "label": "Tên kênh gửi"
      },
      {
        "key": "providerName",
        "label": "Nhà cung cấp"
      },
      {
        "key": "accountOrSender",
        "label": "Tài khoản / BrandName"
      },
      {
        "key": "flagActive",
        "label": "Hoạt động"
      }
    ]
  },
  {
    "index": 72,
    "loai": "cshtml",
    "tenMan": "notification",
    "exactFile": "Notification.cshtml",
    "folder": "ESign",
    "rawFolder": "ESign",
    "provenance": "port 1:1 Notification.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/ESign/Notification.cshtml",
    "spaRoute": "/esign-portal",
    "apiUrl": "/api/v1/esign/notifications",
    "description": "Quản lý thông báo lỗi/cảnh báo và trạng thái phiên ký ESign.",
    "entityName": "Cổng Ký đối tác ESign",
    "domainColumns": [
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "partyCode",
        "label": "Mã bên ký"
      },
      {
        "key": "userNameSign",
        "label": "Người ký"
      },
      {
        "key": "signType",
        "label": "Phương thức ký"
      },
      {
        "key": "otpCode",
        "label": "Xác thực OTP"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 73,
    "loai": "cshtml",
    "tenMan": "productinformation",
    "exactFile": "ProductInformation.cshtml",
    "folder": "Mst_Product",
    "rawFolder": "Mst_Product",
    "provenance": "port 1:1 ProductInformation.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Product/ProductInformation.cshtml",
    "spaRoute": "/catalog/mst-products",
    "apiUrl": "/api/v1/master/products?page=0&pageSize=50",
    "description": "Danh mục Hàng hóa, Dịch vụ & Thông tin chi tiết.",
    "entityName": "Hàng hóa & Dịch vụ",
    "domainColumns": [
      {
        "key": "productCodeUser",
        "label": "Mã hàng"
      },
      {
        "key": "productName",
        "label": "Tên hàng hóa"
      },
      {
        "key": "productType",
        "label": "Loại hàng"
      },
      {
        "key": "unitCode",
        "label": "Đơn vị"
      },
      {
        "key": "upBuy",
        "label": "Giá mua"
      },
      {
        "key": "upSell",
        "label": "Giá bán"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 74,
    "loai": "cshtml",
    "tenMan": "productinformation_update",
    "exactFile": "ProductInformation_Update.cshtml",
    "folder": "Mst_Product",
    "rawFolder": "Mst_Product",
    "provenance": "port 1:1 ProductInformation_Update.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Product/ProductInformation_Update.cshtml",
    "spaRoute": "/catalog/mst-products",
    "apiUrl": "/api/v1/master/products?page=0&pageSize=50",
    "description": "Danh mục Hàng hóa, Dịch vụ & Thông tin chi tiết.",
    "entityName": "Hàng hóa & Dịch vụ",
    "domainColumns": [
      {
        "key": "productCodeUser",
        "label": "Mã hàng"
      },
      {
        "key": "productName",
        "label": "Tên hàng hóa"
      },
      {
        "key": "productType",
        "label": "Loại hàng"
      },
      {
        "key": "unitCode",
        "label": "Đơn vị"
      },
      {
        "key": "upBuy",
        "label": "Giá mua"
      },
      {
        "key": "upSell",
        "label": "Giá bán"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 75,
    "loai": "cshtml",
    "tenMan": "productingredient",
    "exactFile": "ProductIngredient.cshtml",
    "folder": "Mst_Product",
    "rawFolder": "Mst_Product",
    "provenance": "port 1:1 ProductIngredient.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Product/ProductIngredient.cshtml",
    "spaRoute": "/catalog/prd-boms",
    "apiUrl": "/api/v1/master/product-boms?page=0&pageSize=50",
    "description": "Định mức thành phần BOM hàng hóa.",
    "entityName": "Định mức thành phần (BOM)",
    "domainColumns": [
      {
        "key": "productCodeParent",
        "label": "Mã hàng cha"
      },
      {
        "key": "productCode",
        "label": "Mã thành phần"
      },
      {
        "key": "productName",
        "label": "Tên thành phần"
      },
      {
        "key": "qty",
        "label": "Số lượng"
      },
      {
        "key": "mpUpBuy",
        "label": "Giá mua"
      },
      {
        "key": "mpUpSell",
        "label": "Giá bán"
      }
    ]
  },
  {
    "index": 76,
    "loai": "cshtml",
    "tenMan": "productotherinformation",
    "exactFile": "ProductOtherInformation.cshtml",
    "folder": "Mst_Product",
    "rawFolder": "Mst_Product",
    "provenance": "port 1:1 ProductOtherInformation.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Product/ProductOtherInformation.cshtml",
    "spaRoute": "/catalog/mst-products",
    "apiUrl": "/api/v1/master/products?page=0&pageSize=50",
    "description": "Danh mục Hàng hóa, Dịch vụ & Thông tin chi tiết.",
    "entityName": "Hàng hóa & Dịch vụ",
    "domainColumns": [
      {
        "key": "productCodeUser",
        "label": "Mã hàng"
      },
      {
        "key": "productName",
        "label": "Tên hàng hóa"
      },
      {
        "key": "productType",
        "label": "Loại hàng"
      },
      {
        "key": "unitCode",
        "label": "Đơn vị"
      },
      {
        "key": "upBuy",
        "label": "Giá mua"
      },
      {
        "key": "upSell",
        "label": "Giá bán"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 77,
    "loai": "cshtml",
    "tenMan": "remotesigning",
    "exactFile": "RemoteSigning.cshtml",
    "folder": "ESign",
    "rawFolder": "ESign",
    "provenance": "port 1:1 RemoteSigning.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/ESign/RemoteSigning.cshtml",
    "spaRoute": "/esign-portal",
    "apiUrl": "/api/v1/esign/customer-sign",
    "description": "Cổng ký điện tử dành cho khách hàng/đối tác (CustomerSign / RemoteSigning / Success).",
    "entityName": "Cổng Ký đối tác ESign",
    "domainColumns": [
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "partyCode",
        "label": "Mã bên ký"
      },
      {
        "key": "userNameSign",
        "label": "Người ký"
      },
      {
        "key": "signType",
        "label": "Phương thức ký"
      },
      {
        "key": "otpCode",
        "label": "Xác thực OTP"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 78,
    "loai": "cshtml",
    "tenMan": "s",
    "exactFile": "s.cshtml",
    "folder": "Home",
    "rawFolder": "Home",
    "provenance": "port 1:1 s.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/Igoss/2022.9.Igoss/Publish/Views/Home/s.cshtml",
    "spaRoute": "/esign-workbench",
    "apiUrl": "/api/v1/system/health-snapshot",
    "description": "Ảnh chụp nhanh sức khỏe cơ sở dữ liệu và dịch vụ ký số.",
    "entityName": "Kiểm thử & Tiến trình Ký số",
    "domainColumns": [
      {
        "key": "jobCode",
        "label": "Mã tiến trình / Test"
      },
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "signType",
        "label": "Chế độ CKS"
      },
      {
        "key": "progressPercent",
        "label": "Tiến độ (%)"
      },
      {
        "key": "serialNumber",
        "label": "Serial chứng thư"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 79,
    "loai": "cshtml",
    "tenMan": "scripts",
    "exactFile": "Scripts.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Scripts.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Scripts.cshtml",
    "spaRoute": "/contracts",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Quản lý danh sách, tạo mới, cập nhật và chi tiết Hợp đồng điện tử.",
    "entityName": "Hợp đồng điện tử",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề hợp đồng"
      },
      {
        "key": "type",
        "label": "Loại hợp đồng"
      },
      {
        "key": "value",
        "label": "Giá trị"
      },
      {
        "key": "signed",
        "label": "Tiến độ ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 80,
    "loai": "cshtml",
    "tenMan": "scripts_20220111",
    "exactFile": "Scripts_20220111.cshtml",
    "folder": "Contract_TempContract",
    "rawFolder": "Contract_TempContract",
    "provenance": "port 1:1 Scripts_20220111.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_TempContract/Scripts_20220111.cshtml",
    "spaRoute": "/temp-contracts",
    "apiUrl": "/api/v1/temp-contracts?page=0&pageSize=30",
    "description": "Quản lý Mẫu hợp đồng chuẩn (Contract_TempContract) và áp dụng sinh hợp đồng.",
    "entityName": "Mẫu Hợp đồng chuẩn",
    "domainColumns": [
      {
        "key": "tContractCode",
        "label": "Mã mẫu"
      },
      {
        "key": "tContracName",
        "label": "Tên mẫu HĐ"
      },
      {
        "key": "contractType",
        "label": "Loại HĐ"
      },
      {
        "key": "partiesCount",
        "label": "Số bên mặc định"
      },
      {
        "key": "flagCheckOrderSign",
        "label": "Ký tuần tự"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 81,
    "loai": "cshtml",
    "tenMan": "scripts_20221102",
    "exactFile": "Scripts_20221102.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Scripts_20221102.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Scripts_20221102.cshtml",
    "spaRoute": "/contracts",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Quản lý danh sách, tạo mới, cập nhật và chi tiết Hợp đồng điện tử.",
    "entityName": "Hợp đồng điện tử",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề hợp đồng"
      },
      {
        "key": "type",
        "label": "Loại hợp đồng"
      },
      {
        "key": "value",
        "label": "Giá trị"
      },
      {
        "key": "signed",
        "label": "Tiến độ ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 82,
    "loai": "cshtml",
    "tenMan": "scripts_common",
    "exactFile": "Scripts_Common.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Scripts_Common.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Scripts_Common.cshtml",
    "spaRoute": "/contracts",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Quản lý danh sách, tạo mới, cập nhật và chi tiết Hợp đồng điện tử.",
    "entityName": "Hợp đồng điện tử",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề hợp đồng"
      },
      {
        "key": "type",
        "label": "Loại hợp đồng"
      },
      {
        "key": "value",
        "label": "Giá trị"
      },
      {
        "key": "signed",
        "label": "Tiến độ ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 83,
    "loai": "cshtml",
    "tenMan": "scripts_createcontract",
    "exactFile": "Scripts_CreateContract.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Scripts_CreateContract.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Scripts_CreateContract.cshtml",
    "spaRoute": "/contracts",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Quản lý danh sách, tạo mới, cập nhật và chi tiết Hợp đồng điện tử.",
    "entityName": "Hợp đồng điện tử",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề hợp đồng"
      },
      {
        "key": "type",
        "label": "Loại hợp đồng"
      },
      {
        "key": "value",
        "label": "Giá trị"
      },
      {
        "key": "signed",
        "label": "Tiến độ ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 84,
    "loai": "cshtml",
    "tenMan": "scripts_createmulti",
    "exactFile": "Scripts_CreateMulti.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Scripts_CreateMulti.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Scripts_CreateMulti.cshtml",
    "spaRoute": "/contracts/create-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Xử lý lập hợp đồng hàng loạt, lưu nháp & kết quả xử lý lô hợp đồng.",
    "entityName": "Lập Hợp đồng hàng loạt",
    "domainColumns": [
      {
        "key": "batchGuid",
        "label": "Mã lô"
      },
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "customerName",
        "label": "Khách hàng / Đối tác"
      },
      {
        "key": "channelType",
        "label": "Kênh gửi"
      },
      {
        "key": "flagResult",
        "label": "Kết quả xử lý"
      }
    ]
  },
  {
    "index": 85,
    "loai": "cshtml",
    "tenMan": "scripts_pdf",
    "exactFile": "Scripts_Pdf.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Scripts_Pdf.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Scripts_Pdf.cshtml",
    "spaRoute": "/pdf-templates",
    "apiUrl": "/api/v1/contracts/templates",
    "description": "Thiết kế khung PDF, tọa độ ô ký số và tham số chuẩn hợp đồng.",
    "entityName": "Mẫu Ô ký PDF & Tham số động",
    "domainColumns": [
      {
        "key": "elementCode",
        "label": "Mã ô / Tham số"
      },
      {
        "key": "elementName",
        "label": "Tên ô ký"
      },
      {
        "key": "elementType",
        "label": "Loại ô"
      },
      {
        "key": "signByCode",
        "label": "Bên ký"
      },
      {
        "key": "pageIdx",
        "label": "Trang PDF"
      },
      {
        "key": "elementX",
        "label": "Tọa độ X/Y"
      }
    ]
  },
  {
    "index": 86,
    "loai": "cshtml",
    "tenMan": "scripts_pdf_detail",
    "exactFile": "Scripts_Pdf_Detail.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Scripts_Pdf_Detail.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Scripts_Pdf_Detail.cshtml",
    "spaRoute": "/pdf-templates",
    "apiUrl": "/api/v1/contracts/templates",
    "description": "Thiết kế khung PDF, tọa độ ô ký số và tham số chuẩn hợp đồng.",
    "entityName": "Mẫu Ô ký PDF & Tham số động",
    "domainColumns": [
      {
        "key": "elementCode",
        "label": "Mã ô / Tham số"
      },
      {
        "key": "elementName",
        "label": "Tên ô ký"
      },
      {
        "key": "elementType",
        "label": "Loại ô"
      },
      {
        "key": "signByCode",
        "label": "Bên ký"
      },
      {
        "key": "pageIdx",
        "label": "Trang PDF"
      },
      {
        "key": "elementX",
        "label": "Tọa độ X/Y"
      }
    ]
  },
  {
    "index": 87,
    "loai": "cshtml",
    "tenMan": "scripts_pdf_multi",
    "exactFile": "Scripts_Pdf_Multi.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Scripts_Pdf_Multi.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Scripts_Pdf_Multi.cshtml",
    "spaRoute": "/pdf-templates",
    "apiUrl": "/api/v1/contracts/templates",
    "description": "Thiết kế khung PDF, tọa độ ô ký số và tham số chuẩn hợp đồng.",
    "entityName": "Mẫu Ô ký PDF & Tham số động",
    "domainColumns": [
      {
        "key": "elementCode",
        "label": "Mã ô / Tham số"
      },
      {
        "key": "elementName",
        "label": "Tên ô ký"
      },
      {
        "key": "elementType",
        "label": "Loại ô"
      },
      {
        "key": "signByCode",
        "label": "Bên ký"
      },
      {
        "key": "pageIdx",
        "label": "Trang PDF"
      },
      {
        "key": "elementX",
        "label": "Tọa độ X/Y"
      }
    ]
  },
  {
    "index": 88,
    "loai": "cshtml",
    "tenMan": "searchproduct",
    "exactFile": "SearchProduct.cshtml",
    "folder": "Mst_Product",
    "rawFolder": "Mst_Product",
    "provenance": "port 1:1 SearchProduct.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Mst_Product/SearchProduct.cshtml",
    "spaRoute": "/catalog/mst-products",
    "apiUrl": "/api/v1/master/products?page=0&pageSize=50",
    "description": "Danh mục Hàng hóa, Dịch vụ & Thông tin chi tiết.",
    "entityName": "Hàng hóa & Dịch vụ",
    "domainColumns": [
      {
        "key": "productCodeUser",
        "label": "Mã hàng"
      },
      {
        "key": "productName",
        "label": "Tên hàng hóa"
      },
      {
        "key": "productType",
        "label": "Loại hàng"
      },
      {
        "key": "unitCode",
        "label": "Đơn vị"
      },
      {
        "key": "upBuy",
        "label": "Giá mua"
      },
      {
        "key": "upSell",
        "label": "Giá bán"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 89,
    "loai": "cshtml",
    "tenMan": "setting",
    "exactFile": "Setting.cshtml",
    "folder": "Notification",
    "rawFolder": "Notification",
    "provenance": "port 1:1 Setting.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Notification/Setting.cshtml",
    "spaRoute": "/system-ops",
    "apiUrl": "/api/v1/notifications/setting",
    "description": "Cấu hình nhận thông báo theo giải pháp & âm thanh/popup.",
    "entityName": "License, Thông báo & Tài khoản",
    "domainColumns": [
      {
        "key": "mst",
        "label": "MST đơn vị"
      },
      {
        "key": "packageId",
        "label": "Gói License"
      },
      {
        "key": "totalQty",
        "label": "Tổng số lượng"
      },
      {
        "key": "totalQtyUsed",
        "label": "Đã sử dụng"
      },
      {
        "key": "qtyRemain",
        "label": "Còn lại"
      },
      {
        "key": "licStatus",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 90,
    "loai": "cshtml",
    "tenMan": "showdetaildata",
    "exactFile": "ShowDetailData.cshtml",
    "folder": "Sys_Access",
    "rawFolder": "Sys_Access",
    "provenance": "port 1:1 ShowDetailData.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Sys_Access/ShowDetailData.cshtml",
    "spaRoute": "/catalog/sys-access",
    "apiUrl": "/api/v1/master/sys-access?page=0&pageSize=50",
    "description": "Phân quyền Nhóm người dùng - Chức năng (Sys_Access).",
    "entityName": "Phân quyền Chức năng",
    "domainColumns": [
      {
        "key": "groupCode",
        "label": "Mã nhóm"
      },
      {
        "key": "objectCode",
        "label": "Mã chức năng"
      },
      {
        "key": "objectName",
        "label": "Tên chức năng"
      },
      {
        "key": "objectType",
        "label": "Loại Object"
      },
      {
        "key": "serviceCode",
        "label": "Dịch vụ"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 91,
    "loai": "cshtml",
    "tenMan": "showmodalpopuppartysign_qrcode",
    "exactFile": "ShowModalPopupPartySign_QRCode.cshtml",
    "folder": "ESign",
    "rawFolder": "ESign",
    "provenance": "port 1:1 ShowModalPopupPartySign_QRCode.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/ESign/ShowModalPopupPartySign_QRCode.cshtml",
    "spaRoute": "/esign-portal",
    "apiUrl": "/api/v1/esign/verify-otp",
    "description": "Cấp mã QR và xác thực OTP cho đối tác ký từ xa.",
    "entityName": "Cổng Ký đối tác ESign",
    "domainColumns": [
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "partyCode",
        "label": "Mã bên ký"
      },
      {
        "key": "userNameSign",
        "label": "Người ký"
      },
      {
        "key": "signType",
        "label": "Phương thức ký"
      },
      {
        "key": "otpCode",
        "label": "Xác thực OTP"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 92,
    "loai": "cshtml",
    "tenMan": "showpopup_contract_sendhist",
    "exactFile": "ShowPopup_Contract_SendHist.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 ShowPopup_Contract_SendHist.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/ShowPopup_Contract_SendHist.cshtml",
    "spaRoute": "/contracts/sign-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Theo dõi lịch sử gửi hợp đồng và gửi hàng loạt đến các bên ký.",
    "entityName": "Ký số & Gửi nhiều Hợp đồng",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề"
      },
      {
        "key": "signType",
        "label": "Kiểu ký số"
      },
      {
        "key": "signed",
        "label": "Đã ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 93,
    "loai": "cshtml",
    "tenMan": "showpopupchangepassword",
    "exactFile": "ShowPopupChangePassword.cshtml",
    "folder": "Sys_User",
    "rawFolder": "Sys_User",
    "provenance": "port 1:1 ShowPopupChangePassword.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Sys_User/ShowPopupChangePassword.cshtml",
    "spaRoute": "/catalog/sys-users",
    "apiUrl": "/api/v1/master/sys-users?page=0&pageSize=50",
    "description": "Quản lý Người dùng & Đổi mật khẩu (Sys_User).",
    "entityName": "Người dùng hệ thống",
    "domainColumns": [
      {
        "key": "userCode",
        "label": "Mã người dùng"
      },
      {
        "key": "userName",
        "label": "Họ tên"
      },
      {
        "key": "eMail",
        "label": "Email"
      },
      {
        "key": "phoneNo",
        "label": "Điện thoại"
      },
      {
        "key": "departmentName",
        "label": "Phòng ban"
      },
      {
        "key": "userType",
        "label": "Loại user"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 94,
    "loai": "cshtml",
    "tenMan": "showpopupchangepasswordcheckold",
    "exactFile": "ShowPopupChangePasswordCheckOld.cshtml",
    "folder": "Sys_User",
    "rawFolder": "Sys_User",
    "provenance": "port 1:1 ShowPopupChangePasswordCheckOld.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Sys_User/ShowPopupChangePasswordCheckOld.cshtml",
    "spaRoute": "/catalog/sys-users",
    "apiUrl": "/api/v1/master/sys-users?page=0&pageSize=50",
    "description": "Quản lý Người dùng & Đổi mật khẩu (Sys_User).",
    "entityName": "Người dùng hệ thống",
    "domainColumns": [
      {
        "key": "userCode",
        "label": "Mã người dùng"
      },
      {
        "key": "userName",
        "label": "Họ tên"
      },
      {
        "key": "eMail",
        "label": "Email"
      },
      {
        "key": "phoneNo",
        "label": "Điện thoại"
      },
      {
        "key": "departmentName",
        "label": "Phòng ban"
      },
      {
        "key": "userType",
        "label": "Loại user"
      },
      {
        "key": "flagActive",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 95,
    "loai": "cshtml",
    "tenMan": "showpopupmst_customer",
    "exactFile": "ShowPopupMst_Customer.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 ShowPopupMst_Customer.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/ShowPopupMst_Customer.cshtml",
    "spaRoute": "/contract-parties",
    "apiUrl": "/api/v1/contract-parties",
    "description": "Quản lý các bên tham gia hợp đồng & gán khách hàng vào bên ký.",
    "entityName": "Các bên tham gia & Người ký",
    "domainColumns": [
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "partyCode",
        "label": "Mã bên"
      },
      {
        "key": "partyName",
        "label": "Tên bên / Khách hàng"
      },
      {
        "key": "mst",
        "label": "MST / CCCD"
      },
      {
        "key": "customerEmail",
        "label": "Email"
      },
      {
        "key": "contractPartyStatus",
        "label": "Trạng thái ký"
      }
    ]
  },
  {
    "index": 96,
    "loai": "cshtml",
    "tenMan": "signmulti",
    "exactFile": "SignMulti.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 SignMulti.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/SignMulti.cshtml",
    "spaRoute": "/contracts/sign-multi",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Màn hình ký số đơn lẻ / ký nhiều hợp đồng (USB Token, Server HSM, Remote Signing).",
    "entityName": "Ký số & Gửi nhiều Hợp đồng",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề"
      },
      {
        "key": "signType",
        "label": "Kiểu ký số"
      },
      {
        "key": "signed",
        "label": "Đã ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 97,
    "loai": "cshtml",
    "tenMan": "signscripts_bk",
    "exactFile": "SignScripts_bk.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 SignScripts_bk.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/SignScripts_bk.cshtml",
    "spaRoute": "/esign-workbench",
    "apiUrl": "/api/v1/esign/diagnostics?take=30",
    "description": "Kiểm thử ký số USB Token / Server HSM / Remote CA và nhật ký chứng thư.",
    "entityName": "Kiểm thử & Tiến trình Ký số",
    "domainColumns": [
      {
        "key": "jobCode",
        "label": "Mã tiến trình / Test"
      },
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "signType",
        "label": "Chế độ CKS"
      },
      {
        "key": "progressPercent",
        "label": "Tiến độ (%)"
      },
      {
        "key": "serialNumber",
        "label": "Serial chứng thư"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 98,
    "loai": "cshtml",
    "tenMan": "signtest",
    "exactFile": "SignTest.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 SignTest.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/SignTest.cshtml",
    "spaRoute": "/esign-workbench",
    "apiUrl": "/api/v1/esign/diagnostics?take=30",
    "description": "Kiểm thử ký số USB Token / Server HSM / Remote CA và nhật ký chứng thư.",
    "entityName": "Kiểm thử & Tiến trình Ký số",
    "domainColumns": [
      {
        "key": "jobCode",
        "label": "Mã tiến trình / Test"
      },
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "signType",
        "label": "Chế độ CKS"
      },
      {
        "key": "progressPercent",
        "label": "Tiến độ (%)"
      },
      {
        "key": "serialNumber",
        "label": "Serial chứng thư"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 99,
    "loai": "cshtml",
    "tenMan": "stopservice",
    "exactFile": "StopService.cshtml",
    "folder": "Sys_User",
    "rawFolder": "Sys_User",
    "provenance": "port 1:1 StopService.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Sys_User/StopService.cshtml",
    "spaRoute": "/system-ops",
    "apiUrl": "/api/v1/sys-users/stop-service",
    "description": "Yêu cầu tạm ngừng / đóng dịch vụ tài khoản.",
    "entityName": "License, Thông báo & Tài khoản",
    "domainColumns": [
      {
        "key": "mst",
        "label": "MST đơn vị"
      },
      {
        "key": "packageId",
        "label": "Gói License"
      },
      {
        "key": "totalQty",
        "label": "Tổng số lượng"
      },
      {
        "key": "totalQtyUsed",
        "label": "Đã sử dụng"
      },
      {
        "key": "qtyRemain",
        "label": "Còn lại"
      },
      {
        "key": "licStatus",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 100,
    "loai": "cshtml",
    "tenMan": "success",
    "exactFile": "Success.cshtml",
    "folder": "ESign",
    "rawFolder": "ESign",
    "provenance": "port 1:1 Success.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/ESign/Success.cshtml",
    "spaRoute": "/esign-portal",
    "apiUrl": "/api/v1/esign/customer-sign",
    "description": "Cổng ký điện tử dành cho khách hàng/đối tác (CustomerSign / RemoteSigning / Success).",
    "entityName": "Cổng Ký đối tác ESign",
    "domainColumns": [
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "partyCode",
        "label": "Mã bên ký"
      },
      {
        "key": "userNameSign",
        "label": "Người ký"
      },
      {
        "key": "signType",
        "label": "Phương thức ký"
      },
      {
        "key": "otpCode",
        "label": "Xác thực OTP"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 101,
    "loai": "cshtml",
    "tenMan": "template",
    "exactFile": "Template.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Template.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Template.cshtml",
    "spaRoute": "/pdf-templates",
    "apiUrl": "/api/v1/contracts/templates",
    "description": "Thiết kế khung PDF, tọa độ ô ký số và tham số chuẩn hợp đồng.",
    "entityName": "Mẫu Ô ký PDF & Tham số động",
    "domainColumns": [
      {
        "key": "elementCode",
        "label": "Mã ô / Tham số"
      },
      {
        "key": "elementName",
        "label": "Tên ô ký"
      },
      {
        "key": "elementType",
        "label": "Loại ô"
      },
      {
        "key": "signByCode",
        "label": "Bên ký"
      },
      {
        "key": "pageIdx",
        "label": "Trang PDF"
      },
      {
        "key": "elementX",
        "label": "Tọa độ X/Y"
      }
    ]
  },
  {
    "index": 102,
    "loai": "cshtml",
    "tenMan": "template_20221102",
    "exactFile": "Template_20221102.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Template_20221102.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Template_20221102.cshtml",
    "spaRoute": "/pdf-templates",
    "apiUrl": "/api/v1/contracts/templates",
    "description": "Thiết kế khung PDF, tọa độ ô ký số và tham số chuẩn hợp đồng.",
    "entityName": "Mẫu Ô ký PDF & Tham số động",
    "domainColumns": [
      {
        "key": "elementCode",
        "label": "Mã ô / Tham số"
      },
      {
        "key": "elementName",
        "label": "Tên ô ký"
      },
      {
        "key": "elementType",
        "label": "Loại ô"
      },
      {
        "key": "signByCode",
        "label": "Bên ký"
      },
      {
        "key": "pageIdx",
        "label": "Trang PDF"
      },
      {
        "key": "elementX",
        "label": "Tọa độ X/Y"
      }
    ]
  },
  {
    "index": 103,
    "loai": "cshtml",
    "tenMan": "update",
    "exactFile": "Update.cshtml",
    "folder": "Contract_Contract",
    "rawFolder": "Contract_Contract",
    "provenance": "port 1:1 Update.cshtml",
    "sourcePath": "2020.6.QContract/Dev/V10/idn.Skycic.QContract.Website/Views/Contract_Contract/Update.cshtml",
    "spaRoute": "/contracts",
    "apiUrl": "/api/v1/contracts?page=0&pageSize=30",
    "description": "Quản lý danh sách, tạo mới, cập nhật và chi tiết Hợp đồng điện tử.",
    "entityName": "Hợp đồng điện tử",
    "domainColumns": [
      {
        "key": "code",
        "label": "Mã HĐ"
      },
      {
        "key": "contractNo",
        "label": "Số HĐ"
      },
      {
        "key": "title",
        "label": "Tiêu đề hợp đồng"
      },
      {
        "key": "type",
        "label": "Loại hợp đồng"
      },
      {
        "key": "value",
        "label": "Giá trị"
      },
      {
        "key": "signed",
        "label": "Tiến độ ký"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  },
  {
    "index": 104,
    "loai": "winform",
    "tenMan": "frmprosessing",
    "exactFile": "FrmProsessing.cs",
    "folder": "Other",
    "rawFolder": "idn.ESign.Application",
    "provenance": "port 1:1 FrmProsessing.cs",
    "sourcePath": "2020.6.QContract/Dev/V10/ESign/idn.ESign/idn.ESign.Application/FrmProsessing.cs",
    "spaRoute": "/esign-workbench",
    "apiUrl": "/api/v1/esign/processing-jobs",
    "description": "Theo dõi tiến trình ký số nền.",
    "entityName": "Kiểm thử & Tiến trình Ký số",
    "domainColumns": [
      {
        "key": "jobCode",
        "label": "Mã tiến trình / Test"
      },
      {
        "key": "contractCode",
        "label": "Mã HĐ"
      },
      {
        "key": "signType",
        "label": "Chế độ CKS"
      },
      {
        "key": "progressPercent",
        "label": "Tiến độ (%)"
      },
      {
        "key": "serialNumber",
        "label": "Serial chứng thư"
      },
      {
        "key": "status",
        "label": "Trạng thái"
      }
    ]
  }
];
