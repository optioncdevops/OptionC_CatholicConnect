import type { RouteObject } from 'react-router-dom'
import { CUSTOM_REPORT_PATHS } from '../utils/customReportUtils'
import { INSTITUTION_COMPLIANCE_PATH } from '../utils/institutionComplianceUtils'
import { INSTITUTION_REPORT_PATH } from '../utils/institutionReportUtils'
import { REPORT_PATHS } from '../utils/reportUtils'

const directory = async () => ({ Component: (await import('../pages/DirectoryReportPage')).default })
const congregations = async () => ({ Component: (await import('../pages/CongregationReportPage')).default })
const institutions = async () => ({ Component: (await import('../pages/InstitutionReportPage')).default })
const institutionCompliance = async () => ({ Component: (await import('../pages/InstitutionComplianceReportPage')).default })
const pastorTransfer = async () => ({ Component: (await import('../pages/PastorTransferReportPage')).default })
const customList = async () => ({ Component: (await import('../pages/CustomReportListPage')).default })
const customForm = async () => ({ Component: (await import('../pages/CustomReportFormPage')).default })
const customView = async () => ({ Component: (await import('../pages/CustomReportViewPage')).default })

/**
 * The general report screens (menu "Parish Details" 32, "Congregation Report" 37 (the Institute Report until RC9), "Pastor Transfer" report 44, "Custom Report" 42, "Institution Report" 74 of Institutions phase IN4): the Directory
 * with four tabs, the Congregation Report with five tabs and the Pastor Transfer report are one page each; the custom reports are the list, the add and edit builder and the viewer (the id and the type in `location.state`).
 * The paths come from `REPORT_PATHS` and `CUSTOM_REPORT_PATHS`, so the menu route, the screens and the feature right use the same text. The sacramental reports are not here
 * (phase 10 is Blocked): they stay on the placeholder list.
 */
export const reportRoutes: RouteObject[] = [
  { path: REPORT_PATHS.directory.slice(1), lazy: directory },
  { path: REPORT_PATHS.congregations.slice(1), lazy: congregations },
  { path: REPORT_PATHS.pastorTransfer.slice(1), lazy: pastorTransfer },
  { path: INSTITUTION_REPORT_PATH.slice(1), lazy: institutions },
  { path: INSTITUTION_COMPLIANCE_PATH.slice(1), lazy: institutionCompliance },
  { path: CUSTOM_REPORT_PATHS.list.slice(1), lazy: customList },
  { path: CUSTOM_REPORT_PATHS.add.slice(1), lazy: customForm },
  { path: CUSTOM_REPORT_PATHS.edit.slice(1), lazy: customForm },
  { path: CUSTOM_REPORT_PATHS.view.slice(1), lazy: customView },
]
