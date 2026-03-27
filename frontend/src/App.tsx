import { Routes, Route } from 'react-router-dom'
import { Layout } from './components/Layout'
import { ProtectedRoute } from './components/ProtectedRoute'
import { AdminGuard } from './components/AdminGuard'
import { LoginPage } from './pages/LoginPage'
import { VaultListPage } from './pages/VaultListPage'
import { CreateVaultPage } from './pages/CreateVaultPage'
import { VaultMembersPage } from './pages/VaultMembersPage'
import { SecretListPage } from './pages/SecretListPage'
import { SecretDetailPage } from './pages/SecretDetailPage'
import { CreateSecretPage } from './pages/CreateSecretPage'
import { ServiceAccountListPage } from './pages/ServiceAccountListPage'
import { CreateServiceAccountPage } from './pages/CreateServiceAccountPage'
import { AdminUsersPage } from './pages/admin/AdminUsersPage'
import { AdminVaultsPage } from './pages/admin/AdminVaultsPage'
import { AdminAuditPage } from './pages/admin/AdminAuditPage'

function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/" element={<ProtectedRoute><Layout><VaultListPage /></Layout></ProtectedRoute>} />
      <Route path="/vaults/new" element={<ProtectedRoute><Layout><CreateVaultPage /></Layout></ProtectedRoute>} />
      <Route path="/vaults/:vaultId/members" element={<ProtectedRoute><Layout><VaultMembersPage /></Layout></ProtectedRoute>} />
      <Route path="/vaults/:vaultId/secrets" element={<ProtectedRoute><Layout><SecretListPage /></Layout></ProtectedRoute>} />
      <Route path="/vaults/:vaultId/secrets/new" element={<ProtectedRoute><Layout><CreateSecretPage /></Layout></ProtectedRoute>} />
      <Route path="/vaults/:vaultId/secrets/:secretId" element={<ProtectedRoute><Layout><SecretDetailPage /></Layout></ProtectedRoute>} />
      <Route path="/vaults/:vaultId/service-accounts" element={<ProtectedRoute><Layout><ServiceAccountListPage /></Layout></ProtectedRoute>} />
      <Route path="/vaults/:vaultId/service-accounts/new" element={<ProtectedRoute><Layout><CreateServiceAccountPage /></Layout></ProtectedRoute>} />
      <Route path="/admin/users" element={<ProtectedRoute><AdminGuard><Layout><AdminUsersPage /></Layout></AdminGuard></ProtectedRoute>} />
      <Route path="/admin/vaults" element={<ProtectedRoute><AdminGuard><Layout><AdminVaultsPage /></Layout></AdminGuard></ProtectedRoute>} />
      <Route path="/admin/audit" element={<ProtectedRoute><AdminGuard><Layout><AdminAuditPage /></Layout></AdminGuard></ProtectedRoute>} />
      <Route path="*" element={<div className="flex items-center justify-center min-h-screen text-gray-500">404 — Not Found</div>} />
    </Routes>
  )
}

export default App
