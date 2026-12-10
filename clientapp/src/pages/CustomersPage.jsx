import React, { useEffect, useState } from 'react'
import { api, exportRowsToCsv, exportTablePdf, exportTableXlsx } from '../api'
import { DetailDrawer, DetailFieldGrid, Flash, Modal, Pager, PickerField, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

const emptyCust = {
  customerCode: '',
  customerName: '',
  customerType: 'TOCHUC',
  customerGrpCode: '',
  customerSourceCode: '',
  mst: '',
  customerEmail: '',
  customerPhoneNo: '',
  customerAddress: '',
  representName: '',
  representPosition: '',
  bankName: '',
  bankAccountNo: '',
  flagDealer: false,
  flagSupplier: false,
  flagEndUser: true,
  flagActive: true,
}

export default function CustomersPage() {
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(15)
  const [kw, setKw] = useState('')
  const [modal, setModal] = useState(null)
  const [detail, setDetail] = useState(null)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const load = async (p = page, q = kw, ps = pageSize) => {
    try {
      const r = await api.customers({ keyword: q, page: p, pageSize: ps })
      setRows(r.items || []); setTotal(r.totalCount ?? 0)
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => { load(page, kw, pageSize) }, [page, pageSize])

  const buildCustomersPayload = () => ({
    title: 'Danh sách Đối tác & Khách hàng',
    subtitle: `Từ khóa: ${kw || 'Tất cả'} · Tổng ${total} đối tác`,
    fileName: 'DoiTacKhachHang',
    columns: [
      { key: 'customerCode', label: 'Mã KH' },
      { key: 'customerName', label: 'Tên đối tác / Khách hàng' },
      { key: 'customerType', label: 'Loại' },
      { key: 'mst', label: 'MST / CCCD' },
      { key: 'customerEmail', label: 'Email' },
      { key: 'customerPhoneNo', label: 'SĐT' },
      { key: 'representName', label: 'Người đại diện' },
      { key: 'flagActive', label: 'Hoạt động' },
    ],
    rows: rows.map(c => ({ ...c, mst: c.mst || c.taxCode || '' })),
  })

  useVinaPageExport({
    title: 'Đối tác & Khách hàng',
    onExcel: () => exportTableXlsx(buildCustomersPayload()),
    onPdf: () => exportTablePdf(buildCustomersPayload()),
  }, [rows, total, kw])

  const save = async (e) => {
    e.preventDefault()
    try {
      if (modal.id) await api.updateCustomer(modal.id, modal)
      else await api.createCustomer(modal)
      setModal(null)
      flash(true, 'Đã lưu thông tin đối tác / khách hàng!')
      load(page, kw)
    } catch (err) { flash(false, err.message) }
  }

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Quản lý Đối tác &amp; Khách hàng</h1>
          <div className="muted">Quản lý hồ sơ khách hàng, MST, đại diện pháp luật, tài khoản ngân hàng &amp; phân loại đối tác.</div>
        </div>
        <div className="row">
          <button type="button" className="btn ghost sm" onClick={() => exportRowsToCsv('KhachHangDoiTac', rows)}>Xuất CSV</button>
          <button type="button" className="btn sm" onClick={() => setModal({ ...emptyCust })}>+ Thêm Đối tác / KH</button>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="filter-bar">
        <div className="f-item" style={{ flex: 1 }}>
          <label>Mã / Tên / MST / Email / SĐT</label>
          <input value={kw} onChange={e => setKw(e.target.value)} onKeyDown={e => e.key === 'Enter' && (setPage(0), load(0, kw))} />
        </div>
        <button type="button" className="btn sm" onClick={() => { setPage(0); load(0, kw) }}>Tìm kiếm</button>
        <button type="button" className="btn gray sm" onClick={() => { setKw(''); setPage(0); load(0, '') }}>Làm mới</button>
      </div>

      <div className="table-wrap">
        <table>
          <thead><tr><th>Mã KH</th><th>Tên đối tác / Khách hàng</th><th>Loại</th><th>MST / CCCD</th><th>Email</th><th>SĐT</th><th>Người đại diện</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
          <tbody>
            {rows.map(c => (
              <tr key={c.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetail(c)}>
                <td className="mono">{c.customerCode}</td>
                <td><b>{c.customerName}</b></td>
                <td>{c.customerType}</td>
                <td className="mono">{c.mst || c.taxCode || '—'}</td>
                <td>{c.customerEmail || '—'}</td>
                <td>{c.customerPhoneNo || c.customerMobilePhone || '—'}</td>
                <td>{c.representName || '—'}</td>
                <td><StatusBadge value={c.flagActive} /></td>
                <td onClick={e => e.stopPropagation()}>
                  <div className="row">
                    <button type="button" className="btn ghost xs" onClick={() => setModal({ ...c })}>Sửa</button>
                    <button type="button" className="btn danger xs" onClick={async () => { await api.deleteCustomers([c.id]); flash(true, 'Đã xóa khách hàng!'); load(page, kw) }}>Xóa</button>
                  </div>
                </td>
              </tr>
            ))}
            {rows.length === 0 && <tr><td colSpan={9} className="center muted">Chưa có khách hàng.</td></tr>}
          </tbody>
        </table>
      </div>
      <Pager page={page} pageSize={pageSize} total={total} onPage={setPage} onPageSize={sz => { setPage(0); setPageSize(sz) }} />

      {modal && (
        <Modal title={modal.id ? `Cập nhật Đối tác — ${modal.customerCode}` : 'Thêm mới Đối tác / Khách hàng'} size="wide" onClose={() => setModal(null)}
          footer={<><button type="button" className="btn gray" onClick={() => setModal(null)}>Hủy</button><button type="submit" form="cust-form" className="btn">Lưu khách hàng</button></>}>
          <form id="cust-form" onSubmit={save}>
            <div className="form-grid">
              <div><label>Mã khách hàng (tự sinh nếu trống)</label><input value={modal.customerCode || ''} onChange={e => setModal(p => ({ ...p, customerCode: e.target.value }))} /></div>
              <div><label>Tên khách hàng / Đối tác *</label><input required value={modal.customerName || ''} onChange={e => setModal(p => ({ ...p, customerName: e.target.value }))} /></div>
              <div><label>Loại đối tượng</label>
                <select value={modal.customerType || 'TOCHUC'} onChange={e => setModal(p => ({ ...p, customerType: e.target.value }))}>
                  <option value="TOCHUC">Tổ chức (TOCHUC)</option>
                  <option value="CANHAN">Cá nhân (CANHAN)</option>
                </select>
              </div>
              <div><label>Mã số thuế / CCCD</label><input value={modal.mst || ''} onChange={e => setModal(p => ({ ...p, mst: e.target.value, taxCode: e.target.value }))} /></div>
              <div><label>Email</label><input value={modal.customerEmail || ''} onChange={e => setModal(p => ({ ...p, customerEmail: e.target.value }))} /></div>
              <div><label>Số điện thoại</label><input value={modal.customerPhoneNo || ''} onChange={e => setModal(p => ({ ...p, customerPhoneNo: e.target.value }))} /></div>
              <PickerField label="Nhóm KH" type="customerGroup" value={modal.customerGrpCode || ''} onChange={v => setModal(p => ({ ...p, customerGrpCode: v }))} />
              <PickerField label="Nguồn KH" type="customerSource" value={modal.customerSourceCode || ''} onChange={v => setModal(p => ({ ...p, customerSourceCode: v }))} />
              <PickerField label="Tỉnh / TP" type="province" value={modal.provinceCode || ''} onChange={v => setModal(p => ({ ...p, provinceCode: v }))} />
              <PickerField label="Khu vực" type="area" value={modal.areaCode || ''} onChange={v => setModal(p => ({ ...p, areaCode: v }))} />
              <div><label>Người đại diện</label><input value={modal.representName || ''} onChange={e => setModal(p => ({ ...p, representName: e.target.value }))} /></div>
              <div><label>Chức vụ đại diện</label><input value={modal.representPosition || ''} onChange={e => setModal(p => ({ ...p, representPosition: e.target.value }))} /></div>
              <div><label>Ngân hàng</label><input value={modal.bankName || ''} onChange={e => setModal(p => ({ ...p, bankName: e.target.value }))} /></div>
              <div><label>Số tài khoản</label><input value={modal.bankAccountNo || ''} onChange={e => setModal(p => ({ ...p, bankAccountNo: e.target.value }))} /></div>
            </div>
            <div><label>Địa chỉ</label><input value={modal.customerAddress || ''} onChange={e => setModal(p => ({ ...p, customerAddress: e.target.value }))} /></div>
            <div className="row" style={{ gap: 16, marginTop: 10 }}>
              <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0 }}><input type="checkbox" checked={Boolean(modal.flagDealer)} onChange={e => setModal(p => ({ ...p, flagDealer: e.target.checked }))} /> Đại lý</label>
              <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0 }}><input type="checkbox" checked={Boolean(modal.flagSupplier)} onChange={e => setModal(p => ({ ...p, flagSupplier: e.target.checked }))} /> Nhà cung cấp</label>
              <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0 }}><input type="checkbox" checked={Boolean(modal.flagEndUser)} onChange={e => setModal(p => ({ ...p, flagEndUser: e.target.checked }))} /> Khách lẻ</label>
              <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0 }}><input type="checkbox" checked={modal.flagActive ?? true} onChange={e => setModal(p => ({ ...p, flagActive: e.target.checked }))} /> Hoạt động</label>
            </div>
          </form>
        </Modal>
      )}

      {detail && (
        <DetailDrawer
          title={`${detail.customerCode} — ${detail.customerName}`}
          subtitle={`MST/CCCD: ${detail.mst || detail.taxCode || '—'} · Loại: ${detail.customerType || 'TOCHUC'}`}
          onClose={() => setDetail(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setDetail(null)}>Đóng</button>
              <button type="button" className="btn sm" onClick={() => { const r = detail; setDetail(null); setModal({ ...r }) }}>Chỉnh sửa hồ sơ</button>
            </>
          }
        >
          <DetailFieldGrid record={detail} />
        </DetailDrawer>
      )}
    </div>
  )
}
