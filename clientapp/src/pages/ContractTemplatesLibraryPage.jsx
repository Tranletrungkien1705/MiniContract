import React, { useEffect, useState } from 'react'
import { NavLink } from 'react-router-dom'
import {
  api,
  exportTablePdf,
  exportTableXlsx,
  fmtMoney,
  partyImportTemplateXlsxUrl,
  templateEnterpriseUrl,
  templateStandardUrl,
} from '../api'
import { Icon } from '../components/EnterprisePrimitives'
import { openPdfPreview } from '../components/PdfPreviewModal'
import { Flash, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

/**
 * Thư viện Mẫu Hợp đồng Dịch vụ Điện tử (.pdf / .docx) & Import Các bên ký từ Excel (.xlsx).
 */
export default function ContractTemplatesLibraryPage() {
  const [catalog, setCatalog] = useState(null)
  const [selectedContractId, setSelectedContractId] = useState(0)
  const [defaultContractCode, setDefaultContractCode] = useState('')
  const [file, setFile] = useState(null)
  const [quickRow, setQuickRow] = useState({
    contractNo: '',
    taxCode: '03041256409',
    name: 'Công ty Cổ phần Đối tác Số Thành Công',
    address: 'Số 36 Ngõ 97 Thái Thịnh, Quận Đống Đa, Hà Nội',
    signerName: 'Nguyễn Minh Quân',
    signerEmail: 'minhquan@mqtech.vn',
    signerPhone: '0987514268',
    position: 'Giám đốc',
    value: 29000000,
  })
  const [importRes, setImportRes] = useState(null)
  const [busy, setBusy] = useState(false)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(null), 5000)
  }

  const load = async () => {
    try {
      const data = await api.templateCatalog()
      setCatalog(data)
      if (data?.contracts?.length > 0) {
        setSelectedContractId(data.contracts[0].id)
        setDefaultContractCode(data.contracts[0].code || '')
        setQuickRow(p => ({ ...p, contractNo: p.contractNo || data.contracts[0].contractNo || data.contracts[0].code || '' }))
      }
    } catch (e) {
      flash(false, e.message)
    }
  }

  useEffect(() => { load() }, [])

  const selectedContract = (catalog?.contracts || []).find(c => Number(c.id) === Number(selectedContractId))
  const templates = catalog?.templates || []
  const columns = catalog?.partyImport?.columns || []

  const doUploadExcel = async (e) => {
    e.preventDefault()
    if (!file) return flash(false, 'Vui lòng chọn tệp Excel (.xlsx) theo mẫu để nhập các bên ký.')
    setBusy(true)
    try {
      const r = await api.importPartiesFile(file, defaultContractCode)
      setImportRes(r)
      flash(true, r.msg || 'Import các bên ký thành công!')
    } catch (err) {
      flash(false, err.message)
    } finally {
      setBusy(false)
    }
  }

  const doQuickImportRow = async (e) => {
    e.preventDefault()
    setBusy(true)
    try {
      const r = await api.importPartiesRows({
        defaultContractCode,
        rows: [quickRow],
      })
      setImportRes(r)
      flash(true, r.msg || 'Đã thêm bên ký từ dữ liệu mẫu!')
    } catch (err) {
      flash(false, err.message)
    } finally {
      setBusy(false)
    }
  }

  const exportSchemaTable = (isPdf) => {
    const payload = {
      title: 'Đặc tả Mẫu Import Các bên Ký Hợp đồng (.xlsx)',
      subtitle: `Chuẩn QContract Party Template · ${columns.length} cột dữ liệu`,
      fileName: 'QContract_Party_Import_Schema',
      columns: [
        { key: 'code', label: 'Mã trường (Dòng 2)' },
        { key: 'label', label: 'Tiêu đề cột (Dòng 1)' },
        { key: 'required', label: 'Bắt buộc' },
        { key: 'note', label: 'Quy cách nhập liệu' },
      ],
      rows: columns,
    }
    return isPdf ? exportTablePdf(payload) : exportTableXlsx(payload)
  }

  useVinaPageExport({
    title: 'Thư viện Mẫu HĐ Dịch vụ & Import Các bên',
    onExcel: () => exportSchemaTable(false),
    onPdf: () => exportSchemaTable(true),
  }, [columns])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Thư viện Mẫu HĐ Dịch vụ &amp; Import Các bên</h1>
            <div className="muted">
              Xuất bản hợp đồng cung cấp dịch vụ pháp lý chuẩn Việt Nam (.pdf / .docx) gắn dữ liệu hợp đồng thực tế và nhập hàng loạt các bên ký từ Excel (.xlsx).
            </div>
          </div>
          <div className="row">
            <a className="btn ghost sm" href={partyImportTemplateXlsxUrl()} download>
              <Icon name="excel" size={14} />
              <span>Tải Mẫu Import Các bên (.xlsx)</span>
            </a>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item" style={{ flex: 2 }}>
            <label>Chọn Hợp đồng gắn dữ liệu kết xuất Mẫu HĐ Dịch vụ</label>
            <select
              value={selectedContractId}
              onChange={e => {
                const id = Number(e.target.value)
                setSelectedContractId(id)
                const found = (catalog?.contracts || []).find(c => Number(c.id) === id)
                if (found) {
                  setDefaultContractCode(found.code || '')
                  setQuickRow(p => ({ ...p, contractNo: found.contractNo || found.code || '' }))
                }
              }}
            >
              <option value={0}>Dùng dữ liệu mẫu chuẩn mặc định (Xem trước)</option>
              {(catalog?.contracts || []).map(c => (
                <option key={c.id} value={c.id}>
                  {c.code} {c.contractNo ? `(${c.contractNo})` : ''} — {c.title} ({fmtMoney(c.value, c.currencyCode)})
                </option>
              ))}
            </select>
          </div>
          {selectedContract && (
            <div className="f-item" style={{ flex: 1 }}>
              <label>Hợp đồng đang chọn</label>
              <div style={{ padding: '7px 10px', border: '1px solid var(--border)', borderRadius: 7, background: '#f8fafc', fontSize: 12.5 }}>
                <b>{selectedContract.code}</b> · {fmtMoney(selectedContract.value, selectedContract.currencyCode)}
              </div>
            </div>
          )}
          <NavLink to="/contracts" className="btn gray sm">Mở DS Hợp đồng</NavLink>
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(360px, 1fr))', gap: 14 }}>
          {templates.map(tpl => {
            const isEnt = tpl.code === 'hddv-enterprise'
            const pdfUrl = isEnt ? templateEnterpriseUrl(selectedContractId, 'pdf') : templateStandardUrl(selectedContractId, 'pdf')
            const docxUrl = isEnt ? templateEnterpriseUrl(selectedContractId, 'docx') : templateStandardUrl(selectedContractId, 'docx')
            return (
              <div key={tpl.code} className="card" style={{ marginBottom: 0, borderColor: 'var(--border-strong)', background: '#fbfdff' }}>
                <div className="row" style={{ justifyContent: 'space-between', marginBottom: 8 }}>
                  <span className="pill">{tpl.sourceBasis} · {tpl.articlesCount} Điều</span>
                  <StatusBadge value="ACTIVE" />
                </div>
                <h2 style={{ fontSize: 15.5, fontWeight: 700, margin: '0 0 8px', color: 'var(--ink)' }}>{tpl.name}</h2>
                <ul style={{ margin: '0 0 14px', paddingLeft: 18, color: 'var(--muted)', fontSize: 12.5, lineHeight: 1.55 }}>
                  {(tpl.highlights || []).map((h, i) => <li key={i}>{h}</li>)}
                </ul>
                <div className="row" style={{ justifyContent: 'flex-start' }}>
                  <button
                    type="button"
                    className="btn sm"
                    onClick={() => openPdfPreview({
                      url: pdfUrl,
                      title: `${tpl.name} — ${selectedContract?.code || 'Mẫu chuẩn'}`,
                      fileName: `${tpl.code}-${selectedContractId || 'sample'}.pdf`,
                    })}
                  >
                    <Icon name="printer" size={14} />
                    <span>Xem &amp; In PDF (.pdf)</span>
                  </button>
                  <a className="btn ghost sm" href={docxUrl} download>
                    <Icon name="download" size={14} />
                    <span>Tải Word (.docx)</span>
                  </a>
                </div>
              </div>
            )
          })}
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Import Danh sách Các bên Ký từ Excel (.xlsx)</h2>
            <div className="muted">Tải file mẫu chuẩn QContract, điền danh sách đối tác cần ký theo dòng và nạp trực tiếp vào hợp đồng.</div>
          </div>
          <a className="btn success sm" href={partyImportTemplateXlsxUrl()} download>
            <Icon name="excel" size={14} />
            <span>Tải File Mẫu Party Import (.xlsx)</span>
          </a>
        </div>

        <form onSubmit={doUploadExcel} className="filter-bar">
          <div className="f-item" style={{ flex: 1 }}>
            <label>Chọn tệp Excel đã điền (.xlsx)</label>
            <input type="file" accept=".xlsx" onChange={e => setFile(e.target.files?.[0] || null)} />
          </div>
          <div className="f-item" style={{ minWidth: 210 }}>
            <label>Mã HĐ mặc định (nếu cột Số HĐ trống)</label>
            <input value={defaultContractCode} onChange={e => setDefaultContractCode(e.target.value)} placeholder="VD: HD2605-0001" />
          </div>
          <button type="submit" className="btn sm" disabled={busy}>
            {busy ? 'Đang nhập...' : 'Upload & Import Các bên'}
          </button>
        </form>

        <form onSubmit={doQuickImportRow} className="card" style={{ background: '#f8fafc', marginBottom: 14 }}>
          <div className="section-h" style={{ marginTop: 0 }}>Thêm nhanh 1 bên ký theo chuẩn bảng Import Excel</div>
          <div className="form-grid">
            <div><label>Số / Mã HĐ (CONTRACTNO)</label><input value={quickRow.contractNo} onChange={e => setQuickRow(p => ({ ...p, contractNo: e.target.value }))} /></div>
            <div><label>MST / CCCD (2_MST) *</label><input required value={quickRow.taxCode} onChange={e => setQuickRow(p => ({ ...p, taxCode: e.target.value }))} /></div>
            <div><label>Tên tổ chức / bên ký (2_NAME) *</label><input required value={quickRow.name} onChange={e => setQuickRow(p => ({ ...p, name: e.target.value }))} /></div>
            <div><label>Địa chỉ (2_ADDRESS)</label><input value={quickRow.address} onChange={e => setQuickRow(p => ({ ...p, address: e.target.value }))} /></div>
            <div><label>Người ký (2_1_UserNameSign) *</label><input required value={quickRow.signerName} onChange={e => setQuickRow(p => ({ ...p, signerName: e.target.value }))} /></div>
            <div><label>Email người ký (2_1_UserEmail) *</label><input required type="email" value={quickRow.signerEmail} onChange={e => setQuickRow(p => ({ ...p, signerEmail: e.target.value }))} /></div>
            <div><label>Điện thoại (2_1_UserPhone)</label><input value={quickRow.signerPhone} onChange={e => setQuickRow(p => ({ ...p, signerPhone: e.target.value }))} /></div>
            <div><label>Chức vụ (2_1_Position)</label><input value={quickRow.position} onChange={e => setQuickRow(p => ({ ...p, position: e.target.value }))} /></div>
          </div>
          <div className="row" style={{ justifyContent: 'flex-end' }}>
            <button type="submit" className="btn sm" disabled={busy}>Nhập bên ký vào Hợp đồng</button>
          </div>
        </form>

        {importRes && (
          <div className="card" style={{ borderColor: 'var(--ok)', background: '#f0fdf4' }}>
            <div className="row" style={{ justifyContent: 'space-between', marginBottom: 10 }}>
              <b>{importRes.msg}</b>
              <div className="row">
                <span className="badge success">Thêm mới: {importRes.importedCount}</span>
                <span className="badge info">Cập nhật: {importRes.updatedCount}</span>
                {importRes.skippedCount > 0 && <span className="badge warning">Bỏ qua: {importRes.skippedCount}</span>}
              </div>
            </div>
            {(importRes.importedRows || []).length > 0 && (
              <div className="table-wrap">
                <table>
                  <thead><tr><th>Thao tác</th><th>Mã HĐ</th><th>Mã Bên</th><th>Tên đối tác</th><th>MST</th><th>Người ký</th><th>Email</th></tr></thead>
                  <tbody>
                    {importRes.importedRows.map((r, i) => (
                      <tr key={i}>
                        <td><StatusBadge value={r.action} /></td>
                        <td className="mono">{r.contractCode}</td>
                        <td className="mono">{r.partyCode}</td>
                        <td><b>{r.name}</b></td>
                        <td className="mono">{r.taxCode}</td>
                        <td>{r.signerName}</td>
                        <td>{r.email}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        )}

        <div className="section-h">Đặc tả 10 cột chuẩn của tệp Party Import (.xlsx)</div>
        <div className="table-wrap">
          <table>
            <thead><tr><th>STT</th><th>Mã trường (Dòng 2)</th><th>Tiêu đề hiển thị (Dòng 1)</th><th>Bắt buộc</th><th>Quy cách nhập liệu</th></tr></thead>
            <tbody>
              {columns.map((c, idx) => (
                <tr key={c.code}>
                  <td className="center">{idx + 1}</td>
                  <td className="mono">{c.code}</td>
                  <td><b>{c.label}</b></td>
                  <td>{c.required ? <span className="badge danger">Bắt buộc</span> : <span className="badge secondary">Tùy chọn</span>}</td>
                  <td>{c.note}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  )
}
