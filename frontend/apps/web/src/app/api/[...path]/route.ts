// Proxy browser API requests to the configured backend on the same web origin.
import type { NextRequest } from "next/server";

const API_INTERNAL_BASE_URL =
  process.env.API_INTERNAL_BASE_URL ??
  process.env.NEXT_PUBLIC_API_BASE_URL ??
  "http://localhost:8080";

function buildTargetUrl(path: string[], search: string) {
  const base = API_INTERNAL_BASE_URL.endsWith("/")
    ? API_INTERNAL_BASE_URL
    : `${API_INTERNAL_BASE_URL}/`;
  // Forward the original filter query with the resolved API path.
  const url = new URL(`api/${path.join("/")}`, base);
  url.search = search;
  return url;
}

async function proxyRequest(
  request: NextRequest,
  context: { params: Promise<{ path: string[] }> },
) {
  const { path } = await context.params;
  const targetUrl = buildTargetUrl(path, request.nextUrl.search);
  const headers = new Headers(request.headers);

  // Let the upstream request use the destination host and recalculate its own payload length.
  headers.delete("host");
  headers.delete("content-length");

  try {
    const upstreamResponse = await fetch(targetUrl, {
      method: request.method,
      headers,
      body: request.method === "GET" || request.method === "HEAD" ? undefined : await request.text(),
      cache: "no-store",
      redirect: "manual",
    });

    // Keep the upstream response body and status rather than converting every result to JSON.
    return new Response(upstreamResponse.body, {
      status: upstreamResponse.status,
      headers: upstreamResponse.headers,
    });
  } catch {
    return Response.json(
      {
        title: "Obligra API unavailable",
        detail: `The web app could not reach ${targetUrl.origin}. Verify the API container is running.`,
      },
      { status: 502 },
    );
  }
}

// Avoid statically rendering a proxy whose response depends on a caller's request.
export const dynamic = "force-dynamic";

export async function GET(request: NextRequest, context: { params: Promise<{ path: string[] }> }) {
  return proxyRequest(request, context);
}

export async function POST(request: NextRequest, context: { params: Promise<{ path: string[] }> }) {
  return proxyRequest(request, context);
}

export async function PUT(request: NextRequest, context: { params: Promise<{ path: string[] }> }) {
  return proxyRequest(request, context);
}

export async function PATCH(request: NextRequest, context: { params: Promise<{ path: string[] }> }) {
  return proxyRequest(request, context);
}

export async function DELETE(request: NextRequest, context: { params: Promise<{ path: string[] }> }) {
  return proxyRequest(request, context);
}
