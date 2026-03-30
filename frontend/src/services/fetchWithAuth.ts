/**
 * Wrapper around `fetch` that includes credentials (session cookie)
 * and redirects to /login on 401 responses.
 */
export async function fetchWithAuth(
  input: RequestInfo | URL,
  init?: RequestInit,
): Promise<Response> {
  const response = await fetch(input, {
    ...init,
    credentials: 'include' as RequestCredentials,
  });

  if (response.status === 401) {
    // Session expired — redirect to login
    window.location.href = '/login';
    // Return the response anyway in case caller handles it
    return response;
  }

  return response;
}
