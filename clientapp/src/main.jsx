import React from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter, HashRouter, Route, Routes } from 'react-router-dom'
import App from './App.jsx'
import { CustomerSignPublicPage, ESignSuccessPublicPage } from './pages/CustomerSignPublicPage'
import './vinacore-ui/styles/vinacore-responsive.css'
import './styles.css'
import './dash.css'

function LeaveToApp() {
  React.useEffect(() => { window.location.replace('/') }, [])
  return null
}

// Link ký trong email là đường dẫn thường. Khách ký không có tài khoản nên không đi qua App (App bắt đăng nhập).
const isSignLink = /^\/esign\/(customersign|success)\/?$/i.test(window.location.pathname)

createRoot(document.getElementById('root')).render(
  isSignLink ? (
    <BrowserRouter>
      <Routes>
        <Route path="/ESign/CustomerSign" element={<CustomerSignPublicPage />} />
        <Route path="/ESign/Success" element={<ESignSuccessPublicPage />} />
        <Route path="*" element={<LeaveToApp />} />
      </Routes>
    </BrowserRouter>
  ) : (
    <HashRouter>
      <App />
    </HashRouter>
  )
)
