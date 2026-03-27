import { Routes, Route } from 'react-router-dom'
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
import { AdminGuard } from './components/AdminGuard'
import { ProtectedRoute } from './components/ProtectedRoute'
import { LoginPage } from './pages/LoginPage'
import { VaultRole } from './services/VaultService'

function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/" element={<ProtectedRoute><VaultListPage /></ProtectedRoute>} />
      <Route path="/vaults/new" element={<ProtectedRoute><CreateVaultPage /></ProtectedRoute>} />
      <Route path="/vaults/:vaultId/members" element={<ProtectedRoute><VaultMembersPage /></ProtectedRoute>} />
      <Route
        path="/vaults/:vaultId/secrets"
        element={<ProtectedRoute><SecretListPage userRole={VaultRole.Owner} /></ProtectedRoute>}
      />
      <Route
        path="/vaults/:vaultId/secrets/new"
        element={<ProtectedRoute><CreateSecretPage vek="" /></ProtectedRoute>}
      />
      <Route
        path="/vaults/:vaultId/secrets/:secretId"
        element={<ProtectedRoute><SecretDetailPage vek="" userRole={VaultRole.Owner} /></ProtectedRoute>}
      />
      <Route
        path="/vaults/:vaultId/service-accounts"
        element={<ProtectedRoute><ServiceAccountListPage vaultId="" userRole={VaultRole.Owner} /></ProtectedRoute>}
      />
      <Route
        path="/vaults/:vaultId/service-accounts/new"
        element={<ProtectedRoute><CreateServiceAccountPage /></ProtectedRoute>}
      />
      <Route
        path="/admin/users"
        element={<ProtectedRoute><AdminGuard><AdminUsersPage /></AdminGuard></ProtectedRoute>}
      />
      <Route
        path="/admin/vaults"
        element={<ProtectedRoute><AdminGuard><AdminVaultsPage /></AdminGuard></ProtectedRoute>}
      />
      <Route
        path="/admin/audit"
        element={<ProtectedRoute><AdminGuard><AdminAuditPage /></AdminGuard></ProtectedRoute>}
      />
      <Route path="*" element={<div>404 — Not Found</div>} />
    </Routes>
  )
}

export default App
