import React, { useEffect, useState } from 'react'
import { api, exportTablePdf, exportTableXlsx } from '../api'
import { DetailDrawer, DetailFieldGrid, Flash, Modal, PickerField, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

export default function PdfTemplatesPage() {
  const [tab, setTab] = useState('sig')
  const [data, setData] = useState({ signatureTemplates: [], paramElements: [], elementConfigs: [] })
  const [pdfData, setPdfData] = useState(null)
  const [contractCode, setContractCode] = useState('')
  const [sigModal, setSigModal] = useState(null)
  const [paramModal, setParamModal] = useState(null)
  const [detailRow, setDetailRow] = useState(null)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const load = async (cc = contractCode) => {
    try {
      const [t, p] = await Promise.all([
        api.templates({ contractCode: cc || undefined }),
        api.pdfMulti({ contractCode: cc || undefined })
      ])
      setData(t); setPdfData(p)
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => { load() }, [])

  const buildPdfTplPayload = () => {
    if (tab === 'param') {
      return {
        title: 'Danh mục Tham số Động Hợp đồng',
        subtitle: `${data.paramElements?.length || 0} tham số`,
        fileName: 'ThamSoHopDong',
        columns: [
          { key: 'paramContractCode', label: 'Mã tham số' },
          { key: 'paramContractName', label: 'Tên tham số' },
          { key: 'paramContractType', label: 'Kiểu dữ liệu' },
          { key: 'paramContractDes', label: 'Mô tả' },
          { key: 'flagActive', label: 'Trạng thái' },
        ],
        rows: data.paramElements || [],
      }
    }
    if (tab === 'pdf') {
      return {
        title: 'Cấu hình Tọa độ Ô ký PDF Multi',
        subtitle: `${pdfData?.pdfElements?.length || 0} ô ký`,
        fileName: 'CauHinhOKyPdf',
        columns: [
          { key: 'contractCode', label: 'Mã HĐ' },
          { key: 'elementID', label: 'ElementID' },
          { key: 'elementType', label: 'Loại ô' },
          { key: 'partyCode', label: 'Bên ký' },
          { key: 'flagActive', label: 'Trạng thái' },
        ],
        rows: pdfData?.pdfElements || [],
      }
    }
    return {
      title: 'Danh sách Mẫu Chữ ký Điện tử',
      subtitle: `${data.signatureTemplates?.length || 0} mẫu`,
      fileName: 'MauChuKyPdf',
      columns: [
        { key: 'templateCode', label: 'Mã mẫu' },
        { key: 'fullName', label: 'Họ tên' },
        { key: 'position', label: 'Chức vụ' },
        { key: 'workUnit', label: 'Đơn vị' },
        { key: 'elementType', label: 'Loại ô' },
        { key: 'flagActive', label: 'Trạng thái' },
      ],
      rows: data.signatureTemplates || [],
    }
  }

  useVinaPageExport({
    title: 'Mẫu PDF & Ô ký',
    onExcel: () => exportTableXlsx(buildPdfTplPayload()),
    onPdf: () => exportTablePdf(buildPdfTplPayload()),
  }, [tab, data, pdfData])

  const saveSig = async (e) => {
    e.preventDefault()
    try {
      if (sigModal._edit) await api.updateSigTemplate(sigModal.templateCode, sigModal)
      else await api.createSigTemplate(sigModal)
      setSigModal(null); flash(true, 'Đã lưu mẫu chữ ký!'); load()
    } catch (err) { flash(false, err.message) }
  }

  const saveParam = async (e) => {
    e.preventDefault()
    try {
      if (paramModal._edit) await api.updateParamElement(paramModal.paramContractCode, paramModal)
      else await api.createParamElement(paramModal)
      setParamModal(null); flash(true, 'Đã lưu tham số hợp đồng!'); load()
    } catch (err) { flash(false, err.message) }
  }

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Mẫu Ô ký PDF &amp; Tham số Hợp đồng</h1>
          <div className="muted">Cấu hình mẫu chữ ký số, tham số động &amp; liên kết tọa độ ô ký trên tài liệu PDF.</div>
        </div>
        <div className="row">
          <div style={{ width: 220 }}>
            <PickerField type="contract" value={contractCode} placeholder="Chọn Mã HĐ lọc..."
              onChange={setContractCode}
              onPickRow={c => { setContractCode(c.code); load(c.code) }} />
          </div>
          <button type="button" className="btn sm" onClick={() => load(contractCode)}>Tải dữ liệu</button>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'sig' ? 'active' : ''}`} onClick={() => setTab('sig')}>Mẫu Chữ ký ({data.signatureTemplates?.length || 0})</button>
        <button type="button" className={`tab-btn ${tab === 'param' ? 'active' : ''}`} onClick={() => setTab('param')}>Tham số Hợp đồng ({data.paramElements?.length || 0})</button>
        <button type="button" className={`tab-btn ${tab === 'pdf' ? 'active' : ''}`} onClick={() => setTab('pdf')}>PDF Multi & Ô ký ({pdfData?.pdfElements?.length || 0})</button>
      </div>

      {tab === 'sig' && (
        <>
          <div className="toolbar">
            <button type="button" className="btn sm" onClick={() => setSigModal({ templateCode: '', fullName: '', position: '', workUnit: '', email: '', elementType: 'DIGITAL', flagActive: true })}>+ Thêm Mẫu chữ ký</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã mẫu</th><th>Họ tên</th><th>Chức vụ</th><th>Đơn vị</th><th>Loại</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
              <tbody>
                {(data.signatureTemplates || []).map(s => (
                  <tr key={s.templateCode} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ type: 'sig', title: `Mẫu chữ ký — ${s.fullName}`, row: s })}>
                    <td className="mono">{s.templateCode}</td>
                    <td><b>{s.fullName}</b></td>
                    <td>{s.position || '—'}</td>
                    <td>{s.workUnit || '—'}</td>
                    <td>{s.elementType}</td>
                    <td><StatusBadge value={s.flagActive} /></td>
                    <td onClick={e => e.stopPropagation()}>
                      <div className="row">
                        <button type="button" className="btn ghost xs" onClick={() => setSigModal({ ...s, _edit: true })}>Sửa</button>
                        <button type="button" className="btn danger xs" onClick={async () => { await api.deleteSigTemplate(s.templateCode); flash(true, 'Đã xóa mẫu chữ ký!'); load() }}>Xóa</button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}

      {tab === 'param' && (
        <>
          <div className="toolbar">
            <button type="button" className="btn sm" onClick={() => setParamModal({ paramContractCode: '', paramContractName: '', paramContractType: 'TEXT', paramContractDes: '', flagActive: true })}>+ Thêm Tham số</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã tham số</th><th>Tên tham số</th><th>Kiểu dữ liệu</th><th>Mô tả</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
              <tbody>
                {(data.paramElements || []).map(p => (
                  <tr key={p.paramContractCode} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ type: 'param', title: `Tham số — ${p.paramContractName}`, row: p })}>
                    <td className="mono">{p.paramContractCode}</td>
                    <td><b>{p.paramContractName}</b></td>
                    <td>{p.paramContractType}</td>
                    <td>{p.paramContractDes || '—'}</td>
                    <td><StatusBadge value={p.flagActive} /></td>
                    <td onClick={e => e.stopPropagation()}><button type="button" className="btn ghost xs" onClick={() => setParamModal({ ...p, _edit: true })}>Sửa</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}

      {tab === 'pdf' && (
        <div className="table-wrap">
          <table>
            <thead><tr><th>Mã HĐ</th><th>ElementID</th><th>Loại ô</th><th>Bên ký</th><th>Kích thước trang</th><th>Trạng thái</th></tr></thead>
            <tbody>
              {(pdfData?.pdfElements || []).map((e, i) => (
                <tr key={i} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ type: 'pdf', title: `Vị trí ô ký PDF — ${e.elementID}`, row: e })}>
                  <td className="mono">{e.contractCode}</td>
                  <td className="mono">{e.elementID}</td>
                  <td>{e.elementType}</td>
                  <td>{e.partyCode || '—'}</td>
                  <td>{e.pageWidth} × {e.pageHeight}</td>
                  <td><StatusBadge value={e.flagActive} /></td>
                </tr>
              ))}
              {(!pdfData?.pdfElements || pdfData.pdfElements.length === 0) && <tr><td colSpan={6} className="center muted">Chưa có cấu hình ô ký PDF.</td></tr>}
            </tbody>
          </table>
        </div>
      )}

      {sigModal && (
        <Modal title={sigModal._edit ? 'Sửa Mẫu chữ ký' : 'Thêm Mẫu chữ ký'} onClose={() => setSigModal(null)}
          footer={<><button type="button" className="btn gray" onClick={() => setSigModal(null)}>Hủy</button><button type="submit" form="sig-form" className="btn">Lưu</button></>}>
          <form id="sig-form" onSubmit={saveSig} className="form-grid">
            <div><label>Mã mẫu *</label><input required readOnly={sigModal._edit} value={sigModal.templateCode} onChange={e => setSigModal(p => ({ ...p, templateCode: e.target.value }))} /></div>
            <div><label>Họ tên người ký *</label><input required value={sigModal.fullName || ''} onChange={e => setSigModal(p => ({ ...p, fullName: e.target.value }))} /></div>
            <div><label>Chức vụ</label><input value={sigModal.position || ''} onChange={e => setSigModal(p => ({ ...p, position: e.target.value }))} /></div>
            <div><label>Đơn vị</label><input value={sigModal.workUnit || ''} onChange={e => setSigModal(p => ({ ...p, workUnit: e.target.value }))} /></div>
            <div><label>Email</label><input value={sigModal.email || ''} onChange={e => setSigModal(p => ({ ...p, email: e.target.value }))} /></div>
            <div><label>Loại ô</label><select value={sigModal.elementType || 'DIGITAL'} onChange={e => setSigModal(p => ({ ...p, elementType: e.target.value }))}><option value="DIGITAL">DIGITAL</option><option value="ELECTRONIC">ELECTRONIC</option></select></div>
          </form>
        </Modal>
      )}

      {paramModal && (
        <Modal title={paramModal._edit ? 'Sửa Tham số' : 'Thêm Tham số'} onClose={() => setParamModal(null)}
          footer={<><button type="button" className="btn gray" onClick={() => setParamModal(null)}>Hủy</button><button type="submit" form="prm-form" className="btn">Lưu</button></>}>
          <form id="prm-form" onSubmit={saveParam} className="form-grid">
            <div><label>Mã tham số *</label><input required readOnly={paramModal._edit} value={paramModal.paramContractCode} onChange={e => setParamModal(p => ({ ...p, paramContractCode: e.target.value }))} /></div>
            <div><label>Tên tham số *</label><input required value={paramModal.paramContractName || ''} onChange={e => setParamModal(p => ({ ...p, paramContractName: e.target.value }))} /></div>
            <div><label>Kiểu dữ liệu</label><input value={paramModal.paramContractType || 'TEXT'} onChange={e => setParamModal(p => ({ ...p, paramContractType: e.target.value }))} /></div>
            <div><label>Mô tả</label><input value={paramModal.paramContractDes || ''} onChange={e => setParamModal(p => ({ ...p, paramContractDes: e.target.value }))} /></div>
          </form>
        </Modal>
      )}

      {detailRow && (
        <DetailDrawer
          title={detailRow.title}
          onClose={() => setDetailRow(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setDetailRow(null)}>Đóng</button>
              {detailRow.type === 'sig' && (
                <button type="button" className="btn sm" onClick={() => { const r = detailRow.row; setDetailRow(null); setSigModal({ ...r, _edit: true }) }}>Chỉnh sửa</button>
              )}
              {detailRow.type === 'param' && (
                <button type="button" className="btn sm" onClick={() => { const r = detailRow.row; setDetailRow(null); setParamModal({ ...r, _edit: true }) }}>Chỉnh sửa</button>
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
