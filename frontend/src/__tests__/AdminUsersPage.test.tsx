import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import { AdminUsersPage } from '../pages/admin/AdminUsersPage';
import { AuthContext } from '../context/AuthContext';
import { AdminService } from '../services/AdminService';

vi.mock('../services/AdminService', () => ({
  AdminService: {
    listUsers: vi.fn(),
    updateUserStatus: vi.fn(),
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

const mockUsers = {
  items: [
    { id: 'u1', email: 'alice@example.com', displayName: 'Alice', isActive: true, isOrgAdmin: false, createdAt: '2024-01-01T00:00:00Z' },
    { id: 'u2', email: 'bob@example.com', displayName: 'Bob', isActive: false, isOrgAdmin: false, createdAt: '2024-01-02T00:00:00Z' },
  ],
  totalCount: 2,
  skip: 0,
  take: 50,
};

describe('AdminUsersPage', () => {
  it('renders list of users with status badges', async () => {
    vi.mocked(AdminService.listUsers).mockResolvedValue(mockUsers);

    render(<AdminUsersPage />, { wrapper: adminWrapper });

    await waitFor(() => expect(screen.getByText('alice@example.com')).toBeInTheDocument());
    expect(screen.getByText('bob@example.com')).toBeInTheDocument();
    expect(screen.getByText('Active')).toBeInTheDocument();
    expect(screen.getByText('Inactive')).toBeInTheDocument();
  });

  it('shows deactivate/reactivate toggle for each user', async () => {
    vi.mocked(AdminService.listUsers).mockResolvedValue(mockUsers);
    vi.mocked(AdminService.updateUserStatus).mockResolvedValue({
      id: 'u1', email: 'alice@example.com', displayName: 'Alice',
      isActive: false, isOrgAdmin: false, createdAt: '2024-01-01T00:00:00Z',
    });

    render(<AdminUsersPage />, { wrapper: adminWrapper });

    await waitFor(() => expect(screen.getByText('alice@example.com')).toBeInTheDocument());
    const deactivateBtn = screen.getAllByRole('button', { name: /deactivate/i })[0];
    await userEvent.click(deactivateBtn);

    expect(AdminService.updateUserStatus).toHaveBeenCalledWith('mock-token', 'u1', false);
  });

  it('shows Access Denied for non-admin users', () => {
    render(<AdminUsersPage />, { wrapper: nonAdminWrapper });
    expect(screen.getByText(/access denied/i)).toBeInTheDocument();
  });

  it('shows pagination controls', async () => {
    const pagedResult = { ...mockUsers, totalCount: 60 };
    vi.mocked(AdminService.listUsers).mockResolvedValue(pagedResult);

    render(<AdminUsersPage />, { wrapper: adminWrapper });

    await waitFor(() => expect(screen.getByText('alice@example.com')).toBeInTheDocument());
    expect(screen.getByRole('button', { name: /next/i })).toBeInTheDocument();
  });
});
