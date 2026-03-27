import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { vi } from 'vitest';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { CreateServiceAccountPage } from '../pages/CreateServiceAccountPage';
import { AuthContext } from '../context/AuthContext';
import { ServiceAccountService } from '../services/ServiceAccountService';

vi.mock('../services/ServiceAccountService', () => ({
  ServiceAccountService: {
    createServiceAccount: vi.fn(),
  },
  ServiceAccountType: { ReadOnly: 1, ReadWrite: 2 },
}));

const wrapper = ({ children }: { children: React.ReactNode }) => (
  <AuthContext.Provider
    value={{ isAuthenticated: true, token: 'mock-token', isOrgAdmin: false, login: vi.fn(), logout: vi.fn() }}
  >
    <MemoryRouter initialEntries={['/vaults/vault-1/service-accounts/new']}>
      <Routes>
        <Route
          path="/vaults/:vaultId/service-accounts/new"
          element={<CreateServiceAccountPage />}
        />
        <Route path="/vaults/:vaultId/service-accounts" element={<div>SA List</div>} />
      </Routes>
    </MemoryRouter>
  </AuthContext.Provider>
);

describe('CreateServiceAccountPage', () => {
  it('renders form with name, description, and type fields', () => {
    render(<CreateServiceAccountPage />, { wrapper });

    expect(screen.getByLabelText(/name/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/description/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/type/i)).toBeInTheDocument();
  });

  it('on success shows API key in reveal modal', async () => {
    vi.mocked(ServiceAccountService.createServiceAccount).mockResolvedValue({
      id: 'sa-new',
      vaultId: 'vault-1',
      name: 'New Bot',
      description: null,
      type: 1,
      isActive: true,
      createdAt: '2024-01-01',
      apiKey: 'hsa_supersecretkey',
    });

    render(<CreateServiceAccountPage />, { wrapper });

    fireEvent.change(screen.getByLabelText(/name/i), { target: { value: 'New Bot' } });
    fireEvent.click(screen.getByRole('button', { name: /create/i }));

    await waitFor(() => expect(screen.getByText('hsa_supersecretkey')).toBeInTheDocument());
  });

  it('shows validation error when name is empty', async () => {
    render(<CreateServiceAccountPage />, { wrapper });

    fireEvent.click(screen.getByRole('button', { name: /create/i }));

    await waitFor(() => expect(screen.getByText(/name is required/i)).toBeInTheDocument());
  });
});
