'use client';

import { useEffect, useState } from 'react';
import { InteractionType } from '@azure/msal-browser';
import { MsalProvider, MsalAuthenticationTemplate } from '@azure/msal-react';
import { msalInstance, apiScope } from '@/lib/msal-config';

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [ready, setReady] = useState(false);

  useEffect(() => {
    msalInstance.initialize().then(() => setReady(true));
  }, []);

  if (!ready) {
    // Blank screen while MSAL initializes (handles redirect callback too)
    return null;
  }

  return (
    <MsalProvider instance={msalInstance}>
      <MsalAuthenticationTemplate
        interactionType={InteractionType.Redirect}
        authenticationRequest={{ scopes: [apiScope] }}
      >
        {children}
      </MsalAuthenticationTemplate>
    </MsalProvider>
  );
}
