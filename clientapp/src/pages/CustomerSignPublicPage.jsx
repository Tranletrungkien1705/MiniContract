import React, { useEffect, useRef, useState } from 'react'
import { NavLink, useNavigate, useSearchParams } from 'react-router-dom'
import { api, fmtDateTime } from '../api'
import { renderTypedSignaturePng } from '../components/ESignModal'
import { Flash, StatusBadge } from '../components/UiKit'
import { createCustomerAttemptHold, isExactAcceptedReceipt, canSubmitCustomerReceipt, customerStatusCopy } from './customerReceiptGuard.mjs'
import './customer-contract-receipt.css'

/** Chỉ cho phép đường dẫn nội bộ an toàn (tránh Open Redirect với // hoặc http: hoặc javascript:). */
export function isSafeInternalRoute(url) {
  if (!url || typeof url !== 'string') return false
  const t = url.trim()
  return t.startsWith('/') && !t.startsWith('//') && !t.includes('\\')
}

export function CustomerSignPublicPage() {
  const [sp] = useSearchParams()
  const nav = useNavigate()
  const initialTok = sp.get('token') || ''
  const [token, setToken] = useState(initialTok)
  const [vm, setVm] = useState(null)
  const [signType, setSignType] = useState('REMOTE')
  const [signMode, setSignMode] = useState('DRAW') // DRAW | TYPE | CKS
  const [penColor, setPenColor] = useState('#1d4ed8')
  const [hasStroke, setHasStroke] = useState(false)
  const [drawnPreview, setDrawnPreview] = useState('')
  const [typedName, setTypedName] = useState('')
  const [typedPreview, setTypedPreview] = useState('')
  const [otpCode, setOtpCode] = useState('')
  const [reason, setReason] = useState('Đồng ý nội dung hợp đồng điện tử và ký xác nhận')
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const [loading, setLoading] = useState(false)
  const loadIntent = useRef(0)
  const urlOwner = useRef(initialTok)
  const stillCurrentUrl = () => (new URLSearchParams(window.location.search).get('token') || '') === initialTok
  const posting = useRef(false)
  const mounted = useRef(true)
  const attempt = useRef(null)
  if (!attempt.current) attempt.current = createCustomerAttemptHold(() => window.sessionStorage)
  const [uncertain, setUncertain] = useState(() => attempt.current.isHeld())
  const canvasRef = useRef(null)
  const drawingRef = useRef(false)
  const lastPtRef = useRef(null)

  const clearLookup = () => {
    loadIntent.current += 1
    setVm(null)
    setOtpCode('')
    setTypedName('')
    setTypedPreview('')
    setHasStroke(false)
    setDrawnPreview('')
    setSignMode('DRAW')
    setReason('Đồng ý nội dung hợp đồng điện tử và ký xác nhận')
  }
  const load = async (tok = token, explicit = false) => {
    if (posting.current) return
    const cleanTok = String(tok || '').trim()
    clearLookup()
    const intent = loadIntent.current
    setMsg(null)
    if (!cleanTok) {
      setLoading(false)
      if (explicit) setMsg({ ok: false, text: 'Vui lòng nhập mã trong liên kết mời ký.' })
      return
    }
    setLoading(true)
    try {
      const r = await api.customerSign(cleanTok)
      if (!mounted.current || intent !== loadIntent.current || !stillCurrentUrl()) return
      if (!r || typeof r.contractCode !== 'string' || !r.contractCode.trim()) {
        setMsg({ ok: false, text: 'Chưa nhận được hồ sơ hợp lệ. Kiểm tra mã mời ký.' })
        return
      }
      setVm({ ...r, signToken: cleanTok })
      if (typeof r.userNameSign === 'string') setTypedName(r.userNameSign)
    } catch (e) {
      if (mounted.current && intent === loadIntent.current && stillCurrentUrl()) setMsg({ ok: false, text: 'Không tải được hồ sơ. Kiểm tra mã mời ký hoặc liên hệ người gửi.' })
    } finally {
      if (mounted.current && intent === loadIntent.current && stillCurrentUrl()) setLoading(false)
    }
  }

  useEffect(() => {
    mounted.current = true
    urlOwner.current = initialTok
    setToken(initialTok)
    if (!posting.current) load(initialTok, false)
    else { clearLookup(); setLoading(false) }
    return () => {
      mounted.current = false
      loadIntent.current += 1
    }
  }, [initialTok])

  useEffect(() => {
    if (signMode === 'TYPE') {
      setTypedPreview(renderTypedSignaturePng(typedName || vm?.userNameSign || 'Đại diện đối tác'))
    }
  }, [signMode, typedName, vm?.userNameSign])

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
    if (signMode === 'DRAW' && canvasRef.current) resetCanvas()
  }, [signMode, vm?.contractCode])

  const getPt = (e) => {
    const cv = canvasRef.current
    const rect = cv.getBoundingClientRect()
    const cx = e.touches ? e.touches[0].clientX : e.clientX
    const cy = e.touches ? e.touches[0].clientY : e.clientY
    return { x: ((cx - rect.left) / rect.width) * cv.width, y: ((cy - rect.top) / rect.height) * cv.height }
  }

  const onDown = (e) => {
    if (!canvasRef.current) return
    e.preventDefault()
    drawingRef.current = true
    const pt = getPt(e)
    lastPtRef.current = pt
    setHasStroke(true)
  }
  const onMove = (e) => {
    if (!drawingRef.current || !canvasRef.current) return
    e.preventDefault()
    const pt = getPt(e)
    const prev = lastPtRef.current || pt
    const ctx = canvasRef.current.getContext('2d')
    ctx.strokeStyle = penColor
    ctx.lineWidth = 2.6
    ctx.lineCap = 'round'
    ctx.beginPath()
    ctx.moveTo(prev.x, prev.y)
    ctx.lineTo(pt.x, pt.y)
    ctx.stroke()
    lastPtRef.current = pt
    setHasStroke(true)
  }
  const onUp = () => {
    if (!drawingRef.current) return
    drawingRef.current = false
    lastPtRef.current = null
    if (canvasRef.current) setDrawnPreview(canvasRef.current.toDataURL('image/png'))
  }

  const submitSign = async (e) => {
    e.preventDefault()
    if (!vm || urlOwner.current !== initialTok || !stillCurrentUrl() || posting.current || uncertain || !canSubmitCustomerReceipt(vm.status)) return
    let sigImage = null
    if (signMode === 'DRAW') {
      if (!hasStroke || !canvasRef.current) {
        setMsg({ ok: false, text: 'Vui lòng vẽ chữ ký tay lên khung trước khi xác nhận.' })
        return
      }
      sigImage = canvasRef.current.toDataURL('image/png')
    } else if (signMode === 'TYPE') {
      sigImage = renderTypedSignaturePng(typedName.trim() || vm.userNameSign || 'Đại diện đối tác')
    }
    if (!attempt.current.begin()) {
      setUncertain(true)
      setMsg({ ok: false, text: 'Chưa thể gửi yêu cầu ký từ phiên này. Hãy tra cứu trạng thái hồ sơ hoặc liên hệ người gửi.' })
      return
    }
    const before = loadIntent.current
    posting.current = true
    setBusy(true)
    setUncertain(true)
    try {
      const r = await api.submitCustomerSign({
        userToken: vm.signToken,
        contractCode: vm.contractCode,
        otpCode,
        signType: signMode === 'CKS' ? signType : (signMode === 'DRAW' ? 'ELECTRONIC_DRAW' : 'ELECTRONIC_TYPE'),
        signMode,
        signerDisplayName: (signMode === 'TYPE' && typedName.trim()) ? typedName.trim() : vm.userNameSign,
        signatureImageBase64: sigImage,
        signingReason: reason,
      })
      // Only the exact response from this explicitly submitted record releases our tab-local hold.
      if (!mounted.current || before !== loadIntent.current || !stillCurrentUrl()) return
      if (!isExactAcceptedReceipt(r, vm) || !attempt.current.confirmExact()) {
        setMsg({ ok: false, text: 'Chưa xác minh được phản hồi ký. Không gửi lại yêu cầu; hãy tra cứu trạng thái hồ sơ.' })
        return
      }
      setUncertain(false)
      // No contract id, name, token or status is carried in the success URL.
      nav('/ESign/Success', { replace: true })
    } catch (err) {
      if (mounted.current && before === loadIntent.current && stillCurrentUrl()) setMsg({ ok: false, text: 'Chưa xác minh được kết quả ký. Không gửi lại yêu cầu; hãy tra cứu hồ sơ hoặc liên hệ người gửi.' })
    } finally {
      posting.current = false
      if (mounted.current) setBusy(false)
    }
  }

  const ownerVisible = urlOwner.current === initialTok && stillCurrentUrl()
  const statusCopy = ownerVisible && vm ? customerStatusCopy(vm.status) : null
  return (
    <main className="customer-sign-shell">
      <div className="customer-sign-inner">
        <header className="customer-sign-masthead">
          <span className="customer-sign-brand">MiniContract</span>
          <span className="customer-sign-stage-label">Cổng khách hàng</span>
        </header>
        <div className="customer-sign-sheet card">
          <div className="customer-sign-opening">
            <h1>Xem lại hợp đồng</h1>
            <p>Mở tài liệu từ lời mời, kiểm tra nội dung và thực hiện ký khi hồ sơ đến lượt của bạn.</p>
          </div>

          <Flash msg={msg} onClose={() => setMsg(null)} />

          <form className="customer-sign-invite filter-bar" onSubmit={e => { e.preventDefault(); load(token, true) }}>
            <div className="f-item">
              <label htmlFor="customer-invitation-code">Mã mời ký</label>
              <input id="customer-invitation-code" type="password" autoComplete="off" spellCheck={false} value={token}
                disabled={busy} onChange={e => { setToken(e.target.value); clearLookup(); setLoading(false); setMsg(null) }}
                placeholder="Dán mã từ lời mời" />
            </div>
            <button type="submit" className="btn" disabled={busy || loading}>{loading ? 'Đang mở hồ sơ…' : 'Mở hồ sơ'}</button>
          </form>
          <div className="customer-sign-lookup-state" aria-live="polite">
            {loading ? 'Đang kiểm tra mã mời ký…' : !vm || !ownerVisible ? 'Bạn có thể mở liên kết trong lời mời hoặc nhập mã ở trên.' : 'Hồ sơ đã được tải từ mã mời ký này.'}
          </div>
          {uncertain && (
            <div className="customer-sign-note" role="status">
              <strong>{busy ? 'Đang chờ phản hồi ký.' : 'Chưa xác minh được kết quả một yêu cầu ký trong phiên này.'}</strong>
              <p>Vẫn có thể tra cứu để đọc trạng thái hồ sơ. Không gửi lại yêu cầu ký từ phiên này.</p>
            </div>
          )}

          {ownerVisible && vm && (
            <>
              <div className="customer-sign-review-grid">
                <section className="customer-sign-document" aria-label="Thông tin hợp đồng">
                  <h2>Tài liệu của bạn</h2>
                  <div className="dl">
                <div className="dl-item"><span className="k">Mã Hợp đồng</span><span className="v mono">{vm.contractCode}</span></div>
                <div className="dl-item"><span className="k">Số Hợp đồng</span><span className="v mono">{vm.contractNo || '—'}</span></div>
                <div className="dl-item"><span className="k">Tiêu đề</span><span className="v">{vm.contractTitle}</span></div>
                <div className="dl-item"><span className="k">Người ký / Đối tác</span><span className="v">{vm.userNameSign} ({vm.partyCode})</span></div>
              </div>
                  {vm.status !== 'Canceled' && <a className="btn customer-sign-document-link" target="_blank" rel="noreferrer" href={`/api/v1/esign/customer-sign/pdf?token=${encodeURIComponent(vm.signToken)}`}>Mở tài liệu PDF</a>}
                  <p className="customer-sign-small">Đây là liên kết đọc tài liệu của hồ sơ đang mở; không phải chứng nhận ký.</p>
                </section>

                <section className="customer-sign-actions" aria-label="Trạng thái và ký hợp đồng">
                <div className="customer-sign-status" data-tone={statusCopy.tone} role="status"><h2>{statusCopy.title}</h2><p>{statusCopy.detail}</p></div>
                {canSubmitCustomerReceipt(vm.status) ? (
                <form onSubmit={submitSign} className="customer-sign-form card">
                  <div className="tabs customer-sign-methods" style={{ marginBottom: 12 }}>
                    <button type="button" className={`tab-btn ${signMode === 'DRAW' ? 'active' : ''}`} onClick={() => setSignMode('DRAW')}>
                      1. Vẽ chữ ký tay
                    </button>
                    <button type="button" className={`tab-btn ${signMode === 'TYPE' ? 'active' : ''}`} onClick={() => setSignMode('TYPE')}>
                      2. Gõ tên tạo chữ ký
                    </button>
                    <button type="button" className={`tab-btn ${signMode === 'CKS' ? 'active' : ''}`} onClick={() => setSignMode('CKS')}>
                      3. Ký số CKS (RSA-SHA256)
                    </button>
                  </div>

                  <div className="customer-sign-preview-stage">
                  {signMode === 'DRAW' && (
                    <div style={{ marginBottom: 12 }}>
                      <div className="row" style={{ justifyContent: 'space-between', marginBottom: 6 }}>
                        <span style={{ fontWeight: 700, fontSize: 12.5 }}>Vẽ chữ ký tay trực tiếp</span>
                        <div className="row" style={{ gap: 6 }}>
                          <button type="button" className={`btn xs ${penColor === '#1d4ed8' ? '' : 'gray'}`} onClick={() => setPenColor('#1d4ed8')}>Mực xanh</button>
                          <button type="button" className={`btn xs ${penColor === '#0f172a' ? '' : 'gray'}`} onClick={() => setPenColor('#0f172a')}>Mực đen</button>
                          <button type="button" className="btn ghost xs" onClick={resetCanvas}>Xóa vẽ lại</button>
                        </div>
                      </div>
                      <div style={{ border: '1.5px dashed #64748b', borderRadius: 8, background: '#fff', overflow: 'hidden', touchAction: 'none' }}>
                        <canvas
                          ref={canvasRef}
                          width={520}
                          height={150}
                          style={{ width: '100%', height: 150, display: 'block', cursor: 'crosshair' }}
                          onMouseDown={onDown}
                          onMouseMove={onMove}
                          onMouseUp={onUp}
                          onMouseLeave={onUp}
                          onTouchStart={onDown}
                          onTouchMove={onMove}
                          onTouchEnd={onUp}
                        />
                      </div>
                    </div>
                  )}

                  {signMode === 'TYPE' && (
                    <div style={{ marginBottom: 12 }}>
                      <label>Họ tên hiển thị trên chữ ký *</label>
                      <input value={typedName} onChange={e => setTypedName(e.target.value)} placeholder="VD: Nguyễn Văn A" />
                      {typedPreview && (
                        <div style={{ marginTop: 8, border: '1px solid #cbd5e1', borderRadius: 6, background: '#fff', padding: 6, textAlign: 'center' }}>
                          <img src={typedPreview} alt="Chữ ký gõ tên" style={{ maxHeight: 90 }} />
                        </div>
                      )}
                    </div>
                  )}

                    {signMode === 'CKS' && (
                      <div>
                        <label>Phương thức ký số</label>
                        <select value={signType} onChange={e => setSignType(e.target.value)}>
                          <option value="REMOTE">Remote CA</option>
                          <option value="USBTOKEN">USB Token</option>
                          <option value="SERVER">Server HSM</option>
                        </select>
                      </div>
                    )}
                  {signMode === 'CKS' && <p className="customer-sign-small">Chọn phương thức hiện có. Bản xem trước không xác minh chứng thư của nhà cung cấp.</p>}
                  </div>
                  <div className="form-grid" style={{ marginBottom: 10 }}>
                    <div>
                      <label>Mã OTP {vm.checkOTP ? '*' : '(tùy chọn)'}</label>
                      <input required={Boolean(vm.checkOTP)} value={otpCode} onChange={e => setOtpCode(e.target.value)} placeholder="Nhập mã OTP..." />
                    </div>
                    <div style={{ gridColumn: 'span 2' }}>
                      <label>Lý do ký</label>
                      <input value={reason} onChange={e => setReason(e.target.value)} />
                    </div>
                  </div>

                  <div className="row" style={{ justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 10 }}>
                    <div className="customer-sign-preview-paper" aria-label="Bản xem trước chữ ký">
                      <strong>Bản xem trước, chưa ký</strong>
                      {(signMode === 'DRAW' ? drawnPreview : signMode === 'TYPE' ? typedPreview : '') && (
                        <img src={signMode === 'DRAW' ? drawnPreview : typedPreview} alt="Bản xem trước chữ ký" />
                      )}
                      <span>{signMode === 'TYPE' ? typedName : vm.userNameSign}</span>
                      <small>Chưa ghi nhận thời gian ký hoặc chứng thư.</small>
                    </div>
                    <button type="submit" className="btn success customer-sign-submit" disabled={busy || uncertain}>
                      {busy ? 'Đang gửi yêu cầu…' : 'Xác nhận ký hợp đồng'}
                    </button>
                  </div>
                </form>
                ) : null}
                </section>
              </div>

              {(vm.elements || []).length > 0 && (
                <div className="table-wrap customer-sign-elements" style={{ marginTop: 14 }}>
                  <table>
                    <thead><tr><th>Ô ký</th><th>Loại</th><th>Trang</th><th>Trạng thái</th><th>Thời gian</th></tr></thead>
                    <tbody>
                      {vm.elements.map((el, i) => (
                        <tr key={i}>
                          <td className="mono">{el.elementId}</td>
                          <td>{el.elementType}</td>
                          <td>Trang {el.pageIdx}</td>
                          <td><StatusBadge value={el.elementSignStatus === 'CONFIRMED' ? 'SIGNED' : el.elementSignStatus === 'PENDING' ? 'PENDING' : 'UNKNOWN'} /></td>
                          <td>{el.timeOfSigning ? fmtDateTime(el.timeOfSigning) : '—'}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </>
          )}
        </div>
      </div>
    </main>
  )
}

export function ESignSuccessPublicPage() {
  // A URL or client navigation can never certify a signature or authorize a PDF.
  return (
    <main className="customer-sign-shell customer-receipt-shell">
      <div className="customer-sign-inner customer-receipt-inner">
        <header className="customer-sign-masthead">
          <span className="customer-sign-brand">MiniContract</span>
          <span className="customer-sign-stage-label">Trạng thái hồ sơ</span>
        </header>
        <article className="customer-sign-sheet customer-receipt-sheet">
          <div className="customer-receipt-mark" aria-hidden="true">
            <svg width="36" height="36" viewBox="0 0 36 36" fill="none"><path d="M10 5h12l5 5v21H10zM22 5v6h5M14 17h9M14 22h9" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round"/></svg>
          </div>
          <h1>Kiểm tra trạng thái ký</h1>
          <p>Trang này không xác nhận hợp đồng đã ký. Để xem trạng thái được ghi nhận, hãy mở lại hồ sơ bằng mã mời ký.</p>
          <NavLink to="/ESign/CustomerSign" className="btn customer-sign-return">Về cổng mời ký</NavLink>
          <p className="customer-sign-small customer-receipt-note">Nếu kết quả chưa rõ, liên hệ người gửi hợp đồng. Không gửi lại yêu cầu chỉ vì chưa thấy xác nhận.</p>
        </article>
      </div>
    </main>
  )
}
