'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { useMsal } from '@azure/msal-react';
import { apiScope } from '@/lib/msal-config';

const API_BASE = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000';

interface RoleDto { roleId: string; roleName: string; }
interface UserDto {
  id: string;
  displayName: string;
  email: string;
  departmentId: string | null;
  isActive: boolean;
  roles: RoleDto[];
}
interface RoleItem { id: string; name: string; }

export default function AdminUsersPage() {
  const { instance, accounts } = useMsal();
  const [users, setUsers]       = useState<UserDto[]>([]);
  const [roles, setRoles]       = useState<RoleItem[]>([]);
  const [loading, setLoading]   = useState(true);
  const [error, setError]       = useState<string | null>(null);

  const getToken = async () => {
    const result = await instance.acquireTokenSilent({ scopes: [apiScope], account: accounts[0] });
    return result.accessToken;
  };

  const fetchData = async () => {
    try {
      const token = await getToken();
      const [usersRes, rolesRes] = await Promise.all([
        fetch(`${API_BASE}/api/v1/admin/users`, { headers: { Authorization: `Bearer ${token}` } }),
        fetch(`${API_BASE}/api/v1/admin/roles`,  { headers: { Authorization: `Bearer ${token}` } }),
      ]);
      const usersData = await usersRes.json();
      const rolesData = await rolesRes.json();
      setUsers(usersData.items ?? usersData);
      setRoles(rolesData);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { fetchData(); }, []); // eslint-disable-line react-hooks/exhaustive-deps

  const assignRole = async (userId: string, roleId: string) => {
    try {
      const token = await getToken();
      await fetch(`${API_BASE}/api/v1/admin/users/${userId}/roles`, {
        method:  'POST',
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
        body:    JSON.stringify({ roleId }),
      });
      await fetchData();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Assign failed');
    }
  };

  const removeRole = async (userId: string, roleId: string) => {
    if (!confirm('Remove this role?')) return;
    try {
      const token = await getToken();
      await fetch(`${API_BASE}/api/v1/admin/users/${userId}/roles/${roleId}`, {
        method:  'DELETE',
        headers: { Authorization: `Bearer ${token}` },
      });
      await fetchData();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Remove failed');
    }
  };

  return (
    <main className="min-h-screen bg-gray-50">
      <header className="bg-white border-b border-gray-200 px-6 py-4">
        <div className="max-w-5xl mx-auto flex items-center justify-between">
          <h1 className="text-xl font-bold text-gray-900">User Role Management</h1>
          <Link href="/admin" className="text-sm text-blue-600 hover:underline">← Admin</Link>
        </div>
      </header>

      <div className="max-w-5xl mx-auto px-6 py-8">
        {error && (
          <div className="mb-4 rounded-md bg-red-50 border border-red-200 px-4 py-3 text-sm text-red-700">{error}</div>
        )}

        {loading ? (
          <p className="text-sm text-gray-400">Loading…</p>
        ) : (
          <div className="bg-white rounded-lg border border-gray-200 overflow-hidden">
            <table className="w-full text-sm">
              <thead className="bg-gray-50">
                <tr>
                  {['User', 'Email', 'Roles', 'Assign Role'].map((h) => (
                    <th key={h} className="px-4 py-3 text-left text-xs font-medium text-gray-500 uppercase">{h}</th>
                  ))}
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100">
                {users.map((u) => (
                  <tr key={u.id} className={!u.isActive ? 'opacity-50' : undefined}>
                    <td className="px-4 py-3 font-medium">{u.displayName}</td>
                    <td className="px-4 py-3 text-gray-500">{u.email}</td>
                    <td className="px-4 py-3">
                      <div className="flex flex-wrap gap-1">
                        {u.roles.map((r) => (
                          <span key={r.roleId}
                            className="inline-flex items-center gap-1 rounded-full bg-blue-50 px-2 py-0.5 text-xs text-blue-700">
                            {r.roleName}
                            <button onClick={() => removeRole(u.id, r.roleId)}
                              className="text-blue-400 hover:text-red-500 font-bold leading-none">×</button>
                          </span>
                        ))}
                      </div>
                    </td>
                    <td className="px-4 py-3">
                      <select
                        defaultValue=""
                        onChange={(e) => { if (e.target.value) assignRole(u.id, e.target.value); }}
                        className="border border-gray-300 rounded px-2 py-1 text-xs"
                      >
                        <option value="">+ add role</option>
                        {roles
                          .filter((r) => !u.roles.some((ur) => ur.roleId === r.id))
                          .map((r) => (
                            <option key={r.id} value={r.id}>{r.name}</option>
                          ))}
                      </select>
                    </td>
                  </tr>
                ))}
                {users.length === 0 && (
                  <tr><td colSpan={4} className="px-4 py-6 text-center text-gray-400">No provisioned users.</td></tr>
                )}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </main>
  );
}
