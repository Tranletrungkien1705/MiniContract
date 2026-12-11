/**
 * EmailSendAndBrevoModal.jsx — Gửi Email mời ký hợp đồng & Cấu hình Brevo REST API v3 (HTTPS 443).
 * Luôn hiển thị trạng thái gửi thực trung thực (HTTP 201 MessageId hoặc hướng dẫn cụ thể BREVO_API_KEY / BREVO_SENDER_EMAIL).
 */
import React, { useEffect, useState } from 'react'
import { api } from '../api'
import { Flash, Modal } from './UiKit'

export default function EmailSendAndBrevoModal({ contract = null, initialTab = null, onClose, onSent }) {
  const [tab, setTab] = useState(initialTab || (contract ? 'send' : 'config'))
  const [cfg, setCfg] = useState(null)
  const [loadingCfg, setLoadingCfg] = useState(true)

  // Send Contract Email state
  const parties = contract?.parties || []
  const [selectedPartyId, setSelectedPartyId] = useState(() => {
    const first = parties.find(p => !p.hasSigned && p.email) || parties[0]
    return first ? String(first.id) : ''
  })
  const [overrideEmail, setOverrideEmail] = useState(() => {
    const first = parties.find(p => !p.hasSigned && p.email) || parties[0]
    return first?.email || ''
  })
  const [note, setNote] = useState('Vui lòng kiểm tra nội dung và thực hiện ký điện tử hợp đồng đúng thời hạn.')
  const [sendBusy, setSendBusy] = useState(false)

  // Brevo Config & Test state
  const [form, setForm] = useState({ apiKey: '', senderEmail: '', senderName: 'MiniContract — Hợp đồng Điện tử', replyToEmail: '' })
  const [testTo, setTestTo] = useState('')
  const [saveBusy, setSaveBusy] = useState(false)
  const [testBusy, setTestBusy] = useState(false)
  const [msg, setMsg] = useState(null)

  const loadConfig = async () => {
    setLoadingCfg(true)
    try {
      const c = await api.emailConfig()
      setCfg(c)
      setForm(p => ({
        ...p,
        senderEmail: c.senderEmail || p.senderEmail,
        senderName: c.senderName || p.senderName,
        replyToEmail: c.replyToEmail || p.replyToEmail,
      }))
    } catch (e) {
      setMsg({ ok: false, text: e.message })
    } finally {
      setLoadingCfg(false)
    }
  }

  useEffect(() => { loadConfig() }, [])

  const onSelectParty = (pid) => {
    setSelectedPartyId(pid)
    const found = parties.find(p => String(p.id) === String(pid))
    if (found?.email) setOverrideEmail(found.email)
  }

  const handleSendContract = async (e) => {
    e.preventDefault()
    if (!contract) return
    setSendBusy(true)
    setMsg(null)
    try {
      const payload = {
        partyId: selectedPartyId ? Number(selectedPartyId) : null,
        overrideEmail: overrideEmail.trim() || null,
        note: note.trim() || null,
      }
      const res = await api.sendContractEmail(contract.id, payload)
      setMsg({ ok: true, text: res.msg || 'Đã gửi email mời ký hợp đồng thành công qua Brevo!' })
      onSent?.(res)
    } catch (err) {
      setMsg({ ok: false, text: err.message })
    } finally {
      setSendBusy(false)
    }
  }

  const handleSaveConfig = async (e) => {
    e.preventDefault()
    setSaveBusy(true)
    setMsg(null)
    try {
      const res = await api.saveEmailConfig({
        provider: 'BREVO',
        apiKey: form.apiKey.trim() || undefined,
        senderEmail: form.senderEmail.trim(),
        senderName: form.senderName.trim(),
        replyToEmail: form.replyToEmail.trim() || undefined,
      })
      setCfg(res.config)
      setForm(p => ({ ...p, apiKey: '' }))
      setMsg({ ok: true, text: res.msg || 'Đã lưu cấu hình Brevo Email thành công.' })
    } catch (err) {
      setMsg({ ok: false, text: err.message })
    } finally {
      setSaveBusy(false)
    }
  }

  const handleSendTest = async (e) => {
    e.preventDefault()
    if (!testTo.trim()) return setMsg({ ok: false, text: 'Vui lòng nhập email nhận thử nghiệm.' })
    setTestBusy(true)
    setMsg(null)
    try {
      const res = await api.testEmail({ toEmail: testTo.trim() })
      setMsg({ ok: true, text: `${res.msg} (Provider: ${res.provider}${res.messageId ? ` · MessageId: ${res.messageId}` : ''})` })
    } catch (err) {
      setMsg({ ok: false, text: err.message })
    } finally {
      setTestBusy(false)
    }
  }

  return (
    <Modal
      title={contract ? `Gửi Email Ký Hợp Đồng & Cấu hình Brevo — ${contract.contractNo || contract.code}` : 'Cấu hình Brevo Email API v3 & Kiểm thử gửi mail'}
      size="wide"
      top
      onClose={onClose}
      footer={<button type="button" className="btn gray" onClick={onClose}>Đóng</button>}
    >
      <Flash msg={msg} onClose={() => setMsg(null)} />

      {/* Thanh trạng thái cấu hình Brevo */}
      <div
        className="card"
        style={{
          marginBottom: 12,
          background: cfg?.configured ? '#ecfdf5' : '#fffbeb',
          borderColor: cfg?.configured ? '#6ee7b7' : '#fcd34d',
        }}
      >
        <div className="row" style={{ justifyContent: 'space-between', flexWrap: 'wrap', gap: 8 }}>
          <div>
            <div style={{ fontWeight: 700, fontSize: 13.5, color: cfg?.configured ? '#065f46' : '#92400e' }}>
              {loadingCfg
                ? 'Đang kiểm tra trạng thái Brevo Email...'
                : cfg?.configured
                  ? `✓ Đã sẵn sàng gửi mail thực qua ${cfg.provider} (Nguồn: ${cfg.source})`
                  : '⚠ Chưa cấu hình Brevo API v3 (BREVO_API_KEY & BREVO_SENDER_EMAIL)'}
            </div>
            <div style={{ fontSize: 12, color: '#475569', marginTop: 3 }}>
              {cfg?.note || 'Hệ thống sử dụng Brevo REST API v3 qua HTTPS cổng 443 (không bị Render Free chặn cổng SMTP 25/465/587).'}
            </div>
          </div>
          {cfg?.hasApiKey && (
            <span className="pill mono" style={{ background: '#fff' }}>Key: {cfg.maskedApiKey}</span>
          )}
        </div>
      </div>

      <div className="tabs" style={{ marginBottom: 12 }}>
        {contract && (
          <button type="button" className={`tab-btn ${tab === 'send' ? 'active' : ''}`} onClick={() => setTab('send')}>
            Gửi Email mời ký Hợp đồng
          </button>
        )}
        <button type="button" className={`tab-btn ${tab === 'config' ? 'active' : ''}`} onClick={() => setTab('config')}>
          Cấu hình Brevo API v3 &amp; Gửi Test
        </button>
      </div>

      {tab === 'send' && contract && (
        <form onSubmit={handleSendContract}>
          <div className="form-grid">
            <div>
              <label>Chọn bên ký nhận Email</label>
              <select value={selectedPartyId} onChange={e => onSelectParty(e.target.value)}>
                <option value="">— Gửi tới tất cả bên có Email —</option>
                {parties.map(p => (
                  <option key={p.id} value={p.id}>
                    {p.role}: {p.name} ({p.email || 'Chưa có email'})
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label>Email người nhận (có thể nhập trực tiếp)</label>
              <input
                type="email"
                value={overrideEmail}
                onChange={e => setOverrideEmail(e.target.value)}
                placeholder="doitac@company.vn"
              />
            </div>
          </div>
          <div style={{ marginBottom: 12 }}>
            <label>Lời nhắn đính kèm trong email mời ký</label>
            <textarea rows={2} value={note} onChange={e => setNote(e.target.value)} />
          </div>
          <div className="row" style={{ justifyContent: 'space-between' }}>
            <button type="button" className="btn ghost sm" onClick={() => setTab('config')}>
              Mở cấu hình Brevo API v3 →
            </button>
            <button type="submit" className="btn success sm" disabled={sendBusy}>
              {sendBusy ? 'Đang gửi qua Brevo API v3...' : 'Gửi Email mời ký ngay'}
            </button>
          </div>
        </form>
      )}

      {tab === 'config' && (
        <div style={{ display: 'grid', gap: 14 }}>
          <form onSubmit={handleSaveConfig} className="card" style={{ background: '#f8fafc', marginBottom: 0 }}>
            <div className="section-h" style={{ marginTop: 0 }}>1. Cấu hình Brevo REST API v3 (HTTPS 443 — quyền Admin)</div>
            <div className="form-grid">
              <div style={{ gridColumn: 'span 2' }}>
                <label>Brevo API v3 Key (bắt đầu bằng <code>xkeysib-...</code>) {cfg?.hasApiKey ? '— Để trống nếu giữ nguyên key cũ' : '*'}</label>
                <input
                  type="password"
                  autoComplete="off"
                  value={form.apiKey}
                  onChange={e => setForm(p => ({ ...p, apiKey: e.target.value }))}
                  placeholder={cfg?.hasApiKey ? `Đã lưu (${cfg.maskedApiKey}) — nhập mới để thay thế` : 'xkeysib-...'}
                />
              </div>
              <div>
                <label>Email người gửi (đã xác thực trên Brevo) *</label>
                <input
                  type="email"
                  required
                  value={form.senderEmail}
                  onChange={e => setForm(p => ({ ...p, senderEmail: e.target.value }))}
                  placeholder="noreply@yourdomain.vn"
                />
              </div>
              <div>
                <label>Tên hiển thị người gửi</label>
                <input
                  value={form.senderName}
                  onChange={e => setForm(p => ({ ...p, senderName: e.target.value }))}
                  placeholder="MiniContract — Hợp đồng Điện tử"
                />
              </div>
            </div>
            <div className="muted" style={{ fontSize: 11.5, marginBottom: 10 }}>
              Biến môi trường hỗ trợ trên Render/Docker: <code>BREVO_API_KEY</code> (hoặc <code>SMTP_PASS</code> nếu bắt đầu bằng <code>xkeysib-</code>), <code>BREVO_SENDER_EMAIL</code>, <code>BREVO_SENDER_NAME</code>.
            </div>
            <div className="row" style={{ justifyContent: 'flex-end' }}>
              <button type="submit" className="btn sm" disabled={saveBusy}>
                {saveBusy ? 'Đang lưu...' : 'Lưu cấu hình Brevo'}
              </button>
            </div>
          </form>

          <form onSubmit={handleSendTest} className="card" style={{ background: '#f8fafc', marginBottom: 0 }}>
            <div className="section-h" style={{ marginTop: 0 }}>2. Gửi Email Kiểm thử thực tế (POST /api/v1/email/test)</div>
            <div className="row" style={{ gap: 8, alignItems: 'flex-end' }}>
              <div style={{ flex: 1 }}>
                <label>Địa chỉ Email nhận thử nghiệm *</label>
                <input
                  type="email"
                  required
                  value={testTo}
                  onChange={e => setTestTo(e.target.value)}
                  placeholder="ban@company.vn"
                />
              </div>
              <button type="submit" className="btn success sm" disabled={testBusy}>
                {testBusy ? 'Đang gửi thử...' : 'Gửi Email Test qua Brevo'}
              </button>
            </div>
          </form>
        </div>
      )}
    </Modal>
  )
}
