import React, { useEffect, useMemo, useState } from 'react'
import { useParams } from 'react-router-dom'
import { api, exportTablePdf, exportTableXlsx } from '../api'
import { CATALOG_REGISTRY } from '../data/catalogRegistry'
import { Icon } from '../components/EnterprisePrimitives'
import { DetailDrawer, DetailFieldGrid, Flash, Modal, Pager, PickerField, StatusBadge, getPropCI } from '../components/UiKit'

function detectPickerType(fieldName = '') {
  const n = fieldName.toLowerCase()
  if (n === 'provincecode') return 'province'
  if (n === 'districtcode') return 'district'
  if (n === 'wardcode') return 'ward'
  if (n === 'areacode' || n === 'areacodeparent') return 'area'
  if (n === 'customergrpcode' || n === 'customergrpcodeparent') return 'customerGroup'
  if (n === 'customersourcecode' || n === 'customersourcecodeparent') return 'customerSource'
  if (n === 'govidtype') return 'govIdType'
  if (n === 'customercode') return 'customer'
  if (n === 'productcode') return 'product'
  if (n === 'mst') return 'orgBranch'
  return null
}

export default function GenericModulePage() {
  const { moduleId } = useParams()
  const mod = useMemo(() => CATALOG_REGISTRY.find(x => x.id === moduleId) || CATALOG_REGISTRY[0], [moduleId])

  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(15)
  const [filters, setFilters] = useState({})
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [editModal, setEditModal] = useState(null)
  const [detailRow, setDetailRow] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  useEffect(() => {
    setPage(0); setFilters({}); setMsg(null); setEditModal(null); setDetailRow(null)
  }, [mod?.id])

  const load = async (p = page, f = filters, ps = pageSize) => {
    if (!mod) return
    setLoading(true)
    try {
      const r = await api.list(mod.path, { ...f, page: p, pageSize: ps })
      setRows(r.items); setTotal(r.total)
    } catch (e) { flash(false, e.message); setRows([]); setTotal(0) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(page, filters, pageSize) }, [mod?.id, page, pageSize])

  const cols = useMemo(() => {
    if (mod?.columns && mod.columns.length > 0) {
      return mod.columns
    }
    if (rows.length > 0) {
      const keys = Object.keys(rows[0]).filter(k => {
        const v = rows[0][k]
        if (v !== null && typeof v === 'object') return false
        return !['orgId', 'orgID', 'networkID', 'codeGuid', 'logLUDTimeUTC', 'logLUBy', 'updatedAt', 'createdAt', 'bodyTemplate'].includes(k)
      })
      return keys.map(k => ({ key: k, label: k }))
    }
    return mod ? mod.fields.map(f => ({ key: f.name, label: f.label })) : []
  }, [rows, mod])

  if (!mod) return <div className="card">Không tìm thấy danh mục.</div>

  const getRowKey = (row) => {
    const val = getPropCI(row, mod.keyParam)
    if (val !== undefined && val !== null && val !== '') return String(val)
    const firstKey = Object.keys(row).find(k => k.toLowerCase().endsWith('code') || k.toLowerCase().endsWith('no') || k.toLowerCase() === 'id')
    return firstKey ? String(row[firstKey]) : ''
  }

  const doDelete = async (row) => {
    const k = getRowKey(row)
    if (!k) return flash(false, 'Không xác định được khóa bản ghi để xóa.')
    try {
      await api.remove(mod.path, k)
      flash(true, `Đã xóa bản ghi ${k}!`)
      load(page, filters)
    } catch (e) { flash(false, e.message) }
  }

  const doAction = async (row, act) => {
    const k = getRowKey(row)
    try {
      await api.postAction(`${mod.path}/${encodeURIComponent(k)}/${act.code}`, {})
      flash(true, `Đã thực hiện "${act.label}" cho ${k}!`)
      load(page, filters)
    } catch (e) { flash(false, e.message) }
  }

  const [exporting, setExporting] = useState(false)

  const buildExportPayload = async () => {
    let exportRows = rows
    try {
      const res = await api.list(mod.path, { ...filters, page: 0, pageSize: 200 })
      if (res.items && res.items.length > 0) exportRows = res.items
    } catch { /* fallback to current page rows */ }
    return {
      title: `${mod.title} (${mod.code})`,
      subtitle: `${mod.group} · Tổng số bản ghi: ${exportRows.length}`,
      fileName: mod.code.replace(/[^a-zA-Z0-9_-]/g, '_'),
      columns: cols.map(c => ({ key: c.key, label: c.label })),
      rows: exportRows,
    }
  }

  const doExportXlsx = async () => {
    setExporting(true)
    try {
      await exportTableXlsx(await buildExportPayload())
      flash(true, `Đã xuất Excel (.xlsx) cho ${mod.title}!`)
    } catch (e) { flash(false, e.message) }
    finally { setExporting(false) }
  }

  const doExportPdf = async () => {
    setExporting(true)
    try {
      await exportTablePdf(await buildExportPayload())
    } catch (e) { flash(false, e.message) }
    finally { setExporting(false) }
  }

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <div className="row" style={{ gap: 8, alignItems: 'center' }}>
            <h1 className="card-title" style={{ margin: 0 }}>{mod.title}</h1>
            <span className="nav-badge" style={{ background: '#eef2ff', color: '#3730a3' }}>{mod.code}</span>
          </div>
          <div className="muted">Danh mục Master QContract · {mod.group} · Tổng {total} bản ghi</div>
        </div>
        <div className="row">
          {mod.hasExport && (
            <>
              <button type="button" className="btn ghost sm" disabled={exporting} onClick={doExportXlsx}>
                <Icon name="excel" size={14} />
                <span>Xuất Excel (.xlsx)</span>
              </button>
              <button type="button" className="btn ghost sm" disabled={exporting} onClick={doExportPdf}>
                <Icon name="printer" size={14} />
                <span>In / Tải PDF</span>
              </button>
            </>
          )}
          {mod.canCreate && (
            <button type="button" className="btn sm" onClick={() => {
              const init = {}
              mod.fields.forEach(f => { init[f.name] = f.defaultVal !== undefined ? f.defaultVal : (f.type === 'checkbox' ? true : '') })
              setEditModal({ mode: 'create', row: init })
            }}>+ Thêm mới</button>
          )}
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="filter-bar">
        {(mod.filters.length > 0 ? mod.filters : [{ name: 'q', label: 'Từ khóa', type: 'text' }]).map(fl => {
          if (fl.type === 'select' && fl.options) {
            return (
              <div className="f-item" key={fl.name}>
                <label>{fl.label}</label>
                <select value={filters[fl.name] ?? ''} onChange={e => setFilters(prev => ({ ...prev, [fl.name]: e.target.value }))}>
                  {fl.options.map((o, i) => <option key={i} value={o.value}>{o.label}</option>)}
                </select>
              </div>
            )
          }
          const ptype = detectPickerType(fl.name)
          if (ptype && mod.id !== 'provinces' && mod.id !== 'districts' && mod.id !== 'wards') {
            return (
              <div className="f-item" key={fl.name} style={{ minWidth: 190 }}>
                <PickerField label={fl.label} type={ptype} value={filters[fl.name] || ''}
                  onChange={v => setFilters(prev => ({ ...prev, [fl.name]: v }))} />
              </div>
            )
          }
          return (
            <div className="f-item" key={fl.name}>
              <label>{fl.label}</label>
              <input
                type={fl.type === 'date' ? 'date' : fl.type === 'number' ? 'number' : 'text'}
                value={filters[fl.name] || ''}
                onChange={e => setFilters(prev => ({ ...prev, [fl.name]: e.target.value }))}
                onKeyDown={e => e.key === 'Enter' && (setPage(0), load(0, filters))}
              />
            </div>
          )
        })}
        <button type="button" className="btn sm" onClick={() => { setPage(0); load(0, filters) }}>Tìm kiếm</button>
        <button type="button" className="btn gray sm" onClick={() => { setFilters({}); setPage(0); load(0, {}) }}>Làm mới</button>
      </div>

      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              {cols.map(c => <th key={c.key}>{c.label}</th>)}
              {(mod.canEdit || mod.canDelete || (mod.actions && mod.actions.length > 0)) && <th>Thao tác</th>}
            </tr>
          </thead>
          <tbody>
            {loading && <tr><td colSpan={cols.length + 1} className="center muted" style={{ padding: 20 }}>Đang tải dữ liệu...</td></tr>}
            {!loading && rows.length === 0 && <tr><td colSpan={cols.length + 1} className="center muted" style={{ padding: 20 }}>Chưa có dữ liệu.</td></tr>}
            {!loading && rows.map((row, idx) => (
              <tr key={getRowKey(row) + '_' + idx} className="clickable" onClick={() => setDetailRow(row)}>
                {cols.map(c => {
                  const val = getPropCI(row, c.key)
                  if (typeof val === 'boolean' || c.key.toLowerCase().includes('status') || c.key.toLowerCase().startsWith('flag')) {
                    return <td key={c.key}><StatusBadge value={val} /></td>
                  }
                  const isMono = c.key.toLowerCase().endsWith('code') || c.key.toLowerCase().endsWith('no') || c.key.toLowerCase() === 'mst'
                  return <td key={c.key} className={isMono ? 'mono' : ''}>{val === null || val === undefined || val === '' ? '—' : String(val)}</td>
                })}
                {(mod.canEdit || mod.canDelete || (mod.actions && mod.actions.length > 0)) && (
                  <td onClick={e => e.stopPropagation()}>
                    <div className="row">
                      <button type="button" className="btn ghost xs" onClick={() => setDetailRow(row)}>Chi tiết</button>
                      {mod.canEdit && (
                        <button type="button" className="btn ghost xs" onClick={() => setEditModal({ mode: 'edit', row, key: getRowKey(row) })}>Sửa</button>
                      )}
                      {(mod.actions || []).map(act => (
                        <button key={act.code} type="button" className={`btn ${act.cls || 'success'} xs`} onClick={() => doAction(row, act)}>{act.label}</button>
                      ))}
                      {mod.canDelete && (
                        <button type="button" className="btn danger xs" onClick={() => doDelete(row)}>Xóa</button>
                      )}
                    </div>
                  </td>
                )}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Pager page={page} pageSize={pageSize} total={total} onPage={setPage} onPageSize={sz => { setPage(0); setPageSize(sz) }} />

      {editModal && (
        <GenericEditModal
          mod={mod}
          mode={editModal.mode}
          initialRow={editModal.row}
          editKey={editModal.key}
          onClose={() => setEditModal(null)}
          onSaved={(text) => { setEditModal(null); flash(true, text); load(page, filters) }}
        />
      )}

      {detailRow && (
        <DetailDrawer
          title={`Chi tiết ${mod.title} — ${getRowKey(detailRow) || '#'}`}
          subtitle={mod.group}
          onClose={() => setDetailRow(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setDetailRow(null)}>Đóng</button>
              {(mod.actions || []).map(act => (
                <button key={act.code} type="button" className={`btn ${act.cls || 'success'} sm`} onClick={() => { doAction(detailRow, act); setDetailRow(null) }}>
                  {act.label}
                </button>
              ))}
              {mod.canEdit && (
                <button type="button" className="btn sm" onClick={() => {
                  const r = detailRow
                  setDetailRow(null)
                  setEditModal({ mode: 'edit', row: r, key: getRowKey(r) })
                }}>
                  Chỉnh sửa
                </button>
              )}
            </>
          }
        >
          <DetailFieldGrid
            record={detailRow}
            labels={Object.fromEntries((mod.fields || []).map(f => [f.name, f.label]))}
          />
        </DetailDrawer>
      )}
    </div>
  )
}

function GenericEditModal({ mod, mode, initialRow, editKey, onClose, onSaved }) {
  const [form, setForm] = useState(() => {
    const obj = {}
    mod.fields.forEach(f => {
      const existing = getPropCI(initialRow, f.name)
      if (f.type === 'checkbox') {
        obj[f.name] = existing !== undefined && existing !== null ? Boolean(existing) : Boolean(f.defaultVal)
      } else {
        obj[f.name] = existing !== undefined && existing !== null ? String(existing) : (f.defaultVal !== undefined ? String(f.defaultVal) : '')
      }
    })
    return obj
  })
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      const payload = {}
      mod.fields.forEach(f => {
        const raw = form[f.name]
        if (f.type === 'number') {
          if (raw !== '' && raw !== undefined) payload[f.name] = Number(raw)
        } else if (f.type === 'checkbox') {
          payload[f.name] = Boolean(raw)
        } else {
          if (raw !== '' || f.required) payload[f.name] = raw ?? ''
        }
      })
      if (mode === 'create') {
        await api.create(mod.path, payload)
        onSaved(`Đã thêm mới ${mod.code} thành công!`)
      } else {
        await api.update(mod.path, editKey, payload)
        onSaved(`Đã cập nhật ${mod.code} (${editKey}) thành công!`)
      }
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={`${mode === 'create' ? 'Thêm mới' : 'Cập nhật'} — ${mod.title}`}
      size="wide"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="gen-edit-form" className="btn" disabled={saving}>
            {saving ? 'Đang lưu...' : 'Lưu dữ liệu'}
          </button>
        </>
      }
    >
      <form id="gen-edit-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          {mod.fields.map(f => {
            const locked = mode === 'edit' && f.lockOnEdit
            const ptype = !locked ? detectPickerType(f.name) : null
            if (ptype && mod.id !== 'provinces' && !(mod.id === 'districts' && f.name === 'districtCode') && !(mod.id === 'wards' && f.name === 'wardCode')) {
              return (
                <PickerField
                  key={f.name}
                  label={f.label}
                  type={ptype}
                  value={form[f.name]}
                  required={f.required}
                  onChange={v => setForm(p => ({ ...p, [f.name]: v }))}
                />
              )
            }
            if (f.type === 'checkbox') {
              return (
                <div key={f.name} style={{ display: 'flex', alignItems: 'center', gap: 8, paddingTop: 20 }}>
                  <input id={`chk-${f.name}`} type="checkbox" checked={Boolean(form[f.name])} onChange={e => setForm(p => ({ ...p, [f.name]: e.target.checked }))} />
                  <label htmlFor={`chk-${f.name}`} style={{ margin: 0, cursor: 'pointer' }}>{f.label}</label>
                </div>
              )
            }
            if (f.type === 'select' && f.options) {
              return (
                <div key={f.name}>
                  <label>{f.label}{f.required && <span style={{ color: 'var(--danger)' }}> *</span>}</label>
                  <select value={form[f.name] ?? ''} disabled={locked} onChange={e => setForm(p => ({ ...p, [f.name]: e.target.value }))}>
                    {f.options.map((o, i) => <option key={i} value={o.value}>{o.label}</option>)}
                  </select>
                </div>
              )
            }
            if (f.type === 'textarea') {
              return (
                <div key={f.name} style={{ gridColumn: '1 / -1' }}>
                  <label>{f.label}</label>
                  <textarea rows={3} value={form[f.name] ?? ''} onChange={e => setForm(p => ({ ...p, [f.name]: e.target.value }))} />
                </div>
              )
            }
            return (
              <div key={f.name}>
                <label>{f.label}{f.required && <span style={{ color: 'var(--danger)' }}> *</span>}</label>
                <input
                  type={f.type === 'number' ? 'number' : 'text'}
                  value={form[f.name] ?? ''}
                  readOnly={locked}
                  required={f.required}
                  onChange={e => setForm(p => ({ ...p, [f.name]: e.target.value }))}
                />
              </div>
            )
          })}
        </div>
      </form>
    </Modal>
  )
}
