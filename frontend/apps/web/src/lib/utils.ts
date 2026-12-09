// Combine class names while resolving conflicting Tailwind utility classes.
import { type ClassValue, clsx } from "clsx";
import { twMerge } from "tailwind-merge";

export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs));
}

export function formatDate(value?: string | null) {
  if (!value) return "-";

  return new Intl.DateTimeFormat("en-AU", {
    day: "2-digit",
    month: "short",
    year: "numeric",
  }).format(new Date(value));
}

export function formatCurrency(amount: number) {
  return new Intl.NumberFormat("en-AU", {
    style: "currency",
    currency: "USD",
    maximumFractionDigits: 0,
  }).format(amount);
}

export function humanizeEnum(value: string) {
  return value.replace(/([a-z])([A-Z])/g, "$1 $2");
}

export function daysUntil(value?: string | null) {
  if (!value) return null;
  const date = new Date(value);
  const now = new Date();
  const diffMs = date.getTime() - now.getTime();
  return Math.ceil(diffMs / (1000 * 60 * 60 * 24));
}

export function downloadCsvFile(fileName: string, csvContent: string) {
  const blob = new Blob([csvContent], { type: "text/csv;charset=utf-8;" });
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = fileName;
  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);
  URL.revokeObjectURL(url);
}

export function formatMetadataText(value?: string | null) {
  if (!value) return "-";

  try {
    const parsed = JSON.parse(value) as { summary?: string; message?: string; description?: string };
    return parsed.summary ?? parsed.message ?? parsed.description ?? value;
  } catch {
    return value;
  }
}
