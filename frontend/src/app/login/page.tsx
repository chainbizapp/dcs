'use client';

import { useMsal } from '@azure/msal-react';
import { apiScope } from '@/lib/msal-config';

export default function LoginPage() {
  const { instance } = useMsal();

  const handleLogin = () => {
    instance.loginRedirect({ scopes: [apiScope] });
  };

  return (
    <main className="min-h-screen flex items-center justify-center bg-gray-50">
      <div className="bg-white rounded-xl shadow-sm border border-gray-200 p-10 max-w-sm w-full text-center">
        <div className="mb-6">
          <h1 className="text-2xl font-bold text-gray-900">Document Control System</h1>
          <p className="text-sm text-gray-500 mt-2">ISO 27001-aligned document management</p>
        </div>

        <button
          onClick={handleLogin}
          className="w-full flex items-center justify-center gap-3 rounded-lg border border-gray-300 bg-white px-4 py-3 text-sm font-semibold text-gray-700 hover:bg-gray-50 transition-colors shadow-sm"
        >
          {/* Microsoft logo mark (simplified) */}
          <svg className="w-5 h-5" viewBox="0 0 21 21" fill="none" xmlns="http://www.w3.org/2000/svg">
            <rect x="1" y="1" width="9" height="9" fill="#f25022"/>
            <rect x="11" y="1" width="9" height="9" fill="#7fba00"/>
            <rect x="1" y="11" width="9" height="9" fill="#00a4ef"/>
            <rect x="11" y="11" width="9" height="9" fill="#ffb900"/>
          </svg>
          Sign in with Microsoft
        </button>

        <p className="text-xs text-gray-400 mt-6">
          Authentication powered by Microsoft Entra ID
        </p>
      </div>
    </main>
  );
}
