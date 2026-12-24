/**
 * ESignModal.jsx — Cửa sổ Ký Điện Tử (E-Sign) tương tác 3 chế độ:
 * 1) Vẽ chữ ký tay trực tiếp trên HTML5 Canvas (màu xanh mực / đen, Xóa vẽ lại)
 * 2) Gõ tên tạo chữ ký viết tay (3 kiểu nét bút, xuất ra PNG dataURL)
 * 3) Ký số CKS (Chứng thư X.509 RSA-SHA256 — USB Token / Server HSM / Remote CA)
 * Lưu đồng thời ảnh chữ ký PNG + chữ ký mật mã RSA-SHA256 + dấu thời gian UTC+7 vào hợp đồng & PDF.
 */
import React, { useEffect, useRef, useState } from 'react'
import { api, contractPdfUrl, fmtDateTime } from '../api'
import { Icon } from './EnterprisePrimitives'
import { openPdfPreview } from './PdfPreviewModal'
import { Flash, Modal } from './UiKit'

const HANDWRITING_STYLES = [
  { id: 'classic', label: 'Nét nghiêng thanh lịch', font: 'italic 44px "Brush Script MT", "Segoe Script", "Comic Sans MS", Georgia, serif', color: '#1d4ed8' },
  { id: 'executive', label: 'Chữ ký lãnh đạo', font: 'italic 700 38px Georgia, "Times New Roman", serif', color: '#0f172a' },
  { id: 'modern', label: 'Nét bút hiện đại', font: 'italic 600 40px "Lucida Handwriting", "Segoe Print", cursive, serif', color: '#0f766e' },
]

export function renderTypedSignaturePng(text, styleObj) {
  const canvas = document.createElement('canvas')
  canvas.width = 520
  canvas.height = 150
  const ctx = canvas.getContext('2d')
  ctx.fillStyle = '#ffffff'
  ctx.fillRect(0, 0, canvas.width, canvas.height)

  const st = styleObj || HANDWRITING_STYLES[0]
  ctx.font = st.font
  ctx.fillStyle = st.color
  ctx.textAlign = 'center'
  ctx.textBaseline = 'middle'
  const clean = (text || 'Đại diện ký').trim()
  ctx.fillText(clean, canvas.width / 2, canvas.height / 2 - 4, canvas.width - 36)

  // Nét gạch chân chữ ký tự nhiên
  ctx.strokeStyle = st.color
  ctx.globalAlpha = 0.45
  ctx.lineWidth = 1.8
  ctx.beginPath()
  ctx.moveTo(95, 114)
  ctx.quadraticCurveTo(260, 102, 425, 112)
  ctx.stroke()

  return canvas.toDataURL('image/png')
}

export function ElectronicSignatureStampPreview({ signerName, position, companyName, modeLabel, imageUrl, signedAt, serial, hash }) {
  return (
    <div
      style={{
        border: '1.5px solid #059669',
        borderRadius: 8,
        background: '#ecfdf5',
        overflow: 'hidden',
        maxWidth: 380,
      }}
    >
      <div style={{ background: '#059669', color: '#fff', fontWeight: 700, fontSize: 11, padding: '5px 10px', letterSpacing: '0.04em' }}>
        {signedAt ? '✓ SIGNATURE VALID · CHỮ KÝ ĐIỆN TỬ HỢP LỆ' : 'XEM TRƯỚC CHỮ KÝ (CHƯA KÝ)'}
      </div>
      <div style={{ padding: '8px 10px' }}>
        {imageUrl && (
          <div style={{ background: '#fff', border: '1px solid #cbd5e1', borderRadius: 5, padding: 4, marginBottom: 6, textAlign: 'center' }}>
            <img src={imageUrl} alt="Chữ ký điện tử" style={{ maxHeight: 58, maxWidth: '100%', objectFit: 'contain', display: 'inline-block' }} />
          </div>
        )}
        <div style={{ fontWeight: 700, color: '#065f46', fontSize: 12.5 }}>Ký bởi: {signerName || '—'}</div>
        {position && <div style={{ fontSize: 11.5, color: '#334155' }}>Chức vụ: {position}{companyName ? ` · ${companyName}` : ''}</div>}
        <div style={{ fontSize: 11.5, color: '#334155' }}>Thời gian ký: {signedAt ? fmtDateTime(signedAt) : fmtDateTime(new Date().toISOString())} (UTC+7)</div>
        <div style={{ fontSize: 11, color: '#475569' }}>Chứng thư: {modeLabel || 'X.509 RSA-SHA256'}</div>
        {serial && <div className="mono" style={{ fontSize: 10.5, color: '#475569' }}>Serial CA: {serial}</div>}
        {hash && <div className="mono" style={{ fontSize: 10.5, color: '#065f46' }}>SHA-256: {String(hash).slice(0, 26)}…</div>}
      </div>
    </div>
  )
}

export default function ESignModal({ contractId, initialContract = null, initialPartyId = null, onClose, onSigned }) {
  const [contract, setContract] = useState(initialContract)
  const [loading, setLoading] = useState(!initialContract)
  const [partyId, setPartyId] = useState(initialPartyId ? String(initialPartyId) : '')
  const [mode, setMode] = useState('DRAW') // DRAW | TYPE | CKS
  const [penColor, setPenColor] = useState('#1d4ed8')
  const [hasStroke, setHasStroke] = useState(false)
  const [drawnPreview, setDrawnPreview] = useState('')
  const [typedName, setTypedName] = useState('')
  const [typedStyleId, setTypedStyleId] = useState('classic')
  const [typedPreview, setTypedPreview] = useState('')
  const [cksSignType, setCksSignType] = useState('USBTOKEN')
  const [serialNumberCA, setSerialNumberCA] = useState('')
  const [otpCode, setOtpCode] = useState('')
  const [reason, setReason] = useState('Tôi đã đọc, hiểu rõ và đồng ý toàn bộ nội dung hợp đồng điện tử.')
  const [busy, setBusy] = useState(false)
  const [msg, setMsg] = useState(null)
  const [justSigned, setJustSigned] = useState(false)

  const canvasRef = useRef(null)
  const drawingRef = useRef(false)
  const lastPtRef = useRef(null)

  useEffect(() => {
    let mounted = true
    async function load() {
      if (initialContract && initialContract.parties) {
        setContract(initialContract)
        setLoading(false)
        return
      }
      setLoading(true)
      try {
        const d = await api.contract(contractId)
        if (mounted) setContract(d)
      } catch (e) {
        if (mounted) setMsg({ ok: false, text: e.message })
      } finally {
        if (mounted) setLoading(false)
      }
    }
    load()
    return () => { mounted = false }
  }, [contractId, initialContract])

  const parties = contract?.parties || []
  const unsignedParties = parties.filter(p => !p.hasSigned)

  useEffect(() => {
    if (!parties.length) return
    const target = (initialPartyId && parties.find(p => Number(p.id) === Number(initialPartyId)))
      || unsignedParties[0]
      || parties[0]
    if (target && !partyId) {
      setPartyId(String(target.id))
      setTypedName(target.representName || target.userNameSign || target.name || '')
    }
  }, [parties, initialPartyId])

  const selectedParty = parties.find(p => String(p.id) === String(partyId)) || unsignedParties[0] || parties[0]

  useEffect(() => {
    if (selectedParty) {
      const nm = selectedParty.representName || selectedParty.userNameSign || selectedParty.name || ''
      setTypedName(prev => prev || nm)
    }
  }, [selectedParty?.id])

  useEffect(() => {
    if (mode !== 'TYPE') return
    const st = HANDWRITING_STYLES.find(s => s.id === typedStyleId) || HANDWRITING_STYLES[0]
    setTypedPreview(renderTypedSignaturePng(typedName || selectedParty?.name || 'Đại diện ký', st))
  }, [mode, typedName, typedStyleId, selectedParty?.name])

  // Khởi tạo nền trắng cho canvas vẽ tay
  const resetCanvas = () => {
    const cv = canvasRef.current
    if (!cv) return
    const ctx = cv.getContext('2d')
    ctx.fillStyle = '#ffffff'
    ctx.fillRect(0, 0, cv.width, cv.height)
    setHasStroke(false)
    setDrawnPreview('')
  }

  useEffect(() => {
    if (mode === 'DRAW' && canvasRef.current) {
      resetCanvas()
    }
  }, [mode, loading])

  const getCanvasPoint = (e) => {
    const cv = canvasRef.current
    const rect = cv.getBoundingClientRect()
    const clientX = e.touches ? e.touches[0].clientX : e.clientX
    const clientY = e.touches ? e.touches[0].clientY : e.clientY
    return {
      x: ((clientX - rect.left) / rect.width) * cv.width,
      y: ((clientY - rect.top) / rect.height) * cv.height,
    }
  }

  const onPointerDown = (e) => {
    if (!canvasRef.current) return
    e.preventDefault()
    drawingRef.current = true
    const pt = getCanvasPoint(e)
    lastPtRef.current = pt
    const ctx = canvasRef.current.getContext('2d')
    ctx.fillStyle = penColor
    ctx.beginPath()
    ctx.arc(pt.x, pt.y, 1.4, 0, Math.PI * 2)
    ctx.fill()
    setHasStroke(true)
  }

  const onPointerMove = (e) => {
    if (!drawingRef.current || !canvasRef.current) return
    e.preventDefault()
    const pt = getCanvasPoint(e)
    const prev = lastPtRef.current || pt
    const ctx = canvasRef.current.getContext('2d')
    ctx.strokeStyle = penColor
    ctx.lineWidth = 2.8
    ctx.lineCap = 'round'
    ctx.lineJoin = 'round'
    ctx.beginPath()
    ctx.moveTo(prev.x, prev.y)
    ctx.lineTo(pt.x, pt.y)
    ctx.stroke()
    lastPtRef.current = pt
    setHasStroke(true)
  }

  const onPointerUp = () => {
    if (!drawingRef.current) return
    drawingRef.current = false
    lastPtRef.current = null
    if (canvasRef.current) {
      setDrawnPreview(canvasRef.current.toDataURL('image/png'))
    }
  }

  const activeImagePreview = mode === 'DRAW' ? drawnPreview : mode === 'TYPE' ? typedPreview : ''
  const activeSignerDisplay = (mode === 'TYPE' && typedName.trim())
    ? typedName.trim()
    : (selectedParty?.representName || selectedParty?.userNameSign || selectedParty?.name || 'Người ký')

  const handleConfirmSign = async () => {
    if (!contract || !selectedParty) return
    if (selectedParty.hasSigned) {
      setMsg({ ok: false, text: `Bên '${selectedParty.name}' đã ký hợp đồng này trước đó.` })
      return
    }

    let sigImage = null
    if (mode === 'DRAW') {
      if (!hasStroke || !canvasRef.current) {
        setMsg({ ok: false, text: 'Vui lòng vẽ chữ ký tay lên khung trước khi xác nhận.' })
        return
      }
      sigImage = canvasRef.current.toDataURL('image/png')
    } else if (mode === 'TYPE') {
      if (!typedName.trim()) {
        setMsg({ ok: false, text: 'Vui lòng nhập họ tên để tạo chữ ký.' })
        return
      }
      const st = HANDWRITING_STYLES.find(s => s.id === typedStyleId) || HANDWRITING_STYLES[0]
      sigImage = renderTypedSignaturePng(typedName.trim(), st)
    }

    setBusy(true)
    setMsg(null)
    try {
      const payload = {
        actionMode: 'approve_send',
        partyId: Number(selectedParty.id),
        method: 0, // Luôn niêm phong mật mã X.509 RSA-SHA256
        signType: mode === 'CKS' ? cksSignType : (mode === 'DRAW' ? 'ELECTRONIC_DRAW' : 'ELECTRONIC_TYPE'),
        elementType: mode === 'CKS' ? 'DIGITAL' : 'ELECTRONIC',
        signMode: mode,
        signerDisplayName: activeSignerDisplay,
        signatureImageBase64: sigImage,
        signingReason: reason.trim() || 'Đồng ý ký kết hợp đồng điện tử',
        serialNumberCA: serialNumberCA.trim() || undefined,
        otpCode: otpCode.trim() || undefined,
        signFrom: 'WEB_ESIGN_MODAL',
      }
      const res = await api.esign(contract.id, payload)
      if (res.contract) setContract(res.contract)
      setJustSigned(true)
      setMsg({ ok: true, text: res.msg || 'Ký điện tử thành công! Chữ ký & dấu X.509 RSA-SHA256 đã được nhúng vào PDF.' })
      onSigned?.(res.contract)
    } catch (err) {
      setMsg({ ok: false, text: err.message })
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal
      title={`Ký Điện Tử (E-Sign) — ${contract?.contractNo || contract?.code || `#${contractId}`}`}
      size="xl"
      top
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          {contract && (
            <button
              type="button"
              className="btn ghost"
              onClick={() => openPdfPreview({
                url: contractPdfUrl(contract.id, true),
                title: `Hợp đồng ${contract.contractNo || contract.code} — ${contract.title}`,
                fileName: `HopDong-${contract.code || contract.id}.pdf`,
              })}
            >
              <Icon name="printer" size={14} />
              <span>{justSigned ? 'Xem & In PDF đã đóng dấu ký' : 'Xem trước PDF hợp đồng'}</span>
            </button>
          )}
          {!justSigned && (
            <button
              type="button"
              className="btn success"
              disabled={busy || loading || !selectedParty || selectedParty.hasSigned}
              onClick={handleConfirmSign}
            >
              <Icon name="signature" size={14} />
              <span>{busy ? 'Đang niêm phong chữ ký...' : 'Xác nhận Ký điện tử'}</span>
            </button>
          )}
        </>
      }
    >
      <Flash msg={msg} onClose={() => setMsg(null)} />

      {loading ? (
        <p className="muted">Đang tải thông tin hợp đồng và các bên ký...</p>
      ) : !contract ? (
        <p className="muted">Không tìm thấy hợp đồng.</p>
      ) : (
        <>
          <div className="dl" style={{ marginBottom: 12 }}>
            <div className="dl-item"><span className="k">Hợp đồng</span><span className="v">{contract.title}</span></div>
            <div className="dl-item"><span className="k">Số HĐ / Mã</span><span className="v mono">{contract.contractNo || contract.code}</span></div>
            <div className="dl-item">
              <span className="k">Bên thực hiện ký</span>
              <span className="v">
                <select
                  value={partyId}
                  onChange={e => {
                    const pid = e.target.value
                    setPartyId(pid)
                    const p = parties.find(x => String(x.id) === pid)
                    if (p) setTypedName(p.representName || p.userNameSign || p.name || '')
                    setJustSigned(false)
                  }}
                  style={{ minWidth: 240 }}
                >
                  {parties.map(p => (
                    <option key={p.id} value={p.id}>
                      {p.role}: {p.name} {p.hasSigned ? '(Đã ký)' : '(Chờ ký)'}
                    </option>
                  ))}
                </select>
              </span>
            </div>
          </div>

          <div className="tabs" style={{ marginBottom: 14 }}>
            <button type="button" className={`tab-btn ${mode === 'DRAW' ? 'active' : ''}`} onClick={() => setMode('DRAW')}>
              1. Vẽ chữ ký tay (Canvas)
            </button>
            <button type="button" className={`tab-btn ${mode === 'TYPE' ? 'active' : ''}`} onClick={() => setMode('TYPE')}>
              2. Gõ tên tạo chữ ký
            </button>
            <button type="button" className={`tab-btn ${mode === 'CKS' ? 'active' : ''}`} onClick={() => setMode('CKS')}>
              3. Ký số CKS (RSA-SHA256 X.509)
            </button>
          </div>

          <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1.45fr) minmax(260px, 1fr)', gap: 16, alignItems: 'start' }}>
            <div>
              {mode === 'DRAW' && (
                <div className="card" style={{ background: '#f8fafc', marginBottom: 12 }}>
                  <div className="row" style={{ justifyContent: 'space-between', marginBottom: 8 }}>
                    <div style={{ fontWeight: 700, fontSize: 13 }}>Vẽ chữ ký tay trực tiếp bằng chuột hoặc cảm ứng</div>
                    <div className="row" style={{ gap: 6 }}>
                      <button
                        type="button"
                        className={`btn xs ${penColor === '#1d4ed8' ? '' : 'gray'}`}
                        onClick={() => setPenColor('#1d4ed8')}
                      >
                        Mực xanh
                      </button>
                      <button
                        type="button"
                        className={`btn xs ${penColor === '#0f172a' ? '' : 'gray'}`}
                        onClick={() => setPenColor('#0f172a')}
                      >
                        Mực đen
                      </button>
                      <button type="button" className="btn ghost xs" onClick={resetCanvas}>
                        Xóa vẽ lại
                      </button>
                    </div>
                  </div>
                  <div style={{ border: '1.5px dashed #64748b', borderRadius: 8, background: '#fff', overflow: 'hidden', touchAction: 'none' }}>
                    <canvas
                      ref={canvasRef}
                      width={520}
                      height={170}
                      style={{ width: '100%', height: 170, display: 'block', cursor: 'crosshair' }}
                      onMouseDown={onPointerDown}
                      onMouseMove={onPointerMove}
                      onMouseUp={onPointerUp}
                      onMouseLeave={onPointerUp}
                      onTouchStart={onPointerDown}
                      onTouchMove={onPointerMove}
                      onTouchEnd={onPointerUp}
                    />
                  </div>
                  <div className="muted" style={{ fontSize: 11.5, marginTop: 6 }}>
                    Ảnh chữ ký PNG sẽ được nhúng trực tiếp vào khung Chữ ký điện tử hợp lệ trên tệp PDF kèm chứng thư X.509 RSA-SHA256.
                  </div>
                </div>
              )}

              {mode === 'TYPE' && (
                <div className="card" style={{ background: '#f8fafc', marginBottom: 12 }}>
                  <div style={{ marginBottom: 10 }}>
                    <label>Họ và tên người đại diện ký *</label>
                    <input
                      value={typedName}
                      onChange={e => setTypedName(e.target.value)}
                      placeholder="VD: Nguyễn Hoàng Minh"
                    />
                  </div>
                  <div style={{ marginBottom: 10 }}>
                    <label>Chọn kiểu nét chữ ký viết tay</label>
                    <div className="row" style={{ gap: 6, flexWrap: 'wrap' }}>
                      {HANDWRITING_STYLES.map(st => (
                        <button
                          key={st.id}
                          type="button"
                          className={`btn xs ${typedStyleId === st.id ? '' : 'gray'}`}
                          onClick={() => setTypedStyleId(st.id)}
                        >
                          {st.label}
                        </button>
                      ))}
                    </div>
                  </div>
                  {typedPreview && (
                    <div style={{ border: '1px solid #cbd5e1', borderRadius: 8, background: '#fff', padding: 8, textAlign: 'center' }}>
                      <img src={typedPreview} alt="Xem trước chữ ký gõ tên" style={{ maxHeight: 110, maxWidth: '100%' }} />
                    </div>
                  )}
                </div>
              )}

              {mode === 'CKS' && (
                <div className="card" style={{ background: '#f0fdf4', borderColor: '#86efac', marginBottom: 12 }}>
                  <div style={{ fontWeight: 700, color: '#065f46', marginBottom: 8 }}>
                    Ký số Chuyên dùng X.509 RSA-2048 / SHA-256 (XML-DSig)
                  </div>
                  <div className="form-grid">
                    <div>
                      <label>Thiết bị / Giải pháp ký số</label>
                      <select value={cksSignType} onChange={e => setCksSignType(e.target.value)}>
                        <option value="USBTOKEN">USB Token (PKCS#11 CA)</option>
                        <option value="SERVER">Server HSM (Chứng thư X.509 Máy chủ)</option>
                        <option value="REMOTE">Remote Signing (VNPT SmartCA / Viettel MySign)</option>
                      </select>
                    </div>
                    <div>
                      <label>Số Serial CA (để trống dùng chứng thư máy chủ)</label>
                      <input value={serialNumberCA} onChange={e => setSerialNumberCA(e.target.value)} placeholder="Tự nạp chứng thư X.509 RSA-SHA256..." />
                    </div>
                  </div>
                  <div className="muted" style={{ fontSize: 12 }}>
                    Hệ thống sử dụng khóa bí mật RSA-2048 bền vững của <code>SignatureService</code> để ký số chuẩn XML-DSig RSA-SHA256 và gắn dấu xác thực trực tiếp lên tệp PDF.
                  </div>
                </div>
              )}

              <div className="form-grid">
                <div style={{ gridColumn: contract.flagCheckOTP ? 'span 1' : 'span 2' }}>
                  <label>Lý do ký xác nhận</label>
                  <input value={reason} onChange={e => setReason(e.target.value)} />
                </div>
                {contract.flagCheckOTP && (
                  <div>
                    <label>Mã OTP xác thực *</label>
                    <input value={otpCode} onChange={e => setOtpCode(e.target.value)} placeholder="Nhập mã OTP..." />
                  </div>
                )}
              </div>
            </div>

            <div>
              <div style={{ fontWeight: 700, fontSize: 12.5, marginBottom: 8, color: '#334155' }}>
                Xem trước Dấu Chữ Ký Điện Tử trên PDF
              </div>
              <ElectronicSignatureStampPreview
                signerName={activeSignerDisplay}
                position={selectedParty?.representPosition || selectedParty?.signPosition || 'Đại diện hợp pháp'}
                companyName={selectedParty?.customerName || selectedParty?.name}
                modeLabel={mode === 'CKS' ? `${cksSignType} · X.509 RSA-SHA256` : mode === 'DRAW' ? 'Chữ ký tay + X.509 RSA-SHA256' : 'Chữ ký gõ tên + X.509 RSA-SHA256'}
                imageUrl={activeImagePreview}
                serial={serialNumberCA || 'X509-RSA2048-SERVER-CA'}
                hash="sha256-sealed-on-confirm"
              />
            </div>
          </div>
        </>
      )}
    </Modal>
  )
}
