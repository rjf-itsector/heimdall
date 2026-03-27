import { useState, useEffect } from 'react';
import { useAuth } from '../../context/AuthContext';
import { AdminService, type AuditLogEntryDto } from '../../services/AdminService';

const PAGE_SIZE = 50;

export function AdminAuditPage() {
  const { isOrgAdmin, token } = useAuth();
  const [entries, setEntries] = useState<AuditLogEntryDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [skip, setSkip] = useState(0);
  const [eventType, setEventType] = useState('');
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    if (!isOrgAdmin || !token) return;
    setLoading(true);
    AdminService.getAuditLog(token, { eventType: eventType || undefined, skip, take: PAGE_SIZE })
      .then((result) => {
        setEntries(result.items);
        setTotalCount(result.totalCount);
      })
      .finally(() => setLoading(false));
  }, [isOrgAdmin, token, skip, eventType]);

  if (!isOrgAdmin) {
    return <p>Access Denied</p>;
  }

  return (
    <div>
      <h1>Organisation Audit Log</h1>
      <div>
        <label htmlFor="event-type-filter">Event Type</label>
        <input
          id="event-type-filter"
          value={eventType}
          onChange={(e) => { setEventType(e.target.value); setSkip(0); }}
          placeholder="e.g. vault.created"
        />
      </div>
      {loading && <p>Loading...</p>}
      <table>
        <thead>
          <tr>
            <th>#</th>
            <th>Action</th>
            <th>Resource</th>
            <th>Date</th>
          </tr>
        </thead>
        <tbody>
          {entries.map((e) => (
            <tr key={e.id}>
              <td>{e.sequenceNumber}</td>
              <td>{e.action}</td>
              <td>{e.resourceType}</td>
              <td>{new Date(e.createdAt).toLocaleString()}</td>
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
