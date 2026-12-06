import React, { useEffect, useState } from 'react'
import { lookups } from '../api'

export function Flash({ msg, onClose }) {
  if (!msg) return null
  return (
    <div className={`flash ${msg.ok ? 'ok' : 'err'}`} role="alert">
      <span>{msg.text}</span>
      {onClose && <button type="button" className="btn xs gray" onClick={onClose}>×</button>}
    </div>
  )
}

export function StatusBadge({ value }) {
  if (value === true) return <span className="badge success">Hoạt động</span>
  if (value === false) return <span className="badge danger">Ngưng</span>
  const raw = String(value ?? '').trim()
  const v = raw.toUpperCase()
  const map = {
    '0': ['secondary', 'Nháp'],
    '1': ['info', 'Đã gửi ký'],
    '2': ['warning', 'Ký một phần'],
    '3': ['success', 'Hoàn tất'],
    '4': ['dark', 'Đã hủy'],
    DRAFT: ['secondary', 'Nháp'],
    PENDING: ['warning', 'Chờ ký'],
    PARTIAL: ['warning', 'Ký một phần'],
    SIGNED: ['info', 'Đã ký'],
    COMPLETED: ['success', 'Hoàn tất'],
    FINISHED: ['success', 'Hoàn tất'],
    APPROVE: ['success', 'Đã duyệt'],
    APPROVED: ['success', 'Đã duyệt'],
    CANCEL: ['dark', 'Đã hủy'],
    CANCELED: ['dark', 'Đã hủy'],
    NEW: ['info', 'Mới tạo'],
    WAITING: ['warning', 'Chờ lượt ký'],
    ACTIVE: ['success', 'Hoạt động'],
    INACTIVE: ['danger', 'Ngưng'],
    TRUE: ['success', 'Hoạt động'],
    FALSE: ['danger', 'Ngưng'],
  }
  const [css, text] = map[v] || ['secondary', raw || '—']
  return <span className={`badge ${css}`}>{text}</span>
}

export function Modal({ title, onClose, size = '', top = false, footer, children }) {
  return (
    <div className={`modal-bg ${top ? 'top' : ''}`} onClick={onClose}>
      <div className={`modal ${size}`} onClick={e => e.stopPropagation()}>
        <div className="modal-head">
          <h2>{title}</h2>
          <button type="button" className="btn gray sm" onClick={onClose}>Đóng</button>
        </div>
        <div className="modal-body">{children}</div>
        {footer && <div className="modal-foot">{footer}</div>}
      </div>
    </div>
  )
}

export function Pager({ page = 0, pageSize = 15, total = 0, onPage }) {
  const pages = Math.max(1, Math.ceil((total || 0) / (pageSize || 15)))
  return (
    <div className="pager">
      <span>Tổng <b>{total}</b> bản ghi · Trang <b>{page + 1}/{pages}</b></span>
      <div className="row">
        <button type="button" className="btn sm gray" disabled={page <= 0} onClick={() => onPage(page - 1)}>← Trước</button>
        <button type="button" className="btn sm gray" disabled={page + 1 >= pages} onClick={() => onPage(page + 1)}>Sau →</button>
      </div>
    </div>
  )
}

export function getPropCI(obj, key) {
  if (!obj || !key) return undefined
  if (obj[key] !== undefined) return obj[key]
  const low = key.toLowerCase()
  for (const k of Object.keys(obj)) {
    if (k.toLowerCase() === low) return obj[k]
  }
  return undefined
}

export const PICKER_CONFIGS = {
  contractType: {
    title: 'Chọn Loại hợp đồng (Mst_ContractType)',
    fetch: lookups.contractTypes,
    keyField: 'id',
    labelField: 'name',
    cols: [
      { k: 'id', l: 'ID' },
      { k: 'code', l: 'Mã loại' },
      { k: 'name', l: 'Tên loại hợp đồng' },
      { k: 'flagGenContractNo', l: 'Tự sinh số' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  tempContract: {
    title: 'Chọn Mẫu hợp đồng (Contract_TempContract)',
    fetch: lookups.tempContracts,
    keyField: 'tContractCode',
    labelField: 'tContracName',
    cols: [
      { k: 'tContractCode', l: 'Mã mẫu' },
      { k: 'tContracName', l: 'Tên mẫu hợp đồng' },
      { k: 'contractType', l: 'Loại HĐ' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  customer: {
    title: 'Chọn Đối tác / Khách hàng (Mst_Customer)',
    fetch: lookups.customers,
    keyField: 'customerCode',
    labelField: 'customerName',
    cols: [
      { k: 'customerCode', l: 'Mã KH' },
      { k: 'customerName', l: 'Tên đối tác / khách hàng' },
      { k: 'mst', l: 'MST/CCCD' },
      { k: 'customerEmail', l: 'Email' },
      { k: 'customerPhoneNo', l: 'SĐT' },
    ]
  },
  contract: {
    title: 'Chọn Hợp đồng (Contract_Contract)',
    fetch: lookups.contracts,
    keyField: 'contractNo',
    labelField: 'title',
    cols: [
      { k: 'code', l: 'Mã HĐ' },
      { k: 'contractNo', l: 'Số HĐ' },
      { k: 'title', l: 'Tiêu đề hợp đồng' },
      { k: 'value', l: 'Giá trị' },
      { k: 'statusText', l: 'Trạng thái' },
    ]
  },
  sysUser: {
    title: 'Chọn Người dùng (Sys_User)',
    fetch: lookups.sysUsers,
    keyField: 'userCode',
    labelField: 'userName',
    cols: [
      { k: 'userCode', l: 'UserCode' },
      { k: 'userName', l: 'Họ tên' },
      { k: 'eMail', l: 'Email' },
      { k: 'position', l: 'Chức vụ' },
    ]
  },
  orgBranch: {
    title: 'Chọn Chi nhánh / Tổ chức (Mst_NNT)',
    fetch: lookups.orgBranches,
    keyField: 'mst',
    labelField: 'nntFullName',
    cols: [
      { k: 'mst', l: 'MST' },
      { k: 'nntFullName', l: 'Tên đơn vị' },
      { k: 'signType', l: 'Loại CKS' },
      { k: 'contactEmail', l: 'Email' },
    ]
  },
  product: {
    title: 'Chọn Hàng hóa / Dịch vụ (Mst_Product)',
    fetch: lookups.products,
    keyField: 'productCode',
    labelField: 'productName',
    cols: [
      { k: 'productCodeUser', l: 'Mã HH' },
      { k: 'productName', l: 'Tên hàng hóa' },
      { k: 'unitCode', l: 'ĐVT' },
      { k: 'upSell', l: 'Giá bán' },
    ]
  },
  province: {
    title: 'Chọn Tỉnh / Thành phố (Mst_Province)',
    fetch: lookups.provinces,
    keyField: 'provinceCode',
    labelField: 'provinceName',
    cols: [
      { k: 'provinceCode', l: 'Mã tỉnh' },
      { k: 'provinceName', l: 'Tên tỉnh / thành phố' },
    ]
  },
  district: {
    title: 'Chọn Quận / Huyện (Mst_District)',
    fetch: lookups.districts,
    keyField: 'districtCode',
    labelField: 'districtName',
    cols: [
      { k: 'districtCode', l: 'Mã huyện' },
      { k: 'districtName', l: 'Tên quận / huyện' },
      { k: 'provinceCode', l: 'Tỉnh' },
    ]
  },
  ward: {
    title: 'Chọn Phường / Xã (Mst_Ward)',
    fetch: lookups.wards,
    keyField: 'wardCode',
    labelField: 'wardName',
    cols: [
      { k: 'wardCode', l: 'Mã xã' },
      { k: 'wardName', l: 'Tên phường / xã' },
      { k: 'districtCode', l: 'Huyện' },
    ]
  },
  area: {
    title: 'Chọn Khu vực (Mst_Area)',
    fetch: lookups.areas,
    keyField: 'areaCode',
    labelField: 'areaName',
    cols: [
      { k: 'areaCode', l: 'Mã KV' },
      { k: 'areaName', l: 'Tên khu vực' },
    ]
  },
  customerGroup: {
    title: 'Chọn Nhóm khách hàng (Mst_CustomerGroup)',
    fetch: lookups.customerGroups,
    keyField: 'customerGrpCode',
    labelField: 'customerGrpName',
    cols: [
      { k: 'customerGrpCode', l: 'Mã nhóm' },
      { k: 'customerGrpName', l: 'Tên nhóm' },
    ]
  },
  customerSource: {
    title: 'Chọn Nguồn khách hàng (Mst_CustomerSource)',
    fetch: lookups.customerSources,
    keyField: 'customerSourceCode',
    labelField: 'customerSourceName',
    cols: [
      { k: 'customerSourceCode', l: 'Mã nguồn' },
      { k: 'customerSourceName', l: 'Tên nguồn' },
    ]
  },
  govIdType: {
    title: 'Chọn Loại giấy tờ (Mst_GovIDType)',
    fetch: lookups.govIdTypes,
    keyField: 'govIDType',
    labelField: 'govIDTypeName',
    cols: [
      { k: 'govIDType', l: 'Mã loại' },
      { k: 'govIDTypeName', l: 'Tên loại giấy tờ' },
    ]
  },
  finishedReason: {
    title: 'Chọn Lý do kết thúc HĐ (Mst_FinishedContractReason)',
    fetch: lookups.finishedReasons,
    keyField: 'contractFinishReasonCode',
    labelField: 'contractFinishReasonName',
    cols: [
      { k: 'contractFinishReasonCode', l: 'Mã lý do' },
      { k: 'contractFinishReasonName', l: 'Tên lý do' },
      { k: 'finishType', l: 'Loại' },
    ]
  }
}

export function PopupPickerModal({ type, multi = false, onSelect, onClose, title }) {
  const cfg = PICKER_CONFIGS[type]
  const [q, setQ] = useState('')
  const [rows, setRows] = useState([])
  const [loading, setLoading] = useState(true)
  const [err, setErr] = useState('')
  const [picked, setPicked] = useState({})

  const load = async (kw = q) => {
    setLoading(true); setErr('')
    try {
      const r = await cfg.fetch(kw)
      setRows(r.items || [])
    } catch (e) { setErr(e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load('') }, [type])

  const toggle = (row) => {
    const k = String(getPropCI(row, cfg.keyField) ?? '')
    setPicked(prev => {
      const next = { ...prev }
      if (next[k]) delete next[k]
      else next[k] = row
      return next
    })
  }

  const confirmMulti = () => {
    const arr = Object.values(picked)
    if (arr.length > 0) onSelect(arr)
    onClose()
  }

  return (
    <Modal
      title={title || cfg.title}
      size="wide"
      top
      onClose={onClose}
      footer={multi ? (
        <>
          <span className="muted" style={{ marginRight: 'auto' }}>Đã chọn: <b>{Object.keys(picked).length}</b> dòng</span>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="button" className="btn" disabled={Object.keys(picked).length === 0} onClick={confirmMulti}>
            Áp dụng ({Object.keys(picked).length})
          </button>
        </>
      ) : null}
    >
      <div className="toolbar">
        <input
          style={{ flex: 1 }}
          placeholder="Nhập mã / tên để tìm kiếm nhanh..."
          value={q}
          onChange={e => setQ(e.target.value)}
          onKeyDown={e => e.key === 'Enter' && load(q)}
          autoFocus
        />
        <button type="button" className="btn sm" onClick={() => load(q)}>Tìm kiếm</button>
      </div>
      {err && <Flash msg={{ ok: false, text: err }} />}
      <div className="table-wrap" style={{ maxHeight: 420, overflowY: 'auto' }}>
        <table>
          <thead>
            <tr>
              {multi && <th style={{ width: 34 }}>Chọn</th>}
              {cfg.cols.map(c => <th key={c.k}>{c.l}</th>)}
              {!multi && <th style={{ width: 76 }}>Thao tác</th>}
            </tr>
          </thead>
          <tbody>
            {loading && <tr><td colSpan={cfg.cols.length + 1} className="muted center" style={{ padding: 18 }}>Đang tải dữ liệu thực từ API...</td></tr>}
            {!loading && rows.length === 0 && <tr><td colSpan={cfg.cols.length + 1} className="muted center" style={{ padding: 18 }}>Không có dữ liệu phù hợp.</td></tr>}
            {!loading && rows.map((row, idx) => {
              const kv = String(getPropCI(row, cfg.keyField) ?? idx)
              const isSel = Boolean(picked[kv])
              return (
                <tr key={kv + '_' + idx} className="clickable" onClick={() => multi ? toggle(row) : (onSelect(row), onClose())}>
                  {multi && <td className="center"><input type="checkbox" checked={isSel} onChange={() => toggle(row)} onClick={e => e.stopPropagation()} /></td>}
                  {cfg.cols.map(c => {
                    const val = getPropCI(row, c.k)
                    if (typeof val === 'boolean') return <td key={c.k}><StatusBadge value={val} /></td>
                    return <td key={c.k} className={c.k === cfg.keyField ? 'mono' : ''}>{val === null || val === undefined || val === '' ? '—' : String(val)}</td>
                  })}
                  {!multi && (
                    <td>
                      <button type="button" className="btn xs" onClick={e => { e.stopPropagation(); onSelect(row); onClose() }}>Chọn</button>
                    </td>
                  )}
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>
    </Modal>
  )
}

export function PickerField({ label, type, value, onChange, onPickRow, placeholder, required, readOnly }) {
  const [open, setOpen] = useState(false)
  const cfg = PICKER_CONFIGS[type]
  return (
    <div>
      {label && <label>{label}{required && <span style={{ color: 'var(--danger)' }}> *</span>}</label>}
      <div className="picker-box">
        <input
          value={value ?? ''}
          onChange={e => onChange(e.target.value)}
          placeholder={placeholder || `Nhập hoặc chọn ${label || type}...`}
          readOnly={readOnly}
          required={required}
        />
        <button type="button" className="btn ghost sm" title={`Mở popup chọn ${cfg?.title || type}`} onClick={() => setOpen(true)}>
          Chọn
        </button>
      </div>
      {open && (
        <PopupPickerModal
          type={type}
          onClose={() => setOpen(false)}
          onSelect={(row) => {
            const val = getPropCI(row, cfg.keyField) ?? ''
            onChange(String(val))
            if (onPickRow) onPickRow(row)
          }}
        />
      )}
    </div>
  )
}
