'use client';

import { InteractionType } from '@azure/msal-browser';
import { MsalProvider, MsalAuthenticationTemplate } from '@azure/msal-react';
import { msalInstance, apiScope } from '@/lib/msal-config';

export function AuthProvider({ children }: { children: React.ReactNode }) {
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
