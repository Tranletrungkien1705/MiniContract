/**
 * TempContractsPage.jsx — Thiết kế &amp; quản lý Mẫu Hợp đồng chuẩn (Contract_TempContract).
 * Bao gồm thông tin chung, các bên ký mặc định và tọa độ ô ký / tham số PDF (Update - Copy).
 */
import React, { useEffect, useState } from 'react'
import { NavLink, useNavigate } from 'react-router-dom'
import { api, exportRowsToCsv, exportTablePdf, exportTableXlsx, fmtDate } from '../api'
import { DetailDrawer, Flash, Modal, Pager, PickerField, StatusBadge } from '../components/UiKit'
import { BulkEnvelopeCsvModal } from '../components/ContractSigningComponents'
import { useVinaPageExport } from '../vinacore-ui/index.js'

/**
 * Trang Quản lý Mẫu hợp đồng chuẩn.
 * @returns {JSX.Element}
 */

export default function TempContractsPage() {
  const nav = useNavigate()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(15)
  const [q, setQ] = useState('')
  const [modal, setModal] = useState(null)
  const [bulkTpl, setBulkTpl] = useState(null)
  const [detail, setDetail] = useState(null)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const load = async (p = page, kw = q, ps = pageSize) => {
    try {
      const r = await api.tempContracts({ contractName: kw, page: p, pageSize: ps })
      setRows(r.items || []); setTotal(r.totalCount ?? 0)
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => { load(page, q, pageSize) }, [page, pageSize])

  const buildTempExportPayload = () => ({
    title: 'Danh sách Mẫu Hợp đồng Chuẩn',
    subtitle: `Từ khóa: ${q || 'Tất cả'} · Tổng ${total} mẫu`,
    fileName: 'MauHopDongChuan',
    columns: [
      { key: 'tContractCode', label: 'Mã mẫu' },
      { key: 'tContracName', label: 'Tên mẫu hợp đồng' },
      { key: 'contractName', label: 'Tên HĐ mặc định' },
      { key: 'flagCheckOrderSign', label: 'Ký tuần tự' },
      { key: 'flagActive', label: 'Trạng thái' },
    ],
    rows,
  })

  useVinaPageExport({
    title: 'Mẫu hợp đồng chuẩn',
    onExcel: () => exportTableXlsx(buildTempExportPayload()),
    onPdf: () => exportTablePdf(buildTempExportPayload()),
  }, [rows, total, q])

  const openDetail = async (id) => {
    try {
      const d = await api.tempContract(id)
      setDetail(d)
    } catch (e) { flash(false, e.message) }
  }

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
        elements: d.elements || [],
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
          <h1 className="card-title">Quản lý Mẫu Hợp đồng Chuẩn</h1>
          <div className="muted">Thiết kế mẫu hợp đồng đa bên ký &amp; khởi tạo nhanh hợp đồng điện tử mới.</div>
        </div>
        <div className="row">
          <NavLink className="btn ghost sm" to="/service-templates">Thư viện Mẫu HĐ Dịch vụ (.pdf/.docx)</NavLink>
          <button type="button" className="btn ghost sm" onClick={() => exportTableXlsx(buildTempExportPayload())}>Xuất Excel</button>
          <button type="button" className="btn ghost sm" onClick={() => exportTablePdf(buildTempExportPayload())}>Xuất PDF</button>
          <button type="button" className="btn ghost sm" onClick={() => exportRowsToCsv('MauHopDong', rows)}>Xuất CSV</button>
          <button type="button" className="btn sm" onClick={() => setModal({
            tContractCode: '', tContracName: '', contractName: '', typeId: '', tContractBody: '', flagCheckOrderSign: false, flagActive: true,
            parties: [{ partyCode: 'PARTY_A', customerName: 'Công ty HTC', mst: '0100112233' }, { partyCode: 'PARTY_B', customerName: '', mst: '' }],
            elements: [
              { elementType: 'DIGITAL', elementCode: 'SIGN_A', elementName: 'Chữ ký số Bên A', signByCode: 'PARTY_A', pageIdx: 1, elementX: 70, elementY: 630 },
              { elementType: 'DIGITAL', elementCode: 'SIGN_B', elementName: 'Chữ ký số Bên B', signByCode: 'PARTY_B', pageIdx: 1, elementX: 330, elementY: 630 }
            ]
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
              <tr key={t.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => openDetail(t.id)}>
                <td className="mono">{t.tContractCode}</td>
                <td><b>{t.tContracName}</b></td>
                <td>{t.contractType || '—'}</td>
                <td>{t.parties?.length || 0}</td>
                <td>{fmtDate(t.createdAt)}</td>
                <td><StatusBadge value={t.flagActive} /></td>
                <td onClick={e => e.stopPropagation()}>
                  <div className="row">
                    <button type="button" className="btn success xs" onClick={() => useTemplate(t.id)}>Dùng mẫu tạo HĐ</button>
                    <button type="button" className="btn xs" onClick={() => setBulkTpl(t)}>Gửi lô CSV</button>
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
      <Pager page={page} pageSize={pageSize} total={total} onPage={setPage} onPageSize={sz => { setPage(0); setPageSize(sz) }} />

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
            <div className="section-h">
              <span>Tọa độ ô ký &amp; Tham số PDF mẫu ({(modal.elements || []).length})</span>
              <button type="button" className="btn ghost xs" onClick={() => setModal(p => ({ ...p, elements: [...(p.elements || []), { elementType: 'DIGITAL', elementCode: `SIGN_${(p.elements?.length || 0) + 1}`, elementName: 'Ô ký số mới', signByCode: 'PARTY_B', pageIdx: 1, elementX: 120, elementY: 600 }] }))}>+ Thêm ô ký PDF</button>
            </div>
            <div className="table-wrap">
              <table>
                <thead><tr><th>Loại ô</th><th>Tên ô ký</th><th>Bên ký</th><th>Trang</th><th>Tọa độ X / Y</th><th></th></tr></thead>
                <tbody>
                  {(modal.elements || []).map((el, i) => (
                    <tr key={i}>
                      <td>
                        <select value={el.elementType || 'DIGITAL'} onChange={e => setModal(p => ({ ...p, elements: p.elements.map((x, j) => j === i ? { ...x, elementType: e.target.value } : x) }))}>
                          <option value="DIGITAL">DIGITAL</option>
                          <option value="ELECTRONIC">ELECTRONIC</option>
                          <option value="CONTRACTNO">CONTRACTNO</option>
                          <option value="CONTRACTDATE">CONTRACTDATE</option>
                        </select>
                      </td>
                      <td><input value={el.elementName || ''} onChange={e => setModal(p => ({ ...p, elements: p.elements.map((x, j) => j === i ? { ...x, elementName: e.target.value } : x) }))} /></td>
                      <td><input value={el.signByCode || ''} onChange={e => setModal(p => ({ ...p, elements: p.elements.map((x, j) => j === i ? { ...x, signByCode: e.target.value } : x) }))} /></td>
                      <td><input type="number" value={el.pageIdx ?? 1} onChange={e => setModal(p => ({ ...p, elements: p.elements.map((x, j) => j === i ? { ...x, pageIdx: Number(e.target.value) } : x) }))} /></td>
                      <td><input type="number" value={el.elementX ?? 70} onChange={e => setModal(p => ({ ...p, elements: p.elements.map((x, j) => j === i ? { ...x, elementX: Number(e.target.value) } : x) }))} /></td>
                      <td><button type="button" className="btn danger xs" onClick={() => setModal(p => ({ ...p, elements: p.elements.filter((_, j) => j !== i) }))}>×</button></td>
                    </tr>
                  ))}
                  {(modal.elements || []).length === 0 && <tr><td colSpan={6} className="center muted">Chưa có ô ký mẫu.</td></tr>}
                </tbody>
              </table>
            </div>
          </form>
        </Modal>
      )}

      {detail && (
        <DetailDrawer
          title={`${detail.tContractCode} — ${detail.tContracName}`}
          subtitle={`Loại hợp đồng: ${detail.contractType || 'Mặc định'} · Ngày tạo: ${fmtDate(detail.createdAt)}`}
          wide
          onClose={() => setDetail(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setDetail(null)}>Đóng</button>
              <button type="button" className="btn ghost sm" onClick={() => { const id = detail.id; setDetail(null); openEdit(id) }}>Chỉnh sửa mẫu</button>
              <button type="button" className="btn success sm" onClick={() => { const id = detail.id; setDetail(null); useTemplate(id) }}>Dùng mẫu tạo HĐ ngay</button>
            </>
          }
        >
          <div className="dl">
            <div className="dl-item"><span className="k">Mã mẫu</span><span className="v mono">{detail.tContractCode}</span></div>
            <div className="dl-item"><span className="k">Tên mẫu</span><span className="v">{detail.tContracName}</span></div>
            <div className="dl-item"><span className="k">Tên HĐ mặc định</span><span className="v">{detail.contractName || '—'}</span></div>
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={detail.flagActive ?? true} /></span></div>
          </div>
          {detail.tContractBody && (
            <div className="card" style={{ background: '#f8fafc', whiteSpace: 'pre-wrap', fontSize: 13, marginBottom: 14 }}>
              {detail.tContractBody}
            </div>
          )}
          <div className="section-h">Các bên mặc định ({detail.parties?.length || 0})</div>
          <div className="table-wrap" style={{ marginBottom: 14 }}>
            <table>
              <thead><tr><th>Mã bên</th><th>Tên bên mặc định</th><th>MST</th><th>Email</th></tr></thead>
              <tbody>
                {(detail.parties || []).map((pt, i) => (
                  <tr key={i}><td className="mono">{pt.partyCode}</td><td>{pt.customerName || '—'}</td><td className="mono">{pt.mst || '—'}</td><td>{pt.customerEmail || '—'}</td></tr>
                ))}
                {(detail.parties || []).length === 0 && <tr><td colSpan={4} className="center muted">Chưa thiết lập bên mặc định.</td></tr>}
              </tbody>
            </table>
          </div>
          <div className="section-h">Vị trí ô ký PDF mẫu ({detail.elements?.length || 0})</div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Loại ô</th><th>Tên ô ký</th><th>Bên ký</th><th>Trang</th><th>Tọa độ X</th></tr></thead>
              <tbody>
                {(detail.elements || []).map((el, i) => (
                  <tr key={i}><td>{el.elementType}</td><td>{el.elementName || el.elementCode}</td><td>{el.signByCode || '—'}</td><td>Trang {el.pageIdx}</td><td>{el.elementX}</td></tr>
                ))}
                {(detail.elements || []).length === 0 && <tr><td colSpan={5} className="center muted">Chưa có ô ký mẫu.</td></tr>}
              </tbody>
            </table>
          </div>
        </DetailDrawer>
      )}

      <BulkEnvelopeCsvModal
        open={Boolean(bulkTpl)}
        template={bulkTpl}
        onClose={() => setBulkTpl(null)}
        onCompleted={(res) => {
          flash(true, `Đã tạo lô ký ${res?.batch?.batchCode || ''} (${res?.importedCount ?? 0} hồ sơ) từ mẫu!`)
        }}
      />
    </div>
  )
}
