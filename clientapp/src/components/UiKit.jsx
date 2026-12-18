import React, { useEffect, useRef, useState } from 'react'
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
    CANCELLED: ['dark', 'Đã hủy'],
    PAUSED: ['warning', 'Tạm ngưng'],
    ISSUED: ['success', 'Đã xuất TT78'],
    SKIPPED: ['secondary', 'Bỏ qua'],
    DELIVERED: ['success', 'Đã gửi'],
    DEADLETTER: ['danger', 'Thư chết (DLQ)'],
    REPLAYED: ['info', 'Đã Replay'],
    FAILED: ['danger', 'Thất bại'],
    SENT: ['info', 'Đã gửi nhắc'],
    RESUMED: ['success', 'Đã mở lại'],
    DISPATCHED: ['success', 'Đã gửi'],
    SKIPPEDPAUSED: ['warning', 'Đang tạm dừng'],
    NEW: ['info', 'Mới tạo'],
    WAITING: ['warning', 'Chờ lượt ký'],
    LEGALREVIEW: ['info', 'Thẩm định PC'],
    WAITINGPARTYA: ['warning', 'Chờ Bên A'],
    WAITINGPARTYB: ['warning', 'Chờ Bên B'],
    FULLYEXECUTED: ['success', 'Đã thực thi đủ'],
    AMENDED: ['primary', 'Đã sửa đổi'],
    TERMINATED: ['danger', 'Đã chấm dứt'],
    EXPIRED: ['danger', 'Hết hạn'],
    SEQUENTIAL: ['info', 'Tuần tự'],
    PARALLEL: ['primary', 'Song song'],
    '0_30_DAYS': ['danger', 'Hạn 0–30 ngày'],
    '31_60_DAYS': ['warning', 'Hạn 31–60 ngày'],
    '61_90_DAYS': ['info', 'Hạn 61–90 ngày'],
    ACTIVE: ['success', 'Hoạt động'],
    INACTIVE: ['danger', 'Ngưng'],
    QUEUED: ['warning', 'Chờ cấp phát'],
    PROVISIONED: ['info', 'Đã khởi tạo'],
    SUSPENDED: ['danger', 'Tạm ngưng'],
    INSERTED: ['success', 'Thêm mới'],
    UPDATED: ['info', 'Cập nhật'],
    TRUE: ['success', 'Hoạt động'],
    FALSE: ['danger', 'Ngưng'],
  }
  const [css, text] = map[v] || ['secondary', raw || '—']
  return <span className={`badge ${css}`}>{text}</span>
}

export function Modal({ title, onClose, size = '', top = false, footer, children }) {
  const downOnBackdrop = useRef(false)
  return (
    <div
      className={`modal-bg ${top ? 'top' : ''}`}
      onMouseDown={e => { downOnBackdrop.current = e.target === e.currentTarget }}
      onClick={e => {
        if (downOnBackdrop.current && e.target === e.currentTarget) onClose?.()
        downOnBackdrop.current = false
      }}
    >
      <div className={`modal ${size}`} onMouseDown={e => e.stopPropagation()} onClick={e => e.stopPropagation()}>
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

export function Pager({ page = 0, pageSize = 15, total = 0, onPage, onPageSize }) {
  const pages = Math.max(1, Math.ceil((total || 0) / (pageSize || 15)))
  return (
    <div className="pager">
      <span>Tổng <b>{total}</b> bản ghi · Trang <b>{page + 1}/{pages}</b></span>
      <div className="row">
        {onPageSize && (
          <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, margin: 0, fontWeight: 500 }}>
            <span>Dòng/trang</span>
            <select
              aria-label="Số dòng mỗi trang"
              value={pageSize}
              onChange={e => onPageSize(Number(e.target.value))}
              style={{ width: 'auto', padding: '4px 8px', fontSize: 12 }}
            >
              <option value={15}>15</option>
              <option value={25}>25</option>
              <option value={50}>50</option>
            </select>
          </label>
        )}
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
    title: 'Chọn Loại hợp đồng',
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
    title: 'Chọn Mẫu hợp đồng',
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
    title: 'Chọn Đối tác / Khách hàng',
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
    title: 'Chọn Hợp đồng',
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
    title: 'Chọn Người dùng hệ thống',
    fetch: lookups.sysUsers,
    keyField: 'userCode',
    labelField: 'userName',
    cols: [
      { k: 'userCode', l: 'Mã TK' },
      { k: 'userName', l: 'Họ tên' },
      { k: 'eMail', l: 'Email' },
      { k: 'position', l: 'Chức vụ' },
    ]
  },
  orgBranch: {
    title: 'Chọn Chi nhánh / Tổ chức',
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
    title: 'Chọn Hàng hóa / Dịch vụ',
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
    title: 'Chọn Tỉnh / Thành phố',
    fetch: lookups.provinces,
    keyField: 'provinceCode',
    labelField: 'provinceName',
    cols: [
      { k: 'provinceCode', l: 'Mã tỉnh' },
      { k: 'provinceName', l: 'Tên tỉnh / thành phố' },
    ]
  },
  district: {
    title: 'Chọn Quận / Huyện',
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
    title: 'Chọn Phường / Xã',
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
    title: 'Chọn Khu vực',
    fetch: lookups.areas,
    keyField: 'areaCode',
    labelField: 'areaName',
    cols: [
      { k: 'areaCode', l: 'Mã KV' },
      { k: 'areaName', l: 'Tên khu vực' },
    ]
  },
  customerGroup: {
    title: 'Chọn Nhóm khách hàng',
    fetch: lookups.customerGroups,
    keyField: 'customerGrpCode',
    labelField: 'customerGrpName',
    cols: [
      { k: 'customerGrpCode', l: 'Mã nhóm' },
      { k: 'customerGrpName', l: 'Tên nhóm' },
    ]
  },
  customerSource: {
    title: 'Chọn Nguồn khách hàng',
    fetch: lookups.customerSources,
    keyField: 'customerSourceCode',
    labelField: 'customerSourceName',
    cols: [
      { k: 'customerSourceCode', l: 'Mã nguồn' },
      { k: 'customerSourceName', l: 'Tên nguồn' },
    ]
  },
  govIdType: {
    title: 'Chọn Loại giấy tờ',
    fetch: lookups.govIdTypes,
    keyField: 'govIDType',
    labelField: 'govIDTypeName',
    cols: [
      { k: 'govIDType', l: 'Mã loại' },
      { k: 'govIDTypeName', l: 'Tên loại giấy tờ' },
    ]
  },
  finishedReason: {
    title: 'Chọn Lý do kết thúc hợp đồng',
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
            {loading && <tr><td colSpan={cfg.cols.length + 1} className="muted center" style={{ padding: 18 }}>Đang tải dữ liệu...</td></tr>}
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

export function DetailDrawer({ title, subtitle, onClose, wide = false, footer, children }) {
  const downOnBackdrop = useRef(false)
  useEffect(() => {
    const onKey = (e) => { if (e.key === 'Escape') onClose?.() }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])

  return (
    <div
      className="drawer-bg"
      onMouseDown={e => { downOnBackdrop.current = e.target === e.currentTarget }}
      onClick={e => {
        if (downOnBackdrop.current && e.target === e.currentTarget) onClose?.()
        downOnBackdrop.current = false
      }}
      role="dialog"
      aria-modal="true"
      aria-label={title}
    >
      <div className={`drawer ${wide ? 'wide' : ''}`} onMouseDown={e => e.stopPropagation()} onClick={e => e.stopPropagation()}>
        <div className="drawer-head">
          <div>
            <h2 className="drawer-title">{title}</h2>
            {subtitle && <div className="drawer-sub">{subtitle}</div>}
          </div>
          <button type="button" className="btn gray sm" onClick={onClose}>Đóng</button>
        </div>
        <div className="drawer-body">{children}</div>
        {footer && <div className="drawer-foot">{footer}</div>}
      </div>
    </div>
  )
}

const SKIP_DETAIL_KEYS = new Set(['orgId', 'orgID', 'networkID', 'codeGuid', 'passwordHash'])

export function DetailFieldGrid({ record, labels = {} }) {
  if (!record || typeof record !== 'object') return null
  const entries = Object.entries(record).filter(([k, v]) => {
    if (SKIP_DETAIL_KEYS.has(k)) return false
    if (v !== null && typeof v === 'object') return false
    return true
  })
  return (
    <div className="dl">
      {entries.map(([k, v]) => {
        const label = labels[k] || k
        let content = v === null || v === undefined || v === '' ? '—' : String(v)
        if (typeof v === 'boolean' || k.toLowerCase().includes('status') || k.toLowerCase() === 'flagactive') {
          content = <StatusBadge value={v} />
        }
        return (
          <div className="dl-item" key={k}>
            <span className="k">{label}</span>
            <span className="v">{content}</span>
          </div>
        )
      })}
    </div>
  )
}
