import React, { useEffect, useState } from 'react'
import { api, exportRowsToCsv, exportTablePdf, exportTableXlsx, fmtMoney } from '../api'
import { openPdfPreview } from '../components/PdfPreviewModal'
import { DetailDrawer, DetailFieldGrid, Flash, Modal, Pager, PickerField, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

const MEDIA_SPLIT_RX = /(?:\r?\n|;\s*(?=https?:|data:|\/)|(?<!base64),\s*(?=https?:|data:|\/))/i

function splitMediaUrls(raw) {
  if (!raw) return []
  if (Array.isArray(raw)) return raw.map(x => String(x || '').trim()).filter(Boolean)
  return String(raw).split(MEDIA_SPLIT_RX).map(x => x.trim()).filter(Boolean)
}

function buildProductFallbackSvg(p) {
  const bg = p?.productType === 'SERVICE' ? '#0284c7' : p?.productType === 'COMBO' ? '#7c3aed' : '#0d9488'
  const code = String(p?.productCodeUser || p?.productCode || 'SP').replace(/[<>&"']/g, '').slice(0, 18)
  const name = String(p?.productName || 'Hàng hóa QContract').replace(/[<>&"']/g, '').slice(0, 26)
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="240" height="160" viewBox="0 0 240 160"><rect width="240" height="160" rx="10" fill="${bg}"/><text x="50%" y="44%" fill="#ffffff" font-family="sans-serif" font-size="14" font-weight="700" text-anchor="middle">${code}</text><text x="50%" y="65%" fill="#e2e8f0" font-family="sans-serif" font-size="11" text-anchor="middle">${name}</text></svg>`
  return `data:image/svg+xml;utf8,${encodeURIComponent(svg)}`
}

function extractProductMedia(p) {
  const imgs = Array.isArray(p?.images) ? p.images.map(i => i.productImagePath).filter(Boolean) : []
  const extraImgs = splitMediaUrls(p?.imagePath || p?.primaryImageUrl)
  const allImgs = [...new Set([...imgs, ...extraImgs])]
  const files = Array.isArray(p?.files) ? p.files : []
  const videoFile = files.find(f =>
    (f.productFileSpec || '').toLowerCase().includes('video') ||
    /\.(mp4|webm)(\?|$)/i.test(f.productFilePath || '') ||
    String(f.productFilePath || '').startsWith('data:video/')
  )
  const pdfFile = files.find(f =>
    (f.productFileSpec || '').toLowerCase().includes('pdf') ||
    /\.pdf(\?|$)/i.test(f.productFilePath || '') ||
    String(f.productFilePath || '').startsWith('data:application/pdf')
  )
  return {
    images: allImgs,
    primaryImage: allImgs[0] || buildProductFallbackSvg(p),
    videoUrl: p?.videoUrl ?? (videoFile?.productFilePath || ''),
    pdfUrl: p?.pdfFilePath ?? (pdfFile?.productFilePath || ''),
    pdfName: pdfFile?.productFileName || 'spec.pdf',
  }
}

export default function ProductsPage() {
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(15)
  const [kw, setKw] = useState('')
  const [lookups, setLookups] = useState(null)
  const [modal, setModal] = useState(null)
  const [bomModal, setBomModal] = useState(null)
  const [detail, setDetail] = useState(null)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const load = async (p = page, q = kw, ps = pageSize) => {
    try {
      const r = await api.products({ keyword: q, page: p, pageSize: ps })
      setRows(r.items || []); setTotal(r.totalCount ?? 0)
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => {
    api.productLookups().then(setLookups).catch(e => flash(false, e?.message || 'Không tải được danh mục nhóm hàng.'))
    load(page, kw, pageSize)
  }, [page, pageSize])

  const buildProductsPayload = () => ({
    title: 'Danh mục Hàng hóa & Định mức Thành phần',
    subtitle: `Từ khóa: ${kw || 'Tất cả'} · Tổng ${total} mặt hàng`,
    fileName: 'HangHoaDinhMuc',
    columns: [
      { key: 'productCodeUser', label: 'Mã HH' },
      { key: 'productName', label: 'Tên hàng hóa' },
      { key: 'productTypeName', label: 'Loại' },
      { key: 'productGrpName', label: 'Nhóm' },
      { key: 'unitCode', label: 'ĐVT' },
      { key: 'upSell', label: 'Giá bán' },
      { key: 'vatRateCode', label: 'VAT %' },
      { key: 'flagActive', label: 'Trạng thái' },
    ],
    rows: rows.map(p => ({ ...p, productCodeUser: p.productCodeUser || p.productCode })),
  })

  useVinaPageExport({
    title: 'Hàng hóa & Định mức',
    onExcel: () => exportTableXlsx(buildProductsPayload()),
    onPdf: () => exportTablePdf(buildProductsPayload()),
  }, [rows, total, kw])

  const save = async (e) => {
    e.preventDefault()
    try {
      const imageUrls = splitMediaUrls(modal.imagePath)
      const files = []
      if (modal.videoUrl && modal.videoUrl.trim()) {
        files.push({
          productFileName: 'intro-video.mp4',
          productFilePath: modal.videoUrl.trim(),
          productFileSpec: 'video/mp4',
          productFileDesc: 'Video giới thiệu hàng hóa',
          flagIsFilePath: true,
        })
      }
      if (modal.pdfFilePath && modal.pdfFilePath.trim()) {
        files.push({
          productFileName: modal.pdfFileName || 'spec-doc.pdf',
          productFilePath: modal.pdfFilePath.trim(),
          productFileSpec: 'application/pdf',
          productFileDesc: 'Tài liệu đặc tả PDF',
          flagIsFilePath: true,
        })
      }
      const payload = {
        ...modal,
        upBuy: Number(modal.upBuy || 0),
        upSell: Number(modal.upSell || 0),
        valConvert: Number(modal.valConvert || 1),
        images: imageUrls.map((u, idx) => ({
          productImagePath: u,
          productImageName: `product-${idx + 1}.png`,
          flagIsImagePath: true,
          flagPrimaryImage: idx === 0,
        })),
        files,
      }
      if (modal.id) await api.updateProduct(modal.id, payload)
      else await api.createProduct(payload)
      setModal(null)
      flash(true, 'Đã lưu hàng hóa!')
      load(page, kw)
    } catch (err) { flash(false, err.message) }
  }

  const openEditProduct = async (p) => {
    let source = p
    try {
      const full = await api.product(p.id)
      if (full) source = full
    } catch { /* fallback to row */ }
    const media = extractProductMedia(source)
    setModal({
      ...source,
      imagePath: media.images.join('\n'),
      videoUrl: media.videoUrl,
      pdfFilePath: media.pdfUrl,
      pdfFileName: media.pdfName,
    })
  }

  const openDetailProduct = async (p) => {
    setDetail(p)
    try {
      const full = await api.product(p.id)
      if (full) setDetail(full)
    } catch { /* keep row summary */ }
  }

  const handleModalMediaFile = (field, file, append = false) => {
    if (!file) return
    const reader = new FileReader()
    reader.onload = () => {
      const dataUrl = typeof reader.result === 'string' ? reader.result : ''
      if (!dataUrl) return
      setModal(prev => {
        if (!prev) return prev
        if (append) {
          const cur = (prev[field] || '').trim()
          return { ...prev, [field]: cur ? `${cur}\n${dataUrl}` : dataUrl }
        }
        return {
          ...prev,
          [field]: dataUrl,
          ...(field === 'pdfFilePath' ? { pdfFileName: file.name || 'spec-doc.pdf' } : {}),
        }
      })
    }
    reader.readAsDataURL(file)
  }

  const openBom = async (p) => {
    try {
      const b = await api.getBom(p.id)
      setBomModal({ id: p.id, name: p.productName, items: b.items || [] })
    } catch (e) { flash(false, e.message) }
  }

  const saveBom = async () => {
    try {
      await api.saveBom(bomModal.id, bomModal.items.map(x => ({
        productCode: x.productCode,
        qty: Number(x.qty || 1),
        upBuy: Number(x.upBuy || 0),
        upSell: Number(x.upSell || 0),
      })))
      setBomModal(null)
      flash(true, 'Đã lưu định mức BOM!')
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Quản lý Hàng hóa &amp; Định mức Thành phần</h1>
          <div className="muted">Quản lý danh mục hàng hóa/dịch vụ, đơn giá, thuế VAT &amp; cấu trúc định mức đa dòng.</div>
        </div>
        <div className="row">
          <button type="button" className="btn ghost sm" onClick={() => exportRowsToCsv('HangHoaDichVu', rows)}>Xuất CSV</button>
          <button type="button" className="btn sm" onClick={() => setModal({
            productCodeUser: '', productName: '', productType: lookups?.types?.[0]?.productType || 'PRODUCT',
            productGrpCode: lookups?.groups?.[0]?.productGrpCode || 'GRP01', unitCode: 'Cái', upBuy: 0, upSell: 0, vatRateCode: '10', flagActive: true
          })}>+ Thêm Hàng hóa</button>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="filter-bar">
        <div className="f-item" style={{ flex: 1 }}>
          <label>Mã / Tên hàng hóa</label>
          <input value={kw} onChange={e => setKw(e.target.value)} onKeyDown={e => e.key === 'Enter' && (setPage(0), load(0, kw))} />
        </div>
        <button type="button" className="btn sm" onClick={() => { setPage(0); load(0, kw) }}>Tìm kiếm</button>
      </div>

      <div className="table-wrap">
        <table>
          <thead><tr><th>Ảnh / Media</th><th>Mã HH</th><th>Tên hàng hóa</th><th>Loại</th><th>Nhóm</th><th>ĐVT</th><th className="right">Giá bán</th><th>VAT</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
          <tbody>
            {rows.map(p => {
              const media = extractProductMedia(p)
              const fallbackSvg = buildProductFallbackSvg(p)
              return (
              <tr key={p.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => openDetailProduct(p)}>
                <td onClick={e => e.stopPropagation()}>
                  <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
                    <img
                      src={media.primaryImage}
                      alt={p.productName}
                      data-zoomable="1"
                      data-zoom-title={`${p.productCodeUser || p.productCode} — ${p.productName}`}
                      onError={e => { if (e.currentTarget.src !== fallbackSvg) e.currentTarget.src = fallbackSvg }}
                      style={{ width: 44, height: 32, objectFit: 'cover', borderRadius: 6, border: '1px solid #cbd5e1', cursor: 'zoom-in', background: '#f8fafc' }}
                    />
                    {(media.videoUrl || media.pdfUrl) && (
                      <span className="muted" style={{ fontSize: 11, whiteSpace: 'nowrap' }}>
                        {media.videoUrl ? '🎬' : ''}{media.pdfUrl ? ' 📄' : ''}
                      </span>
                    )}
                  </div>
                </td>
                <td className="mono">{p.productCodeUser || p.productCode}</td>
                <td><b>{p.productName}</b></td>
                <td>{p.productTypeName || p.productType}</td>
                <td>{p.productGrpName || p.productGrpCode}</td>
                <td>{p.unitCode || '—'}</td>
                <td className="right">{fmtMoney(p.upSell)}</td>
                <td>{p.vatRateCode || '—'}%</td>
                <td><StatusBadge value={p.flagActive} /></td>
                <td onClick={e => e.stopPropagation()}>
                  <div className="row">
                    <button type="button" className="btn ghost xs" onClick={() => openEditProduct(p)}>Sửa</button>
                    <button type="button" className="btn ghost xs" onClick={() => openBom(p)}>BOM</button>
                    <button type="button" className="btn danger xs" onClick={async () => { await api.deleteProducts([p.id]); flash(true, 'Đã xóa hàng hóa!'); load(page, kw) }}>Xóa</button>
                  </div>
                </td>
              </tr>
              )
            })}
            {rows.length === 0 && <tr><td colSpan={10} className="center muted">Chưa có hàng hóa.</td></tr>}
          </tbody>
        </table>
      </div>
      <Pager page={page} pageSize={pageSize} total={total} onPage={setPage} onPageSize={sz => { setPage(0); setPageSize(sz) }} />

      {modal && (
        <Modal title={modal.id ? `Sửa Hàng hóa — ${modal.productCodeUser}` : 'Thêm mới Hàng hóa'} size="wide" onClose={() => setModal(null)}
          footer={<><button type="button" className="btn gray" onClick={() => setModal(null)}>Hủy</button><button type="submit" form="prd-form" className="btn">Lưu hàng hóa</button></>}>
          <form id="prd-form" onSubmit={save} className="form-grid">
            <div><label>Mã hàng hóa *</label><input required value={modal.productCodeUser || ''} onChange={e => setModal(p => ({ ...p, productCodeUser: e.target.value }))} /></div>
            <div><label>Tên hàng hóa *</label><input required value={modal.productName || ''} onChange={e => setModal(p => ({ ...p, productName: e.target.value }))} /></div>
            <div><label>Nhóm hàng</label>
              <select value={modal.productGrpCode || ''} onChange={e => setModal(p => ({ ...p, productGrpCode: e.target.value }))}>
                <option value="">-- Chọn nhóm hàng --</option>
                {(lookups?.groups || []).map(g => <option key={g.productGrpCode} value={g.productGrpCode}>{g.productGrpName}</option>)}
              </select>
            </div>
            <div><label>ĐVT</label><input value={modal.unitCode || ''} onChange={e => setModal(p => ({ ...p, unitCode: e.target.value }))} /></div>
            <div><label>Giá mua</label><input type="number" value={modal.upBuy ?? 0} onChange={e => setModal(p => ({ ...p, upBuy: e.target.value }))} /></div>
            <div><label>Giá bán</label><input type="number" value={modal.upSell ?? 0} onChange={e => setModal(p => ({ ...p, upSell: e.target.value }))} /></div>
            <div style={{ gridColumn: '1 / -1' }}>
              <label>Ảnh sản phẩm (URL hoặc data:image — mỗi dòng 1 ảnh)</label>
              <div className="row" style={{ gap: 8, alignItems: 'flex-start' }}>
                <textarea rows={2} style={{ flex: 1 }} value={modal.imagePath || ''} onChange={e => setModal(p => ({ ...p, imagePath: e.target.value }))} placeholder="https://... hoặc data:image/svg+xml;utf8,..." />
                <label className="btn ghost sm" style={{ cursor: 'pointer', whiteSpace: 'nowrap' }}>
                  + Chọn ảnh
                  <input type="file" accept="image/*" style={{ display: 'none' }} onChange={e => { handleModalMediaFile('imagePath', e.target.files?.[0], true); e.target.value = '' }} />
                </label>
              </div>
              {splitMediaUrls(modal.imagePath).length > 0 && (
                <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', marginTop: 8 }}>
                  {splitMediaUrls(modal.imagePath).map((u, i) => (
                    <img key={i} src={u} alt={`Preview ${i + 1}`} data-zoomable="1" style={{ width: 64, height: 48, objectFit: 'cover', borderRadius: 6, border: '1px solid #cbd5e1' }} />
                  ))}
                </div>
              )}
            </div>
            <div style={{ gridColumn: '1 / -1' }}>
              <label>Video giới thiệu sản phẩm (MP4 / WebM URL hoặc tải tệp)</label>
              <div className="row" style={{ gap: 8 }}>
                <input style={{ flex: 1 }} value={modal.videoUrl || ''} onChange={e => setModal(p => ({ ...p, videoUrl: e.target.value }))} placeholder="https://.../intro.mp4 hoặc data:video/mp4;..." />
                <label className="btn ghost sm" style={{ cursor: 'pointer', whiteSpace: 'nowrap' }}>
                  + Chọn MP4
                  <input type="file" accept="video/mp4,video/webm,video/*" style={{ display: 'none' }} onChange={e => { handleModalMediaFile('videoUrl', e.target.files?.[0], false); e.target.value = '' }} />
                </label>
              </div>
              {modal.videoUrl && (
                <video controls preload="metadata" src={modal.videoUrl} style={{ width: '100%', maxHeight: 180, borderRadius: 8, marginTop: 8, background: '#0f172a' }} />
              )}
            </div>
            <div style={{ gridColumn: '1 / -1' }}>
              <label>Tài liệu PDF đặc tả / HDSD (URL hoặc tải tệp PDF)</label>
              <div className="row" style={{ gap: 8 }}>
                <input style={{ flex: 1 }} value={modal.pdfFilePath || ''} onChange={e => setModal(p => ({ ...p, pdfFilePath: e.target.value }))} placeholder="/docs/HDSD.pdf hoặc data:application/pdf;..." />
                <label className="btn ghost sm" style={{ cursor: 'pointer', whiteSpace: 'nowrap' }}>
                  + Chọn PDF
                  <input type="file" accept="application/pdf,.pdf" style={{ display: 'none' }} onChange={e => { handleModalMediaFile('pdfFilePath', e.target.files?.[0], false); e.target.value = '' }} />
                </label>
              </div>
            </div>
          </form>
        </Modal>
      )}

      {bomModal && (
        <Modal title={`Thành phần BOM — ${bomModal.name}`} size="wide" onClose={() => setBomModal(null)}
          footer={<><button type="button" className="btn gray" onClick={() => setBomModal(null)}>Hủy</button><button type="button" className="btn" onClick={saveBom}>Lưu BOM</button></>}>
          <div className="toolbar">
            <button type="button" className="btn ghost sm" onClick={() => setBomModal(p => ({ ...p, items: [...p.items, { productCode: '', qty: 1, upBuy: 0, upSell: 0 }] }))}>+ Thêm thành phần</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã thành phần</th><th>Số lượng</th><th>Đơn giá mua</th><th>Đơn giá bán</th><th></th></tr></thead>
              <tbody>
                {bomModal.items.map((it, idx) => (
                  <tr key={idx}>
                    <td><PickerField type="product" value={it.productCode || ''} onChange={v => setBomModal(p => ({ ...p, items: p.items.map((x, j) => j === idx ? { ...x, productCode: v } : x) }))} /></td>
                    <td><input type="number" value={it.qty} onChange={e => setBomModal(p => ({ ...p, items: p.items.map((x, j) => j === idx ? { ...x, qty: e.target.value } : x) }))} /></td>
                    <td><input type="number" value={it.upBuy} onChange={e => setBomModal(p => ({ ...p, items: p.items.map((x, j) => j === idx ? { ...x, upBuy: e.target.value } : x) }))} /></td>
                    <td><input type="number" value={it.upSell} onChange={e => setBomModal(p => ({ ...p, items: p.items.map((x, j) => j === idx ? { ...x, upSell: e.target.value } : x) }))} /></td>
                    <td><button type="button" className="btn danger xs" onClick={() => setBomModal(p => ({ ...p, items: p.items.filter((_, j) => j !== idx) }))}>×</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Modal>
      )}

      {detail && (
        <DetailDrawer
          title={`${detail.productCodeUser || detail.productCode} — ${detail.productName}`}
          subtitle={`ĐVT: ${detail.unitCode || '—'} · Giá bán: ${fmtMoney(detail.upSell)}`}
          onClose={() => setDetail(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setDetail(null)}>Đóng</button>
              <button type="button" className="btn ghost sm" onClick={() => { const p = detail; setDetail(null); openBom(p) }}>Xem BOM</button>
              <button type="button" className="btn sm" onClick={() => { const p = detail; setDetail(null); openEditProduct(p) }}>Chỉnh sửa</button>
            </>
          }
        >
          {(() => {
            const media = extractProductMedia(detail)
            const fallbackSvg = buildProductFallbackSvg(detail)
            const imgs = media.images.length > 0 ? media.images : [fallbackSvg]
            return (
              <div style={{ display: 'grid', gap: 12, marginBottom: 14, padding: 12, background: '#f8fafc', borderRadius: 10, border: '1px solid #e2e8f0' }}>
                <div style={{ fontSize: 12, fontWeight: 700, color: '#0f172a' }}>Hình ảnh, Video &amp; Tài liệu PDF Sản phẩm</div>
                <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
                  {imgs.map((u, idx) => (
                    <img
                      key={idx}
                      src={u}
                      alt={`${detail.productName} (${idx + 1})`}
                      data-zoomable="1"
                      data-zoom-title={`${detail.productCodeUser || detail.productCode} — ${detail.productName}`}
                      onError={e => { if (e.currentTarget.src !== fallbackSvg) e.currentTarget.src = fallbackSvg }}
                      style={{ width: idx === 0 ? 180 : 88, height: idx === 0 ? 120 : 66, objectFit: 'cover', borderRadius: 8, border: '1px solid #cbd5e1', cursor: 'zoom-in', background: '#fff' }}
                    />
                  ))}
                </div>
                {media.videoUrl && (
                  <video controls preload="metadata" src={media.videoUrl} style={{ width: '100%', maxHeight: 220, borderRadius: 8, background: '#0f172a' }} />
                )}
                {media.pdfUrl && (
                  <div className="row" style={{ gap: 8, flexWrap: 'wrap' }}>
                    <button
                      type="button"
                      className="btn ghost xs"
                      onClick={() => openPdfPreview({ url: media.pdfUrl, title: `${detail.productName} — ${media.pdfName}`, fileName: media.pdfName })}
                    >
                      📄 Xem PDF ({media.pdfName})
                    </button>
                    <a className="btn xs" href={media.pdfUrl} download={media.pdfName} target="_blank" rel="noopener noreferrer">Tải PDF</a>
                  </div>
                )}
              </div>
            )
          })()}
          <DetailFieldGrid record={detail} />
        </DetailDrawer>
      )}
    </div>
  )
}
