import { useEffect, useState } from 'react';
import { ApiError } from '../../services/api';
import { approveEditLockRequest, getEditLockRequests, rejectEditLockRequest, type EditLockRequestResponse } from '../course-management/courseManagementApi';

export function AdminEditLockRequestsPage() {
  const [requests, setRequests] = useState<EditLockRequestResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refresh, setRefresh] = useState(0);

  useEffect(() => {
    let active = true;
    setLoading(true);
    getEditLockRequests('Pending')
      .then((data) => { if (active) setRequests(data); })
      .catch((err: unknown) => { if (active) setError(err instanceof ApiError ? err.message : 'Failed to load requests.'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [refresh]);

  async function handleApprove(id: string) {
    try {
      await approveEditLockRequest(id, 'Approved');
      setRefresh((value) => value + 1);
    } catch (err: unknown) {
      setError(err instanceof ApiError ? err.message : 'Approval failed.');
    }
  }

  async function handleReject(id: string) {
    try {
      await rejectEditLockRequest(id, 'Rejected');
      setRefresh((value) => value + 1);
    } catch (err: unknown) {
      setError(err instanceof ApiError ? err.message : 'Rejection failed.');
    }
  }

  return (
    <section className="admin-page">
      <h1>Edit lock requests</h1>
      {error && <p role="alert">{error}</p>}
      {loading ? <p>Loading…</p> : requests.length === 0 ? <p>No pending requests.</p> : (
        <ul>
          {requests.map((request) => (
            <li key={request.id}>
              <strong>{request.courseTitle}</strong> - requested by {request.requestedByName}
              {request.reason && <p>{request.reason}</p>}
              <button type="button" onClick={() => void handleApprove(request.id)}>Approve</button>
              <button type="button" onClick={() => void handleReject(request.id)}>Reject</button>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}