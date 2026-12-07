import React, { useMemo, useState } from 'react'
import { NavLink } from 'react-router-dom'
import { exportTablePdf, exportTableXlsx } from '../api'
import { SCREENS_110 } from '../data/screens110'
import { Icon } from '../components/EnterprisePrimitives'

export default function ScreensLauncherPage() {
  const [q, setQ] = useState('')
  const [folder, setFolder] = useState('ALL')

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
        s.provenance.toLowerCase().includes(kw)
      )
    })
  }, [q, folder])

  const exportPayload = () => ({
    title: 'Danh sách 110 Màn hình 1:1 QContract',
    subtitle: `Tổng số: ${filtered.length} / ${SCREENS_110.length} màn hình thuộc ${folders.length} thư mục`,
    fileName: 'QContract_110_Screens_1_1',
    columns: [
      { key: 'index', label: 'STT' },
      { key: 'folder', label: 'Thư mục' },
      { key: 'exactFile', label: 'File gốc' },
      { key: 'provenance', label: 'Nguồn 1:1' },
      { key: 'url', label: 'Đường dẫn HTML' },
      { key: 'apiUrl', label: 'API kết nối' },
      { key: 'description', label: 'Mô tả chức năng' },
    ],
    rows: filtered,
  })

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Tất cả Màn hình 1:1 QContract ({SCREENS_110.length} Màn hình / {folders.length} Thư mục)</h1>
          <div className="muted">Mỗi màn hình tương tác kết nối trực tiếp API thực của MiniContract và hỗ trợ xuất Excel (.xlsx) / PDF.</div>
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
          <input value={q} onChange={e => setQ(e.target.value)} placeholder="VD: CreateMulti, CustomerSign, Mst_Channel, FrmProsessing..." />
        </div>
        <div className="f-item" style={{ minWidth: 230 }}>
          <label>Thư mục nghiệp vụ ({folders.length})</label>
          <select value={folder} onChange={e => setFolder(e.target.value)}>
            <option value="ALL">Tất cả thư mục ({SCREENS_110.length})</option>
            {folders.map(([f, cnt]) => (
              <option key={f} value={f}>{f} ({cnt})</option>
            ))}
          </select>
        </div>
        <button type="button" className="btn gray sm" onClick={() => { setQ(''); setFolder('ALL') }}>Làm mới</button>
      </div>

      <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap', marginBottom: 14 }}>
        <button type="button" className={`btn xs ${folder === 'ALL' ? '' : 'gray'}`} onClick={() => setFolder('ALL')}>
          Tất cả ({SCREENS_110.length})
        </button>
        {folders.map(([f, cnt]) => (
          <button key={f} type="button" className={`btn xs ${folder === f ? '' : 'gray'}`} onClick={() => setFolder(f)}>
            {f} ({cnt})
          </button>
        ))}
      </div>

      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>#</th>
              <th>Thư mục</th>
              <th>Màn hình &amp; Nguồn 1:1</th>
              <th>Mô tả chức năng</th>
              <th>API kết nối</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {filtered.map(s => (
              <tr key={s.index}>
                <td className="mono">{s.index}</td>
                <td><span className="nav-badge" style={{ background: '#eef2ff', color: '#3730a3' }}>{s.folder}</span></td>
                <td>
                  <div><b>{s.exactFile}</b></div>
                  <div className="mono muted" style={{ fontSize: 11.5 }}>{s.provenance}</div>
                </td>
                <td style={{ maxWidth: 300 }}>{s.description}</td>
                <td className="mono" style={{ fontSize: 11.5 }}>{s.apiUrl}</td>
                <td>
                  <div className="row">
                    <a href={s.url} target="_blank" rel="noreferrer" className="btn xs">Mở màn 1:1 ↗</a>
                    <NavLink to={s.spaRoute || '/'} className="btn ghost xs">Mở SPA</NavLink>
                  </div>
                </td>
              </tr>
            ))}
            {filtered.length === 0 && (
              <tr><td colSpan={6} className="center muted" style={{ padding: 20 }}>Không tìm thấy màn hình phù hợp.</td></tr>
            )}
          </tbody>
        </table>
      </div>
    </div>
  )
}
