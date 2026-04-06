import { NextResponse } from 'next/server';
import type { NextRequest } from 'next/server';

/**
 * Protect all routes except /login and Next.js internals.
 * MSAL handles the actual authentication; this middleware only redirects
 * unauthenticated requests (no valid session cookie) to /login.
 *
 * Note: Full token validation happens server-side in API routes or via MSAL's
 * MsalAuthenticationTemplate on the client. This middleware provides a UX-level
 * redirect guard, not a security boundary.
 */
export function middleware(request: NextRequest) {
  const { pathname } = request.nextUrl;

  // Allow public paths
  const publicPaths = ['/login', '/_next', '/favicon.ico', '/api'];
  if (publicPaths.some((p) => pathname.startsWith(p))) {
    return NextResponse.next();
  }

  // MSAL stores its session in sessionStorage (client-side only).
  // Since middleware runs on the edge, we cannot read sessionStorage here.
  // Instead we rely on the AuthProvider (MsalAuthenticationTemplate) to handle
  // authentication redirects on the client side.
  // This middleware is a placeholder for future cookie-based session checking.

  return NextResponse.next();
}

export const config = {
  matcher: ['/((?!_next/static|_next/image|favicon.ico).*)'],
};
