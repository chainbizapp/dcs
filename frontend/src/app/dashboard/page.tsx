'use client';

import { useEffect, useState } from 'react';
import { Header } from '@/components/shared/Header';
import { acquireToken } from '@/lib/msal-config';
import { dashboardApi, DashboardDto } from '@/lib/api-client';
import { PendingApprovalsWidget } from '@/components/dashboard/PendingApprovalsWidget';
import { ReviewDueWidget } from '@/components/dashboard/ReviewDueWidget';
import { RecentDocumentsWidget } from '@/components/dashboard/RecentDocumentsWidget';
import { ExpiringRetentionWidget } from '@/components/dashboard/ExpiringRetentionWidget';

export default function DashboardPage() {
  const [data, setData] = useState<DashboardDto | null>(null);
  const [token, setToken] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const load = async () => {
      try {
        const t = await acquireToken();
        setToken(t);
        const dashboard = await dashboardApi.getSummary(t);
        setData(dashboard);
      } catch (err) {
        setError(err instanceof Error ? err.message : 'Failed to load dashboard');
      } finally {
        setLoading(false);
      }
    };
    load();
  }, []);

  return (
    <main className="min-h-screen bg-gray-50 flex flex-col">
      <Header token={token} />

      <div className="max-w-7xl mx-auto px-6 py-8 w-full flex-1">
        <div className="flex items-center justify-between mb-8">
          <div>
            <h2 className="text-2xl font-bold text-gray-900">System Dashboard</h2>
            <p className="text-sm text-gray-500">Overview of document activities and compliance tasks</p>
          </div>
          <div className="text-right">
            <p className="text-xs text-gray-400 uppercase font-semibold">Last Updated</p>
            <p className="text-sm font-medium text-gray-600">{new Date().toLocaleString()}</p>
          </div>
        </div>

        {loading && (
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
            {[1, 2, 3, 4].map((i) => (
              <div key={i} className="h-64 bg-gray-100 rounded-lg animate-pulse border border-gray-200" />
            ))}
          </div>
        )}

        {error && (
          <div className="rounded-lg bg-red-50 border border-red-200 p-6 text-center">
            <p className="text-red-700 font-medium mb-2">Error Loading Dashboard</p>
            <p className="text-sm text-red-600">{error}</p>
            <button 
              onClick={() => window.location.reload()}
              className="mt-4 px-4 py-2 bg-red-100 text-red-700 rounded-md text-sm font-semibold hover:bg-red-200"
            >
              Retry
            </button>
          </div>
        )}

        {data && (
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
            <PendingApprovalsWidget 
              count={data.pendingApprovals.count} 
              items={data.pendingApprovals.items} 
            />
            <ReviewDueWidget 
              count={data.reviewsDueSoon.count} 
              items={data.reviewsDueSoon.items} 
            />
            <RecentDocumentsWidget 
              count={data.recentlyUpdated.count} 
              items={data.recentlyUpdated.items} 
            />
            <ExpiringRetentionWidget 
              count={data.expiringRetention.count} 
              items={data.expiringRetention.items} 
            />
          </div>
        )}
      </div>
    </main>
  );
}
