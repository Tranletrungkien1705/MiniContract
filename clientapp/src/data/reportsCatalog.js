export const REPORTS_CATALOG = [
  {
    id: 'rpt-contracts',
    code: 'RPT_CONTRACTS',
    title: 'Báo cáo Danh sách Hợp đồng điện tử',
    path: '/contracts',
    exportHref: '/Contract/Export',
    defaultParams: { page: 0, pageSize: 100 },
    filters: [
      { name: 'q', label: 'Từ khóa', type: 'text' },
      { name: 'contractNo', label: 'Số hợp đồng', type: 'text' },
      {
        name: 'status',
        label: 'Trạng thái',
        type: 'select',
        options: [
          { value: '', label: 'Tất cả' },
          { value: '0', label: '0 - Nháp' },
          { value: '1', label: '1 - Đã gửi ký' },
          { value: '2', label: '2 - Ký một phần' },
          { value: '3', label: '3 - Hoàn tất' },
          { value: '4', label: '4 - Đã hủy' },
        ]
      }
    ]
  },
  {
    id: 'rpt-summary',
    code: 'RPT_SUMMARY',
    title: 'Báo cáo Tổng hợp Sản lượng & Giá trị HĐ',
    path: '/dashboard/summary',
    defaultParams: {},
    filters: [
      { name: 'mst', label: 'MST đơn vị', type: 'text' },
      { name: 'userCode', label: 'Mã người dùng', type: 'text' },
    ]
  },
  {
    id: 'rpt-parties',
    code: 'RPT_PARTIES',
    title: 'Báo cáo Tiến độ Ký các bên tham gia',
    path: '/contract-parties',
    defaultParams: {},
    filters: [
      { name: 'contractCode', label: 'Mã hợp đồng', type: 'text' },
      { name: 'keyword', label: 'Từ khóa', type: 'text' },
    ]
  },
  {
    id: 'rpt-refno',
    code: 'RPT_REFNO',
    title: 'Báo cáo Hợp đồng gốc & Phụ lục (RefNo)',
    path: '/contracts/ref-no',
    defaultParams: { onlyProcessing: false, page: 0, pageSize: 100 },
    filters: [
      { name: 'contractNo', label: 'Số HĐ', type: 'text' },
      { name: 'contractName', label: 'Tên HĐ', type: 'text' },
    ]
  },
  {
    id: 'rpt-temp-contracts',
    code: 'RPT_TEMP_CONTRACTS',
    title: 'Báo cáo Danh mục Mẫu hợp đồng',
    path: '/temp-contracts',
    exportHref: '/TempContract/Export',
    defaultParams: { page: 0, pageSize: 100 },
    filters: [{ name: 'contractName', label: 'Tên mẫu HĐ', type: 'text' }]
  },
  {
    id: 'rpt-contract-types',
    code: 'RPT_CONTRACT_TYPES',
    title: 'Báo cáo Loại hợp đồng (Mst_ContractType)',
    path: '/contract-types',
    exportHref: '/ContractType/Export',
    defaultParams: { page: 0, pageSize: 100 },
    filters: [{ name: 'keyword', label: 'Từ khóa', type: 'text' }]
  },
  {
    id: 'rpt-customers',
    code: 'RPT_CUSTOMERS',
    title: 'Báo cáo Khách hàng & Đối tác ký',
    path: '/customers',
    exportHref: '/Customer/Export',
    defaultParams: { page: 0, pageSize: 100 },
    filters: [{ name: 'keyword', label: 'Mã / Tên / MST', type: 'text' }]
  },
  {
    id: 'rpt-products',
    code: 'RPT_PRODUCTS',
    title: 'Báo cáo Hàng hóa & Dịch vụ hợp đồng',
    path: '/products',
    exportHref: '/Product/Export',
    defaultParams: { page: 0, pageSize: 100 },
    filters: [{ name: 'keyword', label: 'Mã / Tên hàng hóa', type: 'text' }]
  },
  {
    id: 'rpt-order-pos',
    code: 'RPT_ORDER_PO',
    title: 'Báo cáo Đơn hàng PO (Ord_OrderPO)',
    path: '/order-pos',
    exportHref: '/Mst_Product/OrderPOExport',
    defaultParams: { page: 0, pageSize: 100 },
    filters: [
      { name: 'q', label: 'Số PO / KH', type: 'text' },
      { name: 'ordStatus', label: 'Trạng thái PO', type: 'text' }
    ]
  },
  {
    id: 'rpt-org-branches',
    code: 'RPT_ORG_BRANCHES',
    title: 'Báo cáo Chi nhánh & Chứng thư số CKS',
    path: '/org-branches',
    exportHref: '/Org/Export',
    defaultParams: { page: 0, pageSize: 100 },
    filters: [
      { name: 'mst', label: 'MST', type: 'text' },
      { name: 'name', label: 'Tên chi nhánh', type: 'text' }
    ]
  },
  {
    id: 'rpt-users',
    code: 'RPT_USERS',
    title: 'Báo cáo Tài khoản người dùng (Sys_User)',
    path: '/users',
    exportHref: '/User/Export',
    defaultParams: { page: 0, pageSize: 100 },
    filters: [{ name: 'keyword', label: 'Mã / Tên / Email', type: 'text' }]
  },
  {
    id: 'rpt-finished-reasons',
    code: 'RPT_FINISHED_REASONS',
    title: 'Báo cáo Lý do kết thúc hợp đồng',
    path: '/finished-contract-reasons',
    exportHref: '/Mst_FinishedContractReason/Export',
    defaultParams: { page: 0, pageSize: 100 },
    filters: [{ name: 'q', label: 'Từ khóa', type: 'text' }]
  },
  {
    id: 'rpt-license',
    code: 'RPT_LICENSE',
    title: 'Báo cáo Hạn mức License Hợp đồng',
    path: '/dashboard/license',
    defaultParams: {},
    filters: [{ name: 'mst', label: 'MST', type: 'text' }]
  },
  {
    id: 'rpt-esign-notif',
    code: 'RPT_ESIGN_NOTIF',
    title: 'Báo cáo Nhật ký Thông báo ESign',
    path: '/esign/notifications',
    defaultParams: {},
    filters: [
      { name: 'contractCode', label: 'Mã HĐ', type: 'text' },
      { name: 'message', label: 'Nội dung', type: 'text' }
    ]
  },
]
