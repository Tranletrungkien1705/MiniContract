import React, { useEffect, useRef, useState } from 'react'
import { NavLink, useNavigate, useSearchParams } from 'react-router-dom'
import { api, contractPdfUrl, fmtDateTime } from '../api'
import { ElectronicSignatureStampPreview, renderTypedSignaturePng } from '../components/ESignModal'
import { openPdfPreview } from '../components/PdfPreviewModal'
import { Flash, StatusBadge } from '../components/UiKit'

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
  const canvasRef = useRef(null)
  const drawingRef = useRef(false)
  const lastPtRef = useRef(null)

  const load = async (tok = token, explicit = false) => {
    const cleanTok = String(tok || '').trim()
    if (!cleanTok) {
      setVm(null)
      if (explicit) setMsg({ ok: false, text: 'Vui lòng nhập mã ký trong liên kết mời ký.' })
      return
    }
    try {
      const r = await api.customerSign(cleanTok)
      setVm({ ...r, signToken: cleanTok })
      if (r?.userNameSign) setTypedName(prev => prev || r.userNameSign)
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  useEffect(() => { load(initialTok, false) }, [initialTok])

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
    if (!vm) return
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
    setBusy(true)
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
      setMsg({ ok: true, text: r.msg || 'Ký hợp đồng thành công!' })
      const nextUrl = `/ESign/Success?contractId=${encodeURIComponent(vm.contractId || '')}&contractCode=${encodeURIComponent(vm.contractCode || '')}&partyName=${encodeURIComponent(vm.userNameSign || '')}`
      if (isSafeInternalRoute(nextUrl)) nav(nextUrl)
    } catch (err) { setMsg({ ok: false, text: err.message }) }
    finally { setBusy(false) }
  }

  return (
    <div style={{ minHeight: '100vh', background: '#f1f5f9', padding: '24px 16px' }}>
      <div style={{ maxWidth: 880, margin: '0 auto' }}>
        <div className="card">
          <div className="card-header">
            <div>
              <h1 className="card-title">Cổng Ký Hợp đồng Điện tử Khách hàng</h1>
              <div className="muted">Kiểm tra điều khoản, xác thực OTP / Chứng thư số từ xa và hoàn tất ký xác nhận.</div>
            </div>
            <NavLink to="/contracts" className="btn ghost sm">← Về Trang Quản trị</NavLink>
          </div>

          <Flash msg={msg} onClose={() => setMsg(null)} />

          <div className="filter-bar">
            <div className="f-item" style={{ flex: 1 }}>
              <label>Mã ký</label>
              <input value={token} onChange={e => setToken(e.target.value)} placeholder="Dán mã ký trong email mời ký..." />
            </div>
            <button type="button" className="btn sm" onClick={() => load(token, true)}>Tải hồ sơ ký</button>
          </div>

          {!vm && (
            <div className="card" style={{ background: '#f8fafc', marginTop: 8 }}>
              <div style={{ fontWeight: 700, marginBottom: 4 }}>Hướng dẫn truy cập Cổng Ký Khách hàng</div>
              <div className="muted">
                Vui lòng truy cập từ liên kết mời ký được gửi qua Email/Zalo hoặc dán mã ký trong email mời ký vào ô ở trên và bấm <strong>Tải hồ sơ ký</strong>.
              </div>
            </div>
          )}

          {vm && (
            <>
              <div className="dl">
                <div className="dl-item"><span className="k">Mã Hợp đồng</span><span className="v mono">{vm.contractCode}</span></div>
                <div className="dl-item"><span className="k">Số Hợp đồng</span><span className="v mono">{vm.contractNo || '—'}</span></div>
                <div className="dl-item"><span className="k">Tiêu đề</span><span className="v">{vm.contractTitle}</span></div>
                <div className="dl-item"><span className="k">Người ký / Đối tác</span><span className="v">{vm.userNameSign} ({vm.partyCode})</span></div>
                <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={vm.status} /></span></div>
              </div>
              <a className="btn sm" style={{ marginTop: 12 }} target="_blank" rel="noreferrer" href={`/api/v1/esign/customer-sign/pdf?token=${encodeURIComponent(vm.signToken)}`}>
                Đọc nội dung hợp đồng (PDF)
              </a>

              {vm.status !== 'Signed' && vm.status !== 'Finished' && vm.status !== 'Canceled' ? (
                <form onSubmit={submitSign} className="card" style={{ background: '#f8fafc', marginTop: 12 }}>
                  <div className="tabs" style={{ marginBottom: 12 }}>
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

                  <div className="form-grid" style={{ marginBottom: 10 }}>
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
                    <div>
                      <label>Mã OTP {vm.checkOTP ? '*' : '(tùy chọn)'}</label>
                      <input required={Boolean(vm.checkOTP)} value={otpCode} onChange={e => setOtpCode(e.target.value)} placeholder="Nhập mã OTP..." />
                    </div>
                    <div style={{ gridColumn: signMode === 'CKS' ? 'span 1' : 'span 2' }}>
                      <label>Lý do ký</label>
                      <input value={reason} onChange={e => setReason(e.target.value)} />
                    </div>
                  </div>

                  <div className="row" style={{ justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 10 }}>
                    <ElectronicSignatureStampPreview
                      signerName={signMode === 'TYPE' ? (typedName || vm.userNameSign) : vm.userNameSign}
                      position="Đối tác ký điện tử"
                      modeLabel={signMode === 'CKS' ? `${signType} · X.509 RSA-SHA256` : 'Chữ ký điện tử + X.509 RSA-SHA256'}
                      imageUrl={signMode === 'DRAW' ? drawnPreview : signMode === 'TYPE' ? typedPreview : ''}
                    />
                    <button type="submit" className="btn success" disabled={busy}>
                      {busy ? 'Đang niêm phong chữ ký...' : 'Xác nhận Ký Hợp đồng'}
                    </button>
                  </div>
                </form>
              ) : (
                <div className="cert-card">
                  <div className="cert-header" style={{ marginBottom: 0 }}>
                    <div>
                      <div style={{ fontWeight: 800, color: '#065f46' }}>HỒ SƠ ĐÃ HOÀN TẤT KÝ XÁC NHẬN</div>
                      <div className="muted">Mã hợp đồng: {vm.contractCode} · Bên ký: {vm.userNameSign}</div>
                    </div>
                    <NavLink to={`/ESign/Success?contractCode=${encodeURIComponent(vm.contractCode || '')}&partyName=${encodeURIComponent(vm.userNameSign || '')}`} className="btn success sm">
                      Xem Chứng nhận →
                    </NavLink>
                  </div>
                </div>
              )}

              {(vm.elements || []).length > 0 && (
                <div className="table-wrap" style={{ marginTop: 14 }}>
                  <table>
                    <thead><tr><th>Ô ký</th><th>Loại</th><th>Trang</th><th>Trạng thái</th><th>Thời gian</th></tr></thead>
                    <tbody>
                      {vm.elements.map((el, i) => (
                        <tr key={i}>
                          <td className="mono">{el.elementId}</td>
                          <td>{el.elementType}</td>
                          <td>Trang {el.pageIdx}</td>
                          <td><StatusBadge value={el.elementSignStatus === 'CONFIRMED' ? 'SIGNED' : 'PENDING'} /></td>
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
    </div>
  )
}

export function ESignSuccessPublicPage() {
  const [sp] = useSearchParams()
  const contractId = sp.get('contractId')
  const contractCode = sp.get('contractCode') || 'QCONTRACT'
  const partyName = sp.get('partyName') || 'Đại diện đối tác'
  const returnUrl = sp.get('returnUrl') || '/contracts'
  const safeReturn = isSafeInternalRoute(returnUrl) ? returnUrl : '/contracts'

  return (
    <div style={{ minHeight: '100vh', background: '#f1f5f9', padding: '40px 16px' }}>
      <div style={{ maxWidth: 680, margin: '0 auto' }}>
        <div className="card">
          <div className="cert-card">
            <div className="cert-header">
              <div className="cert-seal">
                <svg width="42" height="42" viewBox="0 0 48 48" fill="none" aria-hidden="true">
                  <rect width="48" height="48" rx="12" fill="#059669" />
                  <path d="M18.5 24.5L22.2 28.2L30 20.4" stroke="#ffffff" strokeWidth="3" strokeLinecap="round" strokeLinejoin="round" />
                </svg>
                <div>
                  <h1 style={{ margin: 0, fontSize: 18, color: '#065f46' }}>CHỨNG NHẬN KÝ HỢP ĐỒNG ĐIỆN TỬ THÀNH CÔNG</h1>
                  <div className="muted">Dữ liệu chữ ký điện tử đã được niêm phong và lưu vết kiểm toán trên MiniContract.</div>
                </div>
              </div>
            </div>
            <div className="dl" style={{ marginBottom: 0 }}>
              <div className="dl-item"><span className="k">Mã Hợp đồng</span><span className="v mono">{contractCode}</span></div>
              <div className="dl-item"><span className="k">Người ký / Đối tác</span><span className="v">{partyName}</span></div>
              <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value="SIGNED" /></span></div>
            </div>
          </div>

          <div className="row" style={{ justifyContent: 'flex-end' }}>
            {contractId && (
              <button
                type="button"
                className="btn ghost sm"
                onClick={() => openPdfPreview({
                  url: contractPdfUrl(contractId, true),
                  title: `Hợp đồng ${contractCode}`,
                  fileName: `HopDong-${contractCode}.pdf`,
                })}
              >
                Xem &amp; In PDF Hợp đồng
              </button>
            )}
            <NavLink to="/ESign/CustomerSign" className="btn ghost sm">Quay lại Cổng ký</NavLink>
            <NavLink to={safeReturn} className="btn sm">Về Trang Quản trị →</NavLink>
          </div>
        </div>
      </div>
    </div>
  )
}
