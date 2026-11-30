import { Navigate, useLocation } from 'react-router-dom'
import { findSchoolReport } from '../utils/schoolReportDefinitions'
import { SCHOOL_REPORT_PATHS, schoolReportStateFrom } from '../utils/schoolReportUtils'
import { SchoolReportScreen } from './partials/SchoolReportScreen'

/**
 * One general school report (`/school-report`, the report key and any preset filters in `location.state`; the legacy app had one route per
 * report). The screen is driven by the report's definition (`utils/schoolReportDefinitions.ts`): its filters, its legacy data calls and
 * its Excel file. A new navigation (a row of one report opening another) starts a fresh screen.
 */
export default function SchoolReportPage() {
  //#region Hooks
  const location = useLocation()
  const state = schoolReportStateFrom(location.state)
  const definition = findSchoolReport(state?.report)
  //#endregion

  //#region Render
  if (!state || !definition) return <Navigate to={SCHOOL_REPORT_PATHS.list} replace />
  return <SchoolReportScreen key={location.key} definition={definition} preset={state.filters} />
  //#endregion
}
