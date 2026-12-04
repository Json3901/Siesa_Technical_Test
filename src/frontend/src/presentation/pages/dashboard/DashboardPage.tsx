import { CBadge, CCard, CCardBody, CCardHeader, CCol, CRow, CSpinner } from '@coreui/react'
import { isOperational } from '../../../domain/health/SystemHealth'
import { useSystemHealth } from '../../hooks/useSystemHealth'

export default function DashboardPage() {
  const { data, isPending, isError, error } = useSystemHealth()

  return (
    <CRow>
      <CCol md={6} xl={4}>
        <CCard className="mb-4">
          <CCardHeader>System status</CCardHeader>
          <CCardBody>
            {isPending && <CSpinner size="sm" role="status" aria-label="Checking system status" />}
            {isError && (
              <p className="text-danger mb-0" role="alert">
                Cannot reach the API: {error.message}
              </p>
            )}
            {data && (
              <div className="d-flex align-items-center justify-content-between">
                <span>API and database</span>
                <CBadge color={isOperational(data) ? 'success' : 'danger'}>{data.status}</CBadge>
              </div>
            )}
          </CCardBody>
        </CCard>
      </CCol>
    </CRow>
  )
}
