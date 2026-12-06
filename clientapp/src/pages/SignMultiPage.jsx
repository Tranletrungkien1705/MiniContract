import React, { useEffect, useState } from 'react'
import { api, fmtDate, fmtMoney } from '../api'
import { Flash, StatusBadge } from '../components/UiKit'

export default function SignMultiPage() {
  const [rows, setRows] = useState([])
  const [sel, setSel] = useState({})
  const [signType, setSignType] = useState('USBTOKEN')
  const [reason, setReason] = useState('Ký duyệt hợp đồng điện tử theo lô')
  const [res, setRes] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const load = async () => {
    try {
      const r = await api.contracts({ page: 0, pageSize: 50 })
      setRows(r.items || [])
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => { load() }, [])

  const selectedIds = Object.keys(sel).filter(k => sel[k]).map(Number)
  const toggleAll = (checked) => {
    const next = {}
    if (checked) rows.forEach(r => { next[r.id] = true })
    setSel(next)
  }

  const execBatch = async (fn, label) => {
    if (selectedIds.length === 0) return flash(false, 'Vui lòng chọn ít nhất 1 hợp đồng.')
    setBusy(true)
    try {
      const r = await fn()
      setRes(r)
      flash(true, `${label}: đã xử lý ${selectedIds.length} hợp đồng.`)
      await load()
    } catch (e) { flash(false, e.message) }
    finally { setBusy(false) }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Ký & Gửi nhiều Hợp đồng (SignMulti / ESignMulti / SendMulti)</h1>
            <div className="muted">Chọn nhiều hợp đồng để gửi ký, ký số USBToken, Server CA hoặc Remote CA theo lô.</div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={load}>Làm mới</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item">
            <label>Phương thức ký lô</label>
            <select value={signType} onChange={e => setSignType(e.target.value)}>
              <option value="USBTOKEN">USBTOKEN</option>
              <option value="SERVER">SERVER CA</option>
              <option value="REMOTE">REMOTE CA</option>
            </select>
          </div>
          <div className="f-item" style={{ flex: 1 }}>
            <label>Lý do ký</label>
            <input value={reason} onChange={e => setReason(e.target.value)} />
          </div>
          <button type="button" className="btn ghost sm" disabled={busy}
            onClick={() => execBatch(() => api.sendMulti({ contractIds: selectedIds, sendType: 'NOTRECIEVEDONLY' }), 'Gửi ký nhiều')}>
            Gửi ký ({selectedIds.length})
          </button>
          <button type="button" className="btn sm" disabled={busy}
            onClick={() => execBatch(() => api.signMulti({ contractIds: selectedIds, signType, signingReason: reason, sendAfterSign: true }), 'Ký nhiều HĐ')}>
            Ký lô ({selectedIds.length})
          </button>
          <button type="button" className="btn success sm" disabled={busy}
            onClick={() => execBatch(() => api.esignMulti({ contractIds: selectedIds, signType, signingReason: reason }), 'ESign USB lô')}>
            ESign USB Lô
          </button>
          <button type="button" className="btn warning sm" disabled={busy}
            onClick={() => execBatch(() => api.esignMultiRemote({ contractIds: selectedIds, signType: 'REMOTE', signingReason: reason }), 'ESign Remote lô')}>
            ESign Remote Lô
          </button>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th style={{ width: 34 }}><input type="checkbox" onChange={e => toggleAll(e.target.checked)} /></th>
                <th>Mã HĐ</th>
                <th>Số HĐ</th>
                <th>Tiêu đề</th>
                <th className="right">Giá trị</th>
                <th className="right">Đã ký</th>
                <th>Ngày tạo</th>
                <th>Trạng thái</th>
              </tr>
            </thead>
            <tbody>
              {rows.map(c => (
                <tr key={c.id} className="clickable" onClick={() => setSel(p => ({ ...p, [c.id]: !p[c.id] }))}>
                  <td className="center" onClick={e => e.stopPropagation()}>
                    <input type="checkbox" checked={Boolean(sel[c.id])} onChange={e => setSel(p => ({ ...p, [c.id]: e.target.checked }))} />
                  </td>
                  <td className="mono">{c.code}</td>
                  <td className="mono">{c.contractNo || '—'}</td>
                  <td><b>{c.title}</b></td>
                  <td className="right">{fmtMoney(c.value, c.currencyCode)}</td>
                  <td className="right">{c.signed}/{c.parties}</td>
                  <td>{fmtDate(c.createdAt)}</td>
                  <td><StatusBadge value={c.status} /></td>
                </tr>
              ))}
              {rows.length === 0 && <tr><td colSpan={8} className="center muted">Chưa có hợp đồng.</td></tr>}
            </tbody>
          </table>
        </div>
      </div>

      {res && (
        <div className="card">
          <h2 className="card-title">Kết quả xử lý hàng loạt</h2>
          <pre style={{ background: '#f8fafc', padding: 12, borderRadius: 6, overflow: 'auto', fontSize: 12 }}>
            {JSON.stringify(res, null, 2)}
          </pre>
        </div>
      )}
    </div>
  )
}
