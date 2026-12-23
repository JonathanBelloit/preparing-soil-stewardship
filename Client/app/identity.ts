import type { PublicClientApplication } from "@azure/msal-browser";

const clientId = process.env.NEXT_PUBLIC_CLIENT_ID;
const tenant = process.env.NEXT_PUBLIC_TENANT_ID;
const apiId = process.env.NEXT_PUBLIC_API_ID;
export const live = Boolean(clientId);
const scopes = [`api://${apiId}/Budget.Access`];
let instance: Promise<PublicClientApplication> | undefined;

async function initialize() {
  if (!clientId || !tenant || !apiId) throw new Error("Missing sign-in configuration");
  const { PublicClientApplication } = await import("@azure/msal-browser");
  const client = new PublicClientApplication({
    auth: {
      clientId,
      authority: `https://login.microsoftonline.com/${tenant}`,
      redirectUri: window.location.origin + "/auth",
    },
    cache: { cacheLocation: "sessionStorage" },
  });
  await client.initialize();
  return client;
}

function identity() {
  return instance ??= initialize();
}

export async function hasSession() {
  return Boolean((await identity()).getActiveAccount());
}

export async function signIn() {
  const client = await identity();
  const response = await client.loginPopup({ scopes, prompt: "select_account" });
  client.setActiveAccount(response.account);
}

export async function signOut() {
  const client = await identity();
  await client.clearCache();
  window.location.replace("/");
}

export async function accessToken() {
  const client = await identity();
  const account = client.getActiveAccount();
  if (!account) throw new Error("Sign in again");
  return (await client.acquireTokenSilent({ account, scopes })).accessToken;
}
