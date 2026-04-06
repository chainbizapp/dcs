'use client';

import Link from 'next/link';

const adminSections = [
  {
    href:  '/admin/categories',
    title: 'Document Categories',
    desc:  'Create and manage document categories and workflow template assignments',
  },
  {
    href:  '/admin/users',
    title: 'User Role Management',
    desc:  'Assign and remove roles from provisioned users',
  },
  {
    href:  '/admin/settings',
    title: 'System Settings',
    desc:  'Configure storage provider, audit retention, and notification settings',
  },
];

export default function AdminHomePage() {
  return (
    <main className="min-h-screen bg-gray-50">
      <header className="bg-white border-b border-gray-200 px-6 py-4">
        <div className="max-w-4xl mx-auto flex items-center justify-between">
          <div>
            <h1 className="text-xl font-bold text-gray-900">Administration</h1>
            <p className="text-xs text-gray-500">System configuration — SystemAdministrator only</p>
          </div>
          <Link href="/" className="text-sm text-blue-600 hover:underline">← Dashboard</Link>
        </div>
      </header>

      <div className="max-w-4xl mx-auto px-6 py-10">
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          {adminSections.map((s) => (
            <Link
              key={s.href}
              href={s.href}
              className="bg-white rounded-lg border border-gray-200 p-5 hover:border-blue-400 hover:shadow-sm transition-all"
            >
              <p className="font-semibold text-gray-800">{s.title}</p>
              <p className="text-sm text-gray-500 mt-1">{s.desc}</p>
            </Link>
          ))}
        </div>
      </div>
    </main>
  );
}
