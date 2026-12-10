import React, { useEffect, useState } from 'react'
import { NavLink, useNavigate } from 'react-router-dom'
import { api, contractPdfUrl, exportTablePdf, exportTableXlsx, fmtDate, fmtMoney } from '../api'
import { DetailDrawer, Flash, Pager, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

export default function SignMultiPage() {
  const nav = useNavigate()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(15)
  const [sel, setSel] = useState({})
  const [signType, setSignType] = useState('USBTOKEN')
  const [reason, setReason] = useState('Ký duyệt hợp đồng điện tử theo lô')
  const [res, setRes] = useState(null)
  const [detailRow, setDetailRow] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const load = async (p = page, ps = pageSize) => {
    try {
      const r = await api.contracts({ page: p, pageSize: ps })
      setRows(r.items || []); setTotal(r.total ?? r.totalCount ?? 0)
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => { load(page, pageSize) }, [page, pageSize])

  const buildBatchExportPayload = () => ({
    title: 'Danh sách Hợp đồng Ký số & Gửi ký theo lô',
    subtitle: `Trang ${page + 1} · Hiển thị ${rows.length}/${total} hợp đồng · Đã chọn ${Object.keys(sel).filter(k => sel[k]).length}`,
    fileName: 'KySoHopDongTheoLo',
    columns: [
      { key: 'code', label: 'Mã HĐ' },
      { key: 'contractNo', label: 'Số HĐ' },
      { key: 'title', label: 'Tiêu đề hợp đồng' },
      { key: 'value', label: 'Giá trị' },
      { key: 'currencyCode', label: 'Tiền tệ' },
      { key: 'status', label: 'Trạng thái' },
    ],
    rows,
  })

  useVinaPageExport({
    title: 'Ký số & Gửi ký nhiều Hợp đồng theo lô',
    onExcel: () => exportTableXlsx(buildBatchExportPayload()),
    onPdf: () => exportTablePdf(buildBatchExportPayload()),
  }, [rows, total, page, sel])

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
      setRes({ label, ...r })
      flash(true, `${label}: đã xử lý ${selectedIds.length} hợp đồng.`)
      await load()
    } catch (e) { flash(false, e.message) }
    finally { setBusy(false) }
  }

  const resultItems = res?.items || res?.results || []
  const okCount = res?.successContract ?? res?.successCount ?? resultItems.filter(x => x.ok || x.success).length
  const failCount = res?.failedContract ?? res?.failedCount ?? Math.max(0, resultItems.length - okCount)

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Ký số &amp; Gửi ký nhiều Hợp đồng theo lô</h1>
            <div className="muted">Chọn nhiều hợp đồng để gửi ký, ký số USB Token, Server HSM hoặc Remote CA cùng lúc.</div>
          </div>
          <div className="row">
            <NavLink className="btn ghost sm" to="/governance">Nhật ký Ký lô Audit</NavLink>
            <button type="button" className="btn ghost sm" onClick={() => load(page, pageSize)}>Làm mới</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item">
            <label>Phương thức ký lô</label>
            <select value={signType} onChange={e => setSignType(e.target.value)}>
              <option value="USBTOKEN">USB Token</option>
              <option value="SERVER">Server HSM / CA</option>
              <option value="REMOTE">Remote CA</option>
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
            onClick={() => execBatch(async () => {
              const out = await api.proBulkSign({ contractIds: selectedIds, signType, signingReason: reason }, false)
              return out.result || out
            }, 'Ký số USB lô (có Audit)')}>
            Ký số USB Lô
          </button>
          <button type="button" className="btn warning sm" disabled={busy}
            onClick={() => execBatch(async () => {
              const out = await api.proBulkSign({ contractIds: selectedIds, signType: 'REMOTE', signingReason: reason }, true)
              return out.result || out
            }, 'Ký số Remote lô (có Audit)')}>
            Ký số Remote Lô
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
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {rows.map(c => (
                <tr key={c.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow(c)}>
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
                  <td onClick={e => e.stopPropagation()}>
                    <a className="btn ghost xs" href={contractPdfUrl(c.id)} target="_blank" rel="noreferrer">PDF</a>
                  </td>
                </tr>
              ))}
              {rows.length === 0 && <tr><td colSpan={9} className="center muted">Chưa có hợp đồng.</td></tr>}
            </tbody>
          </table>
        </div>
        <Pager page={page} pageSize={pageSize} total={total} onPage={setPage} onPageSize={sz => { setPage(0); setPageSize(sz) }} />
      </div>

      {res && (
        <div className="card">
          <div className="card-header">
            <div>
              <h2 className="card-title">Kết quả xử lý hàng loạt · {res.label || 'Lô ký số'}</h2>
              <div className="muted">
                {res.batchGuid ? <>Mã lô: <span className="mono">{res.batchGuid}</span> · </> : null}
                Thành công: <b>{okCount}</b> · Thất bại: <b>{failCount}</b>
              </div>
            </div>
            <div className="row">
              <span className="badge success">Thành công: {okCount}</span>
              {failCount > 0 && <span className="badge danger">Lỗi: {failCount}</span>}
            </div>
          </div>

          {resultItems.length > 0 ? (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>STT</th>
                    <th>ID / Mã HĐ</th>
                    <th>Số HĐ</th>
                    <th>Kết quả</th>
                    <th>Chi tiết xử lý</th>
                    <th>Mở hồ sơ</th>
                  </tr>
                </thead>
                <tbody>
                  {resultItems.map((it, idx) => {
                    const isOk = Boolean(it.ok ?? it.success ?? it.message === 'OK')
                    const cid = it.contractId ?? it.id
                    return (
                      <tr key={idx} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => cid && nav(`/contracts?open=${cid}`)}>
                        <td>{idx + 1}</td>
                        <td className="mono">{it.contractCode || it.code || (cid ? `#${cid}` : '—')}</td>
                        <td className="mono">{it.contractNo || '—'}</td>
                        <td><StatusBadge value={isOk ? 'APPROVED' : 'CANCELED'} /></td>
                        <td>{it.message || it.errorDetail || (isOk ? 'Đã xử lý thành công' : 'Không thành công')}</td>
                        <td onClick={e => e.stopPropagation()}>
                          {cid ? (
                            <button type="button" className="btn ghost xs" onClick={() => nav(`/contracts?open=${cid}`)}>Xem chi tiết</button>
                          ) : '—'}
                        </td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          ) : (
            <div className="dl" style={{ marginBottom: 0 }}>
              <div className="dl-item"><span className="k">Thông điệp</span><span className="v">{res.msg || res.message || 'Đã hoàn tất xử lý lô'}</span></div>
              <div className="dl-item"><span className="k">Tổng xử lý</span><span className="v">{res.total ?? selectedIds.length} hợp đồng</span></div>
              <div className="dl-item"><span className="k">Thành công</span><span className="v">{okCount}</span></div>
            </div>
          )}
        </div>
      )}

      {detailRow && (
        <DetailDrawer
          title={`${detailRow.code} — ${detailRow.title}`}
          subtitle={`Số HĐ: ${detailRow.contractNo || 'Chưa cấp số'} · Ký ${detailRow.signed}/${detailRow.parties} bên`}
          onClose={() => setDetailRow(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setDetailRow(null)}>Đóng</button>
              <button type="button" className="btn ghost sm" onClick={() => {
                setSel(p => ({ ...p, [detailRow.id]: !p[detailRow.id] }))
                setDetailRow(null)
              }}>
                {sel[detailRow.id] ? 'Bỏ chọn khỏi lô' : 'Chọn vào lô ký'}
              </button>
              <button type="button" className="btn sm" onClick={() => nav(`/contracts?open=${detailRow.id}`)}>
                Mở chi tiết &amp; Ký ngay
              </button>
            </>
          }
        >
          <div className="dl">
            <div className="dl-item"><span className="k">Mã hợp đồng</span><span className="v mono">{detailRow.code}</span></div>
            <div className="dl-item"><span className="k">Số hợp đồng</span><span className="v mono">{detailRow.contractNo || '—'}</span></div>
            <div className="dl-item"><span className="k">Giá trị</span><span className="v">{fmtMoney(detailRow.value, detailRow.currencyCode)}</span></div>
            <div className="dl-item"><span className="k">Tiến độ ký</span><span className="v">{detailRow.signed}/{detailRow.parties} bên</span></div>
            <div className="dl-item"><span className="k">Phương thức ký</span><span className="v">{detailRow.signType || 'USBTOKEN'}</span></div>
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={detailRow.status} /></span></div>
            <div className="dl-item"><span className="k">Ngày tạo</span><span className="v">{fmtDate(detailRow.createdAt)}</span></div>
          </div>
        </DetailDrawer>
      )}
    </div>
  )
}
