import React, { useEffect, useState } from 'react'
import { NavLink, useNavigate } from 'react-router-dom'
import { api, exportTablePdf, exportTableXlsx, fmtMoney, partyImportTemplateXlsxUrl } from '../api'
import { DetailDrawer, DetailFieldGrid, Flash, Modal, Pager, PickerField, PopupPickerModal, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

export default function ContractPartiesPage() {
  const nav = useNavigate()
  const [filters, setFilters] = useState({ contractCode: '', keyword: '', status: '' })
  const [items, setItems] = useState([])
  const [users, setUsers] = useState([])
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(15)
  const [editModal, setEditModal] = useState(null)
  const [detailRow, setDetailRow] = useState(null)
  const [assignModal, setAssignModal] = useState(false)
  const [assignContractCode, setAssignContractCode] = useState('')
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const load = async (f = filters) => {
    try {
      const r = await api.contractParties(f)
      setItems(r.items || []); setUsers(r.users || [])
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => { load() }, [])

  const buildPartyExportPayload = () => ({
    title: 'Danh sách Các bên tham gia & Người ký Hợp đồng',
    subtitle: `Tổng ${items.length} bên tham gia`,
    fileName: 'CacBenKyKet',
    columns: [
      { key: 'contractCode', label: 'Mã HĐ' },
      { key: 'partyCode', label: 'Mã Bên' },
      { key: 'partyName', label: 'Tên bên' },
      { key: 'mst', label: 'MST' },
      { key: 'customerEmail', label: 'Email' },
      { key: 'role', label: 'Vai trò' },
      { key: 'valContract', label: 'Giá trị' },
      { key: 'contractPartyStatus', label: 'Trạng thái' },
    ],
    rows: items.map(it => ({ ...it, partyName: it.partyName || it.customerName || '' })),
  })

  useVinaPageExport({
    title: 'Các bên ký kết Hợp đồng',
    onExcel: () => exportTableXlsx(buildPartyExportPayload()),
    onPdf: () => exportTablePdf(buildPartyExportPayload()),
  }, [items])

  const saveParty = async (e) => {
    e.preventDefault()
    try {
      if (editModal.id) await api.updateContractParty(editModal.id, editModal)
      else await api.createContractParty(editModal)
      setEditModal(null)
      flash(true, 'Đã lưu thông tin bên tham gia!')
      load()
    } catch (err) { flash(false, err.message) }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Quản lý Các bên tham gia &amp; Người ký</h1>
            <div className="muted">Quản lý danh sách bên ký, phân công đối tác &amp; theo dõi trạng thái ký từng bên.</div>
          </div>
          <div className="row">
            <a className="btn ghost sm" href={partyImportTemplateXlsxUrl()} download>Tải Mẫu Import (.xlsx)</a>
            <NavLink className="btn ghost sm" to="/service-templates">Import từ Excel</NavLink>
            <button type="button" className="btn ghost sm" onClick={() => setAssignModal(true)}>Gán Khách hàng vào HĐ</button>
            <button type="button" className="btn sm" onClick={() => setEditModal({ contractCode: filters.contractCode, partyName: '', role: 'PartyB', mst: '', customerEmail: '', customerPhoneNo: '' })}>+ Thêm bên tham gia</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item" style={{ minWidth: 200 }}>
            <PickerField label="Mã hợp đồng" type="contract" value={filters.contractCode}
              onChange={v => setFilters(p => ({ ...p, contractCode: v }))}
              onPickRow={c => setFilters(p => ({ ...p, contractCode: c.code }))} />
          </div>
          <div className="f-item">
            <label>Từ khóa</label>
            <input value={filters.keyword} onChange={e => setFilters(p => ({ ...p, keyword: e.target.value }))} />
          </div>
          <button type="button" className="btn sm" onClick={() => load(filters)}>Tìm kiếm</button>
          <button type="button" className="btn gray sm" onClick={() => { const b = { contractCode: '', keyword: '', status: '' }; setFilters(b); load(b) }}>Làm mới</button>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr><th>Mã HĐ</th><th>Mã Bên</th><th>Tên bên / Khách hàng</th><th>MST</th><th>Email</th><th>Vai trò</th><th className="right">Giá trị</th><th>Trạng thái</th><th>Thao tác</th></tr>
            </thead>
            <tbody>
              {items.slice(page * pageSize, (page + 1) * pageSize).map(it => (
                <tr key={it.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ type: 'party', title: `Bên tham gia — ${it.partyName || it.customerName}`, row: it })}>
                  <td className="mono">{it.contractCode}</td>
                  <td className="mono">{it.partyCode}</td>
                  <td><b>{it.partyName || it.customerName}</b></td>
                  <td className="mono">{it.mst || '—'}</td>
                  <td>{it.customerEmail || '—'}</td>
                  <td>{it.role}</td>
                  <td className="right">{fmtMoney(it.valContract)}</td>
                  <td><StatusBadge value={it.contractPartyStatus || 'PENDING'} /></td>
                  <td onClick={e => e.stopPropagation()}>
                    <div className="row">
                      <button type="button" className="btn ghost xs" onClick={() => setEditModal({ ...it })}>Sửa</button>
                      <button type="button" className="btn danger xs" onClick={async () => { await api.deleteContractParty(it.id); flash(true, 'Đã xóa bên!'); load() }}>Xóa</button>
                    </div>
                  </td>
                </tr>
              ))}
              {items.length === 0 && <tr><td colSpan={9} className="center muted">Không có dữ liệu bên tham gia.</td></tr>}
            </tbody>
          </table>
        </div>
        <Pager page={page} pageSize={pageSize} total={items.length} onPage={setPage} onPageSize={sz => { setPage(0); setPageSize(sz) }} />
      </div>

      {users.length > 0 && (
        <div className="card">
          <h2 className="card-title">Danh sách Người ký theo các bên ({users.length})</h2>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã HĐ</th><th>Mã Bên</th><th>Mã Người ký</th><th>Họ tên</th><th>Email</th><th>SĐT</th><th>Trạng thái</th></tr></thead>
              <tbody>
                {users.map(u => (
                  <tr key={u.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ type: 'signer', title: `Người ký — ${u.userNameSign}`, row: u })}>
                    <td className="mono">{u.contractCode}</td>
                    <td className="mono">{u.partyCode}</td>
                    <td className="mono">{u.userCodeSign}</td>
                    <td>{u.userNameSign}</td>
                    <td>{u.userEmail || '—'}</td>
                    <td>{u.userPhone || '—'}</td>
                    <td><StatusBadge value={u.userSignSatus || 'PENDING'} /></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {editModal && (
        <Modal title={editModal.id ? 'Cập nhật Bên tham gia' : 'Thêm Bên tham gia'} onClose={() => setEditModal(null)}
          footer={<><button type="button" className="btn gray" onClick={() => setEditModal(null)}>Hủy</button><button type="submit" form="party-form" className="btn">Lưu</button></>}>
          <form id="party-form" onSubmit={saveParty} className="form-grid">
            <PickerField label="Mã Hợp đồng" type="contract" value={editModal.contractCode || ''} required
              onChange={v => setEditModal(p => ({ ...p, contractCode: v }))}
              onPickRow={c => setEditModal(p => ({ ...p, contractCode: c.code }))} />
            <PickerField label="Chọn Khách hàng" type="customer" value={editModal.customerCode || ''}
              onChange={v => setEditModal(p => ({ ...p, customerCode: v }))}
              onPickRow={c => setEditModal(p => ({ ...p, customerCodeSys: c.customerCodeSys, customerCode: c.customerCode, partyName: c.customerName, customerName: c.customerName, mst: c.mst, customerEmail: c.customerEmail, customerPhoneNo: c.customerPhoneNo }))} />
            <div><label>Tên bên *</label><input required value={editModal.partyName || ''} onChange={e => setEditModal(p => ({ ...p, partyName: e.target.value, customerName: e.target.value }))} /></div>
            <div><label>MST</label><input value={editModal.mst || ''} onChange={e => setEditModal(p => ({ ...p, mst: e.target.value }))} /></div>
            <div><label>Email</label><input value={editModal.customerEmail || ''} onChange={e => setEditModal(p => ({ ...p, customerEmail: e.target.value }))} /></div>
            <div><label>SĐT</label><input value={editModal.customerPhoneNo || ''} onChange={e => setEditModal(p => ({ ...p, customerPhoneNo: e.target.value }))} /></div>
          </form>
        </Modal>
      )}

      {assignModal && (
        <PopupPickerModal
          type="customer"
          multi
          title="Chọn Khách hàng gán vào Hợp đồng"
          onClose={() => setAssignModal(false)}
          onSelect={async (list) => {
            const code = assignContractCode || filters.contractCode
            if (!code) return flash(false, 'Hãy nhập hoặc chọn Mã hợp đồng ở bộ lọc trước khi gán!')
            try {
              await api.assignCustomer({ contractCode: code, ctLevel: 2, partyCode: 'PARTY_B', customerCodeSysList: list.map(x => x.customerCodeSys) })
              flash(true, `Đã gán ${list.length} khách hàng vào HĐ ${code}!`)
              load()
            } catch (e) { flash(false, e.message) }
          }}
        />
      )}

      {detailRow && (
        <DetailDrawer
          title={detailRow.title}
          subtitle={`Hợp đồng: ${detailRow.row.contractCode || '—'}`}
          onClose={() => setDetailRow(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setDetailRow(null)}>Đóng</button>
              {(detailRow.row.userToken || detailRow.row.contractCode) && (
                <button type="button" className="btn ghost sm" onClick={() => {
                  const tok = detailRow.row.userToken || detailRow.row.contractCode
                  setDetailRow(null)
                  nav(`/esign-portal?token=${encodeURIComponent(tok)}`)
                }}>Mở Cổng Ký</button>
              )}
              {detailRow.type === 'party' && (
                <button type="button" className="btn sm" onClick={() => { const r = detailRow.row; setDetailRow(null); setEditModal({ ...r }) }}>Chỉnh sửa</button>
              )}
            </>
          }
        >
          <DetailFieldGrid record={detailRow.row} />
        </DetailDrawer>
      )}
    </div>
  )
}
