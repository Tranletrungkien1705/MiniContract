import React, { useEffect, useState } from 'react'
import { api, exportTablePdf, exportTableXlsx } from '../api'
import { DetailDrawer, DetailFieldGrid, Flash, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

export default function SystemAccessPage() {
  const [tab, setTab] = useState('channels')
  const [channels, setChannels] = useState(null)
  const [groups, setGroups] = useState([])
  const [selectedGroup, setSelectedGroup] = useState('')
  const [groupObjData, setGroupObjData] = useState(null)
  const [groupUserData, setGroupUserData] = useState(null)
  const [menus, setMenus] = useState([])
  const [notifyMatrix, setNotifyMatrix] = useState(null)
  const [notifSetting, setNotifSetting] = useState(null)
  const [licenses, setLicenses] = useState([])
  const [newLicense, setNewLicense] = useState({ mst: '', licensePackage: 'PRO', totalQty: 500 })
  const [pwdForm, setPwdForm] = useState({ userCode: 'ADMIN', oldPassword: '', newPassword: '', confirmPassword: '' })
  const [detailRow, setDetailRow] = useState(null)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const loadAll = async () => {
    const [ch, gr, mn, nm, ns, lc] = await Promise.allSettled([
      api.channels(),
      api.sysGroups({ page: 0, pageSize: 50 }),
      api.sysAccessMenus(),
      api.notifyMaps(),
      api.notificationSetting(),
      api.dashboardLicense(),
    ])
    if (ch.status === 'fulfilled') setChannels(ch.value)
    if (gr.status === 'fulfilled') {
      const items = gr.value.items || []
      setGroups(items)
      if (items[0] && !selectedGroup) selectGroup(items[0].groupCode)
    }
    if (mn.status === 'fulfilled') setMenus(mn.value.menus || mn.value.items || [])
    if (nm.status === 'fulfilled') setNotifyMatrix(nm.value)
    if (ns.status === 'fulfilled') setNotifSetting(ns.value)
    if (lc.status === 'fulfilled') setLicenses(lc.value.licenses || [])
  }

  const selectGroup = async (code) => {
    setSelectedGroup(code)
    try {
      const [o, u] = await Promise.all([api.getGroupObjects(code), api.getGroupUsers(code)])
      setGroupObjData(o); setGroupUserData(u)
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => { loadAll() }, [])

  const buildSysOpsPayload = () => {
    if (tab === 'groups') {
      return {
        title: `Phân quyền Nhóm Người dùng (${selectedGroup || 'Tất cả'})`,
        subtitle: `Tổng ${groups.length} nhóm quyền`,
        fileName: 'NhomQuyenHeThong',
        columns: [
          { key: 'groupCode', label: 'Mã nhóm' },
          { key: 'groupName', label: 'Tên nhóm' },
          { key: 'flagActive', label: 'Hoạt động' },
        ],
        rows: groups,
      }
    }
    if (tab === 'notify') {
      return {
        title: 'Ma trận Thông báo Người dùng',
        subtitle: `${notifyMatrix?.users?.length || 0} tài khoản`,
        fileName: 'MaTranThongBao',
        columns: [
          { key: 'userCode', label: 'Mã User' },
          { key: 'userName', label: 'Họ tên' },
          { key: 'eMail', label: 'Email' },
        ],
        rows: notifyMatrix?.users || [],
      }
    }
    if (tab === 'license') {
      return {
        title: 'Danh sách Hạn mức License theo MST',
        subtitle: `Tổng ${licenses.length} gói license`,
        fileName: 'HanMucLicense',
        columns: [
          { key: 'mst', label: 'MST' },
          { key: 'licensePackage', label: 'Gói' },
          { key: 'totalQty', label: 'Tổng cấp' },
          { key: 'totalQtyUsed', label: 'Đã dùng' },
          { key: 'qtyRemain', label: 'Còn lại' },
          { key: 'flagActive', label: 'Trạng thái' },
        ],
        rows: licenses,
      }
    }
    return {
      title: 'Cấu hình Kênh gửi Hợp đồng & OTP',
      subtitle: 'EMAIL / SMS / ZALO ZNS',
      fileName: 'CauHinhKenhGui',
      columns: [
        { key: 'kenh', label: 'Tham số' },
        { key: 'giaTri', label: 'Giá trị' },
      ],
      rows: [
        { kenh: 'Kênh gửi HĐ mặc định', giaTri: channels?.channel?.channelTypeContract || 'EMAIL' },
        { kenh: 'Kênh gửi OTP mặc định', giaTri: channels?.channel?.channelTypeOTP || 'EMAIL' },
        { kenh: 'Email gửi đi', giaTri: channels?.email?.mailFrom || '' },
        { kenh: 'SMS BrandName', giaTri: channels?.sms?.smsBrandName || '' },
        { kenh: 'Zalo OA ID', giaTri: channels?.zalo?.zaloOAID || '' },
      ],
    }
  }

  useVinaPageExport({
    title: 'Phân quyền · Kênh · License',
    onExcel: () => exportTableXlsx(buildSysOpsPayload()),
    onPdf: () => exportTablePdf(buildSysOpsPayload()),
  }, [tab, groups, selectedGroup, notifyMatrix, licenses, channels])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Quản trị Kênh gửi, Phân quyền, Thông báo &amp; License</h1>
          <div className="muted">Cấu hình kênh gửi hợp đồng, nhóm quyền người dùng, ma trận thông báo &amp; hạn mức License.</div>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'channels' ? 'active' : ''}`} onClick={() => setTab('channels')}>Kênh gửi mặc định</button>
        <button type="button" className={`tab-btn ${tab === 'groups' ? 'active' : ''}`} onClick={() => setTab('groups')}>Nhóm & Phân quyền ({groups.length})</button>
        <button type="button" className={`tab-btn ${tab === 'notify' ? 'active' : ''}`} onClick={() => setTab('notify')}>Ma trận Thông báo</button>
        <button type="button" className={`tab-btn ${tab === 'license' ? 'active' : ''}`} onClick={() => setTab('license')}>License & Bảo mật</button>
      </div>

      {tab === 'channels' && channels && (
        <div className="form-grid">
          <div>
            <label>Kênh gửi Hợp đồng mặc định</label>
            <select value={channels.channel?.channelTypeContract || 'EMAIL'} onChange={e => setChannels(p => ({ ...p, channel: { ...p.channel, channelTypeContract: e.target.value } }))}>
              <option value="EMAIL">EMAIL</option><option value="SMS">SMS</option><option value="ZALO">ZALO</option>
            </select>
          </div>
          <div>
            <label>Kênh gửi OTP mặc định</label>
            <select value={channels.channel?.channelTypeOTP || 'EMAIL'} onChange={e => setChannels(p => ({ ...p, channel: { ...p.channel, channelTypeOTP: e.target.value } }))}>
              <option value="EMAIL">EMAIL</option><option value="SMS">SMS</option><option value="ZALO">ZALO</option>
            </select>
          </div>
          <div><label>Email gửi đi (MailFrom)</label><input value={channels.email?.mailFrom || ''} onChange={e => setChannels(p => ({ ...p, email: { ...p.email, mailFrom: e.target.value } }))} /></div>
          <div><label>Tên hiển thị Email</label><input value={channels.email?.displayNameMailFrom || ''} onChange={e => setChannels(p => ({ ...p, email: { ...p.email, displayNameMailFrom: e.target.value } }))} /></div>
          <div><label>SMS BrandName</label><input value={channels.sms?.smsBrandName || ''} onChange={e => setChannels(p => ({ ...p, sms: { ...p.sms, smsBrandName: e.target.value } }))} /></div>
          <div><label>Zalo OA ID</label><input value={channels.zalo?.zaloOAID || ''} onChange={e => setChannels(p => ({ ...p, zalo: { ...p.zalo, zaloOAID: e.target.value } }))} /></div>
          <div style={{ gridColumn: '1 / -1' }}>
            <button type="button" className="btn sm" onClick={async () => {
              try {
                await api.saveChannels({
                  channelTypeContract: channels.channel?.channelTypeContract,
                  channelTypeOTP: channels.channel?.channelTypeOTP,
                  mailFrom: channels.email?.mailFrom,
                  displayNameMailFrom: channels.email?.displayNameMailFrom,
                  smsBrandName: channels.sms?.smsBrandName,
                  zaloOAID: channels.zalo?.zaloOAID,
                })
                flash(true, 'Đã lưu cấu hình kênh gửi!')
              } catch (e) { flash(false, e.message) }
            }}>Lưu Cấu hình Kênh</button>
          </div>
        </div>
      )}

      {tab === 'groups' && (
        <div className="mc-split-grid">
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã nhóm</th><th>Tên nhóm</th></tr></thead>
              <tbody>
                {groups.map(g => (
                  <tr key={g.groupCode} className="clickable" style={selectedGroup === g.groupCode ? { background: '#eff6ff' } : undefined}
                    onClick={() => selectGroup(g.groupCode)}>
                    <td className="mono">{g.groupCode}</td>
                    <td><b>{g.groupName}</b></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <div style={{ minWidth: 0 }}>
            <div className="section-h" style={{ marginTop: 0 }}>Chức năng / Object trong nhóm {selectedGroup}</div>
            <div className="table-wrap" style={{ maxHeight: 260, overflowY: 'auto', marginBottom: 14 }}>
              <table>
                <thead><tr><th>Mã Object</th><th>Tên chức năng</th><th>Loại</th></tr></thead>
                <tbody>
                  {(groupObjData?.assignedAccesses || groupObjData?.allObjects || []).slice(0, 30).map((o, i) => (
                    <tr key={i} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ title: `Chức năng — ${o.objectName || o.so_ObjectName || o.objectCode}`, row: o })}><td className="mono">{o.objectCode || o.so_ObjectCode}</td><td>{o.objectName || o.so_ObjectName}</td><td>{o.objectType || o.so_ObjectType}</td></tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div className="section-h">Người dùng thuộc nhóm {selectedGroup}</div>
            <div className="table-wrap" style={{ maxHeight: 220, overflowY: 'auto' }}>
              <table>
                <thead><tr><th>Mã User</th><th>Họ tên</th><th>Email</th></tr></thead>
                <tbody>
                  {(groupUserData?.usersInGroup || []).map((u, i) => (
                    <tr key={i} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ title: `Tài khoản — ${u.userName || u.userCode}`, row: u })}><td className="mono">{u.userCode}</td><td>{u.userName || '—'}</td><td>{u.eMail || '—'}</td></tr>
                  ))}
                  {(!groupUserData?.usersInGroup || groupUserData.usersInGroup.length === 0) && <tr><td colSpan={3} className="center muted">Chưa có user trong nhóm.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}

      {tab === 'notify' && notifyMatrix && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Người dùng</th>
                {(notifyMatrix.notifyTypes || []).map(t => <th key={t.notifyType}>{t.notifyDesc || t.notifyType}</th>)}
              </tr>
            </thead>
            <tbody>
              {(notifyMatrix.users || []).map(u => (
                <tr key={u.userCode} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ title: `Phân quyền thông báo — ${u.userName}`, row: u })}>
                  <td><b>{u.userName}</b> <span className="mono muted">({u.userCode})</span></td>
                  {(notifyMatrix.notifyTypes || []).map(t => {
                    const m = (notifyMatrix.mappings || []).find(x => x.userCode === u.userCode && x.notifyType === t.notifyType)
                    return <td key={t.notifyType} className="center"><StatusBadge value={m?.flagNotify === '1'} /></td>
                  })}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {tab === 'license' && (
        <>
          <div className="filter-bar">
            <div className="f-item"><label>MST</label><input value={newLicense.mst} onChange={e => setNewLicense(p => ({ ...p, mst: e.target.value }))} /></div>
            <div className="f-item"><label>Gói License</label><input value={newLicense.licensePackage} onChange={e => setNewLicense(p => ({ ...p, licensePackage: e.target.value }))} /></div>
            <div className="f-item"><label>Số lượng cấp</label><input type="number" value={newLicense.totalQty} onChange={e => setNewLicense(p => ({ ...p, totalQty: Number(e.target.value) }))} /></div>
            <button type="button" className="btn sm" onClick={async () => {
              try { await api.upsertLicense(newLicense); flash(true, 'Đã cấp License!'); loadAll() } catch (e) { flash(false, e.message) }
            }}>Lưu License</button>
          </div>
          <div className="table-wrap" style={{ marginBottom: 16 }}>
            <table>
              <thead><tr><th>MST</th><th>Gói</th><th>Tổng cấp</th><th>Đã dùng</th><th>Còn lại</th><th>Trạng thái</th></tr></thead>
              <tbody>
                {licenses.map((l, i) => (
                  <tr key={i} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ title: `Hạn mức License — ${l.mst}`, row: l })}><td className="mono">{l.mst}</td><td>{l.licensePackage}</td><td>{l.totalQty}</td><td>{l.totalQtyUsed}</td><td><b>{l.qtyRemain}</b></td><td><StatusBadge value={l.flagActive} /></td></tr>
                ))}
              </tbody>
            </table>
          </div>
          <div className="section-h">Đổi mật khẩu tài khoản</div>
          <div className="filter-bar">
            <div className="f-item"><label>UserCode</label><input value={pwdForm.userCode} onChange={e => setPwdForm(p => ({ ...p, userCode: e.target.value }))} /></div>
            <div className="f-item"><label>Mật khẩu mới</label><input type="password" value={pwdForm.newPassword} onChange={e => setPwdForm(p => ({ ...p, newPassword: e.target.value }))} /></div>
            <div className="f-item"><label>Xác nhận MK</label><input type="password" value={pwdForm.confirmPassword} onChange={e => setPwdForm(p => ({ ...p, confirmPassword: e.target.value }))} /></div>
            <button type="button" className="btn sm" onClick={async () => {
              try { await api.changePassword(pwdForm); flash(true, 'Đã đổi mật khẩu thành công!') } catch (e) { flash(false, e.message) }
            }}>Đổi mật khẩu</button>
          </div>
        </>
      )}

      {detailRow && (
        <DetailDrawer
          title={detailRow.title}
          onClose={() => setDetailRow(null)}
          footer={<button type="button" className="btn gray sm" onClick={() => setDetailRow(null)}>Đóng</button>}
        >
          <DetailFieldGrid record={detailRow.row} />
        </DetailDrawer>
      )}
    </div>
  )
}
