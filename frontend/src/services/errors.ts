import { isAxiosError } from 'axios'

interface ProblemDetails {
  title?: string
  detail?: string
  errors?: Record<string, string[]>
}

// Turns an API failure into a message a person can read. The backend sends
// RFC 9457 problem details: "detail" for our own validation and conflict
// errors, "errors" for model-binding failures.
export function getErrorMessage(
  error: unknown,
  fallback = 'Something went wrong. Please try again.',
): string {
  if (isAxiosError<ProblemDetails>(error)) {
    if (!error.response) {
      return 'Cannot reach the server. Check that the API is running.'
    }

    const data = error.response.data

    if (data?.detail) return data.detail

    const first = data?.errors ? Object.values(data.errors).flat()[0] : undefined
    if (first) return first

    if (data?.title) return data.title
  }

  return fallback
}
