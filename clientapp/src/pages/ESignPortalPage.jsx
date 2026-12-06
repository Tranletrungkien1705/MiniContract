import React, { useEffect, useState } from 'react'
import { api, fmtDateTime } from '../api'
import { Flash, PickerField, StatusBadge } from '../components/UiKit'

export default function ESignPortalPage() {
  const [tab, setTab] = useState('portal')
  const [token, setToken] = useState('')
  const [signVm, setSignVm] = useState(null)
  const [otpInput, setOtpInput] = useState('')
  const [contractCode, setContractCode] = useState('')
  const [otps, setOtps] = useState([])
  const [genForm, setGenForm] = useState({ contractCode: '', partyCode: 'PARTY_B', channelType: 'EMAIL', recipient: '' })
  const [notifs, setNotifs] = useState([])
  const [newNotif, setNewNotif] = useState({ contractCode: '', partyCode: 'PARTY_B', message: '' })
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const loadPortal = async () => {
    try {
      const r = await api.customerSign(token || undefined)
      setSignVm(r)
    } catch (e) { flash(false, e.message) }
  }

  const loadOtps = async () => {
    try {
      const r = await api.listPartyOtps(contractCode || undefined)
      setOtps(r.items || r || [])
    } catch (e) { flash(false, e.message) }
  }

  const loadNotifs = async () => {
    try {
      const r = await api.esignNotifications({ contractCode: contractCode || undefined })
      setNotifs(r.items || r || [])
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => { loadPortal(); loadOtps(); loadNotifs() }, [])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Cổng ký Đối tác & Xác thực OTP / QR (ESign Portal)</h1>
          <div className="muted">Đối tác ký từ xa bằng Token, tạo/xác thực mã OTP QR & quản lý thông báo ESign.</div>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'portal' ? 'active' : ''}`} onClick={() => setTab('portal')}>Cổng ký Đối tác (Token)</button>
        <button type="button" className={`tab-btn ${tab === 'otp' ? 'active' : ''}`} onClick={() => setTab('otp')}>Cấp & Xác thực OTP / QR ({otps.length})</button>
        <button type="button" className={`tab-btn ${tab === 'notif' ? 'active' : ''}`} onClick={() => setTab('notif')}>Thông báo ESign ({notifs.length})</button>
      </div>

      {tab === 'portal' && (
        <>
          <div className="filter-bar">
            <div className="f-item" style={{ flex: 1 }}>
              <label>UserToken ký hợp đồng</label>
              <input value={token} placeholder="Nhập UserToken hoặc để trống lấy hợp đồng mới nhất..." onChange={e => setToken(e.target.value)} />
            </div>
            <button type="button" className="btn sm" onClick={loadPortal}>Tải hồ sơ ký</button>
          </div>
          {signVm && (
            <div className="card" style={{ background: '#f8fafc' }}>
              <div className="dl">
                <div className="dl-item"><span className="k">Hợp đồng</span><span className="v">{signVm.contractCode} — {signVm.contractTitle}</span></div>
                <div className="dl-item"><span className="k">Người ký / Bên</span><span className="v">{signVm.userNameSign} ({signVm.partyCode})</span></div>
                <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={signVm.status} /></span></div>
                <div className="dl-item"><span className="k">Yêu cầu OTP</span><span className="v">{signVm.checkOTP ? 'Có' : 'Không'}</span></div>
              </div>
              <div className="row" style={{ gap: 8 }}>
                <input style={{ maxWidth: 220 }} placeholder="Mã OTP (nếu có)..." value={otpInput} onChange={e => setOtpInput(e.target.value)} />
                <button type="button" className="btn success sm" onClick={async () => {
                  try {
                    const r = await api.submitCustomerSign({ userToken: signVm.userToken, contractCode: signVm.contractCode, otpCode: otpInput, signType: 'REMOTE' })
                    flash(true, r.msg || 'Đã ký thành công!')
                    loadPortal()
                  } catch (e) { flash(false, e.message) }
                }}>Xác nhận Ký Remote</button>
              </div>
            </div>
          )}
        </>
      )}

      {tab === 'otp' && (
        <>
          <div className="filter-bar">
            <div className="f-item" style={{ minWidth: 200 }}>
              <PickerField label="Mã hợp đồng" type="contract" value={genForm.contractCode}
                onChange={v => setGenForm(p => ({ ...p, contractCode: v }))}
                onPickRow={c => setGenForm(p => ({ ...p, contractCode: c.code }))} />
            </div>
            <div className="f-item"><label>Mã Bên</label><input value={genForm.partyCode} onChange={e => setGenForm(p => ({ ...p, partyCode: e.target.value }))} /></div>
            <div className="f-item"><label>Email / SĐT nhận</label><input value={genForm.recipient} onChange={e => setGenForm(p => ({ ...p, recipient: e.target.value }))} /></div>
            <button type="button" className="btn sm" onClick={async () => {
              try {
                const r = await api.generatePartyOtp(genForm)
                flash(true, `Đã tạo OTP/QR: ${r.otpCode || r.data?.otpCode || 'OK'}`)
                loadOtps()
              } catch (e) { flash(false, e.message) }
            }}>+ Sinh OTP / QR</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã HĐ</th><th>Mã Bên</th><th>OTP</th><th>Kênh</th><th>Người nhận</th><th>Trạng thái</th></tr></thead>
              <tbody>
                {otps.map((o, i) => (
                  <tr key={i}>
                    <td className="mono">{o.contractCode}</td>
                    <td className="mono">{o.partyCode}</td>
                    <td className="mono"><b>{o.otpCode}</b></td>
                    <td>{o.channelType}</td>
                    <td>{o.recipient || '—'}</td>
                    <td><StatusBadge value={o.flagVerified ? 'APPROVED' : 'PENDING'} /></td>
                  </tr>
                ))}
                {otps.length === 0 && <tr><td colSpan={6} className="center muted">Chưa có mã OTP.</td></tr>}
              </tbody>
            </table>
          </div>
        </>
      )}

      {tab === 'notif' && (
        <>
          <div className="filter-bar">
            <div className="f-item" style={{ minWidth: 180 }}>
              <PickerField label="Mã HĐ" type="contract" value={newNotif.contractCode}
                onChange={v => setNewNotif(p => ({ ...p, contractCode: v }))}
                onPickRow={c => setNewNotif(p => ({ ...p, contractCode: c.code }))} />
            </div>
            <div className="f-item" style={{ flex: 1 }}>
              <label>Nội dung thông báo ESign</label>
              <input value={newNotif.message} onChange={e => setNewNotif(p => ({ ...p, message: e.target.value }))} />
            </div>
            <button type="button" className="btn sm" onClick={async () => {
              try {
                await api.createESignNotification(newNotif)
                setNewNotif(p => ({ ...p, message: '' }))
                flash(true, 'Đã tạo thông báo ESign!')
                loadNotifs()
              } catch (e) { flash(false, e.message) }
            }}>+ Gửi thông báo</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã HĐ</th><th>Bên</th><th>Nội dung</th><th>Thời gian</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
              <tbody>
                {notifs.map(n => (
                  <tr key={n.id}>
                    <td className="mono">{n.contractCode}</td>
                    <td>{n.partyCode || '—'}</td>
                    <td>{n.message}</td>
                    <td>{fmtDateTime(n.createdAt || n.logLUDTimeUTC)}</td>
                    <td><StatusBadge value={n.isResolved ? 'APPROVED' : 'PENDING'} /></td>
                    <td>{!n.isResolved && <button type="button" className="btn success xs" onClick={async () => { await api.resolveESignNotification(n.id); flash(true, 'Đã xử lý!'); loadNotifs() }}>Xử lý</button>}</td>
                  </tr>
                ))}
                {notifs.length === 0 && <tr><td colSpan={6} className="center muted">Chưa có thông báo ESign.</td></tr>}
              </tbody>
            </table>
          </div>
        </>
      )}
    </div>
  )
}
