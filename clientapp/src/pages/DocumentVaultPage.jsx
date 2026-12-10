/**
 * DocumentVaultPage.jsx — Kho Tài liệu Hợp đồng & Chứng từ (CKFinder Enterprise Vault).
 * Hợp nhất 4 màn hình CKFinder nguồn: connector.aspx, popup.aspx, popups.aspx, standalone.aspx.
 */
import React, { useEffect, useState } from 'react'
import { api, exportRowsToCsv, exportTablePdf, exportTableXlsx, fmtDateTime, fmtNum } from '../api'
import { Icon, SkeletonRows } from '../components/EnterprisePrimitives'
import { DetailDrawer, DetailFieldGrid, Flash, Modal, Pager, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

const DEFAULT_FOLDERS = ['/', '/HopDong', '/MauHopDong', '/PhuLuc', '/ChungThuSo']

/**
 * Trang quản lý Kho tài liệu hợp đồng & chọn nhanh tệp đính kèm.
 * @returns {JSX.Element} Giao diện Kho tài liệu CKFinder
 */
export default function DocumentVaultPage() {
  const [rows, setRows] = useState([])
  const [folders, setFolders] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(15)
  const [folder, setFolder] = useState('/')
  const [refType, setRefType] = useState('')
  const [q, setQ] = useState('')
  const [loading, setLoading] = useState(true)
  const [msg, setMsg] = useState(null)
  const [modal, setModal] = useState(null)
  const [detail, setDetail] = useState(null)
  const [selectedIds, setSelectedIds] = useState([])

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(null), 4000)
  }

  /**
   * Tải danh sách tài liệu theo thư mục, loại liên kết và từ khóa.
   * @param {number} p Trang hiện tại
   * @param {string} fld Thư mục đang chọn
   */
  const load = async (p = page, fld = folder, ps = pageSize) => {
    setLoading(true)
    try {
      const r = await api.documents({ q, folder: fld, refType, page: p, pageSize: ps })
      setRows(r.items || [])
      setTotal(r.totalCount ?? 0)
      setFolders(r.folders || [])
    } catch (e) {
      flash(false, e.message)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { load(page, folder, pageSize) }, [page, folder, pageSize])

  const buildVaultPayload = () => ({
    title: `Kho Tài liệu Hợp đồng & Chứng từ (${folder})`,
    subtitle: `Tổng ${total} tài liệu · Hiển thị ${rows.length} dòng`,
    fileName: 'KhoTaiLieuHopDong',
    columns: [
      { key: 'folderPath', label: 'Thư mục' },
      { key: 'fileName', label: 'Tên tệp' },
      { key: 'mimeType', label: 'Định dạng' },
      { key: 'sizeBytes', label: 'Kích thước (Bytes)' },
      { key: 'refContractCode', label: 'Mã HĐ liên kết' },
      { key: 'refType', label: 'Loại hồ sơ' },
    ],
    rows,
  })

  useVinaPageExport({
    title: 'Kho Tài liệu Hợp đồng & Chứng từ',
    onExcel: () => exportTableXlsx(buildVaultPayload()),
    onPdf: () => exportTablePdf(buildVaultPayload()),
  }, [rows, total, folder])

  /**
   * Lưu tài liệu mới hoặc cập nhật tài liệu đang chọn.
   * @param {React.FormEvent} e Sự kiện gửi form
   */
  const save = async (e) => {
    e.preventDefault()
    try {
      const payload = { ...modal, sizeBytes: Number(modal.sizeBytes || 128000) }
      if (modal.id) await api.updateDocument(modal.id, payload)
      else await api.createDocument(payload)
      setModal(null)
      flash(true, 'Đã lưu tài liệu vào kho lưu trữ!')
      load(page, folder)
    } catch (err) {
      flash(false, err.message)
    }
  }

  const togglePick = (id) => setSelectedIds(prev => prev.includes(id) ? prev.filter(x => x !== id) : [...prev, id])

  const copyLinks = () => {
    const picked = rows.filter(r => selectedIds.includes(r.id))
    const text = picked.map(p => `${p.fileName}: ${p.fileUrl}`).join('\n')
    if (navigator.clipboard && text) navigator.clipboard.writeText(text).catch(() => {})
    flash(true, `Đã chọn ${picked.length} tệp để đính kèm vào hợp đồng.`)
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Kho Tài liệu Hợp đồng &amp; Chứng từ</h1>
            <div className="muted">Lưu trữ tập trung bản PDF hợp đồng, phụ lục, mẫu biểu và chứng thư số công cộng.</div>
          </div>
          <div className="row">
            {selectedIds.length > 0 && (
              <button type="button" className="btn success sm" onClick={copyLinks}>
                Sao chép đường dẫn ({selectedIds.length})
              </button>
            )}
            <button type="button" className="btn ghost sm" onClick={() => exportRowsToCsv('kho-tai-lieu', rows)}>
              Xuất CSV
            </button>
            <button
              type="button"
              className="btn sm"
              onClick={() => setModal({
                folderPath: folder === '/' ? '/HopDong' : folder,
                fileName: '',
                fileUrl: '',
                mimeType: 'application/pdf',
                sizeBytes: 256000,
                refContractCode: '',
                refType: 'CONTRACT',
                description: '',
                flagPublic: true,
              })}
            >
              + Thêm tài liệu
            </button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="row" style={{ marginBottom: 14, flexWrap: 'wrap' }}>
          {DEFAULT_FOLDERS.map(f => {
            const match = folders.find(x => x.folderPath === f)
            const active = folder === f
            return (
              <button
                key={f}
                type="button"
                className={`btn sm ${active ? '' : 'ghost'}`}
                onClick={() => { setPage(0); setFolder(f) }}
              >
                <Icon name="folder" size={14} />
                <span>{f === '/' ? 'Tất cả thư mục' : f}</span>
                {match && <span className="nav-badge" style={{ marginLeft: 2 }}>{match.count}</span>}
              </button>
            )
          })}
        </div>

        <div className="filter-bar">
          <div className="f-item" style={{ flex: 2 }}>
            <label>Tìm kiếm tài liệu</label>
            <input
              value={q}
              placeholder="Tên tệp, mã tài liệu, mã hợp đồng..."
              onChange={e => setQ(e.target.value)}
              onKeyDown={e => e.key === 'Enter' && (setPage(0), load(0, folder))}
            />
          </div>
          <div className="f-item">
            <label>Phân loại liên kết</label>
            <select value={refType} onChange={e => setRefType(e.target.value)}>
              <option value="">Tất cả loại</option>
              <option value="CONTRACT">Hợp đồng (CONTRACT)</option>
              <option value="TEMPLATE">Mẫu hợp đồng (TEMPLATE)</option>
              <option value="ANNEX">Phụ lục (ANNEX)</option>
              <option value="CERT">Chứng thư số (CERT)</option>
            </select>
          </div>
          <button type="button" className="btn sm" onClick={() => { setPage(0); load(0, folder) }}>Lọc dữ liệu</button>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th style={{ width: 34 }}>Chọn</th>
                <th>Mã tài liệu</th>
                <th>Thư mục</th>
                <th>Tên tệp</th>
                <th>Phân loại</th>
                <th>Hợp đồng / Mẫu</th>
                <th className="right">Dung lượng</th>
                <th>Cập nhật</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <SkeletonRows cols={10} rows={5} />}
              {!loading && rows.length === 0 && (
                <tr><td colSpan={10} className="center muted" style={{ padding: 24 }}>Không có tài liệu nào trong thư mục này.</td></tr>
              )}
              {!loading && rows.map(r => (
                <tr key={r.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetail(r)}>
                  <td className="center" onClick={e => e.stopPropagation()}>
                    <input type="checkbox" checked={selectedIds.includes(r.id)} onChange={() => togglePick(r.id)} />
                  </td>
                  <td className="mono">{r.assetCode}</td>
                  <td><span className="pill">{r.folderPath}</span></td>
                  <td>
                    <b>{r.fileName}</b>
                    {r.description && <div className="muted" style={{ fontSize: 11.5 }}>{r.description}</div>}
                  </td>
                  <td>{r.refType}</td>
                  <td className="mono">{r.refContractCode || '—'}</td>
                  <td className="right tnum">{fmtNum(Math.max(1, Math.round((r.sizeBytes || 0) / 1024)))} KB</td>
                  <td>{fmtDateTime(r.createdAt)}</td>
                  <td><StatusBadge value={r.flagPublic ? 'ACTIVE' : 'PENDING'} /></td>
                  <td onClick={e => e.stopPropagation()}>
                    <div className="row">
                      <a className="btn ghost xs" href={r.fileUrl} target="_blank" rel="noreferrer">Mở</a>
                      <button type="button" className="btn gray xs" onClick={() => setModal({ ...r })}>Sửa</button>
                      <button
                        type="button"
                        className="btn danger xs"
                        onClick={async () => {
                          await api.deleteDocument(r.id)
                          flash(true, `Đã xóa ${r.fileName}`)
                          load(page, folder)
                        }}
                      >
                        Xóa
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <Pager page={page} pageSize={pageSize} total={total} onPage={setPage} onPageSize={sz => { setPage(0); setPageSize(sz) }} />
      </div>

      {modal && (
        <Modal
          title={modal.id ? `Cập nhật tài liệu — ${modal.assetCode}` : 'Thêm tài liệu mới vào kho lưu trữ'}
          size="wide"
          onClose={() => setModal(null)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setModal(null)}>Đóng</button>
              <button type="submit" form="doc-vault-form" className="btn">Lưu tài liệu</button>
            </>
          }
        >
          <form id="doc-vault-form" onSubmit={save}>
            <div className="form-grid">
              <div>
                <label>Thư mục lưu trữ</label>
                <select value={modal.folderPath} onChange={e => setModal(p => ({ ...p, folderPath: e.target.value }))}>
                  <option value="/HopDong">/HopDong</option>
                  <option value="/MauHopDong">/MauHopDong</option>
                  <option value="/PhuLuc">/PhuLuc</option>
                  <option value="/ChungThuSo">/ChungThuSo</option>
                </select>
              </div>
              <div>
                <label>Tên tệp *</label>
                <input required value={modal.fileName} onChange={e => setModal(p => ({ ...p, fileName: e.target.value }))} placeholder="VD: HD-2026-0015.pdf" />
              </div>
              <div>
                <label>Đường dẫn / URL tệp</label>
                <input value={modal.fileUrl} onChange={e => setModal(p => ({ ...p, fileUrl: e.target.value }))} placeholder="/Contract/Pdf/1" />
              </div>
              <div>
                <label>Phân loại liên kết</label>
                <select value={modal.refType} onChange={e => setModal(p => ({ ...p, refType: e.target.value }))}>
                  <option value="CONTRACT">CONTRACT</option>
                  <option value="TEMPLATE">TEMPLATE</option>
                  <option value="ANNEX">ANNEX</option>
                  <option value="CERT">CERT</option>
                </select>
              </div>
              <div>
                <label>Mã hợp đồng / mẫu tham chiếu</label>
                <input value={modal.refContractCode || ''} onChange={e => setModal(p => ({ ...p, refContractCode: e.target.value }))} placeholder="HD2605-0005" />
              </div>
              <div>
                <label>Dung lượng (byte)</label>
                <input type="number" value={modal.sizeBytes} onChange={e => setModal(p => ({ ...p, sizeBytes: e.target.value }))} />
              </div>
            </div>
            <div>
              <label>Mô tả tài liệu</label>
              <textarea rows={2} value={modal.description || ''} onChange={e => setModal(p => ({ ...p, description: e.target.value }))} />
            </div>
            <label style={{ display: 'flex', alignItems: 'center', gap: 6, marginTop: 10 }}>
              <input type="checkbox" checked={Boolean(modal.flagPublic)} onChange={e => setModal(p => ({ ...p, flagPublic: e.target.checked }))} />
              Công khai cho đối tác xem trong quá trình ký
            </label>
          </form>
        </Modal>
      )}

      {detail && (
        <DetailDrawer
          title={`${detail.assetCode} — ${detail.fileName}`}
          subtitle={`Thư mục: ${detail.folderPath} · Phân loại: ${detail.refType}`}
          onClose={() => setDetail(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setDetail(null)}>Đóng</button>
              {detail.fileUrl && (
                <a className="btn ghost sm" href={detail.fileUrl} target="_blank" rel="noreferrer">Mở tài liệu</a>
              )}
              <button type="button" className="btn sm" onClick={() => { const r = detail; setDetail(null); setModal({ ...r }) }}>Chỉnh sửa</button>
            </>
          }
        >
          <DetailFieldGrid record={detail} />
        </DetailDrawer>
      )}
    </div>
  )
}
