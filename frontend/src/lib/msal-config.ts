import { PublicClientApplication, Configuration, InteractionRequiredAuthError } from '@azure/msal-browser';

const clientId = process.env.NEXT_PUBLIC_ENTRA_CLIENT_ID!;
const tenantId = process.env.NEXT_PUBLIC_ENTRA_TENANT_ID ?? 'common';
const redirectUri = process.env.NEXT_PUBLIC_ENTRA_REDIRECT_URI ?? 'http://localhost:3000';
export const apiScope = process.env.NEXT_PUBLIC_ENTRA_API_SCOPE!;

const msalConfig: Configuration = {
  auth: {
    clientId,
    authority: `https://login.microsoftonline.com/${tenantId}`,
    redirectUri,
  },
  cache: {
    cacheLocation: 'sessionStorage',
  },
};

export const msalInstance = new PublicClientApplication(msalConfig);

let initializationPromise: Promise<void> | null = null;
let activeTokenPromise: Promise<string> | null = null;

/**
 * Ensures MSAL instance is initialized only once.
 */
async function initializeMsal(): Promise<void> {
  if (!initializationPromise) {
    initializationPromise = msalInstance.initialize();
  }
  return initializationPromise;
}

/**
 * Acquires an access token for the API silently (uses cached token if valid),
 * falling back to a redirect when interaction is required.
 * Deduplicates concurrent calls to prevent "interaction_in_progress" errors.
 */
export async function acquireToken(): Promise<string> {
  if (activeTokenPromise) {
    return activeTokenPromise;
  }

  activeTokenPromise = (async () => {
    try {
      await initializeMsal();

      let account = msalInstance.getActiveAccount();
      if (!account) {
        const accounts = msalInstance.getAllAccounts();
        if (accounts.length > 0) {
          account = accounts[0];
          msalInstance.setActiveAccount(account);
        }
      }

      if (!account) {
        // No signed-in account — instead of triggering another redirect here,
        // we throw an error. The MsalAuthenticationTemplate in AuthProvider.tsx
        // will handle the primary login redirect during startup.
        throw new Error('No active account found. Please sign in.');
      }

      try {
        const result = await msalInstance.acquireTokenSilent({
          scopes: [apiScope],
          account: account,
        });
        return result.accessToken;
      } catch (err) {
        if (err instanceof InteractionRequiredAuthError) {
          await msalInstance.acquireTokenRedirect({ scopes: [apiScope] });
        }
        throw err;
      }
    } finally {
      activeTokenPromise = null;
    }
  })();

  return activeTokenPromise;
}
