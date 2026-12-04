import { rejectIfInvalid, ValidationErrors, type FieldErrors } from '../../validation'

export const REASON_MAX_LENGTH = 500

/** Mirrors CancellationRules on the backend (HU-07, HU-09). */
export function validateCancellation(reason: string): FieldErrors {
  const errors = new ValidationErrors()
  if (reason.trim() === '') errors.add('Reason', 'Reason is required.')
  else if (reason.trim().length > REASON_MAX_LENGTH) errors.add('Reason', `Reason must be at most ${REASON_MAX_LENGTH} characters.`)
  return errors.result
}

/** Validates the reason and returns it trimmed, or throws a 400 like the API would. */
export function cancellationReason(reason: string): string {
  rejectIfInvalid(validateCancellation(reason))
  return reason.trim()
}
