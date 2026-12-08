import React, { useEffect, useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { buildQs, exportContractsPdfUrl, exportContractsXlsxUrl, exportRowsToCsv, exportTablePdf, exportTableXlsx, extractList, reqData } from '../api'
import { Icon } from '../components/EnterprisePrimitives'
import { REPORTS_CATALOG } from '../data/reportsCatalog'
import { DetailDrawer, DetailFieldGrid, Flash, Pager, PickerField, StatusBadge } from '../components/UiKit'

function detectRptPicker(name = '') {
  const n = name.toLowerCase()
  if (n === 'mst') return 'orgBranch'
  if (n === 'usercode') return 'sysUser'
  return null
}

export default function ReportsHubPage() {
  const nav = useNavigate()
  const [search, setSearch] = useState('')
  const [selectedId, setSelectedId] = useState(REPORTS_CATALOG[0]?.id || '')
  const [filters, setFilters] = useState({})
  const [result, setResult] = useState(null)
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(15)
  const [loading, setLoading] = useState(false)
  const [err, setErr] = useState('')
  const [detailRow, setDetailRow] = useState(null)

  const filteredList = useMemo(() => {
    const q = search.trim().toLowerCase()
    return REPORTS_CATALOG.filter(r => {
      if (!q) return true
      return r.code.toLowerCase().includes(q) || r.title.toLowerCase().includes(q) || r.path.toLowerCase().includes(q)
    })
  }, [search])

  const active = useMemo(() => REPORTS_CATALOG.find(r => r.id === selectedId) || filteredList[0], [selectedId, filteredList])

  const runReport = async (rpt = active, flt = filters) => {
    if (!rpt) return
    setLoading(true); setErr('')
    try {
      const data = await reqData(rpt.path + buildQs({ ...(rpt.defaultParams || {}), ...flt }))
      setResult(data)
    } catch (e) { setErr(e.message); setResult(null) }
    finally { setLoading(false) }
  }

  useEffect(() => {
    setFilters({}); setResult(null); setErr(''); setPage(0)
    if (active) runReport(active, {})
  }, [active?.id])

  const rows = useMemo(() => {
    if (!result) return []
    const ext = extractList(result)
    if (ext.items.length > 0) return ext.items
    if (typeof result === 'object') {
      for (const k of Object.keys(result)) {
        if (Array.isArray(result[k])) return result[k]
      }
      return [result]
    }
    return []
  }, [result])

  const cols = useMemo(() => {
    if (rows.length === 0) return []
    return Object.keys(rows[0]).filter(k => rows[0][k] === null || typeof rows[0][k] !== 'object')
  }, [rows])

  const handleExportCsv = () => {
    if (!exportRowsToCsv(`${active?.code || 'Report'}.csv`, rows)) {
      setErr('Không có dữ liệu để xuất CSV.')
    }
  }

  const handleExportTableXlsx = () => {
    exportTableXlsx({
      title: active?.title || 'Báo cáo hệ thống',
      subtitle: `${active?.code || ''} · Tổng ${rows.length} dòng`,
      fileName: active?.code || 'Report',
      columns: cols.map(c => ({ key: c, label: c })),
      rows,
    }).catch(e => setErr(e.message))
  }

  const handleExportTablePdf = () => {
    exportTablePdf({
      title: active?.title || 'Báo cáo hệ thống',
      subtitle: `${active?.code || ''} · Tổng ${rows.length} dòng`,
      fileName: active?.code || 'Report',
      columns: cols.map(c => ({ key: c, label: c })),
      rows,
    }).catch(e => setErr(e.message))
  }

  const pagedRows = useMemo(() => rows.slice(page * pageSize, (page + 1) * pageSize), [rows, page, pageSize])

  return (
    <div style={{ display: 'grid', gridTemplateColumns: '300px minmax(0, 1fr)', gap: 16, alignItems: 'start' }}>
      <div className="card" style={{ padding: 12, position: 'sticky', top: 68, maxHeight: 'calc(100vh - 90px)', display: 'flex', flexDirection: 'column' }}>
        <h3 className="card-title" style={{ marginBottom: 8 }}>Trung tâm Báo cáo ({filteredList.length})</h3>
        <input
          placeholder="Tìm tên hoặc mã báo cáo..."
          value={search}
          onChange={e => setSearch(e.target.value)}
          style={{ marginBottom: 8 }}
        />
        <div style={{ overflowY: 'auto', flex: 1, display: 'flex', flexDirection: 'column', gap: 4 }}>
          {filteredList.map(r => (
            <button
              key={r.id}
              type="button"
              onClick={() => setSelectedId(r.id)}
              style={{
                textAlign: 'left', padding: '7px 9px', borderRadius: 6, border: '1px solid',
                borderColor: active?.id === r.id ? 'var(--primary)' : 'transparent',
                background: active?.id === r.id ? '#eff6ff' : 'transparent',
                cursor: 'pointer'
              }}
            >
              <div className="mono" style={{ fontWeight: 700, fontSize: 12, color: active?.id === r.id ? 'var(--primary)' : 'var(--ink)' }}>{r.code}</div>
              <div className="muted" style={{ fontSize: 11.5, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>{r.title}</div>
            </button>
          ))}
        </div>
      </div>

      <div style={{ minWidth: 0 }}>
        {active && (
          <div className="card">
            <div className="card-header">
              <div>
                <h1 className="card-title">{active.title}</h1>
                <div className="muted">Mã báo cáo: <span className="mono">{active.code}</span> · Nhấp vào dòng dữ liệu để xem chi tiết</div>
              </div>
              <div className="row">
                <button type="button" className="btn sm" onClick={() => { setPage(0); runReport(active, filters) }}>Chạy báo cáo</button>
                <button type="button" className="btn ghost sm" onClick={handleExportTableXlsx}>
                  <Icon name="excel" size={14} />
                  <span>Xuất Excel (.xlsx)</span>
                </button>
                <button type="button" className="btn ghost sm" onClick={handleExportTablePdf}>
                  <Icon name="printer" size={14} />
                  <span>In / Tải PDF</span>
                </button>
                <a className="btn ghost sm" href={exportContractsXlsxUrl()} download title="Xuất toàn bộ dữ liệu HĐ ra Excel">HĐ Excel</a>
                <a className="btn ghost sm" href={exportContractsPdfUrl()} target="_blank" rel="noreferrer" title="Xuất báo cáo tổng hợp HĐ ra PDF">HĐ PDF</a>
                <button type="button" className="btn ghost sm" onClick={handleExportCsv}>Xuất CSV</button>
              </div>
            </div>

            {active.filters.length > 0 && (
              <div className="filter-bar">
                {active.filters.map(f => {
                  if (f.type === 'select' && f.options) {
                    return (
                      <div className="f-item" key={f.name}>
                        <label>{f.label}</label>
                        <select value={filters[f.name] || ''} onChange={e => setFilters(p => ({ ...p, [f.name]: e.target.value }))}>
                          {f.options.map((o, i) => <option key={i} value={o.value}>{o.label}</option>)}
                        </select>
                      </div>
                    )
                  }
                  const pk = detectRptPicker(f.name)
                  if (pk) {
                    return (
                      <div className="f-item" key={f.name} style={{ minWidth: 185 }}>
                        <PickerField label={f.label} type={pk} value={filters[f.name] || ''}
                          onChange={v => setFilters(p => ({ ...p, [f.name]: v }))} />
                      </div>
                    )
                  }
                  return (
                    <div className="f-item" key={f.name}>
                      <label>{f.label}</label>
                      <input
                        type={f.type === 'date' ? 'date' : f.type === 'number' ? 'number' : 'text'}
                        value={filters[f.name] || ''}
                        onChange={e => setFilters(p => ({ ...p, [f.name]: e.target.value }))}
                        onKeyDown={e => e.key === 'Enter' && runReport(active, filters)}
                      />
                    </div>
                  )
                })}
              </div>
            )}

            {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

            <div className="muted" style={{ marginBottom: 8 }}>
              {loading ? 'Đang truy vấn dữ liệu báo cáo...' : `Kết quả: ${rows.length} dòng hiển thị.`}
            </div>

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    {cols.length > 0 ? cols.map(c => <th key={c}>{c}</th>) : <th>Dữ liệu</th>}
                  </tr>
                </thead>
                <tbody>
                  {!loading && rows.length === 0 && (
                    <tr><td colSpan={Math.max(1, cols.length)} className="center muted" style={{ padding: 20 }}>
                      Không có bản ghi nào khớp điều kiện lọc hiện tại.
                    </td></tr>
                  )}
                  {pagedRows.map((r, i) => (
                    <tr key={i} className="clickable" onClick={() => setDetailRow(r)}>
                      {cols.map(c => {
                        const v = r[c]
                        if (typeof v === 'boolean' || c.toLowerCase().includes('status') || c.toLowerCase() === 'flagactive') {
                          return <td key={c}><StatusBadge value={v} /></td>
                        }
                        return <td key={c}>{v === null || v === undefined || v === '' ? '—' : String(v)}</td>
                      })}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pager page={page} pageSize={pageSize} total={rows.length} onPage={setPage} onPageSize={sz => { setPage(0); setPageSize(sz) }} />
          </div>
        )}
      </div>

      {detailRow && (
        <DetailDrawer
          title={`Chi tiết dòng dữ liệu — ${active?.title || 'Báo cáo'}`}
          subtitle={`Mã báo cáo: ${active?.code || ''}`}
          onClose={() => setDetailRow(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setDetailRow(null)}>Đóng</button>
              {active?.id === 'rpt-contracts' && detailRow.id && (
                <button type="button" className="btn sm" onClick={() => nav(`/contracts?open=${detailRow.id}`)}>
                  Mở Hợp đồng
                </button>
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
