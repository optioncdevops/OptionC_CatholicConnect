import { useState } from 'react'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { RadioGroup, toDropdownOptions } from '@app/components/formControls'
import { FilterBar, PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useAdHocDefinition } from '../hooks/useAdHocReports'
import type { AdHocType } from '../types/AdHocReport.types'
import { AD_HOC_TYPE_OPTIONS, adHocStateFrom, adHocTitle } from '../utils/adHocReportUtils'
import { SCHOOL_REPORT_PATHS } from '../utils/schoolReportUtils'
import { isAdHocType } from '../validators/AdHocReport.validator'
import { AdHocReportBuilder } from './partials/AdHocReportBuilder'

/**
 * Add (`/add-ad-hoc-report`, the type in `location.state`, student by default) and edit (`/edit-ad-hoc-report`, the type and the id in
 * `location.state`) an ad hoc report of the legacy school system. A new report chooses its type here; a saved one keeps its type. The
 * definition and the option lists of the type come from the legacy `GetAdHocPage`; a report the user may not see answers a stub, and the
 * page goes back to the list.
 */
export default function AdHocReportFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === SCHOOL_REPORT_PATHS.editAdHoc
  const state = adHocStateFrom(location.state)
  const access = useFeatureAccess(SCHOOL_REPORT_PATHS.list)
  //#endregion

  //#region States
  const [type, setType] = useState<AdHocType>(state?.type ?? 'student')
  //#endregion

  //#region Functions
  const id = isEdit ? state?.id : undefined
  const definition = useAdHocDefinition(type, id)
  const pageTitle = adHocTitle(type)
  //#endregion

  //#region Handlers
  const handleTypeChange = (value: string) => {
    if (isAdHocType(value)) setType(value)
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={SCHOOL_REPORT_PATHS.adHocList} replace />
  if (isEdit && definition.data && !definition.data.found) return <Navigate to={SCHOOL_REPORT_PATHS.adHocList} replace />
  const back = <Button id="btnBackToAdHocReports" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(SCHOOL_REPORT_PATHS.adHocList) }}>Back</Button>
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={`${isEdit ? 'Edit' : 'Add'} ${pageTitle}`} actions={back} />
      <PagePanel>
        <Show when={!isEdit}>
          <FilterBar>
            <RadioGroup name="rdoReportType" label="Report Type" direction="horizontal" options={toDropdownOptions(AD_HOC_TYPE_OPTIONS)} value={type} onValueChange={handleTypeChange} />
          </FilterBar>
        </Show>
        <Show when={definition.error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(definition.error)}</Alert>
        </Show>
        {definition.isLoading ? <PageSpinner /> : null}
        {definition.data ? (
          <AdHocReportBuilder key={`${type}-${String(id ?? 0)}`} type={type} id={id} definition={definition.data} canWrite={access.canWrite} pageTitle={pageTitle} />
        ) : null}
      </PagePanel>
    </Stack>
  )
  //#endregion
}
