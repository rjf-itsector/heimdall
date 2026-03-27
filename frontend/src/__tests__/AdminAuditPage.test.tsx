import { render, screen, waitFor } from '@testing-library/react';
import { vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import { AdminAuditPage } from '../pages/admin/AdminAuditPage';
import { AuthContext } from '../context/AuthContext';
import { AdminService } from '../services/AdminService';

vi.mock('../services/AdminService', () => ({
  AdminService: {
    getAuditLog: vi.fn(),
  },
}));

const adminWrapper = ({ children }: { children: React.ReactNode }) => (
  <AuthContext.Provider
    value={{ isAuthenticated: true, token: 'mock-token', isOrgAdmin: true, login: vi.fn(), logout: vi.fn() }}
  >
    <MemoryRouter>{children}</MemoryRouter>
  </AuthContext.Provider>
);

const nonAdminWrapper = ({ children }: { children: React.ReactNode }) => (
  <AuthContext.Provider
    value={{ isAuthenticated: true, token: 'mock-token', isOrgAdmin: false, login: vi.fn(), logout: vi.fn() }}
  >
    <MemoryRouter>{children}</MemoryRouter>
  </AuthContext.Provider>
);

const mockAuditLog = {
  items: [
    { id: 1, sequenceNumber: 1, action: 'vault.created', actorId: 'u1', actorType: 0, resourceId: 'v1', resourceType: 'Vault', detailJson: null, entryHmac: 'abc', createdAt: '2024-01-01T00:00:00Z' },
    { id: 2, sequenceNumber: 2, action: 'secret.created', actorId: 'u1', actorType: 0, resourceId: 's1', resourceType: 'Secret', detailJson: null, entryHmac: 'def', createdAt: '2024-01-02T00:00:00Z' },
  ],
  totalCount: 2,
  skip: 0,
  take: 50,
};

describe('AdminAuditPage', () => {
  it('renders audit log table', async () => {
    vi.mocked(AdminService.getAuditLog).mockResolvedValue(mockAuditLog);

    render(<AdminAuditPage />, { wrapper: adminWrapper });

    await waitFor(() => expect(screen.getByText('vault.created')).toBeInTheDocument());
    expect(screen.getByText('secret.created')).toBeInTheDocument();
  });

  it('supports event type filter', async () => {
    vi.mocked(AdminService.getAuditLog).mockResolvedValue(mockAuditLog);

    render(<AdminAuditPage />, { wrapper: adminWrapper });

    await waitFor(() => expect(screen.getByLabelText(/event type/i)).toBeInTheDocument());
  });

  it('shows pagination', async () => {
    const pagedResult = { ...mockAuditLog, totalCount: 120 };
    vi.mocked(AdminService.getAuditLog).mockResolvedValue(pagedResult);

    render(<AdminAuditPage />, { wrapper: adminWrapper });

    await waitFor(() => expect(screen.getByText('vault.created')).toBeInTheDocument());
    expect(screen.getByRole('button', { name: /next/i })).toBeInTheDocument();
  });

  it('shows Access Denied for non-admin', () => {
    render(<AdminAuditPage />, { wrapper: nonAdminWrapper });
    expect(screen.getByText(/access denied/i)).toBeInTheDocument();
  });
});
