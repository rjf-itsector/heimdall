import { renderHook } from '@testing-library/react';
import { AuthContext, useAuth } from '../context/AuthContext';

describe('AuthContext', () => {
  it('provides default unauthenticated state', () => {
    const { result } = renderHook(() => useAuth());
    expect(result.current.isAuthenticated).toBe(false);
    expect(result.current.token).toBeNull();
    expect(result.current.isLoading).toBe(true);
  });
});
