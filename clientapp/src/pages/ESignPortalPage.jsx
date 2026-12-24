import React, { useEffect, useState } from 'react'
import { NavLink, useSearchParams } from 'react-router-dom'
import { api, exportTablePdf, exportTableXlsx, fmtDateTime } from '../api'
import { DetailDrawer, DetailFieldGrid, Flash, Pager, PickerField, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

export default function ESignPortalPage() {
  const [sp] = useSearchParams()
  const initialTok = sp.get('token') || sp.get('contractCode') || ''
  const initTab = sp.get('tab') || 'portal'
  const [tab, setTab] = useState(['portal', 'otp', 'notif'].includes(initTab) ? initTab : 'portal')
  const [token, setToken] = useState(initialTok)
  const [signVm, setSignVm] = useState(null)
  const [signType, setSignType] = useState('REMOTE')
  const [otpInput, setOtpInput] = useState('')
  const [signingReason, setSigningReason] = useState('Đồng ý ký xác nhận hợp đồng điện tử')
  const [contractCode, setContractCode] = useState(sp.get('contractCode') || '')
  const [contractsList, setContractsList] = useState([])
  const [otps, setOtps] = useState([])
  const [genForm, setGenForm] = useState({ contractCode: '', partyCode: 'PARTY_B', channelType: 'EMAIL', recipient: '' })
  const [notifs, setNotifs] = useState([])
  const [newNotif, setNewNotif] = useState({ contractCode: '', partyCode: 'PARTY_B', message: '' })
  const [detailRow, setDetailRow] = useState(null)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  // Nhân viên chọn theo mã hợp đồng: lấy mã ký của bên chưa ký từ hồ sơ hợp đồng (cần đăng nhập).
  const signTokenOf = async (text) => {
    const found = (await api.contracts({ q: text, page: 0, pageSize: 20 })).items?.find(c => c.code === text)
    if (!found) return text
    const parties = (await api.contract(found.id)).parties || []
    const partner = parties.filter(p => !p.flagOrgCreate)
    const pick = partner.find(p => !p.signedAt) || partner[0] || parties[0]
    if (!pick?.userToken) throw new Error('Hợp đồng này chưa có bên ký.')
    return pick.userToken
  }

  const loadPortal = async (tok = token, explicit = false) => {
    const cleanTok = String(tok || '').trim()
    if (!cleanTok) {
      setSignVm(null)
      if (explicit) flash(false, 'Vui lòng chọn hợp đồng hoặc nhập mã phiên ký để tải hồ sơ ký.')
      return
    }
    try {
      const signToken = await signTokenOf(cleanTok)
      const r = await api.customerSign(signToken)
      setSignVm({ ...r, userToken: signToken })
      if (r?.contractCode) {
        setGenForm(p => ({ ...p, contractCode: p.contractCode || r.contractCode }))
      }
    } catch (e) { flash(false, e.message) }
  }

  const loadContractsList = async () => {
    try {
      const r = await api.contracts({ page: 0, pageSize: 20 })
      setContractsList(r.items || [])
    } catch { /* ignore */ }
  }

  const toArr = (r) => Array.isArray(r)
    ? r
    : (Array.isArray(r?.items) ? r.items : (Array.isArray(r?.data) ? r.data : (Array.isArray(r?.sessions) ? r.sessions : (Array.isArray(r?.notifications) ? r.notifications : []))))

  const loadOtps = async () => {
    try {
      const r = await api.listPartyOtps(contractCode || undefined)
      setOtps(toArr(r))
    } catch (e) { flash(false, e.message) }
  }

  const loadNotifs = async () => {
    try {
      const r = await api.esignNotifications({ contractCode: contractCode || undefined })
      setNotifs(toArr(r))
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => {
    const t = sp.get('tab')
    if (t && ['portal', 'otp', 'notif'].includes(t)) setTab(t)
    const qTok = sp.get('token') || sp.get('contractCode') || ''
    if (qTok && qTok !== token) setToken(qTok)
    loadPortal(qTok || token, false)
    loadContractsList()
    loadOtps()
    loadNotifs()
  }, [sp])

  const isCompleted = signVm?.status === 'Signed' || signVm?.status === 'Finished'

  const buildPortalPayload = () => {
    if (tab === 'otp') {
      return {
        title: 'Danh sách Phiên Xác thực OTP / QR Hợp đồng',
        subtitle: `Tổng ${otps.length} phiên OTP`,
        fileName: 'PhienOtpESign',
        columns: [
          { key: 'contractCode', label: 'Mã HĐ' },
          { key: 'partyCode', label: 'Bên ký' },
          { key: 'channelType', label: 'Kênh' },
          { key: 'recipient', label: 'Người nhận' },
          { key: 'flagVerified', label: 'Đã xác thực' },
        ],
        rows: otps,
      }
    }
    if (tab === 'notif') {
      return {
        title: 'Thông báo Phiên Ký Điện tử',
        subtitle: `Tổng ${notifs.length} thông báo`,
        fileName: 'ThongBaoPhienKy',
        columns: [
          { key: 'contractCode', label: 'Mã HĐ' },
          { key: 'partyCode', label: 'Bên' },
          { key: 'messageText', label: 'Nội dung' },
          { key: 'createdAt', label: 'Thời gian' },
          { key: 'isResolved', label: 'Đã xử lý' },
        ],
        rows: notifs.map(n => ({ ...n, messageText: n.messageText || n.message || '' })),
      }
    }
    return {
      title: `Hồ sơ Cổng Ký Đối tác${signVm?.contractCode ? ` — ${signVm.contractCode}` : ''}`,
      subtitle: `${signVm?.contractTitle || 'Chữ ký đối tác'} · Người ký: ${signVm?.userNameSign || '—'}`,
      fileName: 'CongKyDoiTac',
      columns: [
        { key: 'elementId', label: 'Vị trí ký' },
        { key: 'elementType', label: 'Loại ký' },
        { key: 'pageIdx', label: 'Trang' },
        { key: 'elementSignStatus', label: 'Trạng thái' },
        { key: 'timeOfSigning', label: 'Thời gian ký' },
      ],
      rows: signVm?.elements || [],
    }
  }

  useVinaPageExport({
    title: 'Cổng Ký Đối tác & Xác thực OTP / QR',
    onExcel: () => exportTableXlsx(buildPortalPayload()),
    onPdf: () => exportTablePdf(buildPortalPayload()),
  }, [tab, signVm, otps, notifs])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Cổng Ký Đối tác &amp; Xác thực OTP / QR</h1>
          <div className="muted">Đối tác ký từ xa an toàn bằng mã phiên, cấp &amp; xác thực OTP/QR và theo dõi thông báo phiên ký.</div>
        </div>
        {signVm?.userToken && (
          <NavLink
            to={`/ESign/CustomerSign?token=${encodeURIComponent(signVm.userToken)}`}
            className="btn ghost sm"
          >
            Mở trang ký công khai →
          </NavLink>
        )}
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'portal' ? 'active' : ''}`} onClick={() => setTab('portal')}>Cổng ký Đối tác</button>
        <button type="button" className={`tab-btn ${tab === 'otp' ? 'active' : ''}`} onClick={() => setTab('otp')}>Cấp &amp; Xác thực OTP / QR ({otps.length})</button>
        <button type="button" className={`tab-btn ${tab === 'notif' ? 'active' : ''}`} onClick={() => setTab('notif')}>Thông báo phiên ký ({notifs.length})</button>
      </div>

      {tab === 'portal' && (
        <>
          <div className="filter-bar">
            {contractsList.length > 0 && (
              <div className="f-item" style={{ minWidth: 220 }}>
                <label>Chọn nhanh hợp đồng</label>
                <select
                  value={contractsList.some(c => c.code === token) ? token : ''}
                  onChange={e => {
                    const nextCode = e.target.value
                    setToken(nextCode)
                    if (nextCode) loadPortal(nextCode, true)
                  }}
                >
                  <option value="">-- Chọn hợp đồng cần ký --</option>
                  {contractsList.map(c => (
                    <option key={c.id || c.code} value={c.code}>
                      {c.code} — {c.title || c.contractNo || 'Hợp đồng'}
                    </option>
                  ))}
                </select>
              </div>
            )}
            <div className="f-item" style={{ flex: 1 }}>
              <label>Mã phiên ký hoặc Mã hợp đồng</label>
              <input value={token} placeholder="Nhập mã phiên ký hoặc chọn hợp đồng..." onChange={e => setToken(e.target.value)} />
            </div>
            <button type="button" className="btn sm" onClick={() => loadPortal(token, true)}>Tải hồ sơ ký</button>
          </div>
          {!signVm && (
            <div className="card" style={{ background: '#f8fafc' }}>
              <div style={{ fontWeight: 700, marginBottom: 4 }}>Chưa chọn hồ sơ phiên ký</div>
              <div className="muted">
                Chọn một hợp đồng từ danh sách phía trên hoặc nhập Mã phiên ký (Token) / Mã hợp đồng và bấm <strong>Tải hồ sơ ký</strong> để mở giao diện ký đối tác.
              </div>
            </div>
          )}
          {signVm && (
            <div className="card" style={{ background: '#f8fafc' }}>
              {isCompleted && (
                <div className="cert-card">
                  <div className="cert-header" style={{ marginBottom: 4 }}>
                    <div className="cert-seal">
                      <svg width="32" height="32" viewBox="0 0 48 48" fill="none" aria-hidden="true">
                        <rect width="48" height="48" rx="12" fill="#059669" />
                        <path d="M18.5 24.5L22.2 28.2L30 20.4" stroke="#ffffff" strokeWidth="3" strokeLinecap="round" strokeLinejoin="round" />
                      </svg>
                      <div>
                        <div style={{ fontWeight: 800, color: '#065f46', fontSize: 13.5 }}>ĐÃ HOÀN TẤT KÝ XÁC NHẬN ĐIỆN TỬ</div>
                        <div className="muted">Hợp đồng {signVm.contractCode} · Người ký: {signVm.userNameSign}</div>
                      </div>
                    </div>
                    <NavLink
                      to={`/ESign/Success?contractCode=${encodeURIComponent(signVm.contractCode || '')}&partyName=${encodeURIComponent(signVm.userNameSign || '')}`}
                      className="btn success sm"
                    >
                      Xem Chứng nhận Ký số
                    </NavLink>
                  </div>
                </div>
              )}

              <div className="dl">
                <div className="dl-item"><span className="k">Hợp đồng</span><span className="v">{signVm.contractCode} — {signVm.contractTitle}</span></div>
                <div className="dl-item"><span className="k">Số hợp đồng</span><span className="v mono">{signVm.contractNo || '—'}</span></div>
                <div className="dl-item"><span className="k">Người ký / Bên</span><span className="v">{signVm.userNameSign} ({signVm.partyCode})</span></div>
                <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={signVm.status} /></span></div>
                <div className="dl-item"><span className="k">Yêu cầu OTP</span><span className="v">{signVm.checkOTP ? 'Bắt buộc OTP' : 'Không bắt buộc'}</span></div>
              </div>

              {!isCompleted && signVm.status !== 'Canceled' && (
                <div className="filter-bar" style={{ background: '#fff', marginBottom: 14 }}>
                  <div className="f-item">
                    <label>Phương thức ký</label>
                    <select value={signType} onChange={e => setSignType(e.target.value)}>
                      <option value="REMOTE">Remote CA</option>
                      <option value="ELECTRONIC">Ký điện tử (OTP)</option>
                      <option value="USBTOKEN">USB Token</option>
                      <option value="SERVER">Server HSM</option>
                    </select>
                  </div>
                  <div className="f-item">
                    <label>Mã OTP {signVm.checkOTP ? '*' : '(nếu có)'}</label>
                    <input placeholder="Nhập mã OTP..." value={otpInput} onChange={e => setOtpInput(e.target.value)} />
                  </div>
                  <div className="f-item" style={{ flex: 1.5 }}>
                    <label>Lý do ký</label>
                    <input value={signingReason} onChange={e => setSigningReason(e.target.value)} />
                  </div>
                  <button type="button" className="btn success sm" onClick={async () => {
                    try {
                      const r = await api.submitCustomerSign({
                        userToken: signVm.userToken,
                        contractCode: signVm.contractCode,
                        otpCode: otpInput,
                        signType,
                        signingReason,
                      })
                      flash(true, r.msg || 'Đã hoàn tất ký hợp đồng!')
                      await loadPortal(signVm.userToken)
                    } catch (e) { flash(false, e.message) }
                  }}>Xác nhận Ký hợp đồng</button>
                </div>
              )}

              {(signVm.elements || []).length > 0 && (
                <div className="table-wrap">
                  <table>
                    <thead><tr><th>Vị trí ký</th><th>Loại ký</th><th>Trang</th><th>Trạng thái</th><th>Thời gian ký</th></tr></thead>
                    <tbody>
                      {signVm.elements.map((el, i) => (
                        <tr key={i} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ title: 'Chi tiết vị trí ký', row: el })}>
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
              <thead><tr><th>Mã HĐ</th><th>Bên ký</th><th>Kênh</th><th>Người nhận</th><th>Trạng thái</th></tr></thead>
              <tbody>
                {otps.map((o, i) => (
                  <tr key={i} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ title: `Chi tiết phiên OTP — ${o.contractCode}`, row: o })}>
                    <td className="mono">{o.contractCode}</td>
                    <td className="mono">{o.partyCode}</td>
                    <td>{o.channelType}</td>
                    <td>{o.recipient || '—'}</td>
                    <td><StatusBadge value={o.flagVerified ? 'APPROVED' : 'PENDING'} /></td>
                  </tr>
                ))}
                {otps.length === 0 && <tr><td colSpan={5} className="center muted">Chưa có phiên OTP.</td></tr>}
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
              <label>Nội dung thông báo phiên ký</label>
              <input value={newNotif.message} onChange={e => setNewNotif(p => ({ ...p, message: e.target.value }))} />
            </div>
            <button type="button" className="btn sm" onClick={async () => {
              try {
                await api.createESignNotification(newNotif)
                setNewNotif(p => ({ ...p, message: '' }))
                flash(true, 'Đã tạo thông báo phiên ký!')
                loadNotifs()
              } catch (e) { flash(false, e.message) }
            }}>+ Gửi thông báo</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã HĐ</th><th>Bên</th><th>Nội dung</th><th>Thời gian</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
              <tbody>
                {notifs.map(n => (
                  <tr key={n.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ title: `Thông báo phiên ký — ${n.contractCode}`, row: n })}>
                    <td className="mono">{n.contractCode}</td>
                    <td>{n.partyCode || '—'}</td>
                    <td>{n.messageText || n.message}</td>
                    <td>{fmtDateTime(n.createdAt || n.logLUDTimeUTC)}</td>
                    <td><StatusBadge value={n.isResolved ? 'APPROVED' : 'PENDING'} /></td>
                    <td onClick={e => e.stopPropagation()}>{!n.isResolved && <button type="button" className="btn success xs" onClick={async () => { await api.resolveESignNotification(n.id); flash(true, 'Đã xử lý!'); loadNotifs() }}>Xử lý</button>}</td>
                  </tr>
                ))}
                {notifs.length === 0 && <tr><td colSpan={6} className="center muted">Chưa có thông báo phiên ký.</td></tr>}
              </tbody>
            </table>
          </div>
        </>
      )}

      {detailRow && (
        <DetailDrawer title={detailRow.title} onClose={() => setDetailRow(null)} footer={<button type="button" className="btn gray sm" onClick={() => setDetailRow(null)}>Đóng</button>}>
          <DetailFieldGrid record={detailRow.row} />
        </DetailDrawer>
      )}
    </div>
  )
}
