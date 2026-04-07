'use client';

import { useEffect, useRef, useState, useCallback } from 'react';
import Link from 'next/link';

const API_BASE = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000';

const POLL_MS = 30_000; // poll every 30 s

interface NotificationItem {
  id: string;
  eventType: string;
  title: string;
  message: string;
  documentId: string | null;
  isRead: boolean;
  createdAt: string;
}

interface NotificationsResponse {
  items: NotificationItem[];
  totalCount: number;
  unreadCount: number;
}

const EVENT_ICON: Record<string, string> = {
  DOCUMENT_PUBLISHED:  '📢',
  DOCUMENT_EFFECTIVE:  '✅',
  DOCUMENT_APPROVED:   '👍',
  DOCUMENT_REJECTED:   '❌',
  DOCUMENT_SENT_BACK:  '↩️',
  DOCUMENT_SUBMITTED:  '📤',
  REVIEW_REMINDER_SENT:'⏰',
};

function timeAgo(iso: string): string {
  const diff = (Date.now() - new Date(iso).getTime()) / 1000;
  if (diff < 60)    return 'just now';
  if (diff < 3600)  return `${Math.floor(diff / 60)}m ago`;
  if (diff < 86400) return `${Math.floor(diff / 3600)}h ago`;
  return `${Math.floor(diff / 86400)}d ago`;
}

interface Props {
  token: string;
}

export function NotificationBell({ token }: Props) {
  const [open, setOpen]       = useState(false);
  const [data, setData]       = useState<NotificationsResponse>({ items: [], totalCount: 0, unreadCount: 0 });
  const [marking, setMarking] = useState(false);
  const intervalRef           = useRef<ReturnType<typeof setInterval> | null>(null);
  const panelRef              = useRef<HTMLDivElement>(null);

  const fetch_ = useCallback(async () => {
    try {
      const res = await fetch(
        `${API_BASE}/api/v1/notifications?unreadOnly=false&page=1&pageSize=10`,
        { headers: { Authorization: `Bearer ${token}` } },
      );
      if (!res.ok) return;
      setData(await res.json());
    } catch { /* silently ignore */ }
  }, [token]);

  useEffect(() => {
    fetch_();
    intervalRef.current = setInterval(fetch_, POLL_MS);
    return () => { if (intervalRef.current) clearInterval(intervalRef.current); };
  }, [fetch_]);

  // Close on outside click
  useEffect(() => {
    const h = (e: MouseEvent) => {
      if (panelRef.current && !panelRef.current.contains(e.target as Node))
        setOpen(false);
    };
    document.addEventListener('mousedown', h);
    return () => document.removeEventListener('mousedown', h);
  }, []);

  const handleOpen = () => {
    setOpen(o => !o);
    // Mark all read when opening
    if (!open && data.unreadCount > 0) markAllRead();
  };

  const markAllRead = async () => {
    if (marking) return;
    setMarking(true);
    try {
      await fetch(`${API_BASE}/api/v1/notifications/read-all`, {
        method: 'PATCH',
        headers: { Authorization: `Bearer ${token}` },
      });
      setData(prev => ({
        ...prev,
        unreadCount: 0,
        items: prev.items.map(n => ({ ...n, isRead: true })),
      }));
    } catch { /* silently ignore */ }
    finally { setMarking(false); }
  };

  const dismissOne = async (id: string, e: React.MouseEvent) => {
    e.preventDefault();
    e.stopPropagation();
    try {
      await fetch(`${API_BASE}/api/v1/notifications/${id}`, {
        method: 'DELETE',
        headers: { Authorization: `Bearer ${token}` },
      });
      setData(prev => ({
        ...prev,
        totalCount: prev.totalCount - 1,
        unreadCount: prev.unreadCount - (prev.items.find(n => n.id === id && !n.isRead) ? 1 : 0),
        items: prev.items.filter(n => n.id !== id),
      }));
    } catch { /* silently ignore */ }
  };

  const { items, unreadCount } = data;

  return (
    <div ref={panelRef} className="relative">
      {/* Bell button */}
      <button
        onClick={handleOpen}
        className="relative p-2 rounded-full text-gray-500 hover:text-gray-900 hover:bg-gray-100 transition-colors"
        aria-label={`Notifications${unreadCount > 0 ? ` (${unreadCount} unread)` : ''}`}
      >
        <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
          <path strokeLinecap="round" strokeLinejoin="round"
            d="M15 17h5l-1.405-1.405A2.032 2.032 0 0118 14.158V11a6.002 6.002 0 00-4-5.659V5a2 2 0 10-4 0v.341C7.67 6.165 6 8.388 6 11v3.159c0 .538-.214 1.055-.595 1.436L4 17h5m6 0v1a3 3 0 11-6 0v-1m6 0H9" />
        </svg>

        {unreadCount > 0 && (
          <span className="absolute top-0.5 right-0.5 flex h-4 w-4 items-center justify-center rounded-full bg-red-500 text-[10px] font-bold text-white leading-none">
            {unreadCount > 9 ? '9+' : unreadCount}
          </span>
        )}
      </button>

      {/* Dropdown panel */}
      {open && (
        <div className="absolute right-0 mt-2 w-96 bg-white rounded-xl shadow-xl border border-gray-200 z-50 overflow-hidden">
          {/* Header */}
          <div className="flex items-center justify-between px-4 py-3 bg-gray-50 border-b border-gray-100">
            <div className="flex items-center gap-2">
              <h4 className="text-sm font-bold text-gray-800">Notifications</h4>
              {unreadCount > 0 && (
                <span className="text-[10px] font-bold bg-red-500 text-white rounded-full px-1.5 py-0.5">
                  {unreadCount}
                </span>
              )}
            </div>
            {unreadCount > 0 && (
              <button
                onClick={markAllRead}
                disabled={marking}
                className="text-xs text-blue-600 hover:text-blue-800 font-medium disabled:opacity-50"
              >
                Mark all read
              </button>
            )}
          </div>

          {/* List */}
          <ul className="divide-y divide-gray-50 max-h-96 overflow-y-auto">
            {items.length === 0 ? (
              <li className="flex flex-col items-center justify-center py-10 text-center text-gray-400">
                <svg className="w-8 h-8 mb-2 text-gray-200" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5}
                    d="M15 17h5l-1.405-1.405A2.032 2.032 0 0118 14.158V11a6.002 6.002 0 00-4-5.659V5a2 2 0 10-4 0v.341C7.67 6.165 6 8.388 6 11v3.159c0 .538-.214 1.055-.595 1.436L4 17h5" />
                </svg>
                <p className="text-sm">You're all caught up!</p>
              </li>
            ) : (
              items.map(n => {
                const icon = EVENT_ICON[n.eventType] ?? '🔔';
                const row = (
                  <div className={`flex items-start gap-3 px-4 py-3 group transition-colors ${n.isRead ? 'bg-white' : 'bg-blue-50 hover:bg-blue-50/80'}`}>
                    {/* Icon */}
                    <div className={`mt-0.5 w-8 h-8 rounded-full flex items-center justify-center shrink-0 text-sm ${n.isRead ? 'bg-gray-100' : 'bg-blue-100'}`}>
                      {icon}
                    </div>

                    {/* Content */}
                    <div className="flex-1 min-w-0">
                      <p className={`text-sm leading-snug ${n.isRead ? 'text-gray-700' : 'text-gray-900 font-semibold'}`}>
                        {n.title}
                      </p>
                      <p className="text-xs text-gray-500 mt-0.5 line-clamp-2">{n.message}</p>
                      <p className="text-[10px] text-gray-400 mt-1">{timeAgo(n.createdAt)}</p>
                    </div>

                    {/* Dismiss × */}
                    <button
                      onClick={(e) => dismissOne(n.id, e)}
                      className="shrink-0 opacity-0 group-hover:opacity-100 text-gray-300 hover:text-gray-600 transition-opacity mt-0.5"
                      aria-label="Dismiss"
                    >
                      <svg className="w-3.5 h-3.5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2.5}>
                        <path strokeLinecap="round" strokeLinejoin="round" d="M6 18L18 6M6 6l12 12" />
                      </svg>
                    </button>
                  </div>
                );

                return (
                  <li key={n.id}>
                    {n.documentId
                      ? <Link href={`/documents/${n.documentId}`} onClick={() => setOpen(false)}>{row}</Link>
                      : row
                    }
                  </li>
                );
              })
            )}
          </ul>

          {/* Footer */}
          {data.totalCount > items.length && (
            <div className="px-4 py-2.5 border-t border-gray-100 bg-gray-50 text-center">
              <span className="text-xs text-gray-400">
                Showing {items.length} of {data.totalCount} notifications
              </span>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
