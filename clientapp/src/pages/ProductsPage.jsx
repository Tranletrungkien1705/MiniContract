import React, { useEffect, useState } from 'react'
import { api, exportRowsToCsv, exportTablePdf, exportTableXlsx, fmtMoney } from '../api'
import { DetailDrawer, DetailFieldGrid, Flash, Modal, Pager, PickerField, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

export default function ProductsPage() {
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(15)
  const [kw, setKw] = useState('')
  const [lookups, setLookups] = useState(null)
  const [modal, setModal] = useState(null)
  const [bomModal, setBomModal] = useState(null)
  const [detail, setDetail] = useState(null)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const load = async (p = page, q = kw, ps = pageSize) => {
    try {
      const r = await api.products({ keyword: q, page: p, pageSize: ps })
      setRows(r.items || []); setTotal(r.totalCount ?? 0)
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => {
    api.productLookups().then(setLookups).catch(() => {})
    load(page, kw, pageSize)
  }, [page, pageSize])

  const buildProductsPayload = () => ({
    title: 'Danh mục Hàng hóa & Định mức Thành phần',
    subtitle: `Từ khóa: ${kw || 'Tất cả'} · Tổng ${total} mặt hàng`,
    fileName: 'HangHoaDinhMuc',
    columns: [
      { key: 'productCodeUser', label: 'Mã HH' },
      { key: 'productName', label: 'Tên hàng hóa' },
      { key: 'productTypeName', label: 'Loại' },
      { key: 'productGrpName', label: 'Nhóm' },
      { key: 'unitCode', label: 'ĐVT' },
      { key: 'upSell', label: 'Giá bán' },
      { key: 'vatRateCode', label: 'VAT %' },
      { key: 'flagActive', label: 'Trạng thái' },
    ],
    rows: rows.map(p => ({ ...p, productCodeUser: p.productCodeUser || p.productCode })),
  })

  useVinaPageExport({
    title: 'Hàng hóa & Định mức',
    onExcel: () => exportTableXlsx(buildProductsPayload()),
    onPdf: () => exportTablePdf(buildProductsPayload()),
  }, [rows, total, kw])

  const save = async (e) => {
    e.preventDefault()
    try {
      const payload = {
        ...modal,
        upBuy: Number(modal.upBuy || 0),
        upSell: Number(modal.upSell || 0),
        valConvert: Number(modal.valConvert || 1),
      }
      if (modal.id) await api.updateProduct(modal.id, payload)
      else await api.createProduct(payload)
      setModal(null)
      flash(true, 'Đã lưu hàng hóa!')
      load(page, kw)
    } catch (err) { flash(false, err.message) }
  }

  const openBom = async (p) => {
    try {
      const b = await api.getBom(p.id)
      setBomModal({ id: p.id, name: p.productName, items: b.items || [] })
    } catch (e) { flash(false, e.message) }
  }

  const saveBom = async () => {
    try {
      await api.saveBom(bomModal.id, bomModal.items.map(x => ({
        productCode: x.productCode,
        qty: Number(x.qty || 1),
        upBuy: Number(x.upBuy || 0),
        upSell: Number(x.upSell || 0),
      })))
      setBomModal(null)
      flash(true, 'Đã lưu định mức BOM!')
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Quản lý Hàng hóa &amp; Định mức Thành phần</h1>
          <div className="muted">Quản lý danh mục hàng hóa/dịch vụ, đơn giá, thuế VAT &amp; cấu trúc định mức đa dòng.</div>
        </div>
        <div className="row">
          <button type="button" className="btn ghost sm" onClick={() => exportRowsToCsv('HangHoaDichVu', rows)}>Xuất CSV</button>
          <button type="button" className="btn sm" onClick={() => setModal({
            productCodeUser: '', productName: '', productType: lookups?.types?.[0]?.productType || 'PRODUCT',
            productGrpCode: lookups?.groups?.[0]?.productGrpCode || 'GRP01', unitCode: 'Cái', upBuy: 0, upSell: 0, vatRateCode: '10', flagActive: true
          })}>+ Thêm Hàng hóa</button>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="filter-bar">
        <div className="f-item" style={{ flex: 1 }}>
          <label>Mã / Tên hàng hóa</label>
          <input value={kw} onChange={e => setKw(e.target.value)} onKeyDown={e => e.key === 'Enter' && (setPage(0), load(0, kw))} />
        </div>
        <button type="button" className="btn sm" onClick={() => { setPage(0); load(0, kw) }}>Tìm kiếm</button>
      </div>

      <div className="table-wrap">
        <table>
          <thead><tr><th>Mã HH</th><th>Tên hàng hóa</th><th>Loại</th><th>Nhóm</th><th>ĐVT</th><th className="right">Giá bán</th><th>VAT</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
          <tbody>
            {rows.map(p => (
              <tr key={p.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetail(p)}>
                <td className="mono">{p.productCodeUser || p.productCode}</td>
                <td><b>{p.productName}</b></td>
                <td>{p.productTypeName || p.productType}</td>
                <td>{p.productGrpName || p.productGrpCode}</td>
                <td>{p.unitCode || '—'}</td>
                <td className="right">{fmtMoney(p.upSell)}</td>
                <td>{p.vatRateCode || '—'}%</td>
                <td><StatusBadge value={p.flagActive} /></td>
                <td onClick={e => e.stopPropagation()}>
                  <div className="row">
                    <button type="button" className="btn ghost xs" onClick={() => setModal({ ...p })}>Sửa</button>
                    <button type="button" className="btn ghost xs" onClick={() => openBom(p)}>BOM</button>
                    <button type="button" className="btn danger xs" onClick={async () => { await api.deleteProducts([p.id]); flash(true, 'Đã xóa hàng hóa!'); load(page, kw) }}>Xóa</button>
                  </div>
                </td>
              </tr>
            ))}
            {rows.length === 0 && <tr><td colSpan={9} className="center muted">Chưa có hàng hóa.</td></tr>}
          </tbody>
        </table>
      </div>
      <Pager page={page} pageSize={pageSize} total={total} onPage={setPage} onPageSize={sz => { setPage(0); setPageSize(sz) }} />

      {modal && (
        <Modal title={modal.id ? `Sửa Hàng hóa — ${modal.productCodeUser}` : 'Thêm mới Hàng hóa'} size="wide" onClose={() => setModal(null)}
          footer={<><button type="button" className="btn gray" onClick={() => setModal(null)}>Hủy</button><button type="submit" form="prd-form" className="btn">Lưu hàng hóa</button></>}>
          <form id="prd-form" onSubmit={save} className="form-grid">
            <div><label>Mã hàng hóa *</label><input required value={modal.productCodeUser || ''} onChange={e => setModal(p => ({ ...p, productCodeUser: e.target.value }))} /></div>
            <div><label>Tên hàng hóa *</label><input required value={modal.productName || ''} onChange={e => setModal(p => ({ ...p, productName: e.target.value }))} /></div>
            <div><label>Nhóm hàng</label>
              <select value={modal.productGrpCode || ''} onChange={e => setModal(p => ({ ...p, productGrpCode: e.target.value }))}>
                {(lookups?.groups || []).map(g => <option key={g.productGrpCode} value={g.productGrpCode}>{g.productGrpName}</option>)}
              </select>
            </div>
            <div><label>ĐVT</label><input value={modal.unitCode || ''} onChange={e => setModal(p => ({ ...p, unitCode: e.target.value }))} /></div>
            <div><label>Giá mua</label><input type="number" value={modal.upBuy ?? 0} onChange={e => setModal(p => ({ ...p, upBuy: e.target.value }))} /></div>
            <div><label>Giá bán</label><input type="number" value={modal.upSell ?? 0} onChange={e => setModal(p => ({ ...p, upSell: e.target.value }))} /></div>
          </form>
        </Modal>
      )}

      {bomModal && (
        <Modal title={`Thành phần BOM — ${bomModal.name}`} size="wide" onClose={() => setBomModal(null)}
          footer={<><button type="button" className="btn gray" onClick={() => setBomModal(null)}>Hủy</button><button type="button" className="btn" onClick={saveBom}>Lưu BOM</button></>}>
          <div className="toolbar">
            <button type="button" className="btn ghost sm" onClick={() => setBomModal(p => ({ ...p, items: [...p.items, { productCode: '', qty: 1, upBuy: 0, upSell: 0 }] }))}>+ Thêm thành phần</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã thành phần</th><th>Số lượng</th><th>Đơn giá mua</th><th>Đơn giá bán</th><th></th></tr></thead>
              <tbody>
                {bomModal.items.map((it, idx) => (
                  <tr key={idx}>
                    <td><PickerField type="product" value={it.productCode || ''} onChange={v => setBomModal(p => ({ ...p, items: p.items.map((x, j) => j === idx ? { ...x, productCode: v } : x) }))} /></td>
                    <td><input type="number" value={it.qty} onChange={e => setBomModal(p => ({ ...p, items: p.items.map((x, j) => j === idx ? { ...x, qty: e.target.value } : x) }))} /></td>
                    <td><input type="number" value={it.upBuy} onChange={e => setBomModal(p => ({ ...p, items: p.items.map((x, j) => j === idx ? { ...x, upBuy: e.target.value } : x) }))} /></td>
                    <td><input type="number" value={it.upSell} onChange={e => setBomModal(p => ({ ...p, items: p.items.map((x, j) => j === idx ? { ...x, upSell: e.target.value } : x) }))} /></td>
                    <td><button type="button" className="btn danger xs" onClick={() => setBomModal(p => ({ ...p, items: p.items.filter((_, j) => j !== idx) }))}>×</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Modal>
      )}

      {detail && (
        <DetailDrawer
          title={`${detail.productCodeUser || detail.productCode} — ${detail.productName}`}
          subtitle={`ĐVT: ${detail.unitCode || '—'} · Giá bán: ${fmtMoney(detail.upSell)}`}
          onClose={() => setDetail(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setDetail(null)}>Đóng</button>
              <button type="button" className="btn ghost sm" onClick={() => { const p = detail; setDetail(null); openBom(p) }}>Xem BOM</button>
              <button type="button" className="btn sm" onClick={() => { const p = detail; setDetail(null); setModal({ ...p }) }}>Chỉnh sửa</button>
            </>
          }
        >
          <DetailFieldGrid record={detail} />
        </DetailDrawer>
      )}
    </div>
  )
}
