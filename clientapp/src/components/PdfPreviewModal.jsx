/**
 * PdfPreviewModal.jsx — Cửa sổ Xem trước & In PDF trực tiếp trong ứng dụng (Iframe Blob URL).
 * Hỗ trợ: [In ngay], [Tải file .pdf], [Mở tab mới], [Đóng] + bộ phát sự kiện toàn cục openPdfPreview().
 */
import React, { useEffect, useRef, useState } from 'react'
import { Icon } from './EnterprisePrimitives'

const PDF_PREVIEW_EVENT = 'minicontract:pdf-preview'

/**
 * Mở cửa sổ Xem trước PDF toàn cục từ bất kỳ trang nào.
 * @param {{ url?: string, fetchBlob?: () => Promise<Blob>, title?: string, fileName?: string }} opts
 */
export function openPdfPreview(opts) {
  window.dispatchEvent(new CustomEvent(PDF_PREVIEW_EVENT, { detail: opts }))
}

export function PdfPreviewHost() {
  const [req, setReq] = useState(null)

  useEffect(() => {
    const handler = (e) => setReq(e.detail || null)
    window.addEventListener(PDF_PREVIEW_EVENT, handler)
    return () => window.removeEventListener(PDF_PREVIEW_EVENT, handler)
  }, [])

  if (!req) return null
  return (
    <PdfPreviewModal
      url={req.url}
      fetchBlob={req.fetchBlob}
      title={req.title}
      fileName={req.fileName}
      onClose={() => setReq(null)}
    />
  )
}

export default function PdfPreviewModal({ url, fetchBlob, title = 'Xem trước & In PDF', fileName = 'HopDong.pdf', onClose }) {
  const iframeRef = useRef(null)
  const [blobUrl, setBlobUrl] = useState(null)
  const [sizeKb, setSizeKb] = useState(null)
  const [resolvedName, setResolvedName] = useState(fileName)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true
    let createdUrl = null

    async function loadPdf() {
      setLoading(true)
      setError('')
      setBlobUrl(null)
      try {
        let blob
        let name = fileName
        if (typeof fetchBlob === 'function') {
          blob = await fetchBlob()
        } else if (url) {
          const sep = url.includes('?') ? '&' : '?'
          const fetchUrl = url.includes('inline=') ? url : `${url}${sep}inline=true`
          const res = await fetch(fetchUrl, { credentials: 'include' })
          if (!res.ok) {
            const txt = await res.text().catch(() => '')
            throw new Error(txt || `Không tải được tệp PDF (HTTP ${res.status}).`)
          }
          const cd = res.headers.get('content-disposition') || ''
          const m = cd.match(/filename\*?=(?:UTF-8''|")?([^";\r\n"]+)/i)
          if (m) name = decodeURIComponent(m[1].replace(/"/g, '').trim())
          blob = await res.blob()
        } else {
          throw new Error('Không có đường dẫn tệp PDF để xem trước.')
        }

        const pdfBlob = blob.type === 'application/pdf'
          ? blob
          : new Blob([blob], { type: 'application/pdf' })
        createdUrl = URL.createObjectURL(pdfBlob)
        if (!active) {
          URL.revokeObjectURL(createdUrl)
          return
        }
        setResolvedName(name.endsWith('.pdf') ? name : `${name}.pdf`)
        setSizeKb(Math.max(1, Math.round(pdfBlob.size / 1024)))
        setBlobUrl(createdUrl)
      } catch (err) {
        if (active) setError(err?.message || 'Lỗi tải bản xem trước PDF.')
      } finally {
        if (active) setLoading(false)
      }
    }

    loadPdf()
    return () => {
      active = false
      if (createdUrl) URL.revokeObjectURL(createdUrl)
    }
  }, [url, fetchBlob, fileName])

  useEffect(() => {
    const onKey = (e) => {
      if (e.key === 'Escape') onClose?.()
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])

  const handlePrint = () => {
    try {
      const win = iframeRef.current?.contentWindow
      if (win) {
        win.focus()
        win.print()
        return
      }
    } catch { /* fallback below */ }
    if (blobUrl) {
      const w = window.open(blobUrl, '_blank', 'noopener')
      if (w) {
        setTimeout(() => {
          try {
            w.print()
          } catch (err) {
            setError(err?.message || 'Trình duyệt chặn hộp thoại in tự động, vui lòng bấm In hoặc Tải PDF.')
          }
        }, 600)
      }
    }
  }

  const handleDownload = () => {
    if (!blobUrl) return
    const a = document.createElement('a')
    a.href = blobUrl
    a.download = resolvedName || 'HopDong.pdf'
    document.body.appendChild(a)
    a.click()
    document.body.removeChild(a)
  }

  const handleOpenNewTab = () => {
    if (blobUrl) window.open(blobUrl, '_blank', 'noopener')
  }

  return (
    <div
      className="modal-bg top"
      style={{ zIndex: 1200, padding: 14 }}
      onClick={(e) => { if (e.target === e.currentTarget) onClose?.() }}
    >
      <div
        className="modal xl"
        style={{
          width: 'min(1160px, 96vw)',
          maxWidth: '96vw',
          height: '90vh',
          maxHeight: '90vh',
          display: 'flex',
          flexDirection: 'column',
          overflow: 'hidden',
        }}
        onClick={(e) => e.stopPropagation()}
      >
        <div
          className="modal-head"
          style={{
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'space-between',
            gap: 12,
            flexWrap: 'wrap',
            background: '#0f172a',
            color: '#f8fafc',
            padding: '12px 16px',
          }}
        >
          <div style={{ display: 'flex', alignItems: 'center', gap: 10, minWidth: 0 }}>
            <span
              style={{
                display: 'inline-flex',
                alignItems: 'center',
                justifyContent: 'center',
                width: 30,
                height: 30,
                borderRadius: 8,
                background: '#0f766e',
                color: '#fff',
                flexShrink: 0,
              }}
            >
              <Icon name="printer" size={16} />
            </span>
            <div style={{ minWidth: 0 }}>
              <div style={{ fontWeight: 700, fontSize: 14.5, color: '#fff', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                {title}
              </div>
              <div style={{ fontSize: 11.5, color: '#94a3b8' }}>
                {resolvedName}{sizeKb ? ` · ${sizeKb} KB · PDF A4 chuẩn pháp lý` : ''}
              </div>
            </div>
          </div>

          <div className="row" style={{ gap: 6, flexWrap: 'wrap' }}>
            <button type="button" className="btn success sm" disabled={!blobUrl} onClick={handlePrint}>
              <Icon name="printer" size={14} />
              <span>In ngay</span>
            </button>
            <button type="button" className="btn sm" disabled={!blobUrl} onClick={handleDownload}>
              <Icon name="download" size={14} />
              <span>Tải file .pdf</span>
            </button>
            <button type="button" className="btn ghost sm" style={{ background: '#1e293b', color: '#e2e8f0', borderColor: '#334155' }} disabled={!blobUrl} onClick={handleOpenNewTab}>
              <span>Mở tab mới</span>
            </button>
            <button type="button" className="btn gray sm" onClick={onClose}>
              Đóng
            </button>
          </div>
        </div>

        <div style={{ flex: 1, background: '#334155', position: 'relative', display: 'flex', flexDirection: 'column' }}>
          {loading && (
            <div style={{ margin: 'auto', color: '#e2e8f0', textAlign: 'center', padding: 24 }}>
              <div style={{ fontWeight: 700, fontSize: 15, marginBottom: 6 }}>Đang kết xuất bản xem trước PDF...</div>
              <div style={{ fontSize: 12.5, color: '#cbd5e1' }}>Đang dựng tài liệu A4 chuẩn pháp lý và nhúng dấu chữ ký điện tử.</div>
            </div>
          )}

          {!loading && error && (
            <div style={{ margin: 'auto', maxWidth: 520, background: '#fff', padding: 20, borderRadius: 10, border: '1px solid #fecaca', color: '#991b1b' }}>
              <div style={{ fontWeight: 700, marginBottom: 6 }}>Không thể hiển thị bản xem trước PDF</div>
              <div style={{ fontSize: 13 }}>{error}</div>
            </div>
          )}

          {!loading && !error && blobUrl && React.createElement('iframe', {
            ref: iframeRef,
            src: blobUrl,
            title,
            style: { width: '100%', height: '100%', border: 0, background: '#fff', flex: 1 },
          })}
        </div>
      </div>
    </div>
  )
}
