import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom'
import TopNav from './components/TopNav'
import Dashboard from './pages/Dashboard'
import NewRun from './pages/NewRun'
import EditRun from './pages/EditRun'
import RunConfirmation from './pages/RunConfirmation'
import RunInProgress from './pages/RunInProgress'
import Repositories from './pages/Repositories'
import RepositoryConfigure from './pages/RepositoryConfigure'
import Skills from './pages/Skills'
import SkillDetail from './pages/SkillDetail'
import Providers from './pages/Providers'

export default function App() {
  return (
    <BrowserRouter>
      <div style={{ display: 'flex', flexDirection: 'column', minHeight: '100vh' }}>
        <TopNav />
        <main style={{ flex: 1 }}>
          <Routes>
            <Route path="/" element={<Navigate to="/runs" replace />} />
            <Route path="/skills" element={<Skills />} />
            <Route path="/skills/:id" element={<SkillDetail />} />
            <Route path="/providers" element={<Providers />} />
            <Route path="/runs" element={<Dashboard />} />
            <Route path="/runs/new" element={<NewRun />} />
            <Route path="/runs/:id/edit" element={<EditRun />} />
            <Route path="/runs/:id/confirm" element={<RunConfirmation />} />
            <Route path="/runs/:id/progress" element={<RunInProgress />} />
            <Route path="/repositories" element={<Repositories />} />
            <Route path="/repositories/configure" element={<RepositoryConfigure />} />
            <Route path="/repositories/configure/:id" element={<RepositoryConfigure />} />
          </Routes>
        </main>
      </div>
    </BrowserRouter>
  )
}
