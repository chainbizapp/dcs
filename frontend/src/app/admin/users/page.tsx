'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { Header } from '@/components/shared/Header';
import { acquireToken } from '@/lib/msal-config';
import { adminApi, departmentsApi } from '@/lib/api-client';

const API_BASE = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000';

interface RoleDto { roleId: string; roleName: string; }
interface UserDto {
  id: string;
  displayName: string;
  alias: string | null;
  email: string;
  position: string | null;
  phoneNumber: string | null;
  notificationEmail: string | null;
  departmentId: string | null;
  isActive: boolean;
  roles: RoleDto[];
}
interface RoleItem { id: string; name: string; }
interface DepartmentDto { id: string; name: string; code: string; }

export default function AdminUsersPage() {
  const [users, setUsers]             = useState<UserDto[]>([]);
  const [roles, setRoles]             = useState<RoleItem[]>([]);
  const [departments, setDepartments] = useState<DepartmentDto[]>([]);
  const [token, setToken]             = useState('');
  const [loading, setLoading]         = useState(true);
  const [error, setError]             = useState<string | null>(null);

  // Edit Modal State
  const [editingUser, setEditingUser] = useState<UserDto | null>(null);
  const [editForm, setEditForm]       = useState({
    position: '',
    phoneNumber: '',
    notificationEmail: '',
    departmentId: '',
    alias: '',
  });
  const [saving, setSaving]           = useState(false);

  const fetchData = async () => {
    try {
      const t = await acquireToken();
      setToken(t);
      const [usersRes, rolesRes, depts] = await Promise.all([
        fetch(`${API_BASE}/api/v1/admin/users`, { headers: { Authorization: `Bearer ${t}` } }),
        fetch(`${API_BASE}/api/v1/admin/roles`,  { headers: { Authorization: `Bearer ${t}` } }),
        departmentsApi.list(t),
      ]);
      const usersData = await usersRes.json();
      const rolesData = await rolesRes.json();
      setUsers(usersData.items ?? usersData);
      setRoles(rolesData);
      setDepartments(depts);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { fetchData(); }, []); // eslint-disable-line react-hooks/exhaustive-deps

  const handleEdit = (user: UserDto) => {
    setEditingUser(user);
    setEditForm({
      position: user.position || '',
      phoneNumber: user.phoneNumber || '',
      notificationEmail: user.notificationEmail || '',
      departmentId: user.departmentId || '',
      alias: user.alias || '',
    });
  };

  const saveDetails = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!editingUser) return;
    setSaving(true);
    try {
      await adminApi.updateUser(editingUser.id, {
        position: editForm.position,
        phoneNumber: editForm.phoneNumber || undefined,
        notificationEmail: editForm.notificationEmail || undefined,
        departmentId: editForm.departmentId || undefined,
        alias: editForm.alias || undefined,
      }, token);
      setEditingUser(null);
      await fetchData();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Update failed');
    } finally {
      setSaving(false);
    }
  };

  const assignRole = async (userId: string, roleId: string) => {
    try {
      setError(null);
      const t = await acquireToken();
      const res = await fetch(`${API_BASE}/api/v1/admin/users/${userId}/roles`, {
        method:  'POST',
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${t}` },
        body:    JSON.stringify({ roleId }),
      });
      if (!res.ok) throw new Error(`Assign failed (${res.status})`);
      await fetchData();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Assign failed');
    }
  };

  const removeRole = async (userId: string, roleId: string) => {
    if (!confirm('Remove this role?')) return;
    try {
      setError(null);
      const t = await acquireToken();
      const res = await fetch(`${API_BASE}/api/v1/admin/users/${userId}/roles/${roleId}`, {
        method:  'DELETE',
        headers: { Authorization: `Bearer ${t}` },
      });
      if (!res.ok) throw new Error(`Remove failed (${res.status})`);
      await fetchData();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Remove failed');
    }
  };

  return (
    <main className="min-h-screen bg-gray-50 flex flex-col">
      <Header token={token} />
      
      <div className="bg-white border-b border-gray-100 px-6 py-3 shadow-sm z-0">
        <div className="max-w-7xl mx-auto flex items-center justify-between">
          <div className="flex items-center gap-3">
            <Link href="/admin" className="text-gray-400 hover:text-gray-600 transition-colors">
              <span className="text-lg">←</span>
            </Link>
            <div>
              <h1 className="text-sm font-bold text-gray-900 leading-tight">User Management</h1>
              <p className="text-[10px] text-gray-400 uppercase tracking-tight font-semibold">
                Administration
              </p>
            </div>
          </div>
        </div>
      </div>

      <div className="max-w-7xl mx-auto px-6 py-8">
        {error && (
          <div className="mb-4 rounded-md bg-red-50 border border-red-200 px-4 py-3 text-sm text-red-700">{error}</div>
        )}

        {loading ? (
          <p className="text-sm text-gray-400">Loading…</p>
        ) : (
          <div className="bg-white rounded-lg border border-gray-200 overflow-hidden shadow-sm">
            <table className="w-full text-sm">
              <thead className="bg-gray-50 border-b border-gray-200">
                <tr>
                  <th className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase">User</th>
                  <th className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase">Position & Dept</th>
                  <th className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase">Roles</th>
                  <th className="px-4 py-3 text-right text-xs font-semibold text-gray-500 uppercase">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100">
                {users.map((u) => (
                  <tr key={u.id} className={!u.isActive ? 'bg-gray-50 opacity-60' : 'hover:bg-gray-50/50 transition-colors'}>
                    <td className="px-4 py-4">
                      <div className="font-semibold text-gray-900">{u.alias || u.displayName}</div>
                      <div className="text-xs text-gray-500">
                        {u.alias ? `${u.displayName} (${u.email})` : u.email}
                      </div>
                    </td>
                    <td className="px-4 py-4">
                      <div className="text-gray-700">{u.position || <span className="text-gray-300 italic">Not set</span>}</div>
                      <div className="text-[11px] text-gray-400 font-medium">
                        {departments.find(d => d.id === u.departmentId)?.name || 'No Department'}
                      </div>
                    </td>
                    <td className="px-4 py-4">
                      <div className="flex flex-wrap gap-1 mb-2">
                        {u.roles.map((r) => (
                          <span key={r.roleId}
                            className="inline-flex items-center gap-1 rounded-full bg-blue-50 px-2 py-0.5 text-[11px] font-medium text-blue-700 border border-blue-100">
                            {r.roleName}
                            <button onClick={() => removeRole(u.id, r.roleId)}
                              className="text-blue-400 hover:text-red-500 transition-colors">×</button>
                          </span>
                        ))}
                      </div>
                      <select
                        defaultValue=""
                        onChange={(e) => { if (e.target.value) assignRole(u.id, e.target.value); }}
                        className="border border-gray-200 rounded px-2 py-1 text-[11px] bg-white text-gray-600 focus:outline-none focus:ring-1 focus:ring-blue-500"
                      >
                        <option value="">+ Add role</option>
                        {roles
                          .filter((r) => !u.roles.some((ur) => ur.roleId === r.id))
                          .map((r) => (
                            <option key={r.id} value={r.id}>{r.name}</option>
                          ))}
                      </select>
                    </td>
                    <td className="px-4 py-4 text-right">
                      <button
                        onClick={() => handleEdit(u)}
                        className="text-blue-600 hover:text-blue-800 text-xs font-semibold hover:underline"
                      >
                        Edit Profile
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Edit User Modal */}
      {editingUser && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 backdrop-blur-sm p-4">
          <div className="bg-white rounded-xl shadow-2xl border border-gray-200 w-full max-w-md overflow-hidden animate-in fade-in zoom-in duration-200">
            <div className="px-6 py-4 border-b border-gray-100 bg-gray-50 flex items-center justify-between">
              <div>
                <h3 className="font-bold text-gray-900">Edit User Details</h3>
                <p className="text-[10px] text-gray-400 uppercase tracking-widest font-bold">{editingUser.displayName}</p>
              </div>
              <button onClick={() => setEditingUser(null)} className="text-gray-400 hover:text-gray-600 transition-colors">×</button>
            </div>
            
            <form onSubmit={saveDetails} className="p-6 space-y-4">
              <div>
                <label className="block text-[11px] font-bold text-gray-500 uppercase tracking-tight mb-1">Alias / Preferred Display Name</label>
                <input
                  value={editForm.alias}
                  onChange={e => setEditForm({ ...editForm, alias: e.target.value })}
                  placeholder="e.g. Nickname or Formal Name"
                  className="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none transition-all"
                />
                <p className="text-[10px] text-gray-400 mt-1">If set, this will be used throughout the app instead of the Microsoft name.</p>
              </div>

              <div>
                <label className="block text-[11px] font-bold text-gray-500 uppercase tracking-tight mb-1">Position / Job Title</label>
                <input
                  required
                  value={editForm.position}
                  onChange={e => setEditForm({ ...editForm, position: e.target.value })}
                  placeholder="e.g. Sales Manager"
                  className="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 focus:border-transparent transition-all outline-none"
                />
              </div>

              <div className="grid grid-cols-2 gap-4">
                <div>
                  <label className="block text-[11px] font-bold text-gray-500 uppercase tracking-tight mb-1">Department</label>
                  <select
                    value={editForm.departmentId}
                    onChange={e => setEditForm({ ...editForm, departmentId: e.target.value })}
                    className="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none"
                  >
                    <option value="">Select Department</option>
                    {departments.map(d => (
                      <option key={d.id} value={d.id}>{d.name}</option>
                    ))}
                  </select>
                </div>
                <div>
                  <label className="block text-[11px] font-bold text-gray-500 uppercase tracking-tight mb-1">Phone Number</label>
                  <input
                    value={editForm.phoneNumber}
                    onChange={e => setEditForm({ ...editForm, phoneNumber: e.target.value })}
                    className="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none"
                  />
                </div>
              </div>

              <div>
                <label className="block text-[11px] font-bold text-gray-500 uppercase tracking-tight mb-1">Notification Email (Alternative)</label>
                <input
                  type="email"
                  value={editForm.notificationEmail}
                  onChange={e => setEditForm({ ...editForm, notificationEmail: e.target.value })}
                  placeholder="Leave blank to use primary email"
                  className="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm focus:ring-2 focus:ring-blue-500 outline-none"
                />
                <p className="text-[10px] text-gray-400 mt-1">If set, system notifications will be sent here.</p>
              </div>

              <div className="pt-4 flex gap-3">
                <button
                  type="button"
                  onClick={() => setEditingUser(null)}
                  className="flex-1 px-4 py-2 text-sm font-semibold text-gray-600 bg-gray-100 hover:bg-gray-200 rounded-lg transition-colors"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={saving}
                  className="flex-1 px-4 py-2 text-sm font-semibold text-white bg-blue-600 hover:bg-blue-700 rounded-lg shadow-md shadow-blue-200 disabled:opacity-50 transition-all active:scale-95"
                >
                  {saving ? 'Saving...' : 'Save Changes'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </main>
  );
}
