"use client";

import { useEffect } from "react";
import { broadcastResponseToMainFrame } from "@azure/msal-browser/redirect-bridge";

// Keep the MSAL popup callback separate from the dashboard and its data requests.
export default function SignInCallback() {
  useEffect(() => {
    void broadcastResponseToMainFrame().catch(() => {
      document.body.textContent = "Close this window and sign in again from the dashboard.";
    });
  }, []);
  return <p>Completing Microsoft sign-in…</p>;
}
