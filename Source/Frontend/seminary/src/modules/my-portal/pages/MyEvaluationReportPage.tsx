import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { ArrowLeft, Ban, FilePen } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormTextarea } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, PageSpinner, PrimaryCard, PrintableDocument } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useMyReport, useSignReport } from '../hooks/useMyPortal'
import type { SignValues } from '../types/MyPortal.types'
import { LABEL_TONE, MY_PORTAL_PATHS } from '../utils/myPortalUtils'
import { MY_PORTAL_FIELD_LIMITS, isRefusalValid, signSchema } from '../validators/MyPortal.validator'

const PAGE_TITLE = 'Evaluation Report'

/**
 * One of his reports as he reads it: the four dimensions with their ratings and narratives, the goals, the recommendation and the signatures (never the faculty
 * votes or comments). A signed report waits for him: Sign As Read, or Refuse To Sign with a response. A released report can be printed.
 */
export default function MyEvaluationReportPage() {
  //#region Hooks
  const navigate = useNavigate()
  const id = (useLocation().state as { id?: number } | null)?.id
  const { data, isLoading, error } = useMyReport(id)
  const sign = useSignReport()
  //#endregion

  //#region States
  const [decision, setDecision] = useState<'sign' | 'refuse' | null>(null)
  //#endregion

  //#region Form
  const { control, handleSubmit, getValues, setError } = useForm<SignValues>({ resolver: zodResolver(signSchema), mode: 'onBlur', defaultValues: { response: '' } })
  //#endregion

  //#region Handlers
  const ask = (choice: 'sign' | 'refuse') => handleSubmit((values) => {
    if (choice === 'refuse' && !isRefusalValid(values.response)) {
      setError('response', { message: 'A Response Is Required To Refuse To Sign.' })
      notify.error(PAGE_TITLE, ['A Response Is Required To Refuse To Sign.'])
      return
    }
    setDecision(choice)
  })

  const handleConfirm = () => {
    if (!id || !decision) return
    sign.mutate({ id, input: { refuse: decision === 'refuse', response: getValues('response') } }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setDecision(null); void navigate(MY_PORTAL_PATHS.evaluations) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setDecision(null) },
    })
  }
  //#endregion

  //#region Render
  if (!id) return <Navigate to={MY_PORTAL_PATHS.evaluations} replace />
  if (isLoading) return <PageSpinner />
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={data ? `${PAGE_TITLE} · ${data.cycle}` : PAGE_TITLE}
        breadcrumbs={[{ label: 'My Evaluations', to: MY_PORTAL_PATHS.evaluations }, { label: PAGE_TITLE }]}
        actions={data ? <Badge tone={LABEL_TONE[data.label]} dot>{data.label}</Badge> : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {data ? (
        <>
          <Show when={data.canSign}>
            <PrimaryCard id="cardSignReport" title="Read And Sign" description="Read the whole report below, then sign it as read or refuse to sign with your response.">
              <Form id="formSignReport" onSubmit={(e) => { e.preventDefault() }}>
                <Stack gap={3}>
                  <FormTextarea control={control} id="txtaSeminarianResponse" name="response" label="My Response" placeholder="Enter my response" rows={4} maxLength={MY_PORTAL_FIELD_LIMITS.response} showCount hint="Optional when you sign; required when you refuse." />
                  <Row gap={2} justify="center">
                    <Button id="btnSignAsRead" startIcon={<Icon as={FilePen} />} onClick={() => { void ask('sign')() }}>Sign As Read</Button>
                    <Button id="btnRefuseToSign" variant="outline" startIcon={<Icon as={Ban} />} onClick={() => { void ask('refuse')() }}>Refuse To Sign</Button>
                  </Row>
                </Stack>
              </Form>
            </PrimaryCard>
          </Show>
          <PrintableDocument
            id="docMyEvaluation"
            title={`${data.cycle} Evaluation${data.version > 1 ? ` · Version ${intToText(data.version)}` : ''}`}
            letterhead={[data.seminary, 'Program Of Priestly Formation (PPF, 6th Edition)']}
            intro={data.releasedOn ? `Released to ${data.releasedTo ?? 'the sponsor'} on ${formatDate(data.releasedOn)}.` : undefined}
            fields={[
              { label: 'Seminarian', value: data.name },
              { label: 'Sponsor', value: data.sponsor },
              { label: 'Formator', value: data.formator },
              { label: 'Rating Scale', value: data.ratingScale.join(' · ') },
              ...data.dimensions.flatMap((dimension) => [
                { label: `${dimension.name} · Strengths`, value: dimension.strengths, wide: true },
                { label: `${dimension.name} · Areas For Growth`, value: dimension.growth, wide: true },
              ]),
              { label: 'Development Goals', value: data.goals, wide: true },
              { label: 'Recommendation', value: data.recommendation, wide: true },
              { label: 'My Response', value: data.seminarianResponse ?? (data.refusedToSign ? 'Refused to sign.' : ''), wide: true },
            ]}
            tables={data.dimensions.map((dimension) => ({
              id: `tblRatings${dimension.name}`, title: `${dimension.name} Ratings`, headers: ['Criterion', 'Rating'],
              rows: dimension.criteria.map((criterion) => [criterion.name, criterion.rating ? intToText(criterion.rating) : '-']),
            }))}
            signatures={[
              { label: 'Formator', name: data.signatures.formator ? `${data.signatures.formator.name} · ${formatDate(data.signatures.formator.on)}` : undefined },
              { label: 'Admin', name: data.signatures.admin ? `${data.signatures.admin.name} · ${formatDate(data.signatures.admin.on)}` : undefined },
              { label: 'Seminarian', name: data.signatures.seminarian ? `${data.signatures.seminarian.name} · ${formatDate(data.signatures.seminarian.on)}` : data.refusedToSign ? 'Refused To Sign' : undefined },
            ]}
            issued={data.releasedOn ? `Confidential - Released To Sponsor On ${formatDate(data.releasedOn)}` : undefined}
            printButtonId={data.label === 'Released' ? 'btnPrintMyEvaluation' : undefined}
            actions={<Button id="btnBackToEvaluations" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(MY_PORTAL_PATHS.evaluations) }}>Back</Button>}
          />
          <Show when={data.label !== 'Released'}>
            <Row justify="center">
              <Text size="xs" tone="muted">Printing opens once the report is released.</Text>
            </Row>
          </Show>
        </>
      ) : null}
      <ConfirmDialog
        id="dlgConfirmSignature"
        open={decision !== null}
        title={decision === 'refuse' ? 'Refuse To Sign' : 'Sign As Read'}
        message={decision === 'refuse' ? 'Your response goes with the report to the Admin, who may still release it.' : 'You confirm that you have read this report. Signing does not mean you agree with every part.'}
        confirmLabel={decision === 'refuse' ? 'Refuse To Sign' : 'Sign As Read'}
        tone={decision === 'refuse' ? 'warning' : 'primary'}
        confirmIcon={<Icon as={decision === 'refuse' ? Ban : FilePen} />}
        loading={sign.isPending}
        onConfirm={handleConfirm}
        onCancel={() => { setDecision(null) }}
      />
    </Stack>
  )
  //#endregion
}
