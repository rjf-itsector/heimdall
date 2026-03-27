import { useState, useEffect } from 'react';
import { useAuth } from '../../context/AuthContext';
import { AdminService, type UserDto } from '../../services/AdminService';

const PAGE_SIZE = 50;

export function AdminUsersPage() {
  const { isOrgAdmin, token } = useAuth();
  const [users, setUsers] = useState<UserDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [skip, setSkip] = useState(0);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    if (!isOrgAdmin || !token) return;
    setLoading(true);
    AdminService.listUsers(token, { skip, take: PAGE_SIZE })
      .then((result) => {
        setUsers(result.items);
        setTotalCount(result.totalCount);
      })
      .finally(() => setLoading(false));
  }, [isOrgAdmin, token, skip]);

  const handleToggle = async (user: UserDto) => {
    if (!token) return;
    const updated = await AdminService.updateUserStatus(token, user.id, !user.isActive);
    setUsers((prev) => prev.map((u) => (u.id === updated.id ? updated : u)));
  };

  if (!isOrgAdmin) {
    return <p>Access Denied</p>;
  }

  return (
    <div>
      <h1>User Management</h1>
      {loading && <p>Loading...</p>}
      <table>
        <thead>
          <tr>
            <th>Email</th>
            <th>Name</th>
            <th>Status</th>
            <th>Actions</th>
          </tr>
        </thead>
        <tbody>
          {users.map((u) => (
            <tr key={u.id}>
              <td>{u.email}</td>
              <td>{u.displayName}</td>
              <td>
                <span>{u.isActive ? 'Active' : 'Inactive'}</span>
              </td>
              <td>
                <button onClick={() => handleToggle(u)}>
                  {u.isActive ? 'Deactivate' : 'Reactivate'}
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      {totalCount > PAGE_SIZE && (
        <div>
          <button disabled={skip === 0} onClick={() => setSkip((s) => Math.max(0, s - PAGE_SIZE))}>
            Previous
          </button>
          <button disabled={skip + PAGE_SIZE >= totalCount} onClick={() => setSkip((s) => s + PAGE_SIZE)}>
            Next
          </button>
        </div>
      )}
    </div>
  );
}
