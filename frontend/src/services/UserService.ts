import { fetchWithAuth } from './fetchWithAuth';

const BASE_URL = '/api';

export interface UserSearchResult {
  id: string;
  email: string;
  displayName: string;
}

export const UserService = {
  async searchUsers(query: string): Promise<UserSearchResult[]> {
    const res = await fetchWithAuth(`${BASE_URL}/users/search?q=${encodeURIComponent(query)}`);
    if (!res.ok) throw new Error('Failed to search users');
    return res.json() as Promise<UserSearchResult[]>;
  },
};
