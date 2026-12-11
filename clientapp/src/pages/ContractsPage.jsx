/**
 * ContractsPage.jsx — Quản lý Hợp đồng điện tử đa dòng, luồng ký CKS/OTP/Remote,
 * thanh tiến trình WorkflowStepper và bản xem trước in hợp đồng pháp lý.
 */
import React, { useEffect, useState } from 'react'
import { NavLink, useNavigate, useSearchParams } from 'react-router-dom'
import { api, contractPdfUrl, downloadUrlFile, exportContractsPdfUrl, exportContractsXlsxUrl, exportRowsToCsv, fmtDate, fmtDateTime, fmtMoney, ROLES, STATUS, templateEnterpriseUrl, templateStandardUrl } from '../api'
import EmailSendAndBrevoModal from '../components/EmailSendAndBrevoModal'
import { Icon, WorkflowStepper } from '../components/EnterprisePrimitives'
import ESignModal, { ElectronicSignatureStampPreview } from '../components/ESignModal'
import { openPdfPreview } from '../components/PdfPreviewModal'
import { Flash, Modal, Pager, PickerField, PopupPickerModal, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

const emptyParty = (role = 1) => ({
  name: '',
  customerCodeSys: '',
  customerCode: '',
  customerName: '',
  taxCode: '',
  email: '',
  phone: '',
  zaloUserID: '',
  representName: '',
  representPosition: '',
  bankName: '',
  bankAccountNo: '',
  valContract: 0,
  role,
  flagOrgCreate: role === 0,
})

export default function ContractsPage() {
  const [sp, setSp] = useSearchParams()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(15)
  const [filters, setFilters] = useState({ q: '', contractNo: '', status: '', typeId: '', needToSign: false })
  const [appliedFilters, setAppliedFilters] = useState({ q: '', contractNo: '', status: '', typeId: '', needToSign: false })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [openId, setOpenId] = useState(() => {
    const o = sp.get('open')
    return o ? Number(o) : null
  })
  const [formState, setFormState] = useState(() => (sp.get('new') === '1' ? { mode: 'create', contract: null } : null))
  const [esignTarget, setEsignTarget] = useState(null)
  const [brevoModal, setBrevoModal] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const load = async (p = page, f = filters, ps = pageSize) => {
    setLoading(true)
    try {
      const params = {
        page: p,
        pageSize: ps,
        q: f.q || undefined,
        contractNo: f.contractNo || undefined,
        status: f.status !== '' ? Number(f.status) : undefined,
        typeId: f.typeId !== '' ? Number(f.typeId) : undefined,
        needToSign: f.needToSign || undefined,
      }
      const r = await api.contracts(params)
      setRows(r.items); setTotal(r.total)
      setAppliedFilters({ ...f })
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(page, appliedFilters, pageSize) }, [page, pageSize])

  const exportParams = {
    q: appliedFilters.q,
    contractNo: appliedFilters.contractNo,
    status: appliedFilters.status,
    typeId: appliedFilters.typeId,
    needToSign: appliedFilters.needToSign || undefined,
  }

  useVinaPageExport({
    title: 'Quản lý Hợp đồng Điện tử',
    excelLabel: 'Danh sách Hợp đồng theo bộ lọc',
    pdfLabel: 'Xem & In Báo cáo Hợp đồng theo bộ lọc',
    onExcel: () => downloadUrlFile(exportContractsXlsxUrl(exportParams), 'DanhSachHopDong.xlsx'),
    onPdf: () => openPdfPreview({
      url: exportContractsPdfUrl(exportParams),
      title: 'Báo cáo Tổng hợp Hợp đồng Điện tử',
      fileName: 'BaoCaoHopDong.pdf',
    }),
  }, [appliedFilters.q, appliedFilters.contractNo, appliedFilters.status, appliedFilters.typeId, appliedFilters.needToSign])

  useEffect(() => {
    if (sp.get('new') === '1') {
      setFormState({ mode: 'create', contract: null })
      sp.delete('new'); setSp(sp, { replace: true })
    }
    const o = sp.get('open')
    if (o) {
      setOpenId(Number(o))
      sp.delete('open'); setSp(sp, { replace: true })
    }
  }, [sp])

  const quickAct = async (e, fn, okText) => {
    e.stopPropagation()
    try {
      const res = await fn()
      flash(true, res?.msg || okText)
      load(page, filters)
    } catch (err) { flash(false, err.message) }
  }

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Quản lý Hợp đồng Điện tử</h1>
          <div className="muted">Lập hợp đồng từ mẫu chuẩn · Ký điện tử (Vẽ / Gõ tên / CKS) · Xem trước &amp; In PDF · Gửi Email qua Brevo API v3.</div>
        </div>
        <div className="row">
          <button type="button" className="btn ghost sm" onClick={() => setBrevoModal({ contract: null, tab: 'config' })}>
            Cấu hình Brevo Email
          </button>
          <button type="button" className="btn ghost sm" onClick={() => exportRowsToCsv('DanhSachHopDong', rows)}>
            Xuất CSV
          </button>
          <button type="button" className="btn sm" onClick={() => setFormState({ mode: 'create', contract: null })}>
            + Lập Hợp đồng mới
          </button>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="filter-bar">
        <div className="f-item">
          <label>Từ khóa (Tên / Mã)</label>
          <input value={filters.q} placeholder="Tìm tiêu đề / mã..." onChange={e => setFilters(p => ({ ...p, q: e.target.value }))}
            onKeyDown={e => e.key === 'Enter' && (setPage(0), load(0, filters))} />
        </div>
        <div className="f-item">
          <label>Số hợp đồng</label>
          <input value={filters.contractNo} placeholder="HD-..." onChange={e => setFilters(p => ({ ...p, contractNo: e.target.value }))}
            onKeyDown={e => e.key === 'Enter' && (setPage(0), load(0, filters))} />
        </div>
        <div className="f-item">
          <label>Trạng thái</label>
          <select value={filters.status} onChange={e => setFilters(p => ({ ...p, status: e.target.value }))}>
            <option value="">Tất cả trạng thái</option>
            {STATUS.map((s, i) => <option key={i} value={i}>{s}</option>)}
          </select>
        </div>
        <div className="f-item" style={{ minWidth: 190 }}>
          <PickerField label="Loại HĐ (ID)" type="contractType" value={filters.typeId}
            onChange={v => setFilters(p => ({ ...p, typeId: v }))} />
        </div>
        <div className="f-item" style={{ minWidth: 110, justifyContent: 'center', paddingTop: 18 }}>
          <label style={{ display: 'flex', alignItems: 'center', gap: 6, cursor: 'pointer' }}>
            <input type="checkbox" checked={filters.needToSign} onChange={e => setFilters(p => ({ ...p, needToSign: e.target.checked }))} />
            Chờ ký
          </label>
        </div>
        <button type="button" className="btn sm" onClick={() => { setPage(0); load(0, filters) }}>Tìm kiếm</button>
        <button type="button" className="btn gray sm" onClick={() => {
          const blank = { q: '', contractNo: '', status: '', typeId: '', needToSign: false }
          setFilters(blank); setPage(0); load(0, blank)
        }}>Làm mới</button>
      </div>

      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Mã HĐ</th>
              <th>Số HĐ</th>
              <th>Tiêu đề</th>
              <th>Loại HĐ</th>
              <th className="right">Giá trị</th>
              <th className="right">Ký</th>
              <th>Kênh / CKS</th>
              <th>Ngày tạo</th>
              <th>Trạng thái</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {loading && <tr><td colSpan={10} className="center muted" style={{ padding: 20 }}>Đang tải danh sách hợp đồng...</td></tr>}
            {!loading && rows.length === 0 && <tr><td colSpan={10} className="center muted" style={{ padding: 20 }}>Chưa có hợp đồng phù hợp.</td></tr>}
            {!loading && rows.map(c => (
              <tr key={c.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setOpenId(c.id)}>
                <td className="mono">{c.code}</td>
                <td className="mono">{c.contractNo || '—'}</td>
                <td><b>{c.title}</b></td>
                <td>{c.type || '—'}</td>
                <td className="right">{fmtMoney(c.value, c.currencyCode)}</td>
                <td className="right">{c.signed}/{c.parties}</td>
                <td><span className="pill">{c.channelTypeContract || 'EMAIL'} · {c.signType || 'USBTOKEN'}</span></td>
                <td>{fmtDate(c.createdAt)}</td>
                <td><StatusBadge value={c.status} /></td>
                <td onClick={e => e.stopPropagation()}>
                  <div className="row" style={{ gap: 4, flexWrap: 'wrap' }}>
                    <button type="button" className="btn ghost xs" onClick={() => setOpenId(c.id)}>Chi tiết</button>
                    <button
                      type="button"
                      className="btn ghost xs"
                      title="Xem trước & In PDF hợp đồng"
                      onClick={() => openPdfPreview({
                        url: contractPdfUrl(c.id, true),
                        title: `Hợp đồng ${c.contractNo || c.code} — ${c.title}`,
                        fileName: `HopDong-${c.code || c.id}.pdf`,
                      })}
                    >
                      Xem &amp; In PDF
                    </button>
                    {c.status !== 3 && c.status !== 4 && (
                      <button
                        type="button"
                        className="btn success xs"
                        title="Ký điện tử (Vẽ chữ ký tay / Gõ tên / CKS RSA-SHA256)"
                        onClick={() => setEsignTarget({ contractId: c.id })}
                      >
                        Ký điện tử
                      </button>
                    )}
                    {c.status === 0 && (
                      <button type="button" className="btn xs" onClick={e => quickAct(e, () => api.sendContract(c.id), `Đã gửi ký ${c.code}`)}>
                        Gửi ký
                      </button>
                    )}
                    <button type="button" className="btn gray xs" onClick={e => quickAct(e, () => api.copyContract(c.id), `Đã sao chép ${c.code}`)}>
                      Sao chép
                    </button>
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <Pager page={page} pageSize={pageSize} total={total} onPage={setPage} onPageSize={sz => { setPage(0); setPageSize(sz) }} />

      {formState && (
        <ContractFormModal
          mode={formState.mode}
          initial={formState.contract}
          onClose={() => setFormState(null)}
          onSaved={(saved) => {
            setFormState(null)
            flash(true, saved?.msg || 'Đã lưu hợp đồng thành công!')
            load(page, filters)
            if (saved?.id) setOpenId(saved.id)
          }}
        />
      )}

      {openId && (
        <ContractDetailModal
          id={openId}
          onClose={() => setOpenId(null)}
          onEdit={(contract) => { setOpenId(null); setFormState({ mode: 'edit', contract }) }}
          onChanged={() => load(page, filters)}
        />
      )}

      {esignTarget && (
        <ESignModal
          contractId={esignTarget.contractId}
          initialPartyId={esignTarget.partyId}
          onClose={() => setEsignTarget(null)}
          onSigned={() => load(page, filters)}
        />
      )}

      {brevoModal && (
        <EmailSendAndBrevoModal
          contract={brevoModal.contract}
          initialTab={brevoModal.tab}
          onClose={() => setBrevoModal(null)}
        />
      )}
    </div>
  )
}

function ContractFormModal({ mode, initial, onClose, onSaved }) {
  const [f, setF] = useState(() => ({
    tContractCode: initial?.tContractCode || '',
    tContracName: initial?.tContracName || '',
    typeId: initial?.typeId ? String(initial.typeId) : '',
    contractNo: initial?.contractNo || '',
    contractRefNo: initial?.contractRefNo || '',
    title: initial?.title || '',
    value: initial?.value ?? 0,
    currencyCode: initial?.currencyCode || 'VND',
    contractDate: initial?.contractDate ? String(initial.contractDate).slice(0, 10) : new Date().toISOString().slice(0, 10),
    effDateStart: initial?.effDateStart ? String(initial.effDateStart).slice(0, 10) : '',
    effDateEnd: initial?.effDateEnd ? String(initial.effDateEnd).slice(0, 10) : '',
    channelTypeContract: initial?.channelTypeContract || 'EMAIL',
    channelTypeOTP: initial?.channelTypeOTP || 'EMAIL',
    signType: initial?.signType || 'USBTOKEN',
    flagCheckOrderSign: Boolean(initial?.flagCheckOrderSign),
    flagCheckOTP: Boolean(initial?.flagCheckOTP),
    flagContractAnnex: Boolean(initial?.flagContractAnnex),
    body: initial?.body || '',
    note: initial?.note || '',
  }))
  const [parties, setParties] = useState(() => {
    if (initial?.parties?.length > 0) {
      return initial.parties.map(p => ({
        name: p.name || '',
        customerCodeSys: p.customerCodeSys || '',
        customerCode: p.customerCode || '',
        customerName: p.customerName || p.name || '',
        taxCode: p.taxCode || '',
        email: p.email || '',
        phone: p.phone || '',
        zaloUserID: p.zaloUserID || '',
        representName: p.representName || '',
        representPosition: p.representPosition || '',
        bankName: p.bankName || '',
        bankAccountNo: p.bankAccountNo || '',
        valContract: p.valContract ?? 0,
        role: p.role === 'Bên A' ? 0 : p.role === 'Người làm chứng' ? 2 : 1,
        flagOrgCreate: Boolean(p.flagOrgCreate),
      }))
    }
    return [
      { ...emptyParty(0), name: 'Công ty Cổ phần HTC', taxCode: '0100112233', email: 'htc@corp.vn', representName: 'Giám đốc' },
      emptyParty(1)
    ]
  })
  const [files, setFiles] = useState(() => initial?.files?.map(x => ({
    contractFileName: x.contractFileName || '',
    contractFilePath: x.contractFilePath || '',
    contractFileDesc: x.contractFileDesc || '',
    flagPublic: x.flagPublic ?? true
  })) || [])
  const [pickPartyIdx, setPickPartyIdx] = useState(null)
  const [vaultOpen, setVaultOpen] = useState(false)
  const [vaultDocs, setVaultDocs] = useState([])
  const [noStatus, setNoStatus] = useState(null)
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const up = (k, v) => setF(p => ({ ...p, [k]: v }))
  const upParty = (idx, patch) => setParties(prev => prev.map((r, i) => i === idx ? { ...r, ...patch } : r))

  const onPickType = async (row) => {
    const tid = row.id
    try {
      const [sug, def] = await Promise.allSettled([
        api.suggestContractNo(tid),
        api.changeContractType({ typeId: tid })
      ])
      setF(p => ({
        ...p,
        typeId: String(tid),
        contractNo: (sug.status === 'fulfilled' && sug.value?.contractNo) ? sug.value.contractNo : p.contractNo,
        channelTypeContract: (def.status === 'fulfilled' && def.value?.channelTypeContract) || p.channelTypeContract,
        channelTypeOTP: (def.status === 'fulfilled' && def.value?.channelTypeOTP) || p.channelTypeOTP,
        body: (!p.body && row.bodyTemplate) ? row.bodyTemplate : p.body
      }))
    } catch { /* ignore */ }
  }

  const onPickTemplate = async (row) => {
    up('tContractCode', row.tContractCode || '')
    up('tContracName', row.tContracName || '')
    try {
      const d = await api.tempContract(row.id)
      setF(p => ({
        ...p,
        tContractCode: d.tContractCode || p.tContractCode,
        tContracName: d.tContracName || p.tContracName,
        typeId: d.typeId ? String(d.typeId) : p.typeId,
        title: p.title || d.contractName || d.tContracName || '',
        body: d.tContractBody || p.body,
        flagCheckOrderSign: Boolean(d.flagCheckOrderSign),
      }))
      if (d.parties?.length > 0) {
        setParties(d.parties.map((tp, i) => ({
          ...emptyParty(i === 0 ? 0 : 1),
          name: tp.customerName || tp.partyCode || '',
          customerCodeSys: tp.customerCodeSys || '',
          customerCode: tp.customerCode || '',
          customerName: tp.customerName || '',
          taxCode: tp.mst || '',
          email: tp.customerEmail || '',
          phone: tp.customerPhoneNo || '',
          representName: tp.representName || '',
          representPosition: tp.representPosition || '',
          bankName: tp.bankName || '',
          bankAccountNo: tp.bankAccountNo || '',
        })))
      }
    } catch { /* ignore */ }
  }

  const checkDupNo = async () => {
    if (!f.contractNo) return
    try {
      const r = await api.checkContractNo(f.contractNo, initial?.code)
      setNoStatus({ ok: !r.exists, text: r.message })
    } catch (e) { setNoStatus({ ok: false, text: e.message }) }
  }

  const submit = async (actionMode) => {
    setErr('')
    if (!f.title.trim()) return setErr('Vui lòng nhập Tiêu đề hợp đồng.')
    const validParties = parties.filter(p => p.name.trim())
    if (validParties.length === 0) return setErr('Cần ít nhất 1 bên tham gia ký hợp đồng.')
    setSaving(true)
    try {
      const payload = {
        actionMode,
        tContractCode: f.tContractCode || null,
        tContracName: f.tContracName || null,
        typeId: f.typeId ? Number(f.typeId) : null,
        contractNo: f.contractNo || null,
        contractRefNo: f.contractRefNo || null,
        title: f.title.trim(),
        value: Number(f.value || 0),
        currencyCode: f.currencyCode || 'VND',
        contractDate: f.contractDate || null,
        effDateStart: f.effDateStart || null,
        effDateEnd: f.effDateEnd || null,
        channelTypeContract: f.channelTypeContract,
        channelTypeOTP: f.channelTypeOTP,
        signType: f.signType,
        flagCheckOrderSign: f.flagCheckOrderSign,
        flagCheckOTP: f.flagCheckOTP,
        flagContractAnnex: f.flagContractAnnex,
        body: f.body,
        note: f.note,
        parties: validParties.map(p => ({
          ...p,
          valContract: Number(p.valContract || 0),
          role: Number(p.role),
        })),
        files: files.filter(x => x.contractFileName.trim()),
      }
      const res = mode === 'edit' && initial?.id
        ? await api.updateContractFull(initial.id, payload)
        : await api.createContractFull(payload)
      onSaved({ id: res.id || res.contract?.id || initial?.id, msg: res.msg })
    } catch (e) { setErr(e.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={mode === 'edit' ? `Cập nhật Hợp đồng — ${initial.code}` : 'Lập Hợp đồng điện tử mới (Đa dòng & Popup)'}
      size="xl"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="button" className="btn ghost" disabled={saving} onClick={() => submit('save')}>
            {saving ? 'Đang lưu...' : 'Lưu Nháp'}
          </button>
          <button type="button" className="btn" disabled={saving} onClick={() => submit('save_send')}>
            {saving ? 'Đang xử lý...' : 'Lưu & Gửi ký'}
          </button>
        </>
      }
    >
      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

      <div className="section-h" style={{ marginTop: 0 }}>1. Thông tin chung &amp; Chọn Mẫu / Loại hợp đồng</div>
      <div className="form-grid">
        <PickerField label="Mẫu hợp đồng" type="tempContract" value={f.tContractCode}
          onChange={v => up('tContractCode', v)} onPickRow={onPickTemplate} />
        <PickerField label="Loại hợp đồng" type="contractType" value={f.typeId}
          onChange={v => up('typeId', v)} onPickRow={onPickType} />
        <div>
          <label>Số hợp đồng</label>
          <div className="picker-box">
            <input value={f.contractNo} onChange={e => up('contractNo', e.target.value)} placeholder="Tự sinh hoặc nhập..." />
            <button type="button" className="btn gray sm" onClick={checkDupNo}>Kiểm tra</button>
          </div>
          {noStatus && <div style={{ fontSize: 11.5, marginTop: 2, color: noStatus.ok ? 'var(--success)' : 'var(--danger)' }}>{noStatus.text}</div>}
        </div>
        <PickerField label="Số HĐ gốc (Nếu là phụ lục)" type="contract" value={f.contractRefNo}
          onChange={v => up('contractRefNo', v)} />
      </div>

      <div className="form-grid">
        <div style={{ gridColumn: 'span 2' }}>
          <label>Tiêu đề hợp đồng <span style={{ color: 'var(--danger)' }}>*</span></label>
          <input value={f.title} onChange={e => up('title', e.target.value)} placeholder="VD: Hợp đồng cung cấp dịch vụ phần mềm..." />
        </div>
        <div>
          <label>Giá trị hợp đồng</label>
          <input type="number" value={f.value} onChange={e => up('value', e.target.value)} />
        </div>
        <div>
          <label>Loại tiền tệ</label>
          <select value={f.currencyCode} onChange={e => up('currencyCode', e.target.value)}>
            <option value="VND">VND</option>
            <option value="USD">USD</option>
          </select>
        </div>
        <div>
          <label>Ngày lập HĐ</label>
          <input type="date" value={f.contractDate} onChange={e => up('contractDate', e.target.value)} />
        </div>
        <div>
          <label>Hiệu lực từ ngày</label>
          <input type="date" value={f.effDateStart} onChange={e => up('effDateStart', e.target.value)} />
        </div>
        <div>
          <label>Hiệu lực đến ngày</label>
          <input type="date" value={f.effDateEnd} onChange={e => up('effDateEnd', e.target.value)} />
        </div>
        <div>
          <label>Kênh gửi HĐ</label>
          <select value={f.channelTypeContract} onChange={e => up('channelTypeContract', e.target.value)}>
            <option value="EMAIL">EMAIL</option>
            <option value="SMS">SMS</option>
            <option value="ZALO">ZALO</option>
          </select>
        </div>
        <div>
          <label>Phương thức ký số</label>
          <select value={f.signType} onChange={e => up('signType', e.target.value)}>
            <option value="USBTOKEN">USBTOKEN</option>
            <option value="SERVER">SERVER CA</option>
            <option value="REMOTE">REMOTE CA</option>
          </select>
        </div>
      </div>

      <div className="row" style={{ gap: 16, marginBottom: 10, flexWrap: 'wrap' }}>
        <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
          <input type="checkbox" checked={f.flagCheckOrderSign} onChange={e => up('flagCheckOrderSign', e.target.checked)} />
          Ký theo thứ tự các bên
        </label>
        <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
          <input type="checkbox" checked={f.flagCheckOTP} onChange={e => up('flagCheckOTP', e.target.checked)} />
          Bắt buộc xác thực OTP
        </label>
        <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
          <input type="checkbox" checked={f.flagContractAnnex} onChange={e => up('flagContractAnnex', e.target.checked)} />
          Là phụ lục hợp đồng
        </label>
      </div>

      <div style={{ marginBottom: 10 }}>
        <label>Nội dung / Điều khoản hợp đồng</label>
        <textarea rows={3} value={f.body} onChange={e => up('body', e.target.value)} placeholder="Nội dung tóm tắt hoặc điều khoản..." />
      </div>

      <div className="section-h">
        <span>2. Danh sách Các bên tham gia & Người ký (Đa dòng · {parties.length} bên)</span>
        <button type="button" className="btn ghost xs" onClick={() => setParties(p => [...p, emptyParty(1)])}>+ Thêm dòng bên ký</button>
      </div>
      <div className="table-wrap" style={{ marginBottom: 12 }}>
        <table>
          <thead>
            <tr>
              <th style={{ width: 42 }}>TT</th>
              <th style={{ width: 120 }}>Vai trò</th>
              <th>Tên bên / Công ty *</th>
              <th>MST / CCCD</th>
              <th>Email</th>
              <th>SĐT</th>
              <th>Người đại diện</th>
              <th style={{ width: 110 }}>Giá trị</th>
              <th style={{ width: 115 }}>Chọn KH / Xóa</th>
            </tr>
          </thead>
          <tbody>
            {parties.map((p, idx) => (
              <tr key={idx}>
                <td className="center">{idx + 1}</td>
                <td>
                  <select value={p.role} onChange={e => upParty(idx, { role: Number(e.target.value), flagOrgCreate: Number(e.target.value) === 0 })}>
                    {ROLES.map((r, ri) => <option key={ri} value={ri}>{r}</option>)}
                  </select>
                </td>
                <td><input value={p.name} placeholder="Tên đơn vị/cá nhân" onChange={e => upParty(idx, { name: e.target.value, customerName: e.target.value })} /></td>
                <td><input value={p.taxCode} placeholder="MST/CCCD" onChange={e => upParty(idx, { taxCode: e.target.value })} /></td>
                <td><input value={p.email} placeholder="email@..." onChange={e => upParty(idx, { email: e.target.value })} /></td>
                <td><input value={p.phone} placeholder="09..." onChange={e => upParty(idx, { phone: e.target.value })} /></td>
                <td><input value={p.representName} placeholder="Đại diện" onChange={e => upParty(idx, { representName: e.target.value })} /></td>
                <td><input type="number" value={p.valContract} onChange={e => upParty(idx, { valContract: e.target.value })} /></td>
                <td>
                  <div className="row" style={{ gap: 4 }}>
                    <button type="button" className="btn ghost xs" onClick={() => setPickPartyIdx(idx)}>Chọn KH</button>
                    {parties.length > 1 && (
                      <button type="button" className="btn danger xs" onClick={() => setParties(prev => prev.filter((_, i) => i !== idx))}>×</button>
                    )}
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="section-h">
        <span>3. Tệp đính kèm ({files.length})</span>
        <div className="row">
          <button
            type="button"
            className="btn ghost xs"
            onClick={async () => {
              setVaultOpen(true)
              try {
                const r = await api.documents({ page: 0, pageSize: 30 })
                setVaultDocs(r.items || [])
              } catch { setVaultDocs([]) }
            }}
          >
            Chọn từ Kho tài liệu
          </button>
          <button type="button" className="btn ghost xs" onClick={() => setFiles(prev => [...prev, { contractFileName: '', contractFilePath: '', contractFileDesc: '', flagPublic: true }])}>
            + Thêm dòng tệp
          </button>
        </div>
      </div>
      {files.length > 0 && (
        <div className="table-wrap">
          <table>
            <thead><tr><th>Tên tệp</th><th>Đường dẫn / URL</th><th>Mô tả</th><th style={{ width: 60 }}>Xóa</th></tr></thead>
            <tbody>
              {files.map((fl, idx) => (
                <tr key={idx}>
                  <td><input value={fl.contractFileName} onChange={e => setFiles(prev => prev.map((x, i) => i === idx ? { ...x, contractFileName: e.target.value } : x))} /></td>
                  <td><input value={fl.contractFilePath} onChange={e => setFiles(prev => prev.map((x, i) => i === idx ? { ...x, contractFilePath: e.target.value } : x))} /></td>
                  <td><input value={fl.contractFileDesc} onChange={e => setFiles(prev => prev.map((x, i) => i === idx ? { ...x, contractFileDesc: e.target.value } : x))} /></td>
                  <td className="center"><button type="button" className="btn danger xs" onClick={() => setFiles(prev => prev.filter((_, i) => i !== idx))}>×</button></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {pickPartyIdx !== null && (
        <PopupPickerModal
          type="customer"
          onClose={() => setPickPartyIdx(null)}
          onSelect={(cust) => {
            upParty(pickPartyIdx, {
              name: cust.customerName || cust.customerCode || '',
              customerName: cust.customerName || '',
              customerCodeSys: cust.customerCodeSys || '',
              customerCode: cust.customerCode || '',
              taxCode: cust.mst || cust.taxCode || '',
              email: cust.customerEmail || cust.contactEmail || '',
              phone: cust.customerPhoneNo || cust.customerMobilePhone || '',
              zaloUserID: cust.zaloUserID || '',
              representName: cust.representName || '',
              representPosition: cust.representPosition || '',
              bankName: cust.bankName || '',
              bankAccountNo: cust.bankAccountNo || '',
            })
            setPickPartyIdx(null)
          }}
        />
      )}

      {vaultOpen && (
        <Modal title="Chọn tệp từ Kho lưu trữ tài liệu" size="wide" top onClose={() => setVaultOpen(false)}>
          <div className="table-wrap" style={{ maxHeight: 340, overflowY: 'auto' }}>
            <table>
              <thead><tr><th>Mã</th><th>Thư mục</th><th>Tên tệp</th><th>Mô tả</th><th></th></tr></thead>
              <tbody>
                {vaultDocs.map(d => (
                  <tr key={d.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => {
                    setFiles(prev => [...prev, { contractFileName: d.fileName, contractFilePath: d.fileUrl, contractFileDesc: d.description || '', flagPublic: true }])
                    setVaultOpen(false)
                  }}>
                    <td className="mono">{d.assetCode}</td>
                    <td><span className="pill">{d.folderPath}</span></td>
                    <td><b>{d.fileName}</b></td>
                    <td className="muted">{d.description || '—'}</td>
                    <td><button type="button" className="btn xs">Đính kèm</button></td>
                  </tr>
                ))}
                {vaultDocs.length === 0 && <tr><td colSpan={5} className="center muted">Kho tài liệu trống.</td></tr>}
              </tbody>
            </table>
          </div>
        </Modal>
      )}
      {esignModal && (
        <ESignModal
          contractId={c.id}
          initialContract={c}
          initialPartyId={esignModal.partyId}
          onClose={() => setEsignModal(null)}
          onSigned={async () => {
            await load()
            onChanged()
          }}
        />
      )}

      {emailModal && (
        <EmailSendAndBrevoModal
          contract={c}
          initialTab="send"
          onClose={() => setEmailModal(false)}
          onSent={async () => {
            await load()
          }}
        />
      )}
    </Modal>
  )
}

function ContractDetailModal({ id, onClose, onEdit, onChanged }) {
  const nav = useNavigate()
  const [c, setC] = useState(null)
  const [md, setMd] = useState(null)
  const [tab, setTab] = useState('info')
  const [msg, setMsg] = useState(null)
  const [otpFor, setOtpFor] = useState(null)
  const [otpCode, setOtpCode] = useState('')
  const [finishBox, setFinishBox] = useState(false)
  const [finishReason, setFinishReason] = useState('')
  const [finishDesc, setFinishDesc] = useState('')
  const [newChecker, setNewChecker] = useState({ userCode: '', userName: '', email: '', role: 'checker' })
  const [newEl, setNewEl] = useState({ elementName: 'Chữ ký số', elementType: 'DIGITAL', partyCode: '', pageIdx: 1 })
  const [esignModal, setEsignModal] = useState(null)
  const [emailModal, setEmailModal] = useState(false)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const load = async () => {
    try {
      const [detail, modal] = await Promise.all([api.contract(id), api.modalData(id)])
      setC(detail); setMd(modal)
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => { load() }, [id])

  const act = async (fn, okText) => {
    try {
      const r = await fn()
      flash(true, okText || r?.msg || 'Thao tác thành công!')
      await load()
      onChanged()
    } catch (e) { flash(false, e.message) }
  }

  const reqOtp = async (pid) => {
    try {
      const r = await api.otp(id, pid)
      setOtpFor(pid); setOtpCode(r.code || '')
      flash(true, `Đã cấp mã OTP: ${r.code}`)
    } catch (e) { flash(false, e.message) }
  }

  if (!c) return <Modal title="Đang tải hợp đồng..." onClose={onClose}><p className="muted">Đang tải dữ liệu...</p></Modal>

  const checkers = md?.checkers || []
  const sendHists = md?.sendHists || []
  const stepIdx = c.status === 0 ? 0 : c.status === 1 ? 1 : c.status === 2 ? 2 : c.status === 3 ? 4 : 0
  const sortedParties = [...(c.parties || [])].sort((a, b) => (a.signOrder || 0) - (b.signOrder || 0) || a.id - b.id)
  const nextUnsignedParty = sortedParties.find(p => !p.hasSigned)
  const isCompleted = c.status === 3

  return (
    <Modal
      title={`${c.code} ${c.contractNo ? `(${c.contractNo})` : ''} — ${c.title}`}
      size="xl"
      onClose={onClose}
      footer={
        <>
          {!isCompleted && c.status !== 4 && nextUnsignedParty && (
            <button
              type="button"
              className="btn success sm"
              onClick={() => setEsignModal({ partyId: nextUnsignedParty.id })}
            >
              <Icon name="signature" size={14} />
              <span>Ký điện tử (E-Sign)</span>
            </button>
          )}
          <button
            type="button"
            className="btn sm"
            onClick={() => openPdfPreview({
              url: contractPdfUrl(c.id, true),
              title: `Hợp đồng ${c.contractNo || c.code} — ${c.title}`,
              fileName: `HopDong-${c.code || c.id}.pdf`,
            })}
          >
            <Icon name="printer" size={14} />
            <span>Xem &amp; In PDF</span>
          </button>
          <button
            type="button"
            className="btn ghost sm"
            onClick={() => openPdfPreview({
              url: templateEnterpriseUrl(c.id, 'pdf'),
              title: `Mẫu HĐDV Doanh nghiệp — ${c.contractNo || c.code}`,
              fileName: `HopDongDV-Enterprise-${c.id}.pdf`,
            })}
            title="Xem & In PDF HĐ Dịch vụ Doanh nghiệp"
          >
            <Icon name="printer" size={14} />
            <span>HĐDV DN (.pdf)</span>
          </button>
          <a className="btn ghost sm" href={templateStandardUrl(c.id, 'docx')} download title="Xuất Word HĐ Dịch vụ Chuẩn">
            <Icon name="download" size={14} />
            <span>HĐDV Chuẩn (.docx)</span>
          </a>
          <button type="button" className="btn ghost sm" onClick={() => setEmailModal(true)}>
            Gửi Email (Brevo)
          </button>
          {c.status === 0 && <button type="button" className="btn ghost sm" onClick={() => onEdit(c)}>Sửa HĐ</button>}
          {c.status === 0 && <button type="button" className="btn success sm" onClick={() => act(() => api.sendContract(id))}>Gửi ký</button>}
          {(c.status === 1 || c.status === 2) && (
            <button type="button" className="btn warning sm" onClick={() => setFinishBox(v => !v)}>Kết thúc HĐ</button>
          )}
          {c.status !== 3 && c.status !== 4 && (
            <button type="button" className="btn gray sm" onClick={() => act(() => api.cancelContract(id), 'Đã hủy hợp đồng.')}>Hủy HĐ</button>
          )}
          <button type="button" className="btn ghost sm" onClick={() => act(() => api.copyContract(id), 'Đã sao chép hợp đồng mới!')}>Sao chép</button>
          {(c.status === 0 || c.status === 4) && (
            <button type="button" className="btn danger sm" onClick={async () => {
              await api.deleteContract(id); onChanged(); onClose()
            }}>Xóa</button>
          )}
        </>
      }
    >
      <Flash msg={msg} onClose={() => setMsg(null)} />

      <WorkflowStepper steps={['Soạn thảo', 'Gửi ký', 'Đang ký', 'Hoàn tất']} currentIdx={stepIdx} />

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'info' ? 'active' : ''}`} onClick={() => setTab('info')}>Thông tin &amp; Luồng ký</button>
        <button type="button" className={`tab-btn ${tab === 'checkers' ? 'active' : ''}`} onClick={() => setTab('checkers')}>Kiểm tra &amp; Quyền ({checkers.length})</button>
        <button type="button" className={`tab-btn ${tab === 'elements' ? 'active' : ''}`} onClick={() => setTab('elements')}>Ô ký PDF &amp; Tệp ({c.elements?.length || 0})</button>
        <button type="button" className={`tab-btn ${tab === 'hist' ? 'active' : ''}`} onClick={() => setTab('hist')}>Lịch sử gửi ({sendHists.length})</button>
        <button type="button" className={`tab-btn ${tab === 'print' ? 'active' : ''}`} onClick={() => setTab('print')}>Xem bản in pháp lý</button>
      </div>

      {finishBox && (
        <div className="card" style={{ background: '#fffbeb', marginBottom: 12 }}>
          <div className="form-grid" style={{ marginBottom: 8 }}>
            <PickerField label="Lý do kết thúc HĐ" type="finishedReason" value={finishReason} onChange={setFinishReason} />
            <div>
              <label>Mô tả kết thúc</label>
              <input value={finishDesc} onChange={e => setFinishDesc(e.target.value)} placeholder="Ghi chú kết thúc..." />
            </div>
          </div>
          <button type="button" className="btn warning sm" onClick={() => act(async () => {
            const r = await api.finishContract(id, { contractFinishReasonCode: finishReason || 'F01', finishDescription: finishDesc })
            setFinishBox(false); return r
          }, 'Đã kết thúc hợp đồng!')}>Xác nhận Kết thúc</button>
        </div>
      )}

      {tab === 'info' && (
        <>
          {isCompleted && (
            <div className="cert-card">
              <div className="cert-header">
                <div className="cert-seal">
                  <svg width="36" height="36" viewBox="0 0 48 48" fill="none" aria-hidden="true">
                    <rect width="48" height="48" rx="12" fill="#059669" />
                    <path d="M24 9L36 14V23C36 30.7 30.8 37.5 24 39.5C17.2 37.5 12 30.7 12 23V14L24 9Z" fill="#ecfdf5" fillOpacity="0.22" stroke="#ffffff" strokeWidth="2" />
                    <path d="M18.5 24.5L22.2 28.2L30 20.4" stroke="#ffffff" strokeWidth="2.8" strokeLinecap="round" strokeLinejoin="round" />
                  </svg>
                  <div>
                    <div style={{ fontWeight: 800, color: '#065f46', fontSize: 14 }}>CHỨNG NHẬN HOÀN TẤT KÝ SỐ HỢP ĐỒNG</div>
                    <div className="muted">Mã chứng nhận: <span className="mono">CERT-{c.code}</span> · Hoàn tất lúc {fmtDateTime(c.completedAt)}</div>
                  </div>
                </div>
                <div className="row">
                  <button type="button" className="btn success sm" onClick={() => setTab('print')}>Xem Bản in Chứng nhận</button>
                  <NavLink className="btn ghost sm" to={`/ESign/Success?contractId=${c.id}&contractCode=${encodeURIComponent(c.code)}`}>Trang Chứng nhận</NavLink>
                </div>
              </div>
              <div className="dl" style={{ marginBottom: 0 }}>
                <div className="dl-item"><span className="k">Số hợp đồng</span><span className="v mono">{c.contractNo || c.code}</span></div>
                <div className="dl-item"><span className="k">Tổng chữ ký xác thực</span><span className="v">{c.signatures?.length || sortedParties.filter(p => p.hasSigned).length}/{sortedParties.length} bên</span></div>
                <div className="dl-item"><span className="k">Toàn vẹn pháp lý</span><span className="v"><StatusBadge value="COMPLETED" /></span></div>
              </div>
            </div>
          )}

          <div className="dl">
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={c.status} /></span></div>
            <div className="dl-item"><span className="k">Loại hợp đồng</span><span className="v">{c.type || '—'}</span></div>
            <div className="dl-item"><span className="k">Giá trị hợp đồng</span><span className="v">{fmtMoney(c.value, c.currencyCode)}</span></div>
            <div className="dl-item"><span className="k">Kênh gửi / Kiểu ký</span><span className="v">{c.channelTypeContract} / {c.signType} {c.flagCheckOrderSign ? '· Ký theo thứ tự' : ''}</span></div>
            <div className="dl-item"><span className="k">Ngày lập / Hiệu lực</span><span className="v">{fmtDate(c.contractDate || c.createdAt)} · {fmtDate(c.effDateStart)} → {fmtDate(c.effDateEnd)}</span></div>
            <div className="dl-item"><span className="k">Số HĐ gốc / Mẫu</span><span className="v">{c.contractRefNo || '—'} / {c.tContractCode || '—'}</span></div>
          </div>
          {c.body && (
            <div className="card" style={{ background: '#f8fafc', whiteSpace: 'pre-wrap', fontSize: 13, maxHeight: 130, overflow: 'auto', marginBottom: 12 }}>
              {c.body}
            </div>
          )}

          <div className="section-h">
            <span>Các bên tham gia &amp; Thực hiện ký ({sortedParties.length})</span>
            {c.flagCheckOrderSign && <span className="pill">Khóa thứ tự ký tuần tự đang bật</span>}
          </div>
          <div className="table-wrap" style={{ marginBottom: 12 }}>
            <table>
              <thead><tr><th>TT</th><th>Bên tham gia</th><th>MST</th><th>Email / SĐT</th><th>Vai trò</th><th>Trạng thái ký</th><th>Thao tác ký</th></tr></thead>
              <tbody>
                {sortedParties.map(p => {
                  const lockedByOrder = Boolean(c.flagCheckOrderSign && !p.hasSigned && nextUnsignedParty && p.id !== nextUnsignedParty.id)
                  const signTok = p.userToken || c.code
                  return (
                    <tr key={p.id}>
                      <td className="center">{p.signOrder || 1}</td>
                      <td><b>{p.name}</b><div className="muted" style={{ fontSize: 11 }}>{p.partyCode || p.customerCode || ''}</div></td>
                      <td className="mono">{p.taxCode || '—'}</td>
                      <td>{p.email || '—'}<div className="muted" style={{ fontSize: 11 }}>{p.phone || ''}</div></td>
                      <td>{p.role}</td>
                      <td>{p.hasSigned ? <StatusBadge value="SIGNED" /> : <StatusBadge value="PENDING" />} {p.signedAt ? <div className="muted" style={{ fontSize: 11 }}>{fmtDateTime(p.signedAt)}</div> : null}</td>
                      <td>
                        {!p.hasSigned && c.status !== 3 && c.status !== 4 && (
                          lockedByOrder ? (
                            <div className="row" style={{ gap: 4, alignItems: 'center' }}>
                              <button
                                type="button"
                                className="btn gray xs"
                                disabled
                                title={`Khóa theo thứ tự: Cần bên #${nextUnsignedParty?.signOrder || 1} (${nextUnsignedParty?.name}) ký trước`}
                              >
                                Ký điện tử (Chờ lượt)
                              </button>
                              <span className="lock-pill" title={`Cần bên #${nextUnsignedParty?.signOrder || 1} (${nextUnsignedParty?.name}) ký trước`}>
                                Chờ lượt #{nextUnsignedParty?.signOrder || 1}
                              </span>
                            </div>
                          ) : (
                            <div className="row" style={{ gap: 4, flexWrap: 'wrap' }}>
                              <button type="button" className="btn success xs" onClick={() => setEsignModal({ partyId: p.id })}>
                                Ký điện tử
                              </button>
                              {c.status !== 0 && (
                                <>
                                  <button type="button" className="btn xs" onClick={() => act(() => api.signCks(id, p.id))}>Ký CKS</button>
                                  <button type="button" className="btn ghost xs" onClick={() => reqOtp(p.id)}>Lấy OTP</button>
                                </>
                              )}
                              <button type="button" className="btn ghost xs" onClick={() => { onClose(); nav(`/esign-portal?token=${encodeURIComponent(signTok)}`) }}>Cổng Ký</button>
                            </div>
                          )
                        )}
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>

          {otpFor && (
            <div className="card" style={{ background: '#eff6ff', marginBottom: 12 }}>
              <div className="row">
                <div style={{ flex: 1 }}>
                  <label>Nhập mã OTP xác nhận ký cho bên #{otpFor}</label>
                  <input value={otpCode} onChange={e => setOtpCode(e.target.value)} />
                </div>
                <button type="button" className="btn sm" style={{ marginTop: 18 }} onClick={() => act(async () => {
                  const r = await api.signOtp(id, otpFor, otpCode); setOtpFor(null); return r
                })}>Xác nhận Ký OTP</button>
              </div>
            </div>
          )}

          {c.signatures?.length > 0 && (
            <>
              <div className="section-h">Chứng thực Chữ ký điện tử ({c.signatures.length})</div>
              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(280px, 1fr))', gap: 12, marginBottom: 12 }}>
                {c.signatures.map((s, i) => (
                  <ElectronicSignatureStampPreview
                    key={s.id || i}
                    signerName={s.signerName}
                    position={s.signMode ? `Chế độ ${s.signMode}` : 'Đại diện ký'}
                    modeLabel={`${s.method} (${s.signType || 'X.509 RSA-SHA256'})`}
                    imageUrl={s.signatureImageBase64}
                    signedAt={s.signedAt}
                    serial={s.serialNumberCA || s.certSubject}
                    hash={s.sha256Hash}
                  />
                ))}
              </div>
            </>
          )}
        </>
      )}

      {tab === 'checkers' && (
        <>
          <div className="filter-bar">
            <div className="f-item" style={{ minWidth: 180 }}>
              <PickerField label="Người kiểm tra" type="sysUser" value={newChecker.userCode}
                onChange={v => setNewChecker(p => ({ ...p, userCode: v }))}
                onPickRow={u => setNewChecker(p => ({ ...p, userCode: u.userCode, userName: u.userName, email: u.eMail || '' }))} />
            </div>
            <div className="f-item">
              <label>Họ tên</label>
              <input value={newChecker.userName} onChange={e => setNewChecker(p => ({ ...p, userName: e.target.value }))} />
            </div>
            <div className="f-item">
              <label>Email</label>
              <input value={newChecker.email} onChange={e => setNewChecker(p => ({ ...p, email: e.target.value }))} />
            </div>
            <div className="f-item">
              <label>Vai trò</label>
              <select value={newChecker.role} onChange={e => setNewChecker(p => ({ ...p, role: e.target.value }))}>
                <option value="checker">Kiểm tra (Checker)</option>
                <option value="confirmer">Phê duyệt (Confirmer)</option>
              </select>
            </div>
            <button type="button" className="btn sm" onClick={() => act(() => api.saveChecker(id, newChecker), 'Đã thêm người kiểm tra!')}>+ Thêm</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã User</th><th>Họ tên</th><th>Email</th><th>Vai trò</th><th>Trạng thái</th><th>Xóa</th></tr></thead>
              <tbody>
                {checkers.map(ck => (
                  <tr key={ck.id}>
                    <td className="mono">{ck.userCode}</td>
                    <td>{ck.userName}</td>
                    <td>{ck.email || '—'}</td>
                    <td>{ck.flagChecker ? 'Checker' : 'Confirmer'}</td>
                    <td><StatusBadge value={ck.flagActive} /></td>
                    <td><button type="button" className="btn danger xs" onClick={() => act(() => api.deleteChecker(id, ck.id), 'Đã xóa người kiểm tra')}>Xóa</button></td>
                  </tr>
                ))}
                {checkers.length === 0 && <tr><td colSpan={6} className="center muted">Chưa có người kiểm tra / phê duyệt.</td></tr>}
              </tbody>
            </table>
          </div>
        </>
      )}

      {tab === 'elements' && (
        <>
          <div className="filter-bar">
            <div className="f-item"><label>Tên ô ký / tham số</label><input value={newEl.elementName} onChange={e => setNewEl(p => ({ ...p, elementName: e.target.value }))} /></div>
            <div className="f-item"><label>Loại ô</label>
              <select value={newEl.elementType} onChange={e => setNewEl(p => ({ ...p, elementType: e.target.value }))}>
                <option value="DIGITAL">DIGITAL</option><option value="ELECTRONIC">ELECTRONIC</option><option value="PARAM">PARAM</option>
              </select>
            </div>
            <div className="f-item"><label>Mã bên</label><input value={newEl.partyCode} onChange={e => setNewEl(p => ({ ...p, partyCode: e.target.value }))} placeholder="PARTY_A / PARTY_B" /></div>
            <div className="f-item"><label>Trang</label><input type="number" value={newEl.pageIdx} onChange={e => setNewEl(p => ({ ...p, pageIdx: Number(e.target.value) }))} /></div>
            <button type="button" className="btn sm" onClick={() => act(() => api.saveContractElements(id, {
              replaceAll: false,
              elements: [{ elementName: newEl.elementName, elementType: newEl.elementType, partyCode: newEl.partyCode, pageIdx: newEl.pageIdx, elementX: 80, elementY: 600, elementWidth: 160, elementHeight: 60 }]
            }), 'Đã lưu ô ký PDF!')}>+ Thêm ô ký</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã ô</th><th>Tên ô ký</th><th>Loại</th><th>Bên</th><th>Trang</th><th>Trạng thái</th></tr></thead>
              <tbody>
                {(c.elements || []).map(el => (
                  <tr key={el.id}>
                    <td className="mono">{el.elementId}</td>
                    <td>{el.elementName || el.elementCode}</td>
                    <td>{el.elementType}</td>
                    <td>{el.partyCode || '—'}</td>
                    <td>{el.pageIdx}</td>
                    <td>{el.elementSignStatus || 'PENDING'}</td>
                  </tr>
                ))}
                {(!c.elements || c.elements.length === 0) && <tr><td colSpan={6} className="center muted">Chưa có ô ký PDF.</td></tr>}
              </tbody>
            </table>
          </div>
        </>
      )}

      {tab === 'hist' && (
        <div className="table-wrap">
          <table>
            <thead><tr><th>Thời gian gửi</th><th>Bên nhận</th><th>Kênh</th><th>Loại tin</th><th>Địa chỉ nhận</th><th>Trạng thái</th></tr></thead>
            <tbody>
              {sendHists.map(h => (
                <tr key={h.id}>
                  <td>{fmtDateTime(h.dTimeSend)}</td>
                  <td>{h.partyName || h.userName || h.partyCode}</td>
                  <td>{h.channelType}</td>
                  <td>{h.bulletinType}</td>
                  <td>{h.infoReceive || '—'}</td>
                  <td><StatusBadge value={h.flagActive} /></td>
                </tr>
              ))}
              {sendHists.length === 0 && <tr><td colSpan={6} className="center muted">Chưa có lịch sử gửi thông báo.</td></tr>}
            </tbody>
          </table>
        </div>
      )}

      {tab === 'print' && (
        <div>
          <div className="row no-print" style={{ justifyContent: 'flex-end', gap: 8, marginBottom: 12 }}>
            <button
              type="button"
              className="btn success sm"
              onClick={() => openPdfPreview({
                url: contractPdfUrl(c.id, true),
                title: `Hợp đồng ${c.contractNo || c.code} — ${c.title}`,
                fileName: `HopDong-${c.code || c.id}.pdf`,
              })}
            >
              <Icon name="printer" size={14} />
              <span>Mở Bản xem trước PDF A4 đầy đủ</span>
            </button>
            <button type="button" className="btn ghost sm" onClick={() => window.print()}>
              <Icon name="printer" size={14} />
              <span>In nhanh trình duyệt</span>
            </button>
          </div>
          <div className="legal-print-sheet">
            <div className="legal-print-header">
              <div style={{ fontSize: 12, fontWeight: 700, textTransform: 'uppercase', letterSpacing: '0.06em', color: '#475569' }}>
                CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM · Độc lập - Tự do - Hạnh phúc
              </div>
              <h2 style={{ margin: '10px 0 4px', fontSize: 19, color: 'var(--brand)' }}>{c.title}</h2>
              <div className="mono" style={{ fontSize: 12.5, color: '#475569' }}>
                Số HĐ: {c.contractNo || c.code} · Ngày lập: {fmtDate(c.contractDate || c.createdAt)} · Giá trị: {fmtMoney(c.value, c.currencyCode)}
              </div>
            </div>
            <div style={{ whiteSpace: 'pre-wrap', marginBottom: 20 }}>{c.body || 'Nội dung hợp đồng theo mẫu chuẩn đã phê duyệt.'}</div>

            {(c.elements || []).length > 0 && (
              <div style={{ marginTop: 18, marginBottom: 18 }}>
                <div style={{ fontWeight: 700, fontSize: 13, marginBottom: 8, color: '#334155' }}>
                  Sơ đồ Tọa độ Ô ký PDF trên khổ A4 ({c.elements.length} vị trí)
                </div>
                <div style={{ display: 'flex', gap: 14, flexWrap: 'wrap', marginBottom: 12 }}>
                  {Array.from(new Set(c.elements.map(e => e.pageIdx || 1))).sort((a, b) => a - b).map(pageNo => {
                    const pageEls = c.elements.filter(e => (e.pageIdx || 1) === pageNo)
                    return (
                      <div key={pageNo} style={{ border: '1px solid var(--border-strong)', borderRadius: 8, padding: 8, background: '#f8fafc' }}>
                        <div className="muted" style={{ fontSize: 11, fontWeight: 700, marginBottom: 6 }}>Trang A4 #{pageNo} (595 × 842 pt)</div>
                        <div style={{ position: 'relative', width: 298, height: 421, background: '#ffffff', border: '1px solid #cbd5e1', borderRadius: 4, overflow: 'hidden' }}>
                          <div style={{ padding: 12, fontSize: 8.5, color: '#94a3b8', lineHeight: 1.5, pointerEvents: 'none' }}>
                            <div style={{ fontWeight: 700, color: '#64748b', marginBottom: 4 }}>{c.title}</div>
                            <div>Số HĐ: {c.contractNo || c.code}</div>
                            <div style={{ marginTop: 6, borderTop: '1px dashed #e2e8f0', paddingTop: 6 }}>
                              {(c.body || 'Nội dung văn bản hợp đồng điện tử...').slice(0, 180)}
                            </div>
                          </div>
                          {pageEls.map((el, idx) => {
                            const pw = el.pageWidth || 595
                            const ph = el.pageHeight || 842
                            const leftPct = Math.min(82, Math.max(2, ((el.elementX ?? 60) / pw) * 100))
                            const topPct = Math.min(84, Math.max(8, ((el.elementY ?? (580 + idx * 40)) / ph) * 100))
                            const wPct = Math.min(46, Math.max(24, ((el.elementWidth || 160) / pw) * 100))
                            const hPct = Math.min(18, Math.max(11, ((el.elementHeight || 60) / ph) * 100))
                            const signed = el.elementSignStatus === 'CONFIRMED'
                            return (
                              <div
                                key={el.id || idx}
                                title={`${el.elementName || el.elementCode} · X=${el.elementX ?? 0}, Y=${el.elementY ?? 0}`}
                                style={{
                                  position: 'absolute',
                                  left: `${leftPct}%`,
                                  top: `${topPct}%`,
                                  width: `${wPct}%`,
                                  height: `${hPct}%`,
                                  border: `1.5px ${signed ? 'solid #059669' : 'dashed #4338ca'}`,
                                  background: signed ? 'rgba(16, 185, 129, 0.14)' : 'rgba(67, 56, 202, 0.08)',
                                  borderRadius: 4,
                                  padding: '2px 4px',
                                  fontSize: 8.5,
                                  overflow: 'hidden',
                                  display: 'flex',
                                  flexDirection: 'column',
                                  justifyContent: 'center',
                                }}
                              >
                                <div style={{ fontWeight: 700, color: signed ? '#065f46' : '#312e81', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                                  {el.elementName || el.elementCode || 'Ô ký'}
                                </div>
                                <div style={{ fontSize: 7.5, color: '#475569' }}>
                                  {el.partyCode || 'Bên ký'} · ({Math.round(el.elementX ?? 0)}, {Math.round(el.elementY ?? 0)})
                                </div>
                              </div>
                            )
                          })}
                        </div>
                      </div>
                    )
                  })}
                </div>
                <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))', gap: 10 }}>
                  {c.elements.map(el => (
                    <div key={el.id} style={{ border: '1px dashed var(--border-strong)', borderRadius: 8, padding: '10px 12px', background: '#f8fafc' }}>
                      <div style={{ fontWeight: 700, fontSize: 12.5 }}>{el.elementName || el.elementCode || 'Vị trí ký'}</div>
                      <div className="muted" style={{ fontSize: 11.5 }}>
                        {el.elementType === 'ELECTRONIC' ? 'Ký điện tử (OTP)' : el.elementType === 'DIGITAL' ? 'Chữ ký số' : el.elementType} · Trang {el.pageIdx} · {el.partyCode || 'Tất cả bên'}
                      </div>
                      <div style={{ marginTop: 6 }}>
                        <StatusBadge value={el.elementSignStatus === 'CONFIRMED' ? 'SIGNED' : 'PENDING'} />
                        {el.timeOfSigning && <span className="muted" style={{ fontSize: 11, marginLeft: 6 }}>{fmtDateTime(el.timeOfSigning)}</span>}
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            )}

            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(260px, 1fr))', gap: 16, marginTop: 24 }}>
              {sortedParties.map(p => {
                const pSig = (c.signatures || []).find(s => Number(s.partyId) === Number(p.id))
                return (
                  <div key={p.id} style={{ border: '1px solid var(--border)', borderRadius: 8, padding: 14 }}>
                    <div style={{ fontWeight: 700, fontSize: 13, textAlign: 'center' }}>{p.role?.toUpperCase()} — {p.name}</div>
                    <div className="muted" style={{ fontSize: 11.5, textAlign: 'center', marginBottom: 10 }}>MST: {p.taxCode || '—'} · Đại diện: {p.representName || p.name}</div>
                    {p.hasSigned || pSig ? (
                      <ElectronicSignatureStampPreview
                        signerName={pSig?.signerName || p.representName || p.name}
                        position={p.representPosition || 'Đại diện hợp pháp'}
                        companyName={p.customerName || p.name}
                        modeLabel={`${pSig?.method || 'Chữ ký số'} · ${pSig?.signMode || pSig?.signType || 'X.509 RSA-SHA256'}`}
                        imageUrl={pSig?.signatureImageBase64}
                        signedAt={pSig?.signedAt || p.signedAt}
                        serial={pSig?.serialNumberCA || pSig?.certSubject}
                        hash={pSig?.sha256Hash}
                      />
                    ) : (
                      <div style={{ marginTop: 12, padding: '14px 10px', borderRadius: 6, border: '1px dashed #cbd5e1', background: '#f8fafc', color: '#64748b', fontWeight: 700, fontSize: 12, textAlign: 'center' }}>
                        CHỜ KÝ XÁC NHẬN ĐIỆN TỬ
                      </div>
                    )}
                  </div>
                )
              })}
            </div>

            {isCompleted && (
              <div className="cert-card" style={{ marginTop: 22, marginBottom: 0 }}>
                <div className="cert-header">
                  <div className="cert-seal">
                    <svg width="32" height="32" viewBox="0 0 48 48" fill="none" aria-hidden="true">
                      <rect width="48" height="48" rx="12" fill="#059669" />
                      <path d="M18.5 24.5L22.2 28.2L30 20.4" stroke="#ffffff" strokeWidth="3" strokeLinecap="round" strokeLinejoin="round" />
                    </svg>
                    <div>
                      <div style={{ fontWeight: 800, color: '#065f46', fontSize: 13.5 }}>CHỨNG THƯ XÁC NHẬN HOÀN TẤT KÝ SỐ</div>
                      <div className="muted">Mã chứng nhận: <span className="mono">CERT-{c.code}</span> · Thời điểm hoàn tất: {fmtDateTime(c.completedAt)}</div>
                    </div>
                  </div>
                  <StatusBadge value="COMPLETED" />
                </div>
                {(c.signatures || []).length > 0 && (
                  <div style={{ fontSize: 12, color: '#334155' }}>
                    {(c.signatures || []).map((s, idx) => (
                      <div key={idx} style={{ padding: '4px 0', borderTop: idx > 0 ? '1px solid #d1fae5' : 'none' }}>
                        <b>{s.signerName}</b> · {s.method} ({s.signType || 'USBTOKEN'}) · Serial: <span className="mono">{s.serialNumberCA || s.certSubject || 'Đã xác thực'}</span> · {fmtDateTime(s.signedAt)}
                      </div>
                    ))}
                  </div>
                )}
              </div>
            )}
          </div>
        </div>
      )}
      {esignModal && (
        <ESignModal
          contractId={c.id}
          initialContract={c}
          initialPartyId={esignModal.partyId}
          onClose={() => setEsignModal(null)}
          onSigned={async () => {
            await load()
            onChanged()
          }}
        />
      )}

      {emailModal && (
        <EmailSendAndBrevoModal
          contract={c}
          initialTab="send"
          onClose={() => setEmailModal(false)}
          onSent={async () => {
            await load()
          }}
        />
      )}
    </Modal>
  )
}
