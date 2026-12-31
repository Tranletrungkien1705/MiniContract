const BASE = '/api/v1'

export function buildQs(params = {}) {
  const sp = new URLSearchParams()
  for (const [k, v] of Object.entries(params)) {
    if (v !== undefined && v !== null && v !== '') sp.set(k, String(v))
  }
  const s = sp.toString()
  return s ? `?${s}` : ''
}

export async function req(path, opts = {}) {
  const isAbs = path.startsWith('/api/')
  const url = isAbs ? path : `${BASE}${path}`
  const headers = { 'Content-Type': 'application/json', ...(opts.headers || {}) }
  const res = await fetch(url, {
    credentials: 'same-origin',
    ...opts,
    headers,
    body: opts.body !== undefined ? (typeof opts.body === 'string' ? opts.body : JSON.stringify(opts.body)) : undefined
  })
  const text = await res.text()
  let data = null
  try { data = text ? JSON.parse(text) : null } catch { data = text }
  if (!res.ok) {
    const msg = (data && (data.error || data.message || data.title || data.msg)) || `Lỗi HTTP ${res.status}`
    throw new Error(msg)
  }
  return { data, cache: res.headers.get('X-Cache') }
}

export async function reqData(path, opts = {}) {
  const { data } = await req(path, opts)
  return data
}

export function extractList(data) {
  if (!data) return { items: [], total: 0, page: 0, pageSize: 15 }
  if (Array.isArray(data)) return { items: data, total: data.length, page: 0, pageSize: data.length || 15 }
  const items = data.items || data.Items || data.data || data.Data || data.users || data.customers || data.summaryRows || []
  const total = data.totalCount ?? data.TotalCount ?? data.total ?? data.Total ?? items.length
  const page = data.page ?? data.Page ?? 0
  const pageSize = data.pageSize ?? data.PageSize ?? data.recordCount ?? 15
  return { items: Array.isArray(items) ? items : [], total, page, pageSize }
}

export function exportRowsToCsv(filename, rows) {
  if (!rows || rows.length === 0) return false
  const cols = Object.keys(rows[0]).filter(k => rows[0][k] === null || typeof rows[0][k] !== 'object')
  const esc = (v) => {
    const s = v === null || v === undefined ? '' : String(v)
    return /[",\n\r]/.test(s) ? `"${s.replace(/"/g, '""')}"` : s
  }
  const lines = [
    cols.map(esc).join(','),
    ...rows.map(r => cols.map(c => esc(r[c])).join(','))
  ]
  const bom = '\uFEFF'
  const blob = new Blob([bom + lines.join('\r\n')], { type: 'text/csv;charset=utf-8;' })
  const a = document.createElement('a')
  a.href = URL.createObjectURL(blob)
  a.download = filename.endsWith('.csv') ? filename : `${filename}.csv`
  document.body.appendChild(a)
  a.click()
  document.body.removeChild(a)
  URL.revokeObjectURL(a.href)
  return true
}

export function downloadCsv(path, params = {}) {
  const url = (path.startsWith('/') ? path : `${BASE}${path}`) + buildQs(params)
  window.open(url, '_blank')
}

export function exportContractsXlsxUrl(params = {}) {
  return `${BASE}/export/contracts.xlsx` + buildQs(params)
}

export function exportContractsPdfUrl(params = {}) {
  return `${BASE}/export/contracts.pdf` + buildQs(params)
}

export function exportGovernanceXlsxUrl() {
  return `${BASE}/export/governance-bi.xlsx`
}

export function exportGovernancePdfUrl() {
  return `${BASE}/export/governance-bi.pdf`
}

export function templateStandardUrl(contractId = 0, fmt = 'pdf') {
  return `${BASE}/contract-templates/hddv-standard/${contractId}.${fmt}`
}

export function templateEnterpriseUrl(contractId = 0, fmt = 'pdf') {
  return `${BASE}/contract-templates/hddv-enterprise/${contractId}.${fmt}`
}

export function partyImportTemplateXlsxUrl() {
  return `${BASE}/contract-templates/party-import-template.xlsx`
}

export function networkProvisioningXlsxUrl(params = {}) {
  return `${BASE}/network-provisioning/export.xlsx` + buildQs(params)
}

export function networkProvisioningPdfUrl(params = {}) {
  return `${BASE}/network-provisioning/export.pdf` + buildQs(params)
}

async function downloadExportBlob(endpoint, payload, fallbackExt) {
  const normCols = Array.isArray(payload?.columns)
    ? payload.columns.map(c => (typeof c === 'string' ? { key: c, label: c } : c))
    : payload?.columns
  const res = await fetch(`${BASE}${endpoint}`, {
    method: 'POST',
    credentials: 'same-origin',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ ...(payload || {}), columns: normCols })
  })
  if (!res.ok) {
    const txt = await res.text().catch(() => '')
    throw new Error(txt || `Lỗi xuất file (${res.status})`)
  }
  const blob = await res.blob()
  const baseName = (payload?.fileName || 'DanhMucMaster').replace(/[^a-zA-Z0-9_-]/g, '_')
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = `${baseName}.${fallbackExt}`
  document.body.appendChild(a)
  a.click()
  document.body.removeChild(a)
  setTimeout(() => URL.revokeObjectURL(url), 1000)
  return true
}

export async function downloadUrlFile(url, fallbackName = 'BaoCao') {
  const res = await fetch(url, { credentials: 'include' })
  if (!res.ok) {
    const txt = await res.text().catch(() => '')
    throw new Error(txt || `Lỗi tải báo cáo (${res.status})`)
  }
  const blob = await res.blob()
  const cd = res.headers.get('content-disposition') || ''
  const m = cd.match(/filename\*?=(?:UTF-8''|")?([^";\r\n"]+)/i)
  const fileName = m ? decodeURIComponent(m[1].replace(/"/g, '').trim()) : fallbackName
  const objUrl = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = objUrl
  a.download = fileName
  document.body.appendChild(a)
  a.click()
  document.body.removeChild(a)
  setTimeout(() => URL.revokeObjectURL(objUrl), 1000)
  return true
}

export function exportTableXlsx(payload) {
  return downloadExportBlob('/export/table.xlsx', payload, 'xlsx')
}

export function exportTablePdf(payload) {
  return downloadExportBlob('/export/table.pdf', payload, 'pdf')
}

export function contractPdfUrl(id, inline = false) {
  return inline ? `/Contract/Pdf/${id}?inline=true` : `/Contract/Pdf/${id}`
}

export const api = {
  // Generic CRUD for GenericModulePage (0-based paging in MiniContract)
  list: async (path, params = {}) => extractList(await reqData(path + buildQs(params))),
  get: (path, key) => reqData(`${path}/${encodeURIComponent(key)}`),
  create: (path, body) => reqData(path, { method: 'POST', body }),
  update: (path, key, body) => reqData(`${path}/${encodeURIComponent(key)}`, { method: 'PUT', body }),
  remove: (path, key) => reqData(`${path}/${encodeURIComponent(key)}`, { method: 'DELETE' }),
  postAction: (path, body = {}) => reqData(path, { method: 'POST', body }),

  // Dashboard & License & Analytics
  /** Tải chỉ số tổng quan hợp đồng */
  dashboard: () => req('/dashboard'),
  /** Tải phân tích điều hành (theo loại, tháng, trạng thái, hộp thư chờ ký) */
  dashboardAnalytics: () => reqData('/dashboard/analytics'),
  /** Tải ảnh chụp sức khỏe hệ thống */
  systemHealth: () => reqData('/system/health-snapshot'),
  dashboardSummary: (p = {}) => reqData('/dashboard/summary' + buildQs(p)),
  dashboardLicense: (p = {}) => reqData('/dashboard/license' + buildQs(p)),
  upsertLicense: (b) => reqData('/dashboard/license', { method: 'POST', body: b }),
  patchLicense: (mst, b) => reqData(`/dashboard/license/${encodeURIComponent(mst)}`, { method: 'PUT', body: b }),

  // Contracts Core
  types: () => reqData('/types'),
  contracts: async (p = {}) => extractList(await reqData('/contracts' + buildQs(p))),
  contract: (id) => reqData(`/contracts/${id}`),
  createContract: (b) => reqData('/contracts', { method: 'POST', body: b }),
  createContractFull: (b) => reqData('/contracts/full', { method: 'POST', body: b }),
  updateContractFull: (id, b) => reqData(`/contracts/${id}/full`, { method: 'PUT', body: b }),
  updateContractInfo: (id, b) => reqData(`/contracts/${id}/info`, { method: 'PUT', body: b }),
  updateRemark: (id, remark) => reqData(`/contracts/${id}/remark`, { method: 'PATCH', body: { remark } }),
  sendContract: (id) => reqData(`/contracts/${id}/send`, { method: 'POST' }),
  cancelContract: (id) => reqData(`/contracts/${id}/cancel`, { method: 'POST' }),
  finishContract: (id, b) => reqData(`/contracts/${id}/finish`, { method: 'POST', body: b }),
  copyContract: (id) => reqData(`/contracts/${id}/copy`, { method: 'POST' }),
  deleteContract: (id) => reqData(`/contracts/${id}`, { method: 'DELETE' }),
  checkContractNo: (contractNo, excludeCode) => reqData('/contracts/check-no' + buildQs({ contractNo, excludeCode })),
  suggestContractNo: (typeId) => reqData(`/contract-types/${typeId}/suggest-no`),
  changeContractType: (p = {}) => reqData('/contracts/change-contract-type' + buildQs(p)),
  refNoPaged: (p = {}) => reqData('/contracts/ref-no' + buildQs(p)),

  // Signing & Modal Data
  signCks: (id, pid) => reqData(`/contracts/${id}/parties/${pid}/sign-cks`, { method: 'POST' }),
  otp: (id, pid) => reqData(`/contracts/${id}/parties/${pid}/otp`, { method: 'POST' }),
  signOtp: (id, pid, code) => reqData(`/contracts/${id}/parties/${pid}/sign-otp`, { method: 'POST', body: { code } }),
  signInfo: (id, b) => reqData(`/contracts/${id}/sign-info`, { method: 'POST', body: b }),
  signState: (id, partyId) => reqData(`/contracts/${id}/sign-state` + buildQs({ partyId })),
  esign: (id, b) => reqData(`/contracts/${id}/esign`, { method: 'POST', body: b }),
  esignServer: (id, b) => reqData(`/contracts/${id}/esign-server`, { method: 'POST', body: b }),
  esignRemote: (id, b) => reqData(`/contracts/${id}/esign-remote`, { method: 'POST', body: b }),
  updatePartyZalo: (id, pid, zaloUserID) => reqData(`/contracts/${id}/parties/${pid}/zalo`, { method: 'PUT', body: { zaloUserID } }),
  patchParty: (id, pid, b) => reqData(`/contracts/${id}/parties/${pid}`, { method: 'PUT', body: b }),
  modalData: (id) => reqData(`/contracts/${id}/modal-data`),
  saveUsers: (id, users) => reqData(`/contracts/${id}/users`, { method: 'PUT', body: users }),
  saveChecker: (id, b) => reqData(`/contracts/${id}/checkers`, { method: 'POST', body: b }),
  acceptChecker: (id, cid, remark = '') => reqData(`/contracts/${id}/checkers/${cid}/accept`, { method: 'POST', body: { remark } }),
  deleteChecker: (id, cid) => reqData(`/contracts/${id}/checkers/${cid}`, { method: 'DELETE' }),
  updateAttribute: (id, b) => reqData(`/contracts/${id}/attributes`, { method: 'PUT', body: b }),
  sendHistPopup: (id, p = {}) => reqData(`/contracts/${id}/send-hist-popup` + buildQs(p)),
  resend: (id, items) => reqData(`/contracts/${id}/resend`, { method: 'POST', body: items }),

  // Batch Multi
  createMulti: (b) => reqData('/contracts/create-multi', { method: 'POST', body: b }),
  validateMulti: (b) => reqData('/contracts/validate-multi', { method: 'POST', body: b }),
  batchProcess: (b, actionType = 'SAVEDRAFT') => reqData('/contracts/batch-process' + buildQs({ actionType }), { method: 'POST', body: b }),
  batchProcessResult: (guid) => reqData(`/contracts/batch-process/${encodeURIComponent(guid)}`),
  seqContractNo: (b) => reqData('/contracts/seq-contract-no', { method: 'POST', body: b }),
  signMulti: (b) => reqData('/contracts/sign-multi', { method: 'POST', body: b }),
  esignMulti: (b) => reqData('/contracts/esign-multi', { method: 'POST', body: b }),
  esignMultiRemote: (b) => reqData('/contracts/esign-multi-remote', { method: 'POST', body: b }),
  sendMulti: (b) => reqData('/contracts/send-multi', { method: 'POST', body: b }),

  // Parties, PDF Multi, Templates, TempContracts
  contractParties: (p = {}) => reqData('/contract-parties' + buildQs(p)),
  createContractParty: (b) => reqData('/contract-parties', { method: 'POST', body: b }),
  updateContractParty: (id, b) => reqData(`/contract-parties/${id}`, { method: 'PUT', body: b }),
  deleteContractParty: (id) => reqData(`/contract-parties/${id}`, { method: 'DELETE' }),
  customerModal: (p = {}) => reqData('/contract-parties/customer-modal' + buildQs(p)),
  assignCustomer: (b) => reqData('/contract-parties/assign-customer', { method: 'POST', body: b }),
  contractElements: (id) => reqData(`/contracts/${id}/elements`),
  saveContractElements: (id, b) => reqData(`/contracts/${id}/elements`, { method: 'PUT', body: b }),
  paramElements: () => reqData('/contracts/param-elements'),
  pdfMulti: (p = {}) => reqData('/contracts/pdf-multi' + buildQs(p)),
  createPdfRow: (b) => reqData('/contracts/pdf-multi/rows', { method: 'POST', body: b }),
  updatePdfRow: (id, b) => reqData(`/contracts/pdf-multi/rows/${id}`, { method: 'PUT', body: b }),
  savePdfElement: (b) => reqData('/contracts/pdf-multi/elements', { method: 'POST', body: b }),
  templates: (p = {}) => reqData('/contracts/templates' + buildQs(p)),
  createSigTemplate: (b) => reqData('/contracts/templates/signatures', { method: 'POST', body: b }),
  updateSigTemplate: (code, b) => reqData(`/contracts/templates/signatures/${encodeURIComponent(code)}`, { method: 'PUT', body: b }),
  deleteSigTemplate: (code) => reqData(`/contracts/templates/signatures/${encodeURIComponent(code)}`, { method: 'DELETE' }),
  createParamElement: (b) => reqData('/contracts/templates/params', { method: 'POST', body: b }),
  updateParamElement: (code, b) => reqData(`/contracts/templates/params/${encodeURIComponent(code)}`, { method: 'PUT', body: b }),
  tempContracts: (p = {}) => reqData('/temp-contracts' + buildQs(p)),
  tempContract: (id) => reqData(`/temp-contracts/${id}`),
  createTempContract: (b, act = 'save') => reqData('/temp-contracts' + buildQs({ act }), { method: 'POST', body: b }),
  updateTempContract: (id, b, act = 'save') => reqData(`/temp-contracts/${id}` + buildQs({ act }), { method: 'PUT', body: b }),
  useTempContract: (id) => reqData(`/temp-contracts/${id}/use`, { method: 'POST' }),
  deleteTempContracts: (ids) => reqData('/temp-contracts/delete', { method: 'POST', body: { ids } }),

  // ESign Portal
  customerSign: (token) => reqData('/esign/customer-sign' + buildQs({ token }), { _vcRefreshRetried: true, redirect: 'error' }),
  submitCustomerSign: (b) => reqData('/esign/customer-sign', { method: 'POST', body: b, _vcRefreshRetried: true, redirect: 'error' }),
  listPartyOtps: (contractCode) => reqData('/esign/verify-otp' + buildQs({ contractCode })),
  generatePartyOtp: (b) => reqData('/esign/qr-otp', { method: 'POST', body: b }),
  verifyPartyOtp: (b) => reqData('/esign/verify-otp', { method: 'POST', body: b }),
  partyRemoteSign: (b) => reqData('/esign/party-remote-sign', { method: 'POST', body: b }),
  esignNotifications: (p = {}) => reqData('/esign/notifications' + buildQs(p)),
  createESignNotification: (b) => reqData('/esign/notifications', { method: 'POST', body: b }),
  resolveESignNotification: (id) => reqData(`/esign/notifications/${id}/resolve`, { method: 'POST' }),

  // Customers & Products & PO
  customerLookups: () => reqData('/customers/lookups'),
  customers: (p = {}) => reqData('/customers' + buildQs(p)),
  customer: (id) => reqData(`/customers/${id}`),
  createCustomer: (b) => reqData('/customers', { method: 'POST', body: b }),
  updateCustomer: (id, b) => reqData(`/customers/${id}`, { method: 'PUT', body: b }),
  deleteCustomers: (ids) => reqData('/customers/delete', { method: 'POST', body: { ids } }),
  customerWave4: (p = {}) => reqData('/mst-customers/wave4' + buildQs(p)),
  saveCustomerMainInfo: (b) => reqData('/mst-customers/main-information', { method: 'PUT', body: b }),
  saveCustomerAdditionalInfo: (b) => reqData('/mst-customers/additional-information', { method: 'PUT', body: b }),
  customerDynamicFields: () => reqData('/mst-customers/dynamic-fields'),
  createCustomerDynamicField: (b) => reqData('/mst-customers/dynamic-fields', { method: 'POST', body: b }),
  checkCustomerDuplicate: (b) => reqData('/mst-customers/check', { method: 'POST', body: b }),
  quickGroup: (b) => reqData('/mst-customers/quick-group', { method: 'POST', body: b }),
  quickSource: (b) => reqData('/mst-customers/quick-source', { method: 'POST', body: b }),
  quickArea: (b) => reqData('/mst-customers/quick-area', { method: 'POST', body: b }),
  zaloCustomers: (txtSearch) => reqData('/customers/zalo-info' + buildQs({ txtSearch })),
  upsertZaloCustomer: (b) => reqData('/customers/zalo-info', { method: 'POST', body: b }),
  bindZaloCustomer: (code, userId) => reqData(`/customers/${encodeURIComponent(code)}/bind-zalo`, { method: 'POST', body: { userId } }),

  productLookups: () => reqData('/products/lookups'),
  products: (p = {}) => reqData('/products' + buildQs(p)),
  product: (id) => reqData(`/products/${id}`),
  createProduct: (b) => reqData('/products', { method: 'POST', body: b }),
  updateProduct: (id, b) => reqData(`/products/${id}`, { method: 'PUT', body: b }),
  stopProducts: (ids) => reqData('/products/stop', { method: 'POST', body: { ids } }),
  activeProducts: (ids) => reqData('/products/active', { method: 'POST', body: { ids } }),
  deleteProducts: (ids) => reqData('/products/delete', { method: 'POST', body: { ids } }),
  getBom: (id) => reqData(`/products/${id}/bom`),
  saveBom: (id, items) => reqData(`/products/${id}/bom`, { method: 'PUT', body: items }),
  productLoadData: (p = {}) => reqData('/mst-products/load-data' + buildQs(p)),
  createProductVariant: (b) => reqData('/mst-products/load-data', { method: 'POST', body: b }),
  productOtherInfo: (code) => reqData(`/mst-products/other-info/${encodeURIComponent(code)}`),
  saveProductOtherInfo: (b) => reqData('/mst-products/other-info', { method: 'PUT', body: b }),

  // Org, Users, Channels, System, Surveys
  registerOrg: (name) => reqData('/api/orgs/register', { method: 'POST', body: { name } }),
  orgBranches: (p = {}) => reqData('/org-branches' + buildQs(p)),
  createOrgBranch: (b) => reqData('/org-branches', { method: 'POST', body: b }),
  updateOrgBranch: (id, b) => reqData(`/org-branches/${id}`, { method: 'PUT', body: b }),
  setOrgBranchActive: (id, active) => reqData(`/org-branches/${id}/active`, { method: 'POST', body: { active } }),
  saveOrgSignConfig: (id, b) => reqData(`/org-branches/${id}/sign-configs`, { method: 'POST', body: b }),
  deleteOrgSignConfig: (id, cid) => reqData(`/org-branches/${id}/sign-configs/${cid}`, { method: 'DELETE' }),
  checkOrgCert: (b) => reqData('/org-branches/check-cert', { method: 'POST', body: b }),

  users: (p = {}) => reqData('/users' + buildQs(p)),
  createUser: (b) => reqData('/users', { method: 'POST', body: b }),
  updateUser: (id, b) => reqData(`/users/${id}`, { method: 'PUT', body: b }),
  deleteUsers: (ids) => reqData('/users/delete', { method: 'POST', body: { ids } }),
  changePassword: (b) => reqData('/sys-users/change-password', { method: 'POST', body: b }),
  changePasswordCheckOld: (b) => reqData('/sys-users/change-password-check-old', { method: 'POST', body: b }),
  stopServices: (userCode) => reqData('/sys-users/stop-service' + buildQs({ userCode })),
  saveStopServiceDraft: (b) => reqData('/sys-users/stop-service/draft', { method: 'POST', body: b }),
  submitStopService: (b) => reqData('/sys-users/stop-service/submit', { method: 'POST', body: b }),

  channels: () => reqData('/channels'),
  saveChannels: (b, validate = false) => reqData('/channels' + buildQs({ validate }), { method: 'PUT', body: b }),
  connectZalo: (b) => reqData('/channels/zalo/connect', { method: 'POST', body: b }),
  disconnectZalo: () => reqData('/channels/zalo/disconnect', { method: 'POST' }),
  channelInfo: () => reqData('/mst-channels/info'),
  saveChannelInfo: (b) => reqData('/mst-channels/info', { method: 'PUT', body: b }),

  sysGroups: (p = {}) => reqData('/sys-groups' + buildQs(p)),
  createSysGroup: (b) => reqData('/sys-groups', { method: 'POST', body: b }),
  getGroupObjects: (code) => reqData(`/sys-groups/${encodeURIComponent(code)}/objects`),
  saveGroupObjects: (code, codes) => reqData(`/sys-groups/${encodeURIComponent(code)}/objects`, { method: 'PUT', body: { codes } }),
  getGroupUsers: (code, q) => reqData(`/sys-groups/${encodeURIComponent(code)}/users` + buildQs({ q })),
  saveGroupUsers: (code, b) => reqData(`/sys-groups/${encodeURIComponent(code)}/users`, { method: 'PUT', body: b }),
  sysAccessMenus: (q) => reqData('/sys-access/menus' + buildQs({ q })),
  getMenuFunctions: (code) => reqData(`/sys-access/menus/${encodeURIComponent(code)}/functions`),
  saveMenuFunctions: (code, codes) => reqData(`/sys-access/menus/${encodeURIComponent(code)}/functions`, { method: 'PUT', body: { codes } }),
  getObjectGroups: (code) => reqData(`/sys-access/objects/${encodeURIComponent(code)}/groups`),
  saveObjectGroups: (code, b) => reqData(`/sys-access/objects/${encodeURIComponent(code)}/groups`, { method: 'PUT', body: b }),
  notifyMaps: (p = {}) => reqData('/notify-maps' + buildQs(p)),
  saveNotifyMaps: (b) => reqData('/notify-maps', { method: 'PUT', body: b }),
  notificationSetting: (userCode) => reqData('/notifications/setting' + buildQs({ userCode })),
  saveNotificationSetting: (b) => reqData('/notifications/setting', { method: 'PUT', body: b }),

  emailContent: (tpl, p = {}) => reqData(`/email-contents/${encodeURIComponent(tpl)}` + buildQs(p)),
  dispatchEmailContent: (b) => reqData('/email-contents/dispatch', { method: 'POST', body: b }),
  homeAbout: () => reqData('/home/about'),
  homeContact: () => reqData('/home/contact'),
  postHomeContact: (b) => reqData('/home/contact', { method: 'POST', body: b }),
  idealerSurvey: (dealerCode, p = {}) => reqData(`/idealer/surveys/${encodeURIComponent(dealerCode)}` + buildQs(p)),
  updateIdealerConfig: (dealerCode, b) => reqData(`/idealer/surveys/${encodeURIComponent(dealerCode)}/config`, { method: 'PUT', body: b }),
  dispatchIdealerSurvey: (dealerCode, b) => reqData(`/idealer/surveys/${encodeURIComponent(dealerCode)}/dispatch`, { method: 'POST', body: b }),

  // Enterprise Closure: Kho tài liệu CKFinder, Tiến trình ký FrmProsessing & Kiểm thử SignTest
  /** Truy vấn kho tài liệu CKFinder có lọc thư mục và từ khóa */
  documents: (p = {}) => reqData('/documents' + buildQs(p)),
  /** Truy vấn cổng connector CKFinder */
  documentConnector: (p = {}) => reqData('/documents/connector' + buildQs(p)),
  /** Thêm mới tài liệu vào kho CKFinder */
  createDocument: (b) => reqData('/documents', { method: 'POST', body: b }),
  /** Cập nhật tài liệu trong kho CKFinder */
  updateDocument: (id, b) => reqData(`/documents/${id}`, { method: 'PUT', body: b }),
  /** Xóa tài liệu khỏi kho CKFinder */
  deleteDocument: (id) => reqData(`/documents/${id}`, { method: 'DELETE' }),
  /** Danh sách phiên xử lý ký số */
  processingJobs: (contractCode) => reqData('/esign/processing-jobs' + buildQs({ contractCode })),
  /** Tạo phiên xử lý ký số mới */
  createProcessingJob: (b) => reqData('/esign/processing-jobs', { method: 'POST', body: b }),
  /** Cập nhật phần trăm tiến độ ký số */
  updateProcessingJob: (id, b) => reqData(`/esign/processing-jobs/${id}`, { method: 'PUT', body: b }),
  /** Lịch sử kiểm thử chứng thư và ký số (SignTest) */
  diagnosticLogs: (take = 30) => reqData('/esign/diagnostics' + buildQs({ take })),
  /** Thực thi kiểm thử ký số (USB Token / Server HSM / Remote CA) */
  runDiagnosticTest: (b) => reqData('/esign/test-sign', { method: 'POST', body: b }),

  // Enterprise Contract Governance Pro (Workflow, Renewals 30/60/90d, Bulk Audit, Clause Versioning)
  proWorkflows: (p = {}) => reqData('/contract-pro/workflows' + buildQs(p)),
  proWorkflowAudits: (id) => reqData(`/contract-pro/workflows/${id}/audits`),
  proTransition: (id, b) => reqData(`/contract-pro/workflows/${id}/transition`, { method: 'POST', body: b }),
  proSignParty: (id, b) => reqData(`/contract-pro/workflows/${id}/sign-party`, { method: 'POST', body: b }),
  proAmend: (id, b) => reqData(`/contract-pro/workflows/${id}/amend`, { method: 'POST', body: b }),
  proTerminate: (id, b) => reqData(`/contract-pro/workflows/${id}/terminate`, { method: 'POST', body: b }),
  proRenewals: (horizonDays = 90) => reqData('/contract-pro/renewals/dashboard' + buildQs({ horizonDays })),
  proRenewContract: (id, b) => reqData(`/contract-pro/renewals/${id}/renew`, { method: 'POST', body: b }),
  proBulkSign: (b, isRemote = false) => reqData('/contract-pro/bulk-sign' + buildQs({ isRemote }), { method: 'POST', body: b }),
  proBulkAudits: (q) => reqData('/contract-pro/bulk-sign-audits' + buildQs({ q })),
  proClauses: (p = {}) => reqData('/contract-pro/clauses' + buildQs(p)),
  proCreateClause: (b) => reqData('/contract-pro/clauses', { method: 'POST', body: b }),

  // Thư viện Mẫu HĐ Dịch vụ (.pdf/.docx) & Import Các bên (.xlsx)
  templateCatalog: () => reqData('/contract-templates/catalog'),
  importPartiesFile: async (file, defaultContractCode) => {
    const fd = new FormData()
    fd.append('file', file)
    if (defaultContractCode) fd.append('defaultContractCode', defaultContractCode)
    const res = await fetch(`${BASE}/contract-templates/party-import`, {
      method: 'POST',
      credentials: 'same-origin',
      body: fd,
    })
    const txt = await res.text()
    let data = null
    try { data = txt ? JSON.parse(txt) : null } catch { data = txt }
    if (!res.ok) throw new Error((data && (data.error || data.message)) || `Lỗi HTTP ${res.status}`)
    return data
  },
  importPartiesRows: (b) => reqData('/contract-templates/party-import/rows', { method: 'POST', body: b }),

  // ToolGenNetWork — Cấp phát Tenant Network, Quota, Gói mẫu & Bootstrap Ký số
  netOverview: () => reqData('/network-provisioning/overview'),
  netList: (p = {}) => reqData('/network-provisioning/networks' + buildQs(p)),
  netDetail: (id) => reqData(`/network-provisioning/networks/${id}`),
  netCreate: (b) => reqData('/network-provisioning/networks', { method: 'POST', body: b }),
  netUpdate: (id, b) => reqData(`/network-provisioning/networks/${id}`, { method: 'PUT', body: b }),
  netDelete: (id) => reqData(`/network-provisioning/networks/${id}`, { method: 'DELETE' }),
  netProvision: (id) => reqData(`/network-provisioning/networks/${id}/provision`, { method: 'POST' }),
  netAllocateQuota: (id, b) => reqData(`/network-provisioning/networks/${id}/quota`, { method: 'POST', body: b }),
  netDistributeTemplates: (id, b) => reqData(`/network-provisioning/networks/${id}/templates`, { method: 'POST', body: b }),
  netBootstrapWorkflow: (id, b) => reqData(`/network-provisioning/networks/${id}/workflow-bootstrap`, { method: 'POST', body: b }),
  netToggleStatus: (id, active) => reqData(`/network-provisioning/networks/${id}/toggle-status`, { method: 'POST', body: { active } }),

  // Brevo REST API v3 Email Gateway
  emailConfig: () => reqData('/email/config'),
  saveEmailConfig: (b) => reqData('/email/config', { method: 'POST', body: b }),
  testEmail: (b) => reqData('/email/test', { method: 'POST', body: b }),
  sendContractEmail: (contractId, b = {}) => reqData(`/email/send-contract/${contractId}`, { method: 'POST', body: b }),

  // DocumentSignatureField (MiniSign <-> MiniContract Sync & PDF Stamper)
  getEnvelopeFields: (contractId) => reqData(`/envelopes/${contractId}/fields`),
  saveEnvelopeFields: (contractId, b) => reqData(`/envelopes/${contractId}/fields`, { method: 'PUT', body: b }),
  applySignedFields: (contractId, b = {}) => reqData(`/envelopes/${contractId}/apply-signed-fields`, { method: 'POST', body: b }),
  signedFieldsPdfUrl: (contractId) => `${BASE}/envelopes/${contractId}/signed-fields.pdf`,

  // Recurring Billing & Auto-Issued TT78 E-Invoice Subscriptions
  subscriptions: (p = {}) => reqData('/subscriptions' + buildQs(p)),
  recurringSchedules: (p = {}) => reqData('/recurring-schedules' + buildQs(p)),
  createSubscription: (b) => reqData('/subscriptions', { method: 'POST', body: b }),
  updateSubscription: (id, b) => reqData(`/subscriptions/${id}`, { method: 'PUT', body: b }),
  updateSubscriptionStatus: (id, status) => reqData(`/subscriptions/${id}/status`, { method: 'POST', body: { status } }),
  pauseSubscription: (id) => reqData(`/subscriptions/${id}/pause`, { method: 'POST', body: {} }),
  resumeSubscription: (id) => reqData(`/subscriptions/${id}/resume`, { method: 'POST', body: {} }),
  runDueSubscriptions: () => reqData('/subscriptions/run-due', { method: 'POST', body: {} }),
  generateRecurringRun: (id) => reqData(`/subscriptions/${id}/generate-run`, { method: 'POST', body: {} }),
  subscriptionRuns: (p = {}) => reqData('/subscriptions/runs' + buildQs(p)),

  // Automated Dunning & Overdue Reminders
  dunningSchedules: (p = {}) => reqData('/dunning/schedules' + buildQs(p)),
  createDunningSchedule: (b) => reqData('/dunning/schedules', { method: 'POST', body: b }),
  updateDunningSchedule: (id, b) => reqData(`/dunning/schedules/${id}`, { method: 'PUT', body: b }),
  dunningOverdue: (p = {}) => reqData('/dunning/overdue' + buildQs(p)),
  runDunningPreview: (b = {}) => reqData('/dunning/run-preview', { method: 'POST', body: b }),
  pauseContractDunning: (id, b = {}) => reqData(`/contracts/${id}/dunning/pause`, { method: 'POST', body: b }),
  pauseInvoiceDunning: (id, b = {}) => reqData(`/invoices/${id}/dunning/pause`, { method: 'POST', body: b }),
  dunningLogs: (p = {}) => reqData('/dunning/logs' + buildQs(p)),

  // Webhook Endpoints, Deliveries & DLQ Replay Inspector
  webhookEndpoints: () => reqData('/webhooks/endpoints'),
  createWebhookEndpoint: (b) => reqData('/webhooks/endpoints', { method: 'POST', body: b }),
  updateWebhookEndpoint: (id, b) => reqData(`/webhooks/endpoints/${id}`, { method: 'PUT', body: b }),
  webhookDeliveries: (p = {}) => reqData('/webhooks/deliveries' + buildQs(p)),
  webhookDlq: (p = {}) => reqData('/webhooks/dlq' + buildQs(p)),
  replayWebhookDelivery: (id, b = {}) => reqData(`/webhooks/deliveries/${id}/replay`, { method: 'POST', body: b }),
  replayWebhookDlqBatch: (b = {}) => reqData('/webhooks/dlq/replay-batch', { method: 'POST', body: b }),
  testPingWebhookEndpoint: (id, b = {}) => reqData(`/webhooks/endpoints/${id}/test-ping`, { method: 'POST', body: b }),

  // Envelope Routing Order, Remind Pending & Template Bulk Send
  getEnvelopeRoutingOrder: (id) => reqData(`/envelopes/${id}/routing-order`),
  saveEnvelopeRoutingOrder: (id, b) => reqData(`/envelopes/${id}/routing-order`, { method: 'PUT', body: b }),
  remindPendingEnvelope: (id, b = {}) => reqData(`/envelopes/${id}/remind-pending`, { method: 'POST', body: b }),
  bulkSendFromTemplate: (templateId, b) => reqData(`/templates/${templateId}/bulk-send`, { method: 'POST', body: b }),
}

export const lookups = {
  contractTypes: (q) => api.list('/contract-types', { keyword: q, page: 0, pageSize: 50 }),
  tempContracts: (q) => api.list('/temp-contracts', { contractName: q, page: 0, pageSize: 50 }),
  customers: (q) => api.list('/customers/popup-search', { q, page: 0, pageSize: 50 }),
  contracts: (q) => api.list('/contracts', { q, page: 0, pageSize: 50 }),
  sysUsers: (q) => api.list('/users', { keyword: q, page: 0, pageSize: 50 }),
  orgBranches: (q) => api.list('/org-branches', { name: q, page: 0, pageSize: 50 }),
  products: (q) => api.list('/products/search-popup', { q, page: 0, pageSize: 50 }),
  provinces: (q) => api.list('/loaddata/provinces', { q, page: 0, pageSize: 100 }),
  districts: (q) => api.list('/loaddata/districts', { q, page: 0, pageSize: 100 }),
  wards: (q) => api.list('/loaddata/wards', { q, page: 0, pageSize: 100 }),
  areas: (q) => api.list('/loaddata/areas', { q, page: 0, pageSize: 100 }),
  customerGroups: (q) => api.list('/loaddata/customer-groups', { q, page: 0, pageSize: 100 }),
  customerSources: (q) => api.list('/loaddata/customer-sources', { q, page: 0, pageSize: 100 }),
  govIdTypes: (q) => api.list('/loaddata/gov-id-types', { q, page: 0, pageSize: 100 }),
  finishedReasons: (q) => api.list('/finished-contract-reasons', { q, page: 0, pageSize: 100 }),
}

export const fmtNum = (n) => Number(n ?? 0).toLocaleString('vi-VN')
export const fmtMoney = (n, cur = 'VND') => `${Number(n ?? 0).toLocaleString('vi-VN')} ${cur === 'VND' ? '₫' : cur}`
export const fmtDate = (s) => s ? new Date(s).toLocaleDateString('vi-VN') : '—'
export const fmtDateTime = (s) => s ? new Date(s).toLocaleString('vi-VN') : '—'
export const STATUS = ['Nháp', 'Đã gửi ký', 'Ký một phần', 'Hoàn tất', 'Đã hủy']
export const ROLES = ['Bên A', 'Bên B', 'Người làm chứng']
