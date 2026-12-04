import { CAlert } from '@coreui/react'
import { ApiError } from '../../application/errors/ApiError'

/** Shows a request error. Validation details are shown next to each field, so only the summary goes here. */
export function ErrorAlert({ error }: { error: unknown }) {
  if (!error) return null
  const title = error instanceof ApiError ? error.title : 'Unexpected error'
  const message = error instanceof Error ? error.message : String(error)
  return (
    <CAlert color="danger" role="alert" className="py-2">
      <strong>{title}</strong>
      {message !== title && <span>: {message}</span>}
    </CAlert>
  )
}

