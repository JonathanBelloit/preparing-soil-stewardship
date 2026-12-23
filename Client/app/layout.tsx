import type { Metadata } from "next";
import "@fontsource-variable/literata";
import "@fontsource-variable/public-sans";
import "@fontsource-variable/jetbrains-mono";
import "./globals.css";

export const metadata: Metadata = {
  title: "Stewardship · Preparing Soil",
  description: "Manage the Vacation Bible School budget and review expense requests.",
  icons: { icon: "/seal.png" },
  robots: { index: false, follow: false },
};

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return <html lang="en"><body>{children}</body></html>;
}
