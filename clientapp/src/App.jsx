/**
 * App.jsx — Khung ứng dụng QContract eSign Pro (Giao diện Doanh nghiệp 2 cấp).
 * - Top Navbar cố định màu Indigo (#4338ca) gồm các phân hệ chính + Danh mục Master + Tất cả Màn hình 1:1 + Ctrl+K.
 * - Left Sub-Sidebar trắng sáng thu gọn được, hiển thị chức năng thuộc module đang chọn.
 * - Giữ nguyên toàn bộ route nghiệp vụ, Command Palette (Ctrl+K) và Modal chuyển đổi Sys_User.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { api, exportContractsPdfUrl, exportContractsXlsxUrl } from './api'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { REPORTS_CATALOG } from './data/reportsCatalog'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
import { Flash, Modal } from './components/UiKit'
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

/**
 * Xây dựng cấu trúc Top-Level Tabs theo chuẩn giao diện doanh nghiệp 2 cấp.
 * @returns {Array<{key: string, label: string, icon: string, defaultTo: string, sections: Array<{title?: string, items: Array}>}>}
 */
function buildTopModules() {
  const catalogByGroup = new Map()
  for (const m of CATALOG_REGISTRY) {
    if (!catalogByGroup.has(m.group)) catalogByGroup.set(m.group, [])
    catalogByGroup.get(m.group).push({
      to: `/catalog/${m.id}`,
      label: m.title,
      sub: m.code,
      icon: GROUP_ICONS[m.group] || 'layers',
    })
  }

  return [
    {
      key: 'overview',
      label: 'Tổng quan',
      icon: 'dashboard',
      defaultTo: '/',
      sections: [
        {
          items: [
            { to: '/', label: 'Tổng quan điều hành', icon: 'dashboard', end: true },
            { to: '/contracts/sign-multi', label: 'Hợp đồng chờ ký', icon: 'signature' },
          ],
        },
      ],
    },
    {
      key: 'contracts',
      label: 'Hợp đồng & Ký số',
      icon: 'signature',
      defaultTo: '/contracts',
      sections: [
        {
          items: [
            { to: '/contracts', label: 'Quản lý Hợp đồng', icon: 'order', end: true },
            { to: '/governance', label: 'Quy trình & Gia hạn Pro', icon: 'shield' },
            { to: '/contracts/create-multi', label: 'Tạo hàng loạt', icon: 'layers' },
            { to: '/contracts/sign-multi', label: 'Ký & Gửi nhiều HĐ', icon: 'signature' },
            { to: '/contract-parties', label: 'Các bên ký', icon: 'users' },
            { to: '/esign-portal', label: 'Cổng Ký ESign', icon: 'qr' },
            { to: '/esign-workbench', label: 'Kiểm thử & Tiến trình Ký số', icon: 'activity' },
          ],
        },
      ],
    },
    {
      key: 'templates',
      label: 'Mẫu & Tài liệu',
      icon: 'folder',
      defaultTo: '/temp-contracts',
      sections: [
        {
          items: [
            { to: '/temp-contracts', label: 'Mẫu hợp đồng', icon: 'fileCheck' },
            { to: '/service-templates', label: 'Mẫu HĐ Dịch vụ & Import', icon: 'layers' },
            { to: '/pdf-templates', label: 'Mẫu PDF & Ô ký', icon: 'wrench' },
            { to: '/document-vault', label: 'Kho lưu trữ tài liệu', icon: 'folder' },
          ],
        },
      ],
    },
    {
      key: 'catalog',
      label: 'Danh mục Master',
      icon: 'layers',
      defaultTo: '/catalog/mst-channels',
      sections: [
        {
          title: 'Nghiệp vụ Đối tác & Hệ thống',
          items: [
            { to: '/customers', label: 'Đối tác & Khách hàng', icon: 'users' },
            { to: '/products', label: 'Hàng hóa & Định mức', icon: 'warehouse' },
            { to: '/org-branches', label: 'Đơn vị & Chứng thư số', icon: 'shield' },
            { to: '/network-provisioning', label: 'Cấp phát Tenant Network', icon: 'layers' },
            { to: '/system-ops', label: 'Phân quyền · Kênh gửi · License', icon: 'settings' },
            { to: '/surveys', label: 'Khảo sát đại lý & Mẫu Email', icon: 'finance' },
          ],
        },
        {
          title: `Danh mục Master QContract (${CATALOG_REGISTRY.length} bảng)`,
          items: CATALOG_REGISTRY.map(m => ({
            to: `/catalog/${m.id}`,
            label: m.title,
            sub: m.code,
            icon: GROUP_ICONS[m.group] || 'layers',
          })),
        },
      ],
    },
    {
      key: 'screens',
      label: `Màn hình (${SCREENS_110.length})`,
      icon: 'activity',
      defaultTo: '/screens-1-1',
      sections: [
        {
          title: `Danh mục ${SCREENS_110.length} Màn hình SPA`,
          items: [
            {
              to: '/screens-1-1',
              label: `Tất cả Màn hình SPA (${SCREENS_110.length})`,
              icon: 'activity',
              count: SCREENS_110.length,
            },
          ],
        },
      ],
    },
    {
      key: 'reports',
      label: `Báo cáo (${REPORTS_CATALOG.length})`,
      icon: 'chart',
      defaultTo: '/reports',
      sections: [
        {
          items: [
            {
              to: '/reports',
              label: `Trung tâm ${REPORTS_CATALOG.length} báo cáo & Xuất CSV`,
              icon: 'chart',
              count: REPORTS_CATALOG.length,
            },
          ],
        },
      ],
    },
  ]
}

/**
 * Xác định tab chính (canonical) tương ứng với đường dẫn hiện tại.
 * @param {string} pathname
 * @param {Array} modules
 * @returns {string}
 */
function resolveCanonicalTabKey(pathname, modules) {
  if (pathname === '/') return 'overview'
  for (const mod of modules) {
    if (mod.key === 'overview') continue
    for (const sec of mod.sections) {
      for (const it of sec.items) {
        if (it.to === pathname) return mod.key
      }
    }
  }
  if (pathname.startsWith('/screens-1-1')) return 'screens'
  if (pathname.startsWith('/catalog/')) return 'catalog'
  if (pathname.startsWith('/contracts') || pathname.startsWith('/governance')) return 'contracts'
  return 'overview'
}

/**
 * Khung giao diện Doanh nghiệp 2 cấp (Top Navbar 56px + Left Sub-Sidebar 236px + Workspace).
 * @returns {JSX.Element}
 */
function Shell() {
  const modules = useMemo(() => buildTopModules(), [])
  const loc = useLocation()
  const nav = useNavigate()

  const [activeTabKey, setActiveTabKey] = useState(() => resolveCanonicalTabKey(loc.pathname, modules))
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false)
  const [navQuery, setNavQuery] = useState('')
  const [cmdOpen, setCmdOpen] = useState(false)
  const [operator, setOperator] = useState(() => {
    try {
      return JSON.parse(localStorage.getItem('mc_operator') || 'null') || { userCode: 'ADMIN', userName: 'Quản trị viên' }
    } catch { return { userCode: 'ADMIN', userName: 'Quản trị viên' } }
  })
  const [loginModal, setLoginModal] = useState(false)
  const [sysUsers, setSysUsers] = useState([])
  const [loginCode, setLoginCode] = useState('')
  const [loginMsg, setLoginMsg] = useState(null)

  useEffect(() => {
    const currentMod = modules.find(m => m.key === activeTabKey)
    const inCurrentTab = currentMod?.sections.some(s => s.items.some(it => it.to === loc.pathname))
    if (!inCurrentTab) {
      setActiveTabKey(resolveCanonicalTabKey(loc.pathname, modules))
    }
  }, [loc.pathname, modules, activeTabKey])

  useEffect(() => {
    const onKeyDown = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCmdOpen(v => !v)
      } else if (e.key === 'Escape') {
        setCmdOpen(false)
      }
    }
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [])

  useEffect(() => {
    if (loginModal) {
      api.users({ page: 0, pageSize: 50 }).then(r => setSysUsers(r.items || [])).catch(() => {})
    }
  }, [loginModal])

  const activeModule = useMemo(
    () => modules.find(m => m.key === activeTabKey) || modules[0],
    [modules, activeTabKey]
  )

  const commandItems = useMemo(() => {
    const list = []
    const seen = new Set()
    for (const m of modules) {
      for (const s of m.sections) {
        for (const it of s.items) {
          if (seen.has(it.to)) continue
          seen.add(it.to)
          list.push({ label: it.label, group: m.label, path: it.to })
        }
      }
    }
    return list
  }, [modules])

  const activeBreadcrumb = useMemo(() => {
    for (const s of activeModule.sections) {
      for (const it of s.items) {
        if (it.to === loc.pathname) return { group: activeModule.label, page: it.label }
      }
    }
    for (const m of modules) {
      for (const s of m.sections) {
        for (const it of s.items) {
          if (it.to === loc.pathname) return { group: m.label, page: it.label }
        }
      }
    }
    return { group: activeModule.label, page: 'Chi tiết phân hệ' }
  }, [activeModule, modules, loc.pathname])

  const q = navQuery.trim().toLowerCase()
  const filterItems = (items) => {
    if (!q) return items
    return items.filter(it =>
      it.label.toLowerCase().includes(q) ||
      (it.sub || '').toLowerCase().includes(q) ||
      it.to.toLowerCase().includes(q)
    )
  }

  const handleSelectTopTab = (mod) => {
    setActiveTabKey(mod.key)
    setNavQuery('')
    const hasCurrent = mod.sections.some(s => s.items.some(it => it.to === loc.pathname))
    if (!hasCurrent) {
      nav(mod.defaultTo)
    }
  }

  const doSignIn = (u) => {
    const next = { userCode: u.userCode, userName: u.userName || u.userCode, eMail: u.eMail }
    setOperator(next)
    localStorage.setItem('mc_operator', JSON.stringify(next))
    setLoginModal(false)
  }

  return (
    <div className="mc-shell">
      <header className="mc-topbar">
        <NavLink to="/" className="mc-brand" onClick={() => setActiveTabKey('overview')}>
          <div className="mc-brand-mark">QC</div>
          <div>
            <div className="mc-brand-name">QContract Pro</div>
            <div className="mc-brand-sub">Hợp đồng ĐT</div>
          </div>
        </NavLink>

        <nav className="mc-top-tabs" aria-label="Phân hệ chính">
          {modules.map(mod => (
            <button
              key={mod.key}
              type="button"
              className={`mc-top-tab ${activeModule.key === mod.key ? 'active' : ''}`}
              onClick={() => handleSelectTopTab(mod)}
            >
              <Icon name={mod.icon} size={14} />
              <span>{mod.label}</span>
            </button>
          ))}
        </nav>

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
          <button
            type="button"
            className="mc-top-btn"
            onClick={() => setLoginModal(true)}
            title="Chuyển đổi tài khoản vận hành"
          >
            <Icon name="users" size={14} />
            <span>{operator.userCode}</span>
          </button>
        </div>
      </header>

      <div className="mc-body">
        <aside className={`mc-sidebar ${sidebarCollapsed ? 'collapsed' : ''}`}>
          <div className="mc-sidebar-head">
            <span className="mc-sidebar-title">{activeModule.label}</span>
            <button
              type="button"
              className="mc-collapse-btn"
              onClick={() => setSidebarCollapsed(v => !v)}
              title={sidebarCollapsed ? 'Mở rộng menu trái' : 'Thu gọn menu trái'}
              aria-label={sidebarCollapsed ? 'Mở rộng menu trái' : 'Thu gọn menu trái'}
            >
              {sidebarCollapsed ? '›' : '‹'}
            </button>
          </div>

          <div className="mc-sidebar-search">
            <input
              placeholder="Lọc chức năng..."
              value={navQuery}
              onChange={e => setNavQuery(e.target.value)}
            />
          </div>

          <nav className="mc-subnav" aria-label="Chức năng phân hệ">
            {activeModule.sections.map((sec, sIdx) => {
              const visible = filterItems(sec.items)
              if (visible.length === 0) return null
              return (
                <div key={sec.title || sIdx}>
                  {sec.title && <div className="mc-sub-group">{sec.title}</div>}
                  {visible.map(it => (
                    <NavLink
                      key={it.to}
                      to={it.to}
                      end={it.end}
                      title={sidebarCollapsed ? it.label : undefined}
                      className={({ isActive }) => `mc-sublink ${isActive ? 'active' : ''}`}
                    >
                      <Icon name={it.icon || 'order'} size={15} />
                      <span className="mc-sublink-label">{it.label}</span>
                      {it.count !== undefined && <span className="nav-badge">{it.count}</span>}
                    </NavLink>
                  ))}
                </div>
              )
            })}
          </nav>

          <div className="mc-sidebar-foot">
            <NavLink to="/ESign/CustomerSign">Cổng Ký Đối tác</NavLink>
            <button type="button" onClick={() => setLoginModal(true)}>{operator.userName}</button>
          </div>
        </aside>

        <div className="mc-main">
          <div className="mc-subbar">
            <div className="breadcrumb">
              <span>{activeBreadcrumb.group}</span>
              <span>/</span>
              <strong>{activeBreadcrumb.page}</strong>
            </div>
            <div className="row">
              <a className="btn ghost sm" href={exportContractsXlsxUrl()} download>
                <Icon name="excel" size={14} />
                <span>Xuất Excel (.xlsx)</span>
              </a>
              <a className="btn ghost sm" href={exportContractsPdfUrl()} target="_blank" rel="noreferrer">
                <Icon name="printer" size={14} />
                <span>In / Tải PDF</span>
              </a>
              <NavLink to="/contracts?new=1" className="btn ghost sm">+ Lập Hợp đồng</NavLink>
              <NavLink to="/contracts/sign-multi" className="btn sm">
                <Icon name="signature" size={14} />
                <span>Ký nhiều HĐ</span>
              </NavLink>
            </div>
          </div>

          <main className="content-body">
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

      {loginModal && (
        <Modal title="Chuyển đổi Tài khoản Vận hành" onClose={() => setLoginModal(false)}>
          {loginMsg && <Flash msg={loginMsg} onClose={() => setLoginMsg(null)} />}
          <div className="toolbar">
            <input placeholder="Nhập mã người dùng..." value={loginCode} onChange={e => setLoginCode(e.target.value)} />
            <button type="button" className="btn sm" onClick={() => {
              const found = sysUsers.find(x => x.userCode.toLowerCase() === loginCode.trim().toLowerCase())
              if (found) doSignIn(found)
              else if (loginCode.trim()) doSignIn({ userCode: loginCode.trim().toUpperCase(), userName: loginCode.trim() })
              else setLoginMsg({ ok: false, text: 'Nhập mã người dùng hoặc chọn trong danh sách bên dưới.' })
            }}>Xác nhận</button>
          </div>
          <div className="table-wrap" style={{ maxHeight: 300, overflowY: 'auto' }}>
            <table>
              <thead><tr><th>Mã tài khoản</th><th>Họ tên</th><th>Email</th><th>Vai trò</th><th></th></tr></thead>
              <tbody>
                {sysUsers.map(u => (
                  <tr key={u.id} className="clickable" onClick={() => doSignIn(u)}>
                    <td className="mono">{u.userCode}</td>
                    <td><b>{u.userName}</b></td>
                    <td>{u.eMail || '—'}</td>
                    <td>{u.userType}</td>
                    <td><button type="button" className="btn xs">Chọn</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Modal>
      )}
    </div>
  )
}

/**
 * Định tuyến toàn bộ phân hệ của QContract eSign Pro.
 * @returns {JSX.Element}
 */
export default function App() {
  return (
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
  )
}
