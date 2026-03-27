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
import { VaultRole } from './services/VaultService'

function App() {
  return (
    <Routes>
      <Route path="/" element={<VaultListPage />} />
      <Route path="/vaults/new" element={<CreateVaultPage />} />
      <Route path="/vaults/:vaultId/members" element={<VaultMembersPage />} />
      <Route
        path="/vaults/:vaultId/secrets"
        element={<SecretListPage userRole={VaultRole.Owner} />}
      />
      <Route
        path="/vaults/:vaultId/secrets/new"
        element={<CreateSecretPage vek="" />}
      />
      <Route
        path="/vaults/:vaultId/secrets/:secretId"
        element={<SecretDetailPage vek="" userRole={VaultRole.Owner} />}
      />
      <Route
        path="/vaults/:vaultId/service-accounts"
        element={<ServiceAccountListPage vaultId="" userRole={VaultRole.Owner} />}
      />
      <Route
        path="/vaults/:vaultId/service-accounts/new"
        element={<CreateServiceAccountPage />}
      />
      <Route
        path="/admin/users"
        element={<AdminGuard><AdminUsersPage /></AdminGuard>}
      />
      <Route
        path="/admin/vaults"
        element={<AdminGuard><AdminVaultsPage /></AdminGuard>}
      />
      <Route
        path="/admin/audit"
        element={<AdminGuard><AdminAuditPage /></AdminGuard>}
      />
      <Route path="/login" element={<div>Heimdall — Login (coming soon)</div>} />
      <Route path="*" element={<div>404 — Not Found</div>} />
    </Routes>
  )
}

export default App
