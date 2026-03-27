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
    return (
      <div className="flex items-center justify-center py-20">
        <p className="text-red-600 font-medium">Access Denied</p>
      </div>
    );
  }

  const currentPage = Math.floor(skip / PAGE_SIZE) + 1;
  const totalPages = Math.ceil(totalCount / PAGE_SIZE);

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <div>
          <h1 className="text-2xl font-bold text-gray-900">Audit Log</h1>
          <p className="mt-1 text-sm text-gray-500">{totalCount} entr{totalCount !== 1 ? 'ies' : 'y'} total</p>
        </div>
      </div>

      {/* Filter */}
      <div className="mb-4">
        <label htmlFor="event-type-filter" className="block text-sm font-medium text-gray-700 mb-1">Filter by Event Type</label>
        <input
          id="event-type-filter"
          value={eventType}
          onChange={(e) => { setEventType(e.target.value); setSkip(0); }}
          placeholder="e.g. vault.created"
          className="block w-full max-w-xs rounded-lg border border-gray-300 px-3 py-2 text-sm shadow-sm focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 outline-none"
        />
      </div>

      {loading && (
        <div className="flex items-center justify-center py-10">
          <div className="animate-spin rounded-full h-8 w-8 border-t-2 border-b-2 border-indigo-500" />
        </div>
      )}

      {!loading && (
        <div className="overflow-hidden rounded-lg border border-gray-200 bg-white shadow-sm">
          <table className="min-w-full divide-y divide-gray-200">
            <thead className="bg-gray-50">
              <tr>
                <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-gray-500">#</th>
                <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-gray-500">Action</th>
                <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-gray-500">Resource</th>
                <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-gray-500">Date</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-200">
              {entries.length === 0 ? (
                <tr>
                  <td colSpan={4} className="px-6 py-8 text-center text-sm text-gray-500">No audit entries found.</td>
                </tr>
              ) : (
                entries.map((e) => (
                  <tr key={e.id} className="hover:bg-gray-50 transition-colors">
                    <td className="px-6 py-3 text-sm text-gray-500 font-mono">{e.sequenceNumber}</td>
                    <td className="px-6 py-3 text-sm font-medium text-gray-900">{e.action}</td>
                    <td className="px-6 py-3">
                      <span className="inline-flex items-center rounded-full bg-gray-100 px-2.5 py-0.5 text-xs font-medium text-gray-600">
                        {e.resourceType}
                      </span>
                    </td>
                    <td className="px-6 py-3 text-sm text-gray-500">{new Date(e.createdAt).toLocaleString()}</td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      )}

      {totalPages > 1 && (
        <div className="flex items-center justify-between mt-4 text-sm">
          <p className="text-gray-500">Page {currentPage} of {totalPages}</p>
          <div className="flex gap-2">
            <button
              disabled={skip === 0}
              onClick={() => setSkip((s) => Math.max(0, s - PAGE_SIZE))}
              className="rounded-lg border border-gray-300 px-3 py-1.5 text-sm font-medium text-gray-700 hover:bg-gray-50 disabled:opacity-40 disabled:cursor-not-allowed transition-colors"
            >
              Previous
            </button>
            <button
              disabled={skip + PAGE_SIZE >= totalCount}
              onClick={() => setSkip((s) => s + PAGE_SIZE)}
              className="rounded-lg border border-gray-300 px-3 py-1.5 text-sm font-medium text-gray-700 hover:bg-gray-50 disabled:opacity-40 disabled:cursor-not-allowed transition-colors"
            >
              Next
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
