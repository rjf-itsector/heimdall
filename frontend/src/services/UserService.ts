const BASE_URL = '/api';

export interface UserSearchResult {
  id: string;
  email: string;
  displayName: string;
}

export const UserService = {
  async searchUsers(token: string, query: string): Promise<UserSearchResult[]> {
    const res = await fetch(`${BASE_URL}/users/search?q=${encodeURIComponent(query)}`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error('Failed to search users');
    return res.json() as Promise<UserSearchResult[]>;
  },
};
