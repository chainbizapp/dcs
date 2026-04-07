'use client';

import { useState, useEffect } from 'react';
import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { useMsal } from '@azure/msal-react';
import { NotificationBell } from './NotificationBell';

interface HeaderProps {
  token?: string;
}

export function Header({ token }: HeaderProps) {
  const { accounts } = useMsal();
  const [dbIsAdmin, setDbIsAdmin] = useState(false);
  const [userAlias, setUserAlias] = useState<string | null>(null);
  const pathname = usePathname();
  const user = accounts[0];

  const msalRoles = (user?.idTokenClaims as { roles?: string[] })?.roles ?? [];
  const isAdmin = msalRoles.some(r => r === 'SystemAdministrator' || r === 'System Administrator') || dbIsAdmin;

  useEffect(() => {
    if (token) {
      import('@/lib/api-client').then(({ usersApi }) => {
        usersApi.getMe(token).then(profile => {
          setDbIsAdmin(profile.permissions.includes('admin:all'));
          setUserAlias(profile.alias);
        }).catch(console.error);
      });
    }
  }, [token]);

  const navLinks = [
    { label: 'Documents', href: '/' },
    { label: 'Dashboard', href: '/dashboard' },
    { label: 'Audit Log', href: '/audit' },
    ...(isAdmin ? [{ label: 'Admin', href: '/admin' }] : []),
  ];

  return (
    <header className="sticky top-0 z-10 bg-white border-b border-gray-200 px-6 py-4">
      <div className="max-w-7xl mx-auto flex items-center justify-between">
        {/* Left: Brand & Nav */}
        <div className="flex items-center gap-8">
          <Link href="/" className="flex flex-col group">
            <h1 className="text-xl font-bold text-gray-900 group-hover:text-blue-600 transition-colors">
              DCS
            </h1>
            <p className="text-[10px] text-gray-500 uppercase tracking-widest font-semibold">
              Document Control
            </p>
          </Link>

          <nav className="hidden md:flex items-center gap-1">
            {navLinks.map((link) => {
              const isActive = pathname === link.href;
              return (
                <Link
                  key={link.href}
                  href={link.href}
                  className={`px-3 py-2 text-sm font-medium rounded-md transition-colors ${
                    isActive
                      ? 'bg-blue-50 text-blue-700'
                      : 'text-gray-600 hover:text-gray-900 hover:bg-gray-50'
                  }`}
                >
                  {link.label}
                </Link>
              );
            })}
          </nav>
        </div>

        {/* Right: User & Actions */}
        <div className="flex items-center gap-4">
          <div className="hidden sm:flex flex-col items-end mr-2">
            {user && (
              <>
                <span className="text-sm font-semibold text-gray-900 leading-tight">
                  {userAlias || user.name || user.username}
                </span>
                <span className="text-[10px] text-gray-400">
                  {userAlias ? `Authenticated as ${user.name}` : 'Authenticated'}
                </span>
              </>
            )}
          </div>

          <div className="flex items-center gap-2">
            {token && <NotificationBell token={token} />}
            
            <Link
              href="/documents/new"
              className="ml-2 rounded-md bg-blue-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-blue-700 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600 transition-all active:scale-95"
            >
              + New
            </Link>
          </div>
        </div>
      </div>
    </header>
  );
}
