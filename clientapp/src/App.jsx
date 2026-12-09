/**
 * App.jsx — Khung ứng dụng QContract eSign Pro (Single Clean Left Sidebar + Mobile Drawer + Top Context Bar).
 * - Một menu điều hướng trái thống nhất 4 tầng quy trình & Danh mục Master (không lặp menu ngang trên Topbar).
 * - Nút Xuất Excel (.xlsx) & In / Tải PDF động theo từng màn hình qua VinaPageExportContext.
 * - Tích hợp Đăng nhập tập trung MiniSSO (OAuth2/OIDC); NĐ 13/2023 tách riêng khỏi màn hình Đăng nhập.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { api } from './api'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { REPORTS_CATALOG } from './data/reportsCatalog'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
import { Flash, Modal } from './components/UiKit'
import {
  VinaConsentCheckbox,
  VinaCopilotDrawer,
  VinaPageExportProvider,
  submitVinaConsent,
  useVinaPageExportContext,
} from './vinacore-ui/index.js'
import DashboardPage from './pages/DashboardPage'
import ContractsPage from './pages/ContractsPage'
import CreateMultiPage from './pages/CreateMultiPage'
import SignMultiPage from './pages/SignMultiPage'
import ContractPartiesPage from './pages/ContractPartiesPage'
import TempContractsPage from './pages/TempContractsPage'
import PdfTemplatesPage from './pages/PdfTemplatesPage'
import ESignPortalPage from './pages/ESignPortalPage'
import DocumentVaultPage from './pages/DocumentVaultPage'
import ESignWorkbenchPage from './pages/ESignWorkbenchPage'
import CustomersPage from './pages/CustomersPage'
import ProductsPage from './pages/ProductsPage'
import OrgAndUsersPage from './pages/OrgAndUsersPage'
import SystemAccessPage from './pages/SystemAccessPage'
import SurveysAndContentPage from './pages/SurveysAndContentPage'
import GenericModulePage from './pages/GenericModulePage'
import ReportsHubPage from './pages/ReportsHubPage'
import ScreensLauncherPage from './pages/ScreensLauncherPage'
import ContractGovernancePage from './pages/ContractGovernancePage'
import ContractTemplatesLibraryPage from './pages/ContractTemplatesLibraryPage'
import NetworkProvisioningPage from './pages/NetworkProvisioningPage'
import { CustomerSignPublicPage, ESignSuccessPublicPage } from './pages/CustomerSignPublicPage'
import { SCREENS_110 } from './data/screens110'

const GROUP_ICONS = {
  'Danh mục Hợp đồng & Kênh gửi': 'layers',
  'Danh mục Địa chính & Khách hàng': 'folder',
  'Hàng hóa, Đối tác & Đơn hàng': 'warehouse',
  'Hệ thống & Phân quyền': 'shield',
}

function isLinkMatched(to, loc) {
  const [p, qs] = to.split('?')
  if (qs) {
    if (loc.pathname !== p) return false
    const targetSp = new URLSearchParams(qs)
    const curSp = new URLSearchParams(loc.search)
    for (const [k, v] of targetSp.entries()) {
      if (curSp.get(k) !== v) return false
    }
    return true
  }
  if (loc.pathname !== p) return false
  if ((p === '/governance' || p === '/esign-portal' || p === '/esign-workbench') && loc.search.includes('tab=')) return false
  return true
}

function buildProcessTiers() {
  const masterItems = CATALOG_REGISTRY.map(m => ({
    to: `/catalog/${m.id}`,
    label: m.title,
    sub: m.code,
    icon: GROUP_ICONS[m.group] || 'layers',
  }))

  return {
    tiers: [
      {
        key: 'tier1',
        tierNo: 1,
        phase: 'input',
        title: 'Tầng 1 · Soạn thảo & Mẫu Hợp đồng',
        items: [
          { to: '/', label: 'Tổng quan điều hành', icon: 'dashboard', end: true },
          { to: '/service-templates', label: 'Mẫu HĐ Dịch vụ & Import', icon: 'layers' },
          { to: '/temp-contracts', label: 'Mẫu hợp đồng (Temp)', icon: 'fileCheck' },
          { to: '/pdf-templates', label: 'Mẫu PDF & Ô ký', icon: 'wrench' },
          { to: '/contracts', label: 'Quản lý Hợp đồng', icon: 'order', end: true },
          { to: '/contracts/create-multi', label: 'Tạo HĐ hàng loạt', icon: 'layers' },
        ],
      },
      {
        key: 'tier2',
        tierNo: 2,
        phase: 'approve',
        title: 'Tầng 2 · Trình duyệt & Xác thực eKYC',
        items: [
          { to: '/governance?tab=workflow', label: 'Ma trận Duyệt & Ký đa bên', icon: 'shield' },
          { to: '/contract-parties', label: 'Các bên ký kết', icon: 'users' },
          { to: '/esign-portal?tab=otp', label: 'Xác thực eKYC / OTP & QR', icon: 'qr' },
          { to: '/customers', label: 'Đối tác & Khách hàng', icon: 'users' },
          { to: '/products', label: 'Hàng hóa & Định mức', icon: 'warehouse' },
        ],
      },
      {
        key: 'tier3',
        tierNo: 3,
        phase: 'process',
        title: 'Tầng 3 · Ký số PAdES/CeCA & Gia hạn',
        items: [
          { to: '/contracts/sign-multi', label: 'Ký số PAdES & Gửi nhiều HĐ', icon: 'signature' },
          { to: '/esign-portal?tab=portal', label: 'Cổng Ký Đối tác & CeCA', icon: 'qr' },
          { to: '/esign-workbench?tab=processing', label: 'Kiểm thử & Tiến trình Ký số', icon: 'activity' },
          { to: '/governance?tab=renewals', label: 'Thanh toán & Gia hạn 30/60/90d', icon: 'finance' },
        ],
      },
      {
        key: 'tier4',
        tierNo: 4,
        phase: 'done',
        title: 'Tầng 4 · Lưu trữ, SLA, BI & Master',
        items: [
          { to: '/document-vault', label: 'Kho lưu trữ tài liệu số', icon: 'folder' },
          { to: '/reports', label: `Trung tâm ${REPORTS_CATALOG.length} Báo cáo SLA & BI`, icon: 'chart', count: REPORTS_CATALOG.length },
          { to: '/screens-1-1', label: `Tất cả Màn hình SPA (${SCREENS_110.length})`, icon: 'activity', count: SCREENS_110.length },
          { to: '/org-branches', label: 'Đơn vị & Chứng thư số', icon: 'shield' },
          { to: '/network-provisioning', label: 'Cấp phát Tenant Network', icon: 'layers' },
          { to: '/system-ops', label: 'Phân quyền · Kênh · License', icon: 'settings' },
          { to: '/surveys', label: 'Khảo sát đại lý & Mẫu Email', icon: 'finance' },
        ],
        masterItems,
      },
    ],
  }
}

function resolveCanonicalTabKey(pathname, search, tiers) {
  if (pathname === '/') return 'overview'
  for (const tier of tiers) {
    if (tier.items.some(it => it.to !== '/' && isLinkMatched(it.to, { pathname, search }))) {
      return tier.key
    }
  }
  if (pathname.startsWith('/screens-1-1') || pathname.startsWith('/catalog/') || pathname.startsWith('/reports')) return 'tier4'
  if (pathname.startsWith('/contracts/sign-multi')) return 'tier3'
  if (pathname.startsWith('/contracts') || pathname.startsWith('/temp') || pathname.startsWith('/service-templates')) return 'tier1'
  if (pathname.startsWith('/governance') || pathname.startsWith('/esign')) return 'tier2'
  return 'overview'
}

/**
 * Khung giao diện Doanh nghiệp 2 cấp (Top Navbar 56px + Left Sub-Sidebar 236px + Workspace).
 * @returns {JSX.Element}
 */
function Shell() {
  const { tiers } = useMemo(() => buildProcessTiers(), [])
  const loc = useLocation()
  const nav = useNavigate()
  const { exportConfig } = useVinaPageExportContext()

  const [activeTabKey, setActiveTabKey] = useState(() => resolveCanonicalTabKey(loc.pathname, loc.search, tiers))
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false)
  const [mobileNavOpen, setMobileNavOpen] = useState(false)
  const [navQuery, setNavQuery] = useState('')
  const [openTiers, setOpenTiers] = useState({ tier1: true, tier2: true, tier3: true, tier4: true })
  const [masterOpen, setMasterOpen] = useState(() => loc.pathname.startsWith('/catalog/'))
  const [cmdOpen, setCmdOpen] = useState(false)
  const [operator, setOperator] = useState(() => {
    try {
      const saved = JSON.parse(localStorage.getItem('mc_operator') || 'null')
      if (saved && saved.userCode) return saved
    } catch {}
    return { userCode: 'GUEST', userName: 'Khách (Đăng nhập)', roles: ['Guest'], authenticated: false }
  })
  const [ssoSession, setSsoSession] = useState({ authenticated: false, loading: true, ssoLoginUrl: '/api/auth/sso/login', authority: 'https://minisso.onrender.com' })
  const [ssoBanner, setSsoBanner] = useState(null)
  const [loginModal, setLoginModal] = useState(false)
  const [sessionModal, setSessionModal] = useState(false)
  const [consentModal, setConsentModal] = useState(false)
  const [sysUsers, setSysUsers] = useState([])
  const [loginCode, setLoginCode] = useState('kinhdoanh@htc.vn')
  const [loginPwd, setLoginPwd] = useState('User@123')
  const [loginBusy, setLoginBusy] = useState(false)
  const [loginMsg, setLoginMsg] = useState(null)
  const [exportBusy, setExportBusy] = useState(false)
  const [exportErr, setExportErr] = useState(null)
  const [consentEmail, setConsentEmail] = useState('')
  const [consentName, setConsentName] = useState('')
  const [consentTier1, setConsentTier1] = useState(true)
  const [consentTier2, setConsentTier2] = useState(true)
  const [consentBusy, setConsentBusy] = useState(false)
  const [consentMsg, setConsentMsg] = useState(null)

  const returnTarget = `#${loc.pathname}${loc.search}`
  const ssoLoginHref = `${ssoSession?.ssoLoginUrl || '/api/auth/sso/login'}?returnTo=${encodeURIComponent(returnTarget)}`
  const ssoAuthority = (ssoSession?.authority || 'https://minisso.onrender.com').replace(/\/$/, '')

  useEffect(() => {
    const sp = new URLSearchParams(window.location.search)
    const ssoErr = sp.get('sso_error')
    if (ssoErr) {
      setSsoBanner({ ok: false, text: `Đăng nhập MiniSSO không hoàn tất: ${ssoErr}` })
      sp.delete('sso_error')
      const qs = sp.toString()
      window.history.replaceState({}, '', `${window.location.pathname}${qs ? `?${qs}` : ''}${window.location.hash}`)
    }
    fetch('/api/auth/session', { credentials: 'include' })
      .then(r => (r.ok ? r.json() : null))
      .then(s => {
        if (!s) return
        setSsoSession({ ...s, loading: false })
        if (s.authenticated) {
          const next = {
            userCode: s.email || s.sub || s.name || 'SSO_USER',
            userName: s.name || s.email || 'Người dùng MiniSSO',
            eMail: s.email || '',
            tenant: s.tenant || '',
            roles: Array.isArray(s.roles) && s.roles.length > 0 ? s.roles : ['Kinh doanh B2B'],
            authenticated: true,
            viaSso: true,
          }
          setOperator(next)
          localStorage.setItem('mc_operator', JSON.stringify(next))
        }
      })
      .catch(() => {})

    fetch('/api/v1/auth/me', { credentials: 'include' })
      .then(r => (r.ok ? r.json() : null))
      .then(d => {
        if (!d) return
        if (d.authenticated) {
          const next = {
            userCode: d.userCode,
            userName: d.fullName || d.userCode,
            eMail: d.email || '',
            roles: d.roles || [],
            authenticated: true
          }
          setOperator(prev => (prev?.viaSso ? prev : next))
          localStorage.setItem('mc_operator', JSON.stringify(next))
        }
      })
      .catch(() => {})
  }, [])

  useEffect(() => {
    setMobileNavOpen(false)
    setActiveTabKey(resolveCanonicalTabKey(loc.pathname, loc.search, tiers))
    if (loc.pathname.startsWith('/catalog/')) setMasterOpen(true)
  }, [loc.pathname, loc.search, tiers])

  useEffect(() => {
    const onKeyDown = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCmdOpen(v => !v)
      } else if (e.key === 'Escape') {
        setCmdOpen(false)
        setMobileNavOpen(false)
      }
    }
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [])

  useEffect(() => {
    if (loginModal) {
      setLoginMsg(null)
      api.users({ page: 0, pageSize: 50 }).then(r => setSysUsers(r.items || [])).catch(() => {})
    }
  }, [loginModal])

  useEffect(() => {
    if (consentModal) {
      setConsentMsg(null)
      setConsentName(operator?.authenticated ? (operator.userName || operator.userCode) : 'Nhân viên Pháp chế / Kinh doanh')
      setConsentEmail(operator?.eMail || (operator?.userCode?.includes('@') ? operator.userCode : 'phapche@htc.vn'))
    }
  }, [consentModal, operator])

  const commandItems = useMemo(() => {
    const list = []
    const seen = new Set()
    for (const tier of tiers) {
      for (const it of tier.items) {
        if (seen.has(it.to)) continue
        seen.add(it.to)
        list.push({ label: it.label, group: tier.title, path: it.to })
      }
      for (const it of (tier.masterItems || [])) {
        if (seen.has(it.to)) continue
        seen.add(it.to)
        list.push({ label: it.label, group: 'Danh mục Master', path: it.to })
      }
    }
    return list
  }, [tiers])

  const activeBreadcrumb = useMemo(() => {
    for (const tier of tiers) {
      for (const it of tier.items) {
        if (isLinkMatched(it.to, loc)) return { group: tier.title, page: it.label }
      }
      for (const it of (tier.masterItems || [])) {
        if (loc.pathname === it.to) return { group: 'Danh mục Master', page: it.label }
      }
    }
    const foundTier = tiers.find(t => t.key === activeTabKey)
    return { group: foundTier?.title || 'Tổng quan điều hành', page: 'Chi tiết phân hệ' }
  }, [tiers, activeTabKey, loc])

  const q = navQuery.trim().toLowerCase()
  const filterItems = (items) => {
    if (!q) return items
    return items.filter(it =>
      it.label.toLowerCase().includes(q) ||
      (it.sub || '').toLowerCase().includes(q) ||
      it.to.toLowerCase().includes(q)
    )
  }

  const toggleTier = (tierKey) => {
    setOpenTiers(prev => ({ ...prev, [tierKey]: !prev[tierKey] }))
  }

  const triggerExport = async (kind) => {
    const fn = kind === 'pdf' ? exportConfig?.onPdf : exportConfig?.onExcel
    if (!fn) return
    setExportBusy(true)
    setExportErr(null)
    try {
      await fn()
    } catch (e) {
      setExportErr(e?.message || 'Lỗi xuất tệp báo cáo.')
    } finally {
      setExportBusy(false)
    }
  }

  const doSignIn = async (u, customPwd) => {
    const account = (u?.userCode || loginCode || '').trim()
    const pwd = (customPwd ?? loginPwd ?? '').trim()
    if (!account || !pwd) {
      setLoginMsg({ ok: false, text: 'Vui lòng nhập tài khoản và mật khẩu.' })
      return
    }
    setLoginBusy(true)
    setLoginMsg(null)
    try {
      const res = await fetch('/api/v1/auth/login', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'include',
        body: JSON.stringify({ userCode: account, password: pwd, rememberMe: true })
      })
      const data = await res.json().catch(() => ({}))
      if (!res.ok || !data.ok) {
        throw new Error(data.error || `Đăng nhập thất bại (${res.status})`)
      }
      const next = {
        userCode: data.user?.userCode || account,
        userName: data.user?.userName || account,
        eMail: data.user?.eMail || '',
        roles: data.roles || ['Kinh doanh B2B'],
        authenticated: true
      }
      setOperator(next)
      localStorage.setItem('mc_operator', JSON.stringify(next))
      setLoginModal(false)
    } catch (err) {
      setLoginMsg({ ok: false, text: err.message })
    } finally {
      setLoginBusy(false)
    }
  }

  const doSignOut = async () => {
    await fetch('/api/v1/auth/logout', { method: 'POST', credentials: 'include' }).catch(() => {})
    const ssoRes = await fetch('/api/auth/logout', { method: 'POST', credentials: 'include' })
      .then(r => (r.ok ? r.json() : null))
      .catch(() => null)
    localStorage.removeItem('mc_operator')
    setOperator({ userCode: 'GUEST', userName: 'Khách (Đăng nhập)', roles: ['Guest'], authenticated: false })
    setSsoSession(s => ({ ...s, authenticated: false }))
    setLoginModal(false)
    setSessionModal(false)
    if (ssoRes?.ssoLogoutUrl) {
      window.location.href = ssoRes.ssoLogoutUrl
    }
  }

  const saveStandaloneConsent = async (e) => {
    e.preventDefault()
    setConsentMsg(null)
    setConsentBusy(true)
    try {
      const saved = await submitVinaConsent('', {
        userId: operator?.authenticated ? operator.userCode : consentEmail.trim(),
        email: consentEmail.trim(),
        fullName: consentName.trim(),
        role: (operator?.roles || [])[0] || 'Kinh doanh B2B',
        systemCode: 'MiniContract',
        consentProfileAndLogin: consentTier1,
        consentPreferencesAndAiHistory: consentTier2
      })
      setConsentMsg({ ok: true, text: `Đã lưu đồng thuận NĐ 13/2023 (phiên bản ${saved.policyVersion || '2026.1'}).` })
    } catch (err) {
      setConsentMsg({ ok: false, text: err.message })
    } finally {
      setConsentBusy(false)
    }
  }

  return (
    <div className="mc-shell">
      <header className="mc-topbar">
        <button
          type="button"
          className="vc-hamburger-btn"
          onClick={() => setMobileNavOpen(v => !v)}
          aria-label="Mở menu điều hướng"
          style={{ background: 'rgba(255,255,255,0.16)', color: '#fff', borderColor: 'rgba(255,255,255,0.28)' }}
        >
          ☰
        </button>
        <NavLink to="/" className="mc-brand" onClick={() => { setActiveTabKey('overview'); setMobileNavOpen(false) }}>
          <div className="mc-brand-mark">QC</div>
          <div>
            <div className="mc-brand-name">QContract Pro</div>
            <div className="mc-brand-sub">Hợp đồng ĐT</div>
          </div>
        </NavLink>

        <div className="mc-top-context" aria-label="Ngữ cảnh màn hình hiện tại">
          <span className="mc-top-crumb-group">{activeBreadcrumb.group.replace(/^Tầng \d+ · /, '')}</span>
          <span className="mc-top-crumb-page">{activeBreadcrumb.page}</span>
        </div>

        <div className="mc-top-right">
          <button type="button" className="mc-top-btn" onClick={() => setCmdOpen(true)} title="Tìm nhanh phân hệ (Ctrl+K)">
            <Icon name="search" size={14} />
            <span>Tìm nhanh</span>
            <span className="mc-kbd">Ctrl+K</span>
          </button>
          <a
            className="mc-top-btn"
            href="https://minisso.onrender.com/customer"
            target="_blank"
            rel="noreferrer"
            title="Mở Cổng Khách hàng MiniSSO"
          >
            <Icon name="qr" size={14} />
            <span>Cổng KH</span>
          </a>
          {ssoSession?.authenticated ? (
            <>
              <button
                type="button"
                className="mc-top-btn"
                onClick={() => setSessionModal(true)}
                title="Thông tin phiên MiniSSO"
              >
                <Icon name="users" size={14} />
                <span>{ssoSession.tenant ? `[${ssoSession.tenant}] ` : ''}{ssoSession.name || ssoSession.email || 'MiniSSO'}</span>
              </button>
              <button type="button" className="mc-top-btn" onClick={doSignOut} title="Đăng xuất MiniSSO">
                Đăng xuất
              </button>
            </>
          ) : (
            <>
              <a className="mc-top-btn" href={ssoLoginHref} title="Đăng nhập một lần qua MiniSSO (OAuth2/OIDC)">
                <Icon name="shield" size={14} />
                <span>Đăng nhập MiniSSO</span>
              </a>
              <button
                type="button"
                className="mc-top-btn"
                onClick={() => setLoginModal(true)}
                title="Đăng nhập / Chuyển đổi tài khoản vận hành"
              >
                <Icon name="users" size={14} />
                <span>{operator.authenticated ? operator.userCode : 'Demo'}</span>
              </button>
            </>
          )}
        </div>
      </header>

      <div className="mc-body">
        {mobileNavOpen && (
          <div
            className="mobile-nav-backdrop vc-mobile-backdrop"
            onClick={() => setMobileNavOpen(false)}
            aria-hidden="true"
          />
        )}
        <aside className={`mc-sidebar ${sidebarCollapsed ? 'collapsed' : ''} ${mobileNavOpen ? 'mobile-open' : ''}`}>
          <div className="mc-sidebar-head">
            <span className="mc-sidebar-title">Quy trình 4 Tầng · HĐĐT</span>
            <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
              <button
                type="button"
                className="mc-collapse-btn"
                onClick={() => setSidebarCollapsed(v => !v)}
                title={sidebarCollapsed ? 'Mở rộng menu trái' : 'Thu gọn menu trái'}
                aria-label={sidebarCollapsed ? 'Mở rộng menu trái' : 'Thu gọn menu trái'}
              >
                {sidebarCollapsed ? '›' : '‹'}
              </button>
              <button
                type="button"
                className="vc-sidebar-close"
                onClick={() => setMobileNavOpen(false)}
                aria-label="Đóng menu"
                style={{ background: '#f1f5f9', color: '#0f172a', border: '1px solid var(--border)' }}
              >
                ✕
              </button>
            </div>
          </div>

          <div className="mc-sidebar-search">
            <input
              placeholder="Lọc chức năng & Master..."
              value={navQuery}
              onChange={e => setNavQuery(e.target.value)}
            />
          </div>

          <nav className="mc-subnav" aria-label="Chức năng phân hệ">
            {tiers.map(tier => {
              const visible = filterItems(tier.items)
              const mVis = filterItems(tier.masterItems || [])
              const showMaster = tier.key === 'tier4' && (masterOpen || Boolean(q) || loc.pathname.startsWith('/catalog/'))
              if (visible.length === 0 && mVis.length === 0) return null
              const isTierActive = activeTabKey === tier.key
              const isTierOpen = Boolean(q) || openTiers[tier.key] !== false
              return (
                <div key={tier.key} className={`mc-tier-block ${isTierActive ? 'tier-active' : ''}`}>
                  <button
                    type="button"
                    className={`mc-tier-head tier-phase-${tier.phase}`}
                    title={tier.title}
                    onClick={() => toggleTier(tier.key)}
                    aria-expanded={isTierOpen}
                  >
                    <span className="mc-tier-no">{tier.tierNo}</span>
                    <span className="mc-tier-name" style={{ flex: 1 }}>{tier.title.replace(/^Tầng \d+ · /, '')}</span>
                    {!sidebarCollapsed && <span style={{ fontSize: 10 }}>{isTierOpen ? '▾' : '▸'}</span>}
                  </button>
                  {isTierOpen && visible.map(it => {
                    const active = isLinkMatched(it.to, loc)
                    return (
                      <NavLink
                        key={it.to}
                        to={it.to}
                        end={it.end}
                        title={sidebarCollapsed ? it.label : undefined}
                        onClick={() => setMobileNavOpen(false)}
                        className={() => `mc-sublink ${active ? 'active' : ''}`}
                      >
                        <Icon name={it.icon || 'order'} size={15} />
                        <span className="mc-sublink-label">{it.label}</span>
                        {it.count !== undefined && <span className="nav-badge">{it.count}</span>}
                      </NavLink>
                    )
                  })}
                  {isTierOpen && tier.key === 'tier4' && (tier.masterItems?.length || 0) > 0 && (
                    <>
                      <button
                        type="button"
                        className="mc-master-toggle"
                        onClick={() => setMasterOpen(o => !o)}
                        aria-expanded={showMaster}
                      >
                        <span>Danh mục Master ({CATALOG_REGISTRY.length})</span>
                        <span>{showMaster ? '▴' : '▾'}</span>
                      </button>
                      {showMaster && mVis.map(it => (
                        <NavLink
                          key={it.to}
                          to={it.to}
                          title={sidebarCollapsed ? it.label : undefined}
                          onClick={() => setMobileNavOpen(false)}
                          className={({ isActive }) => `mc-sublink ${isActive ? 'active' : ''}`}
                        >
                          <Icon name={it.icon || 'layers'} size={14} />
                          <span className="mc-sublink-label">{it.label}</span>
                        </NavLink>
                      ))}
                    </>
                  )}
                </div>
              )
            })}
          </nav>

          <div className="mc-sidebar-foot">
            <button type="button" onClick={() => { setConsentModal(true); setMobileNavOpen(false) }}>Quyền riêng tư NĐ 13/2023</button>
            <NavLink to="/ESign/CustomerSign" onClick={() => setMobileNavOpen(false)}>Cổng Ký</NavLink>
          </div>
        </aside>

        <div className="mc-main">
          <div className="mc-subbar">
            <div className="breadcrumb">
              <span>{activeBreadcrumb.group}</span>
              <span>/</span>
              <strong>{exportConfig?.title || activeBreadcrumb.page}</strong>
            </div>
            <div className="row">
              <button
                type="button"
                className="btn ghost sm"
                disabled={exportBusy || !exportConfig?.onExcel}
                onClick={() => triggerExport('excel')}
                title={exportConfig?.excelLabel ? `Xuất Excel: ${exportConfig.excelLabel}` : 'Xuất Excel màn hình hiện tại'}
              >
                <Icon name="excel" size={14} />
                <span>{exportBusy ? 'Đang xuất...' : 'Xuất Excel (.xlsx)'}</span>
              </button>
              <button
                type="button"
                className="btn ghost sm"
                disabled={exportBusy || !exportConfig?.onPdf}
                onClick={() => triggerExport('pdf')}
                title={exportConfig?.pdfLabel ? `In / Tải PDF: ${exportConfig.pdfLabel}` : 'In / Tải PDF màn hình hiện tại'}
              >
                <Icon name="printer" size={14} />
                <span>{exportBusy ? 'Đang tải...' : 'In / Tải PDF'}</span>
              </button>
              <NavLink to="/contracts?new=1" className="btn ghost sm">+ Lập Hợp đồng</NavLink>
              <NavLink to="/contracts/sign-multi" className="btn sm">
                <Icon name="signature" size={14} />
                <span>Ký nhiều HĐ</span>
              </NavLink>
            </div>
          </div>

          <main className="content-body">
            {ssoBanner && <Flash msg={ssoBanner} onClose={() => setSsoBanner(null)} />}
            {exportErr && <Flash msg={{ ok: false, text: exportErr }} onClose={() => setExportErr(null)} />}
            <Outlet />
          </main>
        </div>
      </div>

      <CommandPalette
        open={cmdOpen}
        onClose={() => setCmdOpen(false)}
        items={commandItems}
        onNavigate={(path) => nav(path)}
      />

      {sessionModal && ssoSession?.authenticated && (
        <Modal
          title="Phiên đăng nhập tập trung MiniSSO"
          onClose={() => setSessionModal(false)}
          footer={
            <>
              <a
                className="btn ghost sm"
                href={`${ssoAuthority}/privacy-consent`}
                target="_blank"
                rel="noreferrer"
              >
                Quản trị tài khoản &amp; NĐ 13
              </a>
              <button type="button" className="btn danger sm" onClick={doSignOut}>Đăng xuất MiniSSO</button>
            </>
          }
        >
          <div className="dl">
            <div className="dl-item"><span className="k">Họ tên</span><span className="v">{ssoSession.name || '—'}</span></div>
            <div className="dl-item"><span className="k">Email</span><span className="v">{ssoSession.email || '—'}</span></div>
            <div className="dl-item"><span className="k">Tenant</span><span className="v mono">{ssoSession.tenant || 'default'}</span></div>
            <div className="dl-item"><span className="k">Vai trò</span><span className="v">{(ssoSession.roles || []).join(', ') || 'User'}</span></div>
          </div>
        </Modal>
      )}

      {loginModal && (
        <Modal title="Đăng nhập Hệ thống QContract Pro" onClose={() => setLoginModal(false)}>
          <div className="card" style={{ background: '#eef2ff', borderColor: '#c7d2fe', marginBottom: 14, padding: 14 }}>
            <div style={{ fontWeight: 700, color: '#312e81', marginBottom: 6 }}>Đăng nhập tập trung qua MiniSSO (OAuth2 / OIDC)</div>
            <div className="muted" style={{ marginBottom: 10 }}>
              Một tài khoản dùng chung toàn bộ hệ sinh thái VinaCore. Nếu chưa có tài khoản, bạn có thể đăng ký mới và xác nhận NĐ 13/2023 tại cổng MiniSSO.
            </div>
            <div className="row">
              <a className="btn sm" href={ssoLoginHref}>
                <Icon name="shield" size={14} />
                <span>Đăng nhập tập trung qua MiniSSO</span>
              </a>
              <a
                className="btn ghost sm"
                href="https://minisso.onrender.com/register"
                target="_blank"
                rel="noreferrer"
              >
                Đăng ký tài khoản mới
              </a>
            </div>
          </div>

          {loginMsg && <Flash msg={loginMsg} onClose={() => setLoginMsg(null)} />}
          {operator.authenticated && (
            <div className="flash ok" style={{ marginBottom: 12 }}>
              <span>Đang đăng nhập: <strong>{operator.userName}</strong> ({(operator.roles || []).join(', ')})</span>
              <button type="button" className="btn xs gray" onClick={doSignOut}>Đăng xuất</button>
            </div>
          )}
          <div className="form-grid" style={{ marginBottom: 10 }}>
            <div>
              <label>Tài khoản nội bộ (UserCode / Email)</label>
              <input placeholder="VD: kinhdoanh@htc.vn" value={loginCode} onChange={e => setLoginCode(e.target.value)} />
            </div>
            <div>
              <label>Mật khẩu</label>
              <input type="password" placeholder="Nhập mật khẩu..." value={loginPwd} onChange={e => setLoginPwd(e.target.value)} />
            </div>
          </div>
          <div className="toolbar" style={{ justifyContent: 'space-between' }}>
            <div className="row">
              <button type="button" className="btn xs ghost" onClick={() => { setLoginCode('admin@htc.vn'); setLoginPwd('Admin@123') }}>Admin</button>
              <button type="button" className="btn xs ghost" onClick={() => { setLoginCode('phapche@htc.vn'); setLoginPwd('User@123') }}>Pháp chế</button>
              <button type="button" className="btn xs ghost" onClick={() => { setLoginCode('kinhdoanh@htc.vn'); setLoginPwd('User@123') }}>Kinh doanh B2B</button>
            </div>
            <button type="button" className="btn sm" disabled={loginBusy} onClick={() => doSignIn(null)}>
              {loginBusy ? 'Đang xác thực...' : 'Đăng nhập cục bộ'}
            </button>
          </div>
          <div className="muted" style={{ fontSize: 12, marginBottom: 8 }}>
            Demo: <span className="mono">admin@htc.vn</span> / <span className="mono">Admin@123</span> · <span className="mono">phapche@htc.vn</span> hoặc <span className="mono">kinhdoanh@htc.vn</span> / <span className="mono">User@123</span>
          </div>
          <div className="table-wrap" style={{ maxHeight: 220, overflowY: 'auto' }}>
            <table>
              <thead><tr><th>Mã tài khoản</th><th>Họ tên</th><th>Phòng ban</th><th>Loại</th><th></th></tr></thead>
              <tbody>
                {sysUsers.map(u => (
                  <tr key={u.id} className="clickable" onClick={() => {
                    const pwd = u.userCode.toLowerCase().includes('admin') ? 'Admin@123' : 'User@123'
                    setLoginCode(u.userCode)
                    setLoginPwd(pwd)
                  }}>
                    <td className="mono">{u.userCode}</td>
                    <td><b>{u.userName}</b></td>
                    <td>{u.departmentName || u.eMail || '—'}</td>
                    <td>{u.userType}</td>
                    <td><button type="button" className="btn xs">Điền</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Modal>
      )}

      {consentModal && (
        <Modal
          title="Quyền riêng tư & Đồng thuận Dữ liệu (NĐ 13/2023)"
          onClose={() => setConsentModal(false)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setConsentModal(false)}>Đóng</button>
              <button type="submit" form="mc-consent-form" className="btn" disabled={consentBusy || !consentTier1}>
                {consentBusy ? 'Đang lưu...' : 'Lưu xác nhận'}
              </button>
            </>
          }
        >
          <form id="mc-consent-form" onSubmit={saveStandaloneConsent}>
            {consentMsg && <Flash msg={consentMsg} onClose={() => setConsentMsg(null)} />}
            <div className="form-grid" style={{ marginBottom: 10 }}>
              <div><label>Họ và tên *</label><input value={consentName} onChange={e => setConsentName(e.target.value)} required /></div>
              <div><label>Email *</label><input type="email" value={consentEmail} onChange={e => setConsentEmail(e.target.value)} required /></div>
            </div>
            <VinaConsentCheckbox
              consentProfileAndLogin={consentTier1}
              consentPreferencesAndAiHistory={consentTier2}
              onChangeTier1={setConsentTier1}
              onChangeTier2={setConsentTier2}
              showError={!consentTier1}
            />
          </form>
        </Modal>
      )}

      <VinaCopilotDrawer
        key={operator?.authenticated ? operator.userCode : 'guest'}
        botName="ContractCopilot"
        roleLabel={operator?.authenticated ? (operator.roles?.join(', ') || 'Kinh doanh B2B') : 'Guest (Đăng nhập để soạn HĐ)'}
        providerLabel="Gemini 3.5 Flash"
        onActionConfirmed={() => window.dispatchEvent(new CustomEvent('vinacore:refresh'))}
        welcomeMessage="Xin chào! Tôi là ContractCopilot — trợ lý Pháp chế & Kinh doanh B2B của QContract Pro. Bạn có thể xem mẫu HĐDV, kiểm tra hợp đồng sắp hết hạn, theo dõi trạng thái ký số hoặc tạo dự thảo hợp đồng dịch vụ (qua Thẻ Xác Nhận)."
        suggestedPrompts={[
          'Xem danh sách mẫu HĐDV chuẩn và doanh nghiệp',
          'Danh sách hợp đồng sắp hết hạn trong 90 ngày',
          'Kiểm tra trạng thái ký các bên hợp đồng',
          'Tạo hợp đồng dịch vụ nháp trị giá 50.000.000 đ'
        ]}
      />
    </div>
  )
}

/**
 * Định tuyến toàn bộ phân hệ của QContract eSign Pro.
 * @returns {JSX.Element}
 */
export default function App() {
  return (
    <VinaPageExportProvider>
      <Routes>
        <Route path="/ESign/CustomerSign" element={<CustomerSignPublicPage />} />
        <Route path="/esign/customersign" element={<CustomerSignPublicPage />} />
        <Route path="/ESign/Success" element={<ESignSuccessPublicPage />} />
        <Route path="/esign/success" element={<ESignSuccessPublicPage />} />
        <Route element={<Shell />}>
          <Route path="/" element={<DashboardPage />} />
          <Route path="/contracts" element={<ContractsPage />} />
          <Route path="/governance" element={<ContractGovernancePage />} />
          <Route path="/contracts/create-multi" element={<CreateMultiPage />} />
          <Route path="/contracts/sign-multi" element={<SignMultiPage />} />
          <Route path="/contract-parties" element={<ContractPartiesPage />} />
          <Route path="/temp-contracts" element={<TempContractsPage />} />
          <Route path="/service-templates" element={<ContractTemplatesLibraryPage />} />
          <Route path="/pdf-templates" element={<PdfTemplatesPage />} />
          <Route path="/esign-portal" element={<ESignPortalPage />} />
          <Route path="/document-vault" element={<DocumentVaultPage />} />
          <Route path="/esign-workbench" element={<ESignWorkbenchPage />} />
          <Route path="/customers" element={<CustomersPage />} />
          <Route path="/products" element={<ProductsPage />} />
          <Route path="/org-branches" element={<OrgAndUsersPage />} />
          <Route path="/network-provisioning" element={<NetworkProvisioningPage />} />
          <Route path="/system-ops" element={<SystemAccessPage />} />
          <Route path="/surveys" element={<SurveysAndContentPage />} />
          <Route path="/reports" element={<ReportsHubPage />} />
          <Route path="/screens-1-1" element={<ScreensLauncherPage />} />
          <Route path="/catalog/:moduleId" element={<GenericModulePage />} />
          <Route path="*" element={<DashboardPage />} />
        </Route>
      </Routes>
    </VinaPageExportProvider>
  )
}
