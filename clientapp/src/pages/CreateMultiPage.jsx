import React, { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, downloadCsv, exportTablePdf, exportTableXlsx, fmtMoney } from '../api'
import { DetailDrawer, DetailFieldGrid, Flash, PickerField, PopupPickerModal, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

const emptyRow = () => ({
  contractNo: '',
  customerCodeSys: '',
  customerCode: '',
  customerName: '',
  taxCode: '',
  email: '',
  phone: '',
  representName: '',
  valContract: '',
  remark: '',
})

export default function CreateMultiPage() {
  const nav = useNavigate()
  const [f, setF] = useState({
    tContractCode: '',
    typeId: '',
    contractName: 'Hợp đồng dịch vụ theo lô',
    defaultValContract: 15000000,
    channelTypeContract: 'EMAIL',
    channelTypeOTP: 'EMAIL',
    signType: 'USBTOKEN',
    contractNoGenMode: 'SYSGEN',
    typefixCode: 'PREFIX',
    typefixInput: 'HDLO-',
    seqNumberLength: 4,
    numberStart: 1,
    partyAName: 'Công ty Cổ phần HTC',
    partyATaxCode: '0100112233',
    partyAEmail: 'htc@corp.vn',
    body: 'Hợp đồng điện tử được khởi tạo hàng loạt.',
  })
  const [rows, setRows] = useState([emptyRow(), emptyRow()])
  const [pickRowIdx, setPickRowIdx] = useState(null)
  const [multiPicker, setMultiPicker] = useState(false)
  const [batchRes, setBatchRes] = useState(null)
  const [detailRow, setDetailRow] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 5000) }
  const up = (k, v) => setF(p => ({ ...p, [k]: v }))
  const upRow = (idx, patch) => setRows(prev => prev.map((r, i) => i === idx ? { ...r, ...patch } : r))

  const buildCreateMultiPayload = () => ({
    title: 'Bảng Kê Tạo Hợp đồng Hàng loạt theo Lô',
    subtitle: `Mẫu: ${f.tContractCode || 'Tự do'} · ${rows.length} dòng nhập liệu`,
    fileName: 'TaoHopDongHangLoat',
    columns: [
      { key: 'contractNo', label: 'Số HĐ' },
      { key: 'customerCode', label: 'Mã KH' },
      { key: 'customerName', label: 'Tên đối tác / Khách hàng' },
      { key: 'taxCode', label: 'MST' },
      { key: 'email', label: 'Email' },
      { key: 'phone', label: 'SĐT' },
      { key: 'valContract', label: 'Giá trị' },
    ],
    rows,
  })

  useVinaPageExport({
    title: 'Tạo Hợp đồng hàng loạt',
    onExcel: () => exportTableXlsx(buildCreateMultiPayload()),
    onPdf: () => exportTablePdf(buildCreateMultiPayload()),
  }, [rows, f.tContractCode])

  const buildPayload = (actionMode = 'save') => ({
    ...f,
    actionMode,
    typeId: f.typeId ? Number(f.typeId) : null,
    defaultValContract: Number(f.defaultValContract || 0),
    seqNumberLength: Number(f.seqNumberLength || 4),
    numberStart: Number(f.numberStart || 1),
    rows: rows.filter(r => r.customerName.trim()).map(r => ({
      ...r,
      valContract: r.valContract !== '' ? Number(r.valContract) : null,
    }))
  })

  const genSeqNos = async () => {
    setBusy(true)
    try {
      const r = await api.seqContractNo({
        typeId: f.typeId ? Number(f.typeId) : null,
        typefixCode: f.typefixCode,
        typefixInput: f.typefixInput,
        seqNumberLength: Number(f.seqNumberLength || 4),
        numberStart: Number(f.numberStart || 1),
        count: rows.length,
      })
      const nos = r.numbers || r.contractNos || []
      setRows(prev => prev.map((row, idx) => ({ ...row, contractNo: nos[idx] || row.contractNo })))
      flash(true, `Đã sinh ${nos.length} số hợp đồng tự động.`)
    } catch (e) { flash(false, e.message) }
    finally { setBusy(false) }
  }

  const runBatch = async (actionType) => {
    const payload = buildPayload(actionType === 'SAVESIGN' ? 'save_send' : 'save')
    if (payload.rows.length === 0) return flash(false, 'Vui lòng nhập ít nhất 1 dòng đối tác.')
    setBusy(true)
    try {
      const r = await api.batchProcess(payload, actionType)
      setBatchRes(r)
      flash(true, `Xử lý lô ${r.batchGuid}: thành công ${r.successCount}/${r.total}, lỗi ${r.failedCount}.`)
    } catch (e) { flash(false, e.message) }
    finally { setBusy(false) }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Tạo Hợp đồng hàng loạt theo lô</h1>
            <div className="muted">Chọn mẫu/loại HĐ, sinh dải số tự động, chọn nhiều đối tác &amp; xử lý phát hành theo lô.</div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" disabled={busy} onClick={genSeqNos}>Sinh dải số HĐ</button>
            <button type="button" className="btn ghost sm" disabled={busy} onClick={() => runBatch('SAVEDRAFT')}>Lưu lô Nháp</button>
            <button type="button" className="btn sm" disabled={busy} onClick={() => runBatch('SEND')}>Tạo & Gửi ký lô</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="form-grid">
          <PickerField label="Mẫu hợp đồng" type="tempContract" value={f.tContractCode}
            onChange={v => up('tContractCode', v)}
            onPickRow={row => setF(p => ({ ...p, tContractCode: row.tContractCode, contractName: row.tContracName || p.contractName }))} />
          <PickerField label="Loại hợp đồng (ID)" type="contractType" value={f.typeId} onChange={v => up('typeId', v)} />
          <div><label>Tên hợp đồng chung *</label><input value={f.contractName} onChange={e => up('contractName', e.target.value)} /></div>
          <div><label>Giá trị mặc định</label><input type="number" value={f.defaultValContract} onChange={e => up('defaultValContract', e.target.value)} /></div>
          <div><label>Tiền tố / Hậu tố số HĐ</label><input value={f.typefixInput} onChange={e => up('typefixInput', e.target.value)} /></div>
          <div><label>Số bắt đầu</label><input type="number" value={f.numberStart} onChange={e => up('numberStart', e.target.value)} /></div>
          <div><label>Bên A (Đơn vị lập)</label><input value={f.partyAName} onChange={e => up('partyAName', e.target.value)} /></div>
          <div><label>MST Bên A</label><input value={f.partyATaxCode} onChange={e => up('partyATaxCode', e.target.value)} /></div>
        </div>

        <div className="section-h">
          <span>Danh sách Bên B nhận hợp đồng ({rows.length} dòng)</span>
          <div className="row">
            <button type="button" className="btn ghost xs" onClick={() => setMultiPicker(true)}>+ Chọn nhiều KH (Popup)</button>
            <button type="button" className="btn ghost xs" onClick={() => setRows(p => [...p, emptyRow()])}>+ Thêm dòng trống</button>
          </div>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th style={{ width: 38 }}>#</th>
                <th>Số HĐ</th>
                <th>Tên Đối tác / Khách hàng *</th>
                <th>MST/CCCD</th>
                <th>Email</th>
                <th>SĐT</th>
                <th>Giá trị</th>
                <th style={{ width: 110 }}>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((r, i) => (
                <tr key={i}>
                  <td className="center">{i + 1}</td>
                  <td><input value={r.contractNo} placeholder="Tự sinh" onChange={e => upRow(i, { contractNo: e.target.value })} /></td>
                  <td><input value={r.customerName} placeholder="Tên khách hàng..." onChange={e => upRow(i, { customerName: e.target.value })} /></td>
                  <td><input value={r.taxCode} onChange={e => upRow(i, { taxCode: e.target.value })} /></td>
                  <td><input value={r.email} onChange={e => upRow(i, { email: e.target.value })} /></td>
                  <td><input value={r.phone} onChange={e => upRow(i, { phone: e.target.value })} /></td>
                  <td><input type="number" value={r.valContract} placeholder={String(f.defaultValContract)} onChange={e => upRow(i, { valContract: e.target.value })} /></td>
                  <td>
                    <div className="row" style={{ gap: 4 }}>
                      <button type="button" className="btn ghost xs" onClick={() => setPickRowIdx(i)}>Chọn</button>
                      {rows.length > 1 && <button type="button" className="btn danger xs" onClick={() => setRows(p => p.filter((_, j) => j !== i))}>×</button>}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {batchRes && (
        <div className="card">
          <div className="card-header">
            <h2 className="card-title">Kết quả xử lý lô <span className="mono">{batchRes.batchGuid}</span></h2>
            <button type="button" className="btn ghost sm" onClick={() => downloadCsv(`/api/v1/contracts/batch-process/${batchRes.batchGuid}/export`)}>
              Xuất CSV kết quả lô
            </button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>STT</th><th>Số HĐ</th><th>Mã HĐ</th><th>Khách hàng</th><th>Kết quả</th><th>Ghi chú</th></tr></thead>
              <tbody>
                {(batchRes.items || []).map((it, idx) => (
                  <tr key={idx} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow(it)}>
                    <td>{idx + 1}</td>
                    <td className="mono">{it.contractNo || '—'}</td>
                    <td className="mono">{it.contractCode || '—'}</td>
                    <td>{it.customerName || '—'}</td>
                    <td><StatusBadge value={it.message === 'OK' ? 'APPROVED' : 'CANCELED'} /></td>
                    <td>{it.errorDetail || it.message}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {pickRowIdx !== null && (
        <PopupPickerModal
          type="customer"
          onClose={() => setPickRowIdx(null)}
          onSelect={(c) => {
            upRow(pickRowIdx, {
              customerCodeSys: c.customerCodeSys || '',
              customerCode: c.customerCode || '',
              customerName: c.customerName || '',
              taxCode: c.mst || c.taxCode || '',
              email: c.customerEmail || c.contactEmail || '',
              phone: c.customerPhoneNo || c.customerMobilePhone || '',
              representName: c.representName || '',
            })
            setPickRowIdx(null)
          }}
        />
      )}

      {multiPicker && (
        <PopupPickerModal
          type="customer"
          multi
          onClose={() => setMultiPicker(false)}
          onSelect={(list) => {
            const added = list.map(c => ({
              ...emptyRow(),
              customerCodeSys: c.customerCodeSys || '',
              customerCode: c.customerCode || '',
              customerName: c.customerName || '',
              taxCode: c.mst || c.taxCode || '',
              email: c.customerEmail || c.contactEmail || '',
              phone: c.customerPhoneNo || c.customerMobilePhone || '',
              representName: c.representName || '',
            }))
            setRows(prev => [...prev.filter(x => x.customerName.trim()), ...added])
          }}
        />
      )}

      {detailRow && (
        <DetailDrawer
          title={`Kết quả tạo HĐ — ${detailRow.contractNo || detailRow.contractCode || 'Chi tiết'}`}
          onClose={() => setDetailRow(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setDetailRow(null)}>Đóng</button>
              {detailRow.contractId && (
                <button type="button" className="btn sm" onClick={() => nav(`/contracts?open=${detailRow.contractId}`)}>Mở Hợp đồng</button>
              )}
            </>
          }
        >
          <DetailFieldGrid record={detailRow} />
        </DetailDrawer>
      )}
    </div>
  )
}
