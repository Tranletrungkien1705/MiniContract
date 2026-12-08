import React, { useMemo, useState } from 'react'
import { NavLink } from 'react-router-dom'
import { exportTablePdf, exportTableXlsx } from '../api'
import { SCREENS_110 } from '../data/screens110'
import { Icon } from '../components/EnterprisePrimitives'
import { DetailDrawer, DetailFieldGrid, Pager } from '../components/UiKit'

export default function ScreensLauncherPage() {
  const [q, setQ] = useState('')
  const [folder, setFolder] = useState('ALL')
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(15)
  const [detailRow, setDetailRow] = useState(null)

  const folders = useMemo(() => {
    const map = new Map()
    for (const s of SCREENS_110) {
      map.set(s.folder, (map.get(s.folder) || 0) + 1)
    }
    return Array.from(map.entries()).sort((a, b) => a[0].localeCompare(b[0]))
  }, [])

  const filtered = useMemo(() => {
    const kw = q.trim().toLowerCase()
    return SCREENS_110.filter(s => {
      if (folder !== 'ALL' && s.folder !== folder) return false
      if (!kw) return true
      return (
        s.exactFile.toLowerCase().includes(kw) ||
        s.folder.toLowerCase().includes(kw) ||
        s.tenMan.toLowerCase().includes(kw) ||
        s.description.toLowerCase().includes(kw) ||
        s.provenance.toLowerCase().includes(kw) ||
        (s.apiUrl || '').toLowerCase().includes(kw)
      )
    })
  }, [q, folder])

  const paged = useMemo(() => filtered.slice(page * pageSize, (page + 1) * pageSize), [filtered, page, pageSize])

  const exportPayload = () => ({
    title: `Danh sách ${SCREENS_110.length} Màn hình Nghiệp vụ QContract React SPA`,
    subtitle: `Tổng số: ${filtered.length} / ${SCREENS_110.length} màn hình thuộc ${folders.length} phân hệ`,
    fileName: 'QContract_Screens_SPA',
    columns: [
      { key: 'index', label: 'STT' },
      { key: 'folder', label: 'Phân hệ' },
      { key: 'entityName', label: 'Đối tượng nghiệp vụ' },
      { key: 'exactFile', label: 'Màn hình nghiệp vụ' },
      { key: 'spaRoute', label: 'Route React SPA' },
      { key: 'description', label: 'Mô tả chức năng' },
    ],
    rows: filtered,
  })

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Danh mục {SCREENS_110.length} Màn hình Nghiệp vụ SPA ({folders.length} Phân hệ)</h1>
          <div className="muted">100% chuyển đổi sang React SPA thuần kết nối API thực của MiniContract và hỗ trợ xuất Excel (.xlsx) / PDF.</div>
        </div>
        <div className="row">
          <button type="button" className="btn ghost sm" onClick={() => exportTableXlsx(exportPayload())}>
            <Icon name="excel" size={14} />
            <span>Xuất Excel (.xlsx)</span>
          </button>
          <button type="button" className="btn ghost sm" onClick={() => exportTablePdf(exportPayload())}>
            <Icon name="printer" size={14} />
            <span>In / Tải PDF</span>
          </button>
        </div>
      </div>

      <div className="filter-bar">
        <div className="f-item" style={{ flex: 1 }}>
          <label>Tìm theo tên màn hình, thư mục, API hoặc mô tả</label>
          <input value={q} onChange={e => { setQ(e.target.value); setPage(0) }} placeholder="VD: CreateMulti, CustomerSign, Mst_Channel, FrmProsessing..." />
        </div>
        <div className="f-item" style={{ minWidth: 230 }}>
          <label>Thư mục nghiệp vụ ({folders.length})</label>
          <select value={folder} onChange={e => { setFolder(e.target.value); setPage(0) }}>
            <option value="ALL">Tất cả thư mục ({SCREENS_110.length})</option>
            {folders.map(([f, cnt]) => (
              <option key={f} value={f}>{f} ({cnt})</option>
            ))}
          </select>
        </div>
        <button type="button" className="btn gray sm" onClick={() => { setQ(''); setFolder('ALL'); setPage(0) }}>Làm mới</button>
      </div>

      <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap', marginBottom: 14 }}>
        <button type="button" className={`btn xs ${folder === 'ALL' ? '' : 'gray'}`} onClick={() => { setFolder('ALL'); setPage(0) }}>
          Tất cả ({SCREENS_110.length})
        </button>
        {folders.map(([f, cnt]) => (
          <button key={f} type="button" className={`btn xs ${folder === f ? '' : 'gray'}`} onClick={() => { setFolder(f); setPage(0) }}>
            {f} ({cnt})
          </button>
        ))}
      </div>

      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>#</th>
              <th>Phân hệ</th>
              <th>Màn hình &amp; Đối tượng</th>
              <th>Cột dữ liệu nghiệp vụ</th>
              <th>Mô tả chức năng</th>
              <th>Route SPA</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {paged.map(s => (
              <tr key={s.index} className="clickable" onClick={() => setDetailRow(s)}>
                <td className="mono">{s.index}</td>
                <td><span className="nav-badge" style={{ background: '#eef2ff', color: '#3730a3' }}>{s.folder}</span></td>
                <td>
                  <div><b>{s.exactFile}</b></div>
                  <div className="muted" style={{ fontSize: 11.5 }}>{s.entityName || 'Nghiệp vụ QContract'}</div>
                </td>
                <td style={{ maxWidth: 260 }}>
                  <div style={{ display: 'flex', flexWrap: 'wrap', gap: 4 }}>
                    {(s.domainColumns || []).slice(0, 5).map(col => (
                      <span key={col.key} className="nav-badge" style={{ background: '#f1f5f9', color: '#334155', fontSize: 10.5 }}>{col.label}</span>
                    ))}
                  </div>
                </td>
                <td style={{ maxWidth: 240 }}>{s.description}</td>
                <td className="mono" style={{ fontSize: 11.5 }}>{s.spaRoute || '/'}</td>
                <td onClick={e => e.stopPropagation()}>
                  <div className="row">
                    <button type="button" className="btn ghost xs" onClick={() => setDetailRow(s)}>Đặc tả</button>
                    <NavLink to={s.spaRoute || '/'} className="btn xs">Mở màn SPA</NavLink>
                  </div>
                </td>
              </tr>
            ))}
            {paged.length === 0 && (
              <tr><td colSpan={7} className="center muted" style={{ padding: 20 }}>Không tìm thấy màn hình phù hợp.</td></tr>
            )}
          </tbody>
        </table>
      </div>

      <Pager page={page} pageSize={pageSize} total={filtered.length} onPage={setPage} onPageSize={sz => { setPage(0); setPageSize(sz) }} />

      {detailRow && (
        <DetailDrawer
          title={`Đặc tả Màn hình SPA — ${detailRow.exactFile}`}
          subtitle={`${detailRow.folder} · ${detailRow.provenance}`}
          onClose={() => setDetailRow(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setDetailRow(null)}>Đóng</button>
              <NavLink to={detailRow.spaRoute || '/'} className="btn sm">Mở màn SPA ngay →</NavLink>
            </>
          }
        >
          <DetailFieldGrid record={detailRow} />
          {(detailRow.domainColumns || []).length > 0 && (
            <div style={{ marginTop: 14 }}>
              <div className="section-h">Cấu trúc cột dữ liệu nghiệp vụ ({detailRow.domainColumns.length} cột)</div>
              <div className="table-wrap">
                <table>
                  <thead><tr><th>STT</th><th>Tên cột nghiệp vụ</th><th>Khóa JSON API</th></tr></thead>
                  <tbody>
                    {detailRow.domainColumns.map((col, idx) => (
                      <tr key={col.key}>
                        <td className="center">{idx + 1}</td>
                        <td><b>{col.label}</b></td>
                        <td className="mono">{col.key}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}
        </DetailDrawer>
      )}
    </div>
  )
}
