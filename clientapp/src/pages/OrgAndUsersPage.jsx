import React, { useEffect, useState } from 'react'
import { api, exportRowsToCsv, exportTablePdf, exportTableXlsx } from '../api'
import { DetailDrawer, DetailFieldGrid, Flash, Modal, Pager, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

export default function OrgAndUsersPage() {
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(15)
  const [kw, setKw] = useState('')
  const [modal, setModal] = useState(null)
  const [signModal, setSignModal] = useState(null)
  const [detail, setDetail] = useState(null)
  const [newOrgName, setNewOrgName] = useState('')
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const load = async (p = page, q = kw, ps = pageSize) => {
    try {
      const r = await api.orgBranches({ name: q, page: p, pageSize: ps })
      setRows(r.items || []); setTotal(r.totalCount ?? 0)
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => { load(page, kw, pageSize) }, [page, pageSize])

  const buildOrgPayload = () => ({
    title: 'Danh sách Chi nhánh, Tổ chức & Cấu hình Chữ ký số',
    subtitle: `Tổng ${total} chi nhánh / đơn vị`,
    fileName: 'ChiNhanhChungThuSo',
    columns: [
      { key: 'mst', label: 'MST' },
      { key: 'nntFullName', label: 'Tên đơn vị / Chi nhánh' },
      { key: 'contactName', label: 'Người đại diện' },
      { key: 'contactEmail', label: 'Email' },
      { key: 'signType', label: 'Kiểu CKS' },
      { key: 'flagActive', label: 'Hoạt động' },
    ],
    rows: rows.map(b => ({ ...b, contactName: b.presentBy || b.contactName || '' })),
  })

  useVinaPageExport({
    title: 'Đơn vị & Chứng thư số',
    onExcel: () => exportTableXlsx(buildOrgPayload()),
    onPdf: () => exportTablePdf(buildOrgPayload()),
  }, [rows, total])

  const saveBranch = async (e) => {
    e.preventDefault()
    try {
      if (modal.id) await api.updateOrgBranch(modal.id, modal)
      else await api.createOrgBranch(modal)
      setModal(null); flash(true, 'Đã lưu chi nhánh / đơn vị!'); load(page, kw)
    } catch (err) { flash(false, err.message) }
  }

  const saveSignCfg = async (e) => {
    e.preventDefault()
    try {
      await api.saveOrgSignConfig(signModal.branchId, signModal)
      setSignModal(null); flash(true, 'Đã lưu cấu hình chữ ký số!'); load(page, kw)
    } catch (err) { flash(false, err.message) }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Chi nhánh, Tổ chức &amp; Cấu hình Chữ ký số</h1>
            <div className="muted">Quản lý đơn vị phát hành hợp đồng, chứng thư số USB Token / Server CA / Remote CA.</div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={() => exportRowsToCsv('ChiNhanhCKS', rows)}>Xuất CSV</button>
            <button type="button" className="btn sm" onClick={() => setModal({
              mst: '', nntFullName: '', nntShortName: '', nntAddress: '', contactName: '', contactEmail: '', contactPhone: '', signType: 'USBTOKEN', flagActive: true
            })}>+ Thêm Chi nhánh</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item" style={{ flex: 1 }}>
            <label>Tên chi nhánh / MST</label>
            <input value={kw} onChange={e => setKw(e.target.value)} onKeyDown={e => e.key === 'Enter' && (setPage(0), load(0, kw))} />
          </div>
          <button type="button" className="btn sm" onClick={() => { setPage(0); load(0, kw) }}>Tìm kiếm</button>
          <div className="f-item" style={{ minWidth: 220 }}>
            <label>Đăng ký Tenant Org mới</label>
            <div className="picker-box">
              <input value={newOrgName} placeholder="Tên tổ chức mới..." onChange={e => setNewOrgName(e.target.value)} />
              <button type="button" className="btn ghost sm" onClick={async () => {
                if (!newOrgName.trim()) return
                try {
                  const r = await api.registerOrg(newOrgName)
                  setNewOrgName('')
                  flash(true, `Đã đăng ký Org #${r.orgId} (ApiKey: ${r.apiKey})`)
                } catch (e) { flash(false, e.message) }
              }}>Tạo Org</button>
            </div>
          </div>
        </div>

        <div className="table-wrap">
          <table>
            <thead><tr><th>MST</th><th>Tên đơn vị / Chi nhánh</th><th>Người đại diện</th><th>Email</th><th>Kiểu CKS</th><th>Số cấu hình CKS</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
            <tbody>
              {rows.map(b => (
                <tr key={b.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetail(b)}>
                  <td className="mono">{b.mst}</td>
                  <td><b>{b.nntFullName}</b></td>
                  <td>{b.presentBy || b.contactName || '—'}</td>
                  <td>{b.contactEmail || '—'}</td>
                  <td><span className="pill">{b.signType || 'USBTOKEN'}</span></td>
                  <td className="center">{b.signConfigs?.length || 0}</td>
                  <td><StatusBadge value={b.flagActive} /></td>
                  <td onClick={e => e.stopPropagation()}>
                    <div className="row">
                      <button type="button" className="btn ghost xs" onClick={() => setModal({ ...b })}>Sửa</button>
                      <button type="button" className="btn ghost xs" onClick={() => setSignModal({ branchId: b.id, signType: b.signType || 'USBTOKEN', caNumber: '', caOrg: '', flagActive: true })}>+ CKS</button>
                      <button type="button" className="btn gray xs" onClick={async () => { await api.setOrgBranchActive(b.id, !b.flagActive); load(page, kw) }}>
                        {b.flagActive ? 'Ngưng' : 'Kích hoạt'}
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
              {rows.length === 0 && <tr><td colSpan={8} className="center muted">Chưa có chi nhánh.</td></tr>}
            </tbody>
          </table>
        </div>
        <Pager page={page} pageSize={pageSize} total={total} onPage={setPage} onPageSize={sz => { setPage(0); setPageSize(sz) }} />
      </div>

      {modal && (
        <Modal title={modal.id ? `Sửa Chi nhánh — ${modal.mst}` : 'Thêm Chi nhánh mới'} size="wide" onClose={() => setModal(null)}
          footer={<><button type="button" className="btn gray" onClick={() => setModal(null)}>Hủy</button><button type="submit" form="org-form" className="btn">Lưu chi nhánh</button></>}>
          <form id="org-form" onSubmit={saveBranch} className="form-grid">
            <div><label>Mã số thuế (MST) *</label><input required value={modal.mst || ''} onChange={e => setModal(p => ({ ...p, mst: e.target.value }))} /></div>
            <div><label>Tên đầy đủ *</label><input required value={modal.nntFullName || ''} onChange={e => setModal(p => ({ ...p, nntFullName: e.target.value }))} /></div>
            <div><label>Tên viết tắt</label><input value={modal.nntShortName || ''} onChange={e => setModal(p => ({ ...p, nntShortName: e.target.value }))} /></div>
            <div><label>Người đại diện</label><input value={modal.presentBy || ''} onChange={e => setModal(p => ({ ...p, presentBy: e.target.value }))} /></div>
            <div><label>Email liên hệ</label><input value={modal.contactEmail || ''} onChange={e => setModal(p => ({ ...p, contactEmail: e.target.value }))} /></div>
            <div><label>SĐT liên hệ</label><input value={modal.contactPhone || ''} onChange={e => setModal(p => ({ ...p, contactPhone: e.target.value }))} /></div>
            <div><label>Kiểu CKS mặc định</label>
              <select value={modal.signType || 'USBTOKEN'} onChange={e => setModal(p => ({ ...p, signType: e.target.value }))}>
                <option value="USBTOKEN">USBTOKEN</option><option value="SERVER">SERVER</option><option value="REMOTE">REMOTE</option>
              </select>
            </div>
            <div><label>Địa chỉ</label><input value={modal.nntAddress || ''} onChange={e => setModal(p => ({ ...p, nntAddress: e.target.value }))} /></div>
          </form>
        </Modal>
      )}

      {signModal && (
        <Modal title="Thêm cấu hình Chữ ký số" onClose={() => setSignModal(null)}
          footer={<><button type="button" className="btn gray" onClick={() => setSignModal(null)}>Hủy</button><button type="submit" form="cks-form" className="btn">Lưu cấu hình CKS</button></>}>
          <form id="cks-form" onSubmit={saveSignCfg} className="form-grid">
            <div><label>Loại chữ ký</label>
              <select value={signModal.signType} onChange={e => setSignModal(p => ({ ...p, signType: e.target.value }))}>
                <option value="USBTOKEN">USBTOKEN</option><option value="SERVER">SERVER</option><option value="REMOTE">REMOTE</option>
              </select>
            </div>
            <div><label>{signModal.signType === 'USBTOKEN' ? 'Số serial chứng thư số *' : 'Số serial chứng thư số'}</label><input required={signModal.signType === 'USBTOKEN'} value={signModal.caNumber || ''} onChange={e => setSignModal(p => ({ ...p, caNumber: e.target.value }))} /></div>
            <div><label>Tổ chức cấp CA</label><input value={signModal.caOrg || ''} onChange={e => setSignModal(p => ({ ...p, caOrg: e.target.value }))} /></div>
            {signModal.signType === 'SERVER' && (
              <>
                <div><label>Đường dẫn file chứng thư PFX *</label><input required value={signModal.serverSignFilePath || ''} onChange={e => setSignModal(p => ({ ...p, serverSignFilePath: e.target.value }))} /></div>
                <div><label>Mật khẩu chứng thư *</label><input required type="password" autoComplete="new-password" value={signModal.serverSignPassword || ''} onChange={e => setSignModal(p => ({ ...p, serverSignPassword: e.target.value }))} /></div>
              </>
            )}
            {signModal.signType === 'REMOTE' && (
              <div><label>Mã nhà cung cấp ký từ xa * (VD: EFY / VNPT / VIETTEL)</label><input required placeholder="EFY / VNPT / VIETTEL" value={signModal.supplierCode || ''} onChange={e => setSignModal(p => ({ ...p, supplierCode: e.target.value }))} /></div>
            )}
            <div><label>{signModal.signType === 'REMOTE' ? 'Remote Agreement UUID *' : 'Remote Agreement UUID'}</label><input required={signModal.signType === 'REMOTE'} value={signModal.remoteSignAgreementUUID || ''} onChange={e => setSignModal(p => ({ ...p, remoteSignAgreementUUID: e.target.value }))} /></div>
          </form>
        </Modal>
      )}

      {detail && (
        <DetailDrawer
          title={`${detail.mst} — ${detail.nntFullName}`}
          subtitle={`Phương thức CKS mặc định: ${detail.signType || 'USBTOKEN'}`}
          onClose={() => setDetail(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setDetail(null)}>Đóng</button>
              <button type="button" className="btn ghost sm" onClick={() => { const b = detail; setDetail(null); setSignModal({ branchId: b.id, signType: b.signType || 'USBTOKEN', caNumber: '', caOrg: '', flagActive: true }) }}>+ Thêm CKS</button>
              <button type="button" className="btn sm" onClick={() => { const b = detail; setDetail(null); setModal({ ...b }) }}>Chỉnh sửa</button>
            </>
          }
        >
          <DetailFieldGrid record={detail} />
          {(detail.signConfigs || []).length > 0 && (
            <>
              <div className="section-h">Cấu hình Chữ ký số ({detail.signConfigs.length})</div>
              <div className="table-wrap">
                <table>
                  <thead><tr><th>Loại</th><th>Serial CA</th><th>Tổ chức cấp</th><th>Trạng thái</th></tr></thead>
                  <tbody>
                    {detail.signConfigs.map((sc, i) => (
                      <tr key={i}><td>{sc.signType}</td><td className="mono">{sc.caNumber || '—'}</td><td>{sc.caOrg || '—'}</td><td><StatusBadge value={sc.flagActive} /></td></tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </>
          )}
        </DetailDrawer>
      )}
    </div>
  )
}
