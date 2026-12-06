import React, { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, downloadCsv, fmtDate } from '../api'
import { Flash, Modal, Pager, PickerField, StatusBadge } from '../components/UiKit'

export default function TempContractsPage() {
  const nav = useNavigate()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(0)
  const [q, setQ] = useState('')
  const [modal, setModal] = useState(null)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const load = async (p = page, kw = q) => {
    try {
      const r = await api.tempContracts({ contractName: kw, page: p, pageSize: 15 })
      setRows(r.items || []); setTotal(r.totalCount ?? 0)
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => { load(page, q) }, [page])

  const openEdit = async (id) => {
    try {
      const d = await api.tempContract(id)
      setModal({
        id: d.id,
        tContractCode: d.tContractCode || '',
        tContracName: d.tContracName || '',
        contractName: d.contractName || '',
        typeId: d.typeId ? String(d.typeId) : '',
        tContractBody: d.tContractBody || '',
        flagCheckOrderSign: Boolean(d.flagCheckOrderSign),
        flagActive: d.flagActive ?? true,
        parties: d.parties?.length ? d.parties : [{ partyCode: 'PARTY_A', customerName: 'Công ty HTC', mst: '0100112233' }, { partyCode: 'PARTY_B', customerName: '', mst: '' }],
      })
    } catch (e) { flash(false, e.message) }
  }

  const save = async (e) => {
    e.preventDefault()
    try {
      const payload = {
        ...modal,
        typeId: modal.typeId ? Number(modal.typeId) : null,
      }
      if (modal.id) await api.updateTempContract(modal.id, payload)
      else await api.createTempContract(payload)
      setModal(null)
      flash(true, 'Đã lưu mẫu hợp đồng!')
      load(page, q)
    } catch (err) { flash(false, err.message) }
  }

  const useTemplate = async (id) => {
    try {
      const r = await api.useTempContract(id)
      flash(true, r.msg || 'Đã tạo hợp đồng từ mẫu!')
      if (r.contractId) nav(`/contracts?open=${r.contractId}`)
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Quản lý Mẫu Hợp đồng (Contract_TempContract)</h1>
          <div className="muted">Thiết kế mẫu hợp đồng đa bên ký & sinh nhanh hợp đồng điện tử mới.</div>
        </div>
        <div className="row">
          <button type="button" className="btn ghost sm" onClick={() => downloadCsv('/TempContract/Export', { contractName: q })}>Xuất CSV</button>
          <button type="button" className="btn sm" onClick={() => setModal({
            tContractCode: '', tContracName: '', contractName: '', typeId: '', tContractBody: '', flagCheckOrderSign: false, flagActive: true,
            parties: [{ partyCode: 'PARTY_A', customerName: 'Công ty HTC', mst: '0100112233' }, { partyCode: 'PARTY_B', customerName: '', mst: '' }]
          })}>+ Tạo Mẫu HĐ</button>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="filter-bar">
        <div className="f-item" style={{ flex: 1 }}>
          <label>Tên mẫu hợp đồng</label>
          <input value={q} onChange={e => setQ(e.target.value)} onKeyDown={e => e.key === 'Enter' && (setPage(0), load(0, q))} />
        </div>
        <button type="button" className="btn sm" onClick={() => { setPage(0); load(0, q) }}>Tìm kiếm</button>
      </div>

      <div className="table-wrap">
        <table>
          <thead><tr><th>Mã mẫu</th><th>Tên mẫu hợp đồng</th><th>Loại HĐ</th><th>Số bên</th><th>Ngày tạo</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
          <tbody>
            {rows.map(t => (
              <tr key={t.id}>
                <td className="mono">{t.tContractCode}</td>
                <td><b>{t.tContracName}</b></td>
                <td>{t.contractType || '—'}</td>
                <td>{t.parties?.length || 0}</td>
                <td>{fmtDate(t.createdAt)}</td>
                <td><StatusBadge value={t.flagActive} /></td>
                <td>
                  <div className="row">
                    <button type="button" className="btn success xs" onClick={() => useTemplate(t.id)}>Dùng mẫu tạo HĐ</button>
                    <button type="button" className="btn ghost xs" onClick={() => openEdit(t.id)}>Sửa</button>
                    <button type="button" className="btn danger xs" onClick={async () => { await api.deleteTempContracts([t.id]); flash(true, 'Đã xóa mẫu!'); load(page, q) }}>Xóa</button>
                  </div>
                </td>
              </tr>
            ))}
            {rows.length === 0 && <tr><td colSpan={7} className="center muted">Chưa có mẫu hợp đồng.</td></tr>}
          </tbody>
        </table>
      </div>
      <Pager page={page} pageSize={15} total={total} onPage={setPage} />

      {modal && (
        <Modal title={modal.id ? `Sửa Mẫu HĐ — ${modal.tContractCode}` : 'Tạo Mẫu hợp đồng mới'} size="wide" onClose={() => setModal(null)}
          footer={<><button type="button" className="btn gray" onClick={() => setModal(null)}>Hủy</button><button type="submit" form="tpl-form" className="btn">Lưu mẫu</button></>}>
          <form id="tpl-form" onSubmit={save}>
            <div className="form-grid">
              <div><label>Mã mẫu (để trống tự sinh)</label><input value={modal.tContractCode} onChange={e => setModal(p => ({ ...p, tContractCode: e.target.value }))} /></div>
              <div><label>Tên mẫu hợp đồng *</label><input required value={modal.tContracName} onChange={e => setModal(p => ({ ...p, tContracName: e.target.value }))} /></div>
              <div><label>Tên HĐ mặc định</label><input value={modal.contractName} onChange={e => setModal(p => ({ ...p, contractName: e.target.value }))} /></div>
              <PickerField label="Loại hợp đồng (ID)" type="contractType" value={modal.typeId} onChange={v => setModal(p => ({ ...p, typeId: v }))} />
            </div>
            <div style={{ marginBottom: 10 }}>
              <label>Nội dung mẫu hợp đồng</label>
              <textarea rows={4} value={modal.tContractBody} onChange={e => setModal(p => ({ ...p, tContractBody: e.target.value }))} />
            </div>
            <div className="section-h">
              <span>Các bên mặc định ({modal.parties.length})</span>
              <button type="button" className="btn ghost xs" onClick={() => setModal(p => ({ ...p, parties: [...p.parties, { partyCode: `PARTY_${p.parties.length + 1}`, customerName: '', mst: '' }] }))}>+ Thêm bên</button>
            </div>
            <div className="table-wrap">
              <table>
                <thead><tr><th>Mã bên</th><th>Tên bên mặc định</th><th>MST</th><th>Email</th><th></th></tr></thead>
                <tbody>
                  {modal.parties.map((pt, i) => (
                    <tr key={i}>
                      <td><input value={pt.partyCode || ''} onChange={e => setModal(p => ({ ...p, parties: p.parties.map((x, j) => j === i ? { ...x, partyCode: e.target.value } : x) }))} /></td>
                      <td><input value={pt.customerName || ''} onChange={e => setModal(p => ({ ...p, parties: p.parties.map((x, j) => j === i ? { ...x, customerName: e.target.value } : x) }))} /></td>
                      <td><input value={pt.mst || ''} onChange={e => setModal(p => ({ ...p, parties: p.parties.map((x, j) => j === i ? { ...x, mst: e.target.value } : x) }))} /></td>
                      <td><input value={pt.customerEmail || ''} onChange={e => setModal(p => ({ ...p, parties: p.parties.map((x, j) => j === i ? { ...x, customerEmail: e.target.value } : x) }))} /></td>
                      <td>{modal.parties.length > 1 && <button type="button" className="btn danger xs" onClick={() => setModal(p => ({ ...p, parties: p.parties.filter((_, j) => j !== i) }))}>×</button>}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </form>
        </Modal>
      )}
    </div>
  )
}
