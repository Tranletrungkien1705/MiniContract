/**
 * App.jsx — Khung ứng dụng QContract eSign Pro (Single Clean Left Sidebar + Mobile Drawer + Top Context Bar).
 * - Một menu điều hướng trái thống nhất 4 tầng quy trình & Danh mục Master (không lặp menu ngang trên Topbar).
 * - Nút Xuất Excel (.xlsx) & In / Tải PDF động theo từng màn hình qua VinaPageExportContext.
 * - Tích hợp Đăng nhập tập trung MiniSSO (OAuth2/OIDC); NĐ 13/2023 tách riêng khỏi màn hình Đăng nhập.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { getSsoAuthority, setSsoAuthority } from './vinacore-ui/config/ssoAuthority'
import { REPORTS_CATALOG } from './data/reportsCatalog'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
import { PdfPreviewHost } from './components/PdfPreviewModal'
import { Flash, Modal } from './components/UiKit'
import {
  VinaAppSwitcherButton,
  VinaConsentCheckbox,
  VinaCopilotDrawer,
  VinaI18nProvider,
  VinaLanguageSwitcher,
  VinaNotifBell,
  VinaPageExportProvider,
  VinaRowDetailHost,
  submitVinaConsent,
  useVinaPageExportContext,
} from './vinacore-ui/index.js'
import DashboardPage from './pages/DashboardPage'
import ContractsPage from './pages/ContractsPage'
import ContractDetailPage from './pages/ContractDetailPage'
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
          { to: '/service-templates', label: 'Mẫu HĐ Dịch vụ & Nhập khẩu', icon: 'layers' },
          { to: '/temp-contracts', label: 'Mẫu hợp đồng chuẩn', icon: 'fileCheck' },
          { to: '/pdf-templates', label: 'Mẫu PDF & vị trí ký', icon: 'wrench' },
          { to: '/contracts', label: 'Quản lý Hợp đồng', icon: 'order', end: true },
          { to: '/contracts/create-multi', label: 'Tạo HĐ hàng loạt', icon: 'layers' },
        ],
      },
      {
        key: 'tier2',
        tierNo: 2,
        phase: 'approve',
        title: 'Tầng 2 · Trình duyệt & Xác thực định danh',
        items: [
          { to: '/governance?tab=workflow', label: 'Duyệt & ký nhiều bên', icon: 'shield' },
          { to: '/contract-parties', label: 'Các bên ký kết', icon: 'users' },
          { to: '/esign-portal?tab=otp', label: 'Xác thực người ký', icon: 'qr' },
          { to: '/customers', label: 'Đối tác & Khách hàng', icon: 'users' },
          { to: '/products', label: 'Hàng hóa & Định mức', icon: 'warehouse' },
        ],
      },
      {
        key: 'tier3',
        tierNo: 3,
        phase: 'process',
        title: 'Tầng 3 · Ký số điện tử & Gia hạn',
        items: [
          { to: '/contracts/sign-multi', label: 'Ký số & Gửi nhiều HĐ', icon: 'signature' },
          { to: '/esign-portal?tab=portal', label: 'Cổng ký trực tuyến', icon: 'qr' },
          { to: '/esign-workbench?tab=processing', label: 'Theo dõi tiến trình ký', icon: 'activity' },
          { to: '/governance?tab=renewals', label: 'Gia hạn hợp đồng sắp hết hạn', icon: 'finance' },
        ],
      },
      {
        key: 'tier4',
        tierNo: 4,
        phase: 'done',
        title: 'Tầng 4 · Lưu trữ, Báo cáo & Danh mục',
        items: [
          { to: '/document-vault', label: 'Kho lưu trữ tài liệu số', icon: 'folder' },
          { to: '/reports', label: `Trung tâm ${REPORTS_CATALOG.length} Báo cáo quản trị`, icon: 'chart', count: REPORTS_CATALOG.length },
          { to: '/screens-1-1', label: `Tất cả màn hình nghiệp vụ (${SCREENS_110.length})`, icon: 'activity', count: SCREENS_110.length },
          { to: '/org-branches', label: 'Đơn vị & Chứng thư số', icon: 'shield' },
          { to: '/network-provisioning', label: 'Cấp phát mạng đơn vị', icon: 'layers' },
          { to: '/system-ops', label: 'Phân quyền & hạn mức', icon: 'settings' },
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
 * Khung giao diện Doanh nghiệp 1-Sidebar + Topbar Hub chuẩn VinaCore UI/UX Pro Max.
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
  const [openGroups, setOpenGroups] = useState({}) // mặc định đóng tất cả nhóm
  const [masterOpen, setMasterOpen] = useState(() => loc.pathname.startsWith('/catalog/'))
  const [cmdOpen, setCmdOpen] = useState(false)
  const [operator, setOperator] = useState(() => {
    try {
      const saved = JSON.parse(localStorage.getItem('mc_operator') || 'null')
      if (saved && saved.userCode) return saved
    } catch {}
    return { userCode: 'GUEST', userName: 'Khách (Đăng nhập)', roles: ['Guest'], authenticated: false }
  })
  const [ssoSession, setSsoSession] = useState({ authenticated: false, loading: true, checked: false, ssoLoginUrl: '/api/auth/sso/login', authority: getSsoAuthority() })
  const [ssoError, setSsoError] = useState(() => new URLSearchParams(window.location.search).get('sso_error') || '')
  const [ssoBanner, setSsoBanner] = useState(null)
  const [sessionModal, setSessionModal] = useState(false)
  const [consentModal, setConsentModal] = useState(false)
  const [exportBusy, setExportBusy] = useState(false)
  const [exportErr, setExportErr] = useState(null)
  const [consentEmail, setConsentEmail] = useState('')
  const [consentName, setConsentName] = useState('')
  const [consentTier1, setConsentTier1] = useState(true)
  const [consentTier2, setConsentTier2] = useState(true)
  const [consentBusy, setConsentBusy] = useState(false)
  const [consentMsg, setConsentMsg] = useState(null)

  const startSsoLogin = () => {
    window.location.assign(`${ssoSession?.ssoLoginUrl || '/api/auth/sso/login'}?returnTo=${encodeURIComponent(window.location.pathname + window.location.search + window.location.hash)}`)
  }
  const ssoAuthority = (ssoSession?.authority || getSsoAuthority() || '').replace(/\/$/, '')

  useEffect(() => {
    const sp = new URLSearchParams(window.location.search)
    const ssoErr = sp.get('sso_error')
    if (ssoErr) {
      setSsoError(ssoErr)
      sp.delete('sso_error')
      const qs = sp.toString()
      window.history.replaceState({}, '', `${window.location.pathname}${qs ? `?${qs}` : ''}${window.location.hash}`)
    }
    fetch('/api/auth/session', { credentials: 'include' })
      .then(r => (r.ok ? r.json() : null))
      .then(s => {
        if (!s) {
          setSsoSession(p => ({ ...p, loading: false, checked: true }))
          return
        }
        const auth = s.authority || s.ssoAuthority
        if (auth) setSsoAuthority(auth)
        setSsoSession(p => ({ ...p, ...s, authority: auth || p.authority, loading: false, checked: true }))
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
      .catch(() => setSsoSession(p => ({ ...p, loading: false, checked: true })))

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
    setExportErr(null)
    const key = resolveCanonicalTabKey(loc.pathname, loc.search, tiers)
    setActiveTabKey(key)
    if (loc.pathname.startsWith('/catalog/')) setMasterOpen(true)
  }, [loc.pathname, loc.search, tiers])

  const ssoRetrying = Boolean(
    ssoError &&
      (() => {
        try {
          return sessionStorage.getItem('vc_sso_retried') !== '1'
        } catch {
          return false
        }
      })()
  )

  useEffect(() => {
    if (ssoSession.authenticated) {
      try { sessionStorage.removeItem('vc_sso_retried') } catch {}
      return
    }
    if (!ssoSession.checked) return
    if (!ssoError) {
      startSsoLogin()
      return
    }
    try {
      if (sessionStorage.getItem('vc_sso_retried') !== '1') {
        const t = setTimeout(() => {
          try { sessionStorage.setItem('vc_sso_retried', '1') } catch {}
          startSsoLogin()
        }, 1200)
        return () => clearTimeout(t)
      }
    } catch {}
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [ssoSession.checked, ssoSession.authenticated, ssoError])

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
    if (consentModal) {
      setConsentMsg(null)
      setConsentName(operator?.authenticated ? (operator.userName || operator.userCode) : 'Nhân viên Pháp chế / Kinh doanh')
      setConsentEmail(operator?.eMail || (operator?.userCode?.includes('@') ? operator.userCode : 'phapche@vinacore.vn'))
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
    if (loc.pathname === '/contracts/new') {
      return { group: 'Tầng 1 · Soạn thảo & Mẫu Hợp đồng', page: 'Lập Hợp đồng Điện tử mới' }
    }
    if (/^\/contracts\/\d+/.test(loc.pathname)) {
      return { group: 'Tầng 1 · Soạn thảo & Mẫu Hợp đồng', page: 'Không gian Hợp đồng Điện tử' }
    }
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
    setOpenGroups(prev => ({ ...prev, [tierKey]: !prev[tierKey] }))
  }

  // Chỉ các màn hình dạng bảng/báo cáo/phiếu đã đăng ký export mới hiển thị nút Xuất; màn hình cấu hình/thiết kế/quy trình thì không.
  const EXPORT_BLOCKED = ['/pdf-templates', '/system-ops', '/network-provisioning', '/screens-1-1', '/esign-portal', '/esign-workbench', '/surveys', '/governance']
  const exportBlocked = loc.pathname === '/' || EXPORT_BLOCKED.some(p => loc.pathname.startsWith(p))
  const excelFn = exportBlocked ? null : (exportConfig?.onExcel || exportConfig?.onExportExcel || null)
  const pdfFn = exportBlocked ? null : (exportConfig?.onPdf || exportConfig?.onExportPdf || null)

  const triggerExport = async (kind) => {
    const fn = kind === 'pdf' ? pdfFn : excelFn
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

  const doSignOut = async () => {
    await fetch('/api/v1/auth/logout', { method: 'POST', credentials: 'include' }).catch(() => {})
    const data = await fetch('/api/auth/logout', { method: 'POST', credentials: 'include' })
      .then(r => (r.ok ? r.json() : null))
      .catch(() => null)
    localStorage.removeItem('mc_operator')
    setOperator({ userCode: 'GUEST', userName: 'Khách (Đăng nhập)', roles: ['Guest'], authenticated: false })
    setSsoSession(s => ({ ...s, authenticated: false }))
    setSessionModal(false)
    if (data?.ssoLogoutUrl) {
      window.location.assign(data.ssoLogoutUrl)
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

  if (!ssoSession.checked || (!ssoSession.authenticated && (!ssoError || ssoRetrying))) {
    return (
      <div style={{ minHeight: '100dvh', display: 'grid', placeItems: 'center', background: '#0f172a', color: '#e2e8f0', padding: 24, textAlign: 'center' }}>
        <div style={{ fontSize: 15, fontWeight: 600 }}>Đang đồng bộ phiên đăng nhập tập trung MiniSSO...</div>
      </div>
    )
  }

  if (!ssoSession.authenticated) {
    return (
      <div style={{ minHeight: '100dvh', display: 'grid', placeItems: 'center', background: '#0f172a', padding: 24 }}>
        <div className="card" style={{ maxWidth: 420, width: '100%', textAlign: 'center', marginBottom: 0 }}>
          <h2 className="card-title" style={{ marginBottom: 8 }}>Hợp đồng Điện tử VinaCore</h2>
          <div className="muted" style={{ marginBottom: 6 }}>Đăng nhập MiniSSO không hoàn tất: {ssoError}</div>
          <div className="muted" style={{ marginBottom: 16 }}>Vui lòng đăng nhập tập trung để tiếp tục.</div>
          <div className="row" style={{ justifyContent: 'center' }}>
            <button type="button" className="btn" onClick={startSsoLogin}>Đăng nhập qua MiniSSO</button>
          </div>
        </div>
      </div>
    )
  }

  return (
    <div className="mc-shell">
      <VinaRowDetailHost />
      <header className="mc-topbar vc-topbar">
        <div className="mc-topbar-left vc-topbar-left">
          <button
            type="button"
            className="vc-hamburger-btn"
            onClick={() => setMobileNavOpen(v => !v)}
            aria-label="Mở menu điều hướng"
            aria-expanded={mobileNavOpen}
          >
            <Icon name="menu" size={18} />
          </button>
          <button
            type="button"
            className="mc-desktop-toggle vc-tb-btn vc-tb-icon"
            onClick={() => setSidebarCollapsed(v => !v)}
            title={sidebarCollapsed ? 'Mở rộng menu trái' : 'Thu gọn menu trái'}
            aria-label={sidebarCollapsed ? 'Mở rộng menu trái' : 'Thu gọn menu trái'}
          >
            <Icon name={sidebarCollapsed ? 'panelLeftOpen' : 'panelLeftClose'} size={18} />
          </button>
          <VinaAppSwitcherButton />
          <NavLink to="/" className="mc-brand" onClick={() => { setActiveTabKey('overview'); setMobileNavOpen(false) }}>
            <div className="mc-brand-mark">HD</div>
            <div style={{ minWidth: 0 }}>
              <div className="mc-brand-name">Hợp đồng Điện tử</div>
              <div className="mc-brand-sub">Hệ thống quản lý</div>
            </div>
          </NavLink>
          <div className="mc-top-context" aria-label="Ngữ cảnh màn hình hiện tại">
            <span className="mc-top-crumb-group">{activeBreadcrumb.group.replace(/^Tầng \d+ · /, '')}</span>
            <span className="mc-top-crumb-page">{activeBreadcrumb.page}</span>
          </div>
        </div>

        <div className="mc-top-right vc-topbar-actions">
          <button type="button" className="mc-top-btn mc-hide-md" onClick={() => setCmdOpen(true)} title="Tìm nhanh phân hệ (Ctrl+K)">
            <Icon name="search" size={14} />
            <span>Tìm nhanh</span>
            <span className="mc-kbd">Ctrl+K</span>
          </button>
          <a
            className="mc-top-btn mc-hide-lg"
            href={`${ssoAuthority}/customer`}
            target="_blank"
            rel="noreferrer"
            title="Mở Cổng khách hàng"
          >
            <Icon name="qr" size={14} />
            <span>Cổng khách hàng</span>
          </a>
          <VinaNotifBell />
          <VinaLanguageSwitcher />
          <button
            type="button"
            className="mc-top-btn mc-user-btn"
            onClick={() => setSessionModal(true)}
            title="Thông tin phiên đăng nhập"
          >
            <Icon name="users" size={14} />
            <span className="mc-user-label">{ssoSession.tenant ? `[${ssoSession.tenant}] ` : ''}{ssoSession.name || ssoSession.email || 'MiniSSO'}</span>
          </button>
          <button type="button" className="mc-top-btn mc-logout-btn" onClick={doSignOut} title="Đăng xuất">
            <Icon name="logOut" size={15} />
            <span className="mc-logout-label">Đăng xuất</span>
          </button>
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
                  className="vc-sidebar-close"
                  onClick={() => setMobileNavOpen(false)}
                  aria-label="Đóng menu"
                  style={{ background: '#f1f5f9', color: '#0f172a', border: '1px solid var(--border)' }}
                >
                  <Icon name="x" size={16} />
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
              const isTierOpen = Boolean(q) || Boolean(openGroups[tier.key])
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
                    <span className="mc-chevron" aria-hidden="true">
                      <Icon name={isTierOpen ? 'chevronDown' : 'chevronRight'} size={15} />
                    </span>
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
                        <span className="mc-chevron" aria-hidden="true">
                          <Icon name={showMaster ? 'chevronDown' : 'chevronRight'} size={15} />
                        </span>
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
              {excelFn && (
                <button
                  type="button"
                  className="btn ghost sm"
                  disabled={exportBusy}
                  onClick={() => triggerExport('excel')}
                  title={exportConfig?.excelLabel ? `Xuất Excel: ${exportConfig.excelLabel}` : 'Xuất Excel màn hình hiện tại'}
                >
                  <Icon name="excel" size={14} />
                  <span>{exportBusy ? 'Đang xuất...' : 'Xuất Excel (.xlsx)'}</span>
                </button>
              )}
              {pdfFn && (
                <button
                  type="button"
                  className="btn ghost sm"
                  disabled={exportBusy}
                  onClick={() => triggerExport('pdf')}
                  title={exportConfig?.pdfLabel ? `In / Tải PDF: ${exportConfig.pdfLabel}` : 'In / Tải PDF màn hình hiện tại'}
                >
                  <Icon name="printer" size={14} />
                  <span>{exportBusy ? 'Đang tải...' : 'In / Tải PDF'}</span>
                </button>
              )}
              <NavLink to="/contracts/new" className="btn ghost sm">+ Lập Hợp đồng</NavLink>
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
              <button type="button" className="btn danger sm" onClick={doSignOut}>Đăng xuất</button>
            </>
          }
        >
          <div className="dl">
            <div className="dl-item"><span className="k">Họ tên</span><span className="v">{ssoSession.name || '—'}</span></div>
            <div className="dl-item"><span className="k">Email</span><span className="v">{ssoSession.email || '—'}</span></div>
            <div className="dl-item"><span className="k">Tổ chức</span><span className="v mono">{ssoSession.tenant || '—'}</span></div>
            <div className="dl-item"><span className="k">Vai trò</span><span className="v">{(ssoSession.roles || []).join(', ') || 'User'}</span></div>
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
    <VinaI18nProvider>
    <VinaPageExportProvider>
      <PdfPreviewHost />
      <Routes>
        <Route path="/ESign/CustomerSign" element={<CustomerSignPublicPage />} />
        <Route path="/esign/customersign" element={<CustomerSignPublicPage />} />
        <Route path="/ESign/Success" element={<ESignSuccessPublicPage />} />
        <Route path="/esign/success" element={<ESignSuccessPublicPage />} />
        <Route element={<Shell />}>
          <Route path="/" element={<DashboardPage />} />
          <Route path="/contracts" element={<ContractsPage />} />
          <Route path="/contracts/new" element={<ContractDetailPage mode="create" />} />
          <Route path="/contracts/create-multi" element={<CreateMultiPage />} />
          <Route path="/contracts/sign-multi" element={<SignMultiPage />} />
          <Route path="/contracts/:id" element={<ContractDetailPage />} />
          <Route path="/governance" element={<ContractGovernancePage />} />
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
    </VinaI18nProvider>
  )
}
