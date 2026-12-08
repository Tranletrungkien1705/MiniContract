import React, { useEffect, useState } from 'react'
import { NavLink, useNavigate, useSearchParams } from 'react-router-dom'
import { api, contractPdfUrl, fmtDateTime } from '../api'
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
  const initialTok = sp.get('token') || sp.get('contractCode') || ''
  const [token, setToken] = useState(initialTok)
  const [vm, setVm] = useState(null)
  const [signType, setSignType] = useState('REMOTE')
  const [otpCode, setOtpCode] = useState('')
  const [reason, setReason] = useState('Đồng ý nội dung hợp đồng điện tử và ký xác nhận')
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)

  const load = async (tok = token) => {
    try {
      const r = await api.customerSign(tok || undefined)
      setVm(r)
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  useEffect(() => { load(initialTok) }, [initialTok])

  const submitSign = async (e) => {
    e.preventDefault()
    if (!vm) return
    setBusy(true)
    try {
      const r = await api.submitCustomerSign({
        userToken: vm.userToken,
        contractCode: vm.contractCode,
        otpCode,
        signType,
        signingReason: reason,
      })
      setMsg({ ok: true, text: r.msg || 'Ký hợp đồng thành công!' })
      const nextUrl = `/ESign/Success?contractCode=${encodeURIComponent(vm.contractCode || '')}&partyName=${encodeURIComponent(vm.userNameSign || '')}`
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
              <h1 className="card-title">Cổng Ký Hợp đồng Điện tử Khách hàng (MiniContract SPA)</h1>
              <div className="muted">Kiểm tra điều khoản, xác thực OTP / Chứng thư số từ xa và hoàn tất ký xác nhận.</div>
            </div>
            <NavLink to="/contracts" className="btn ghost sm">← Về Trang Quản trị</NavLink>
          </div>

          <Flash msg={msg} onClose={() => setMsg(null)} />

          <div className="filter-bar">
            <div className="f-item" style={{ flex: 1 }}>
              <label>Mã phiên ký (Token) hoặc Mã Hợp đồng</label>
              <input value={token} onChange={e => setToken(e.target.value)} placeholder="Nhập mã token hoặc để trống lấy phiên đang chờ ký..." />
            </div>
            <button type="button" className="btn sm" onClick={() => load(token)}>Tải hồ sơ ký</button>
          </div>

          {vm && (
            <>
              <div className="dl">
                <div className="dl-item"><span className="k">Mã Hợp đồng</span><span className="v mono">{vm.contractCode}</span></div>
                <div className="dl-item"><span className="k">Số Hợp đồng</span><span className="v mono">{vm.contractNo || '—'}</span></div>
                <div className="dl-item"><span className="k">Tiêu đề</span><span className="v">{vm.contractTitle}</span></div>
                <div className="dl-item"><span className="k">Người ký / Đối tác</span><span className="v">{vm.userNameSign} ({vm.partyCode})</span></div>
                <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={vm.status} /></span></div>
              </div>

              {vm.status !== 'Signed' && vm.status !== 'Finished' && vm.status !== 'Canceled' ? (
                <form onSubmit={submitSign} className="filter-bar">
                  <div className="f-item">
                    <label>Phương thức ký số</label>
                    <select value={signType} onChange={e => setSignType(e.target.value)}>
                      <option value="REMOTE">Remote CA</option>
                      <option value="ELECTRONIC">Ký điện tử (OTP)</option>
                      <option value="USBTOKEN">USB Token</option>
                      <option value="SERVER">Server HSM</option>
                    </select>
                  </div>
                  <div className="f-item">
                    <label>Mã OTP {vm.checkOTP ? '*' : '(tùy chọn)'}</label>
                    <input required={Boolean(vm.checkOTP)} value={otpCode} onChange={e => setOtpCode(e.target.value)} placeholder="Nhập mã OTP..." />
                  </div>
                  <div className="f-item" style={{ flex: 1.5 }}>
                    <label>Lý do ký</label>
                    <input value={reason} onChange={e => setReason(e.target.value)} />
                  </div>
                  <button type="submit" className="btn success sm" disabled={busy}>Xác nhận Ký Hợp đồng</button>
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
              <a className="btn ghost sm" href={contractPdfUrl(contractId)} target="_blank" rel="noreferrer">
                Tải Bản PDF Hợp đồng
              </a>
            )}
            <NavLink to="/ESign/CustomerSign" className="btn ghost sm">Quay lại Cổng ký</NavLink>
            <NavLink to={safeReturn} className="btn sm">Về Trang Quản trị →</NavLink>
          </div>
        </div>
      </div>
    </div>
  )
}
