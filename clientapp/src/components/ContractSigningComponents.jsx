import React, { useEffect, useMemo, useRef, useState } from 'react'
import { api, fmtDateTime } from '../api'
import { Modal, StatusBadge } from './UiKit'

const SAMPLE_BULK_CSV = `FullName,Email,TaxOrCccd,Position,SalaryVnd
Nguyễn Minh Tuấn,tuan.nm@vinacore.vn,001092001122,Giám đốc Kinh doanh,42000000
Lê Thị Hương,huong.lt@vinacore.vn,079194002233,Trưởng phòng Nhân sự,35000000
Phạm Quốc Bảo,bao.pq@vinacore.vn,048095003344,Chuyên viên Pháp chế,29000000`

/**
 * Điều phối thứ tự ký kết đa bên (Tuần tự SEQUENTIAL / Song song PARALLEL), sắp xếp SignOrder & gửi nhắc ký.
 */
export function SigningOrderStepper({ contractId, parties = [], signingMode = 'SEQUENTIAL', onSaved, onFlash }) {
  const [mode, setMode] = useState(signingMode === 'PARALLEL' ? 'PARALLEL' : 'SEQUENTIAL')
  const [ordered, setOrdered] = useState([])
  const [saving, setSaving] = useState(false)
  const [reminding, setReminding] = useState(false)

  useEffect(() => {
    setMode(signingMode === 'PARALLEL' ? 'PARALLEL' : 'SEQUENTIAL')
    const sorted = [...(parties || [])].sort((a, b) => (a.signOrder || 1) - (b.signOrder || 1) || a.id - b.id)
    setOrdered(sorted.map((p, idx) => ({ ...p, signOrder: p.signOrder || idx + 1 })))
  }, [parties, signingMode, contractId])

  const moveParty = (index, delta) => {
    const nextIdx = index + delta
    if (nextIdx < 0 || nextIdx >= ordered.length) return
    const copy = [...ordered]
    const tmp = copy[index]
    copy[index] = copy[nextIdx]
    copy[nextIdx] = tmp
    setOrdered(copy.map((p, idx) => ({ ...p, signOrder: idx + 1 })))
  }

  const saveRouting = async () => {
    if (!contractId) return
    setSaving(true)
    try {
      const res = await api.saveEnvelopeRoutingOrder(contractId, {
        signingMode: mode,
        parties: ordered.map((p, idx) => ({ partyId: p.id, signOrder: idx + 1 })),
        note: `Cập nhật thứ tự ký ${mode} (${ordered.length} bên)`,
      })
      onFlash?.(true, res?.msg || 'Đã lưu thứ tự ký kết.')
      await onSaved?.()
    } catch (e) {
      onFlash?.(false, e.message)
    } finally {
      setSaving(false)
    }
  }

  const remindPending = async () => {
    if (!contractId) return
    setReminding(true)
    try {
      const res = await api.remindPendingEnvelope(contractId, { channel: 'EMAIL' })
      onFlash?.(true, res?.msg || 'Đã gửi nhắc ký các bên chưa hoàn tất.')
      await onSaved?.()
    } catch (e) {
      onFlash?.(false, e.message)
    } finally {
      setReminding(false)
    }
  }

  const firstUnsignedId = ordered.find(p => !p.hasSigned)?.id
  const hasUnsigned = ordered.some(p => !p.hasSigned)

  return (
    <div className="card" style={{ background: '#f8fafc', marginBottom: 16 }}>
      <div className="row" style={{ justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 10, marginBottom: 12 }}>
        <div>
          <div style={{ fontWeight: 700, fontSize: 13.5 }}>Luồng Thứ tự Ký kết (Signing Order Stepper)</div>
          <div className="muted" style={{ fontSize: 12 }}>
            Chọn chế độ ký tuần tự hoặc song song, điều chỉnh thứ tự các bên và nhắc ký tức thì.
          </div>
        </div>
        <div className="row" style={{ gap: 8, flexWrap: 'wrap' }}>
          <select
            aria-label="Chế độ ký kết"
            value={mode}
            onChange={e => setMode(e.target.value)}
            style={{ width: 'auto', minWidth: 180 }}
          >
            <option value="SEQUENTIAL">Tuần tự (SEQUENTIAL)</option>
            <option value="PARALLEL">Song song (PARALLEL)</option>
          </select>
          <button type="button" className="btn sm" disabled={saving || ordered.length === 0} onClick={saveRouting}>
            {saving ? 'Đang lưu...' : 'Lưu thứ tự ký'}
          </button>
          {hasUnsigned && (
            <button type="button" className="btn ghost sm" disabled={reminding} onClick={remindPending}>
              {reminding ? 'Đang gửi...' : 'Nhắc bên chưa ký'}
            </button>
          )}
        </div>
      </div>

      <div style={{ display: 'flex', flexWrap: 'wrap', gap: 10 }}>
        {ordered.map((p, idx) => {
          const isTurn = !p.hasSigned && (mode === 'PARALLEL' || p.id === firstUnsignedId)
          return (
            <div
              key={p.id || idx}
              style={{
                flex: '1 1 220px',
                background: '#fff',
                border: `1px solid ${p.hasSigned ? '#86efac' : isTurn ? 'var(--brand)' : 'var(--border)'}`,
                borderRadius: 10,
                padding: '10px 12px',
              }}
            >
              <div className="row" style={{ justifyContent: 'space-between', marginBottom: 4 }}>
                <span className="pill">
                  {mode === 'SEQUENTIAL' ? `Bước #${idx + 1}` : 'Song song'}
                </span>
                <StatusBadge value={p.hasSigned ? 'SIGNED' : isTurn ? 'WAITING' : 'PENDING'} />
              </div>
              <div style={{ fontWeight: 700, fontSize: 13 }}>{p.name || p.customerName}</div>
              <div className="muted" style={{ fontSize: 11.5 }}>{p.email || 'Chưa có email'}</div>
              <div className="row" style={{ justifyContent: 'space-between', marginTop: 8 }}>
                <span className="muted" style={{ fontSize: 11 }}>
                  {p.hasSigned ? `Đã ký: ${fmtDateTime(p.signedAt)}` : (isTurn ? 'Đang đến lượt ký' : 'Chờ lượt trước')}
                </span>
                <div className="row" style={{ gap: 4 }}>
                  <button
                    type="button"
                    className="btn gray xs"
                    disabled={idx === 0}
                    onClick={() => moveParty(idx, -1)}
                    aria-label="Tăng thứ tự ưu tiên"
                  >
                    ↑
                  </button>
                  <button
                    type="button"
                    className="btn gray xs"
                    disabled={idx === ordered.length - 1}
                    onClick={() => moveParty(idx, 1)}
                    aria-label="Giảm thứ tự ưu tiên"
                  >
                    ↓
                  </button>
                </div>
              </div>
            </div>
          )
        })}
      </div>
    </div>
  )
}

/**
 * Trình đặt tọa độ ô chữ ký trực quan trên khung PDF A4 chuẩn hóa (tọa độ 0..1).
 */
export function PdfFieldPlacer({ contractId, parties = [], fields = [], onFieldsUpdated, onFlash }) {
  const [localFields, setLocalFields] = useState([])
  const [activeFieldType, setActiveFieldType] = useState('Signature')
  const [activePage, setActivePage] = useState(1)
  const [activePartyIdx, setActivePartyIdx] = useState(0)
  const [saving, setSaving] = useState(false)
  const canvasBoxRef = useRef(null)

  useEffect(() => {
    setLocalFields(Array.isArray(fields) ? fields : [])
  }, [fields])

  const pageFields = useMemo(
    () => localFields.filter(f => (Number(f.pageNo) || 1) === activePage),
    [localFields, activePage]
  )

  const handleCanvasClick = (e) => {
    if (!canvasBoxRef.current) return
    const rect = canvasBoxRef.current.getBoundingClientRect()
    const xRatio = Math.max(0.02, Math.min(0.70, Number(((e.clientX - rect.left) / rect.width).toFixed(4))))
    const yRatio = Math.max(0.02, Math.min(0.88, Number(((e.clientY - rect.top) / rect.height).toFixed(4))))
    const party = parties[activePartyIdx] || parties[0]
    const wRatio = activeFieldType === 'Stamp' ? 0.18 : activeFieldType === 'Date' ? 0.22 : activeFieldType === 'Initial' ? 0.14 : 0.30
    const hRatio = activeFieldType === 'Stamp' ? 0.11 : activeFieldType === 'Date' || activeFieldType === 'Text' ? 0.045 : 0.08

    const nextKey = `${activeFieldType.slice(0, 3).toUpperCase()}-P${activePage}-${localFields.length + 1}`
    const created = {
      fieldKey: nextKey,
      recipientId: party?.id || null,
      fieldType: activeFieldType,
      pageNo: activePage,
      xRatio,
      yRatio,
      widthRatio: wRatio,
      heightRatio: hRatio,
      required: true,
      signerRole: party?.partyCode || (party?.role === 0 ? 'PARTY_A' : 'PARTY_B'),
      signerName: party?.representName || party?.name || 'Người ký',
      label: activeFieldType === 'Stamp' ? 'Con dấu' : activeFieldType === 'Date' ? 'Ngày ký' : activeFieldType === 'Initial' ? 'Ký nháy' : 'Chữ ký số',
    }
    setLocalFields(prev => [...prev, created])
  }

  const removeField = (fieldKey) => {
    setLocalFields(prev => prev.filter(f => f.fieldKey !== fieldKey))
  }

  const saveAllFields = async () => {
    if (!contractId) return
    setSaving(true)
    try {
      const res = await api.saveEnvelopeFields(contractId, {
        fields: localFields,
        syncToMiniSign: true,
        note: `Lưu ${localFields.length} ô ký từ PdfFieldPlacer`,
      })
      const savedList = res?.documentSignatureFields || localFields
      onFieldsUpdated?.(savedList)
      onFlash?.(true, `Đã lưu ${savedList.length} tọa độ ô ký trên PDF A4!`)
    } catch (e) {
      onFlash?.(false, e.message)
    } finally {
      setSaving(false)
    }
  }

  return (
    <div className="card" style={{ background: '#f8fafc', marginBottom: 14 }}>
      <div className="row" style={{ justifyContent: 'space-between', flexWrap: 'wrap', gap: 8, marginBottom: 10 }}>
        <div>
          <div style={{ fontWeight: 700, fontSize: 13.5 }}>Đặt tọa độ Ký trên PDF A4 (PdfFieldPlacer · 0..1)</div>
          <div className="muted" style={{ fontSize: 12 }}>
            Chọn loại ô &amp; bên ký, sau đó nhấp trực tiếp lên khung giấy A4 bên dưới để đặt vị trí ký.
          </div>
        </div>
        <button type="button" className="btn success sm" disabled={saving} onClick={saveAllFields}>
          {saving ? 'Đang lưu...' : `Lưu tọa độ (${localFields.length} ô)`}
        </button>
      </div>

      <div className="row" style={{ gap: 8, flexWrap: 'wrap', marginBottom: 12 }}>
        <select aria-label="Loại ô ký" value={activeFieldType} onChange={e => setActiveFieldType(e.target.value)} style={{ width: 'auto' }}>
          <option value="Signature">Chữ ký số (Signature)</option>
          <option value="Initial">Chữ ký nháy (Initial)</option>
          <option value="Stamp">Con dấu pháp nhân (Stamp)</option>
          <option value="Date">Ngày ký (Date)</option>
          <option value="Text">Văn bản (Text)</option>
        </select>
        <select aria-label="Gán bên ký" value={activePartyIdx} onChange={e => setActivePartyIdx(Number(e.target.value))} style={{ width: 'auto' }}>
          {(parties.length ? parties : [{ name: 'Bên A' }]).map((p, idx) => (
            <option key={p.id || idx} value={idx}>{p.name || p.customerName || `Bên #${idx + 1}`}</option>
          ))}
        </select>
        <div className="row" style={{ gap: 4 }}>
          <span className="muted">Trang:</span>
          {[1, 2, 3].map(pg => (
            <button key={pg} type="button" className={`btn xs ${activePage === pg ? '' : 'gray'}`} onClick={() => setActivePage(pg)}>
              T{pg}
            </button>
          ))}
        </div>
      </div>

      <div
        ref={canvasBoxRef}
        onClick={handleCanvasClick}
        style={{
          position: 'relative',
          width: 'min(420px, 100%)',
          aspectRatio: '595 / 842',
          background: '#fff',
          border: '1px solid #cbd5e1',
          borderRadius: 8,
          margin: '0 auto',
          cursor: 'crosshair',
          overflow: 'hidden',
          boxShadow: 'var(--shadow-xs)',
        }}
      >
        <div style={{ padding: 14, color: '#94a3b8', fontSize: 11, pointerEvents: 'none' }}>
          <div style={{ fontWeight: 700, color: '#475569', marginBottom: 6 }}>TRANG {activePage} — KHUNG A4 (595 × 842 pt)</div>
          <div>Nhấp vào vị trí bất kỳ để thêm ô {activeFieldType}</div>
        </div>
        {pageFields.map(f => (
          <div
            key={f.fieldKey}
            onClick={e => e.stopPropagation()}
            style={{
              position: 'absolute',
              left: `${(f.xRatio || 0) * 100}%`,
              top: `${(f.yRatio || 0) * 100}%`,
              width: `${(f.widthRatio || 0.28) * 100}%`,
              height: `${(f.heightRatio || 0.08) * 100}%`,
              background: 'rgba(0, 112, 60, 0.12)',
              border: '1.5px solid var(--brand)',
              borderRadius: 5,
              padding: '2px 5px',
              fontSize: 10,
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'space-between',
              gap: 4,
              overflow: 'hidden',
            }}
          >
            <span style={{ fontWeight: 700, color: 'var(--brand)', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
              {f.fieldType} · {f.signerRole}
            </span>
            <button
              type="button"
              className="btn danger xs"
              style={{ padding: '0 4px', minWidth: 16, lineHeight: 1.2 }}
              onClick={() => removeField(f.fieldKey)}
              aria-label={`Xóa ô ${f.fieldKey}`}
            >
              ×
            </button>
          </div>
        ))}
      </div>
    </div>
  )
}

/**
 * Modal gửi hợp đồng hàng loạt từ Mẫu Hợp đồng bằng dữ liệu CSV (POST /api/v1/templates/{id}/bulk-send).
 */
export function BulkEnvelopeCsvModal({ open, template, onClose, onCompleted }) {
  const [title, setTitle] = useState('')
  const [csvText, setCsvText] = useState(SAMPLE_BULK_CSV)
  const [reminderHours, setReminderHours] = useState(24)
  const [expiresInDays, setExpiresInDays] = useState(7)
  const [dispatchNow, setDispatchNow] = useState(true)
  const [busy, setBusy] = useState(false)
  const [err, setErr] = useState('')

  useEffect(() => {
    if (open && template) {
      setTitle(`Gửi hàng loạt — ${template.tContracName || template.title || template.tContractCode || 'Mẫu HĐ'}`)
      setErr('')
    }
  }, [open, template])

  const validRowCount = useMemo(() => {
    return String(csvText || '')
      .split(/\r?\n/)
      .filter(l => l.trim() && !/fullname|họ tên/i.test(l) && l.includes('@')).length
  }, [csvText])

  if (!open || !template) return null

  const submit = async (e) => {
    e.preventDefault()
    setBusy(true)
    setErr('')
    try {
      const res = await api.bulkSendFromTemplate(template.id, {
        title: title.trim(),
        csvText,
        reminderIntervalHours: Number(reminderHours) || 24,
        expiresInDays: Number(expiresInDays) || 7,
        dispatchImmediately: Boolean(dispatchNow),
      })
      onCompleted?.(res)
      onClose?.()
    } catch (ex) {
      setErr(ex.message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal
      title={`Gửi hàng loạt theo mẫu: ${template.tContracName || template.tContractCode}`}
      size="wide"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="submit" form="mc-tpl-bulk-csv-form" className="btn" disabled={busy || validRowCount === 0}>
            {busy ? 'Đang tạo lô gửi...' : `Phát hành lô (${validRowCount} người nhận)`}
          </button>
        </>
      }
    >
      <form id="mc-tpl-bulk-csv-form" onSubmit={submit}>
        {err && <div className="flash err"><span>{err}</span></div>}
        <div className="form-grid" style={{ gap: 10 }}>
          <div style={{ gridColumn: '1 / -1' }}>
            <label>Tên đợt gửi hàng loạt *</label>
            <input required value={title} onChange={e => setTitle(e.target.value)} />
          </div>
          <div>
            <label>Nhắc ký tự động</label>
            <select value={reminderHours} onChange={e => setReminderHours(Number(e.target.value))}>
              <option value={24}>Mỗi 24 giờ</option>
              <option value={72}>Mỗi 72 giờ</option>
            </select>
          </div>
          <div>
            <label>Hạn ký (ngày)</label>
            <input type="number" min="1" max="90" value={expiresInDays} onChange={e => setExpiresInDays(Number(e.target.value))} />
          </div>
        </div>
        <div style={{ marginBottom: 10 }}>
          <label>Danh sách CSV người nhận (FullName,Email,TaxOrCccd,Position,SalaryVnd) *</label>
          <textarea rows={6} className="mono" value={csvText} onChange={e => setCsvText(e.target.value)} />
        </div>
        <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
          <input id="tpl-bulk-dispatch" type="checkbox" checked={dispatchNow} onChange={e => setDispatchNow(e.target.checked)} />
          <label htmlFor="tpl-bulk-dispatch" style={{ margin: 0 }}>Phát hành email ký số ngay sau khi nhập CSV</label>
        </div>
      </form>
    </Modal>
  )
}
