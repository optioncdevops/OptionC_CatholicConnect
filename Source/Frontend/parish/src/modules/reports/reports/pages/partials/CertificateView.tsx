import { lazy, Suspense, useState } from 'react'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Button, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { useCertificateTemplateOptions } from '../../hooks/useReports'
import { certificateIdFromState, certificateTemplateChoices, defaultCertificateTemplateCode, toCertificateReportUrl, type CertificateReportName } from '../../utils/reportUtils'

const ReportViewer = lazy(() => import('./ReportViewer'))

/** The props of a certificate page: its title, the Report API report, the report page it returns to, and the ids of its back button and card. */
export interface CertificateViewProps {
  pageTitle: string
  reportName: CertificateReportName
  backTo: string
  backButtonId: string
  cardId: string
}

/**
 * The page of one sacrament certificate (Baptism, First Holy Communion, Confirmation, Holy Matrimony), opened by the certificate icon of a report row
 * with the entry id in `location.state`: the certificate report of the Report API (DevExpress) for that person, in the DevExpress viewer, which previews, prints and
 * exports it to PDF. The Template select offers the certificate's templates (built-in and the parish's own designs, Report Settings) and starts on the one the parish
 * chose; picking another previews the same person's certificate in it before printing. While the templates are read the card shows a skeleton; when they cannot be
 * read the select is left out and the Report API's standard layout opens. Without an id it returns to the report page. The Report API reads the entry with the scope
 * of the token's parish, checks the role's right and shows its own message in the viewer when it refuses.
 */
export function CertificateView({ pageTitle, reportName, backTo, backButtonId, cardId }: CertificateViewProps) {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const templates = useCertificateTemplateOptions()
  const id = certificateIdFromState(location.state)
  //#endregion

  //#region States
  const [chosenCode, setChosenCode] = useState<string | null>(null)
  const choices = certificateTemplateChoices(templates.data, reportName)
  const templateCode = chosenCode ?? defaultCertificateTemplateCode(templates.data, reportName)
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={backTo} replace />

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={pageTitle}
        actions={<Button id={backButtonId} variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(backTo) }}>Back</Button>}
      />
      <Show when={choices.length > 1}>
        <FilterBar fit>
          <Select id="ddlCertificateTemplate" label="Template" options={choices} value={templateCode} onChange={(code) => { setChosenCode(code) }} clearable={false} searchable={false}
            hint="The certificate is previewed with this person's register entry in the chosen template; a field without a value in the register prints blank." />
        </FilterBar>
      </Show>
      <PrimaryCard id={cardId}>
        {templates.isLoading ? <Skeleton height="lg" /> : (
          <Suspense fallback={<Skeleton height="lg" />}>
            <ReportViewer key={templateCode ?? ''} reportUrl={toCertificateReportUrl(reportName, id, templateCode)} />
          </Suspense>
        )}
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
