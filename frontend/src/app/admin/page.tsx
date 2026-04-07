'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { Header } from '@/components/shared/Header';
import { acquireToken } from '@/lib/msal-config';

const adminSections = [
  {
    href:  '/admin/categories',
    title: 'Document Categories',
    desc:  'Create and manage document categories and workflow template assignments',
  },
  {
    href:  '/admin/workflows',
    title: 'Workflow Templates',
    desc:  'Define multi-step approval workflows and assign them to document categories',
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
  const [token, setToken] = useState('');

  useEffect(() => {
    acquireToken().then(setToken).catch(console.error);
  }, []);

  return (
    <main className="min-h-screen bg-gray-50 flex flex-col">
      <Header token={token} />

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
