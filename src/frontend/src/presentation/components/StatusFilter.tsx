import { CFormSelect } from '@coreui/react'
import type { StatusFilterValue } from './statusFilterValue'

export function StatusFilter({ value, onChange }: { value: StatusFilterValue; onChange: (value: StatusFilterValue) => void }) {
  return (
    <CFormSelect
      aria-label="Status"
      value={value}
      onChange={(event) => onChange(event.target.value as StatusFilterValue)}
      options={[
        { label: 'All statuses', value: 'all' },
        { label: 'Active', value: 'active' },
        { label: 'Inactive', value: 'inactive' },
      ]}
    />
  )
}
